using FluentValidation;
using FluentValidation.AspNetCore;
using Keystone.Api;
using Keystone.Api.Data;
using Keystone.Api.Data.Interceptors;
using Keystone.Api.Features.ApiKeys.Create;
using Keystone.Api.Features.ApiKeys.List;
using Keystone.Api.Features.ApiKeys.Revoke;
using Keystone.Api.Features.Attachments.Create;
using Keystone.Api.Features.Attachments.ListByTask;
using Keystone.Api.Features.Auth.Login;
using Keystone.Api.Features.Auth.Register;
using Keystone.Api.Features.Comments.Create;
using Keystone.Api.Features.Comments.ListByTask;
using Keystone.Api.Features.Health.Live;
using Keystone.Api.Features.Health.Ready;
using Keystone.Api.Features.Invites.Accept;
using Keystone.Api.Features.Invites.Create;
using Keystone.Api.Features.Invites.List;
using Keystone.Api.Features.Labels.Assign;
using Keystone.Api.Features.Labels.Create;
using Keystone.Api.Features.Labels.List;
using Keystone.Api.Features.Labels.Unassign;
using Keystone.Api.Features.Memberships.ChangeRole;
using Keystone.Api.Features.Memberships.List;
using Keystone.Api.Features.Organizations.Create;
using Keystone.Api.Features.Organizations.Delete;
using Keystone.Api.Features.Organizations.List;
using Keystone.Api.Features.Projects.Create;
using Keystone.Api.Features.Projects.Delete;
using Keystone.Api.Features.Projects.GetById;
using Keystone.Api.Features.Projects.List;
using Keystone.Api.Features.Tasks.Create;
using Keystone.Api.Features.Tasks.Delete;
using Keystone.Api.Features.Tasks.ListByProject;
using Keystone.Api.Features.Tasks.Update;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Auth.ApiKey;
using Keystone.Api.Infrastructure.Auth.Jwt;
using Keystone.Api.Infrastructure.Background;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Idempotency;
using Keystone.Api.Infrastructure.Logging;
using Keystone.Api.Infrastructure.Security;
using Keystone.Api.Infrastructure.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Exporter;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(o =>
{
    o.ValidateOnBuild = true;
    o.ValidateScopes = true;
});

builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

builder.Host.UseSerilog((ctx, sp, cfg) =>
{
    cfg.ReadFrom.Configuration(ctx.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

var appSettings = builder.Configuration.GetSection("AppSettings").Get<AppSettings>() ?? new AppSettings();

builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<AppSettings>>().Value);

builder.Services.AddHttpContextAccessor();
#pragma warning disable CS0618
builder.Services.AddSingleton<ISystemClock, SystemClock>();
#pragma warning restore CS0618
builder.Services.AddScoped<CurrentUserAccessor>();
builder.Services.AddSingleton<JwtTokenService>();

builder.Services.AddScoped<AuditSaveChangesInterceptor>();
builder.Services.AddScoped<OutboxSaveChangesInterceptor>();

builder.Services.AddDbContext<AppDbContext>((sp, opt) =>
{
    var cs = builder.Configuration.GetConnectionString("Default") ?? "Data Source=keystone.db";
    opt.UseSqlite(cs);

    opt.AddInterceptors(
        sp.GetRequiredService<AuditSaveChangesInterceptor>(),
        sp.GetRequiredService<OutboxSaveChangesInterceptor>()
    );
});

const string CompositeScheme = "Composite";

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CompositeScheme;
        options.DefaultChallengeScheme = CompositeScheme;
    })
    .AddPolicyScheme(CompositeScheme, CompositeScheme, options =>
    {
        options.ForwardDefaultSelector = ctx =>
        {
            var hasApiKey = ctx.Request.Headers.ContainsKey("XApiKey");
            return hasApiKey ? "ApiKey" : JwtBearerDefaults.AuthenticationScheme;
        };
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = JwtTokenService.BuildTokenValidationParameters(builder.Configuration);
    })
    .AddScheme<ApiKeySchemeOptions, ApiKeyAuthenticationHandler>("ApiKey", _ => { });

builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    o.AddPolicy("UserOnly", p =>
        p.RequireAssertion(ctx =>
        {
            var authType = ctx.User.FindFirst("auth_type")?.Value;
            return string.IsNullOrEmpty(authType) || string.Equals(authType, "Jwt", StringComparison.OrdinalIgnoreCase);
        }));

    o.AddPolicy("OrgAdminOrOwner", p =>
        p.RequireAssertion(ctx =>
            ctx.User.HasClaim("orgRole", "Owner") || ctx.User.HasClaim("orgRole", "Admin")));
});

builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ApiAuthorizationMiddlewareResultHandler>();

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddSingleton(SecurityHeadersPolicy.Build());

if (!builder.Environment.IsEnvironment("Test"))
{
    builder.Services.AddRateLimiter(options =>
    {
        var permitLimit = Math.Max(1, appSettings.RateLimiting.AuthPermitLimit);
        var windowSeconds = Math.Max(1, appSettings.RateLimiting.AuthWindowSeconds);
        var queueLimit = Math.Max(0, appSettings.RateLimiting.AuthQueueLimit);

        options.AddFixedWindowLimiter("AuthLimiter", o =>
        {
            o.Window = TimeSpan.FromSeconds(windowSeconds);
            o.PermitLimit = permitLimit;
            o.QueueLimit = queueLimit;
        });
    });
}

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddRuntimeInstrumentation()
            .AddMeter(KeystoneMetrics.MeterName)
            .AddPrometheusExporter();
    });

builder.Services.Configure<IdempotencyOptions>(builder.Configuration.GetSection("Idempotency"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<IdempotencyOptions>>().Value);

builder.Services.AddScoped<IOutboxProcessor, OutboxProcessor>();
builder.Services.AddHostedService<OutboxProcessorHostedService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseSerilogRequestLogging();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseSecurityHeaders(SecurityHeadersPolicy.Build());

if (!app.Environment.IsEnvironment("Test"))
{
    app.UseRateLimiter();
}

app.UseMiddleware<LogEnrichmentMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<IdempotencyMiddleware>();

// Map endpoints
RegisterEndpoint.Map(app);
LoginEndpoint.Map(app);

CreateOrganizationEndpoint.Map(app);
ListOrganizationsEndpoint.Map(app);
DeleteOrganizationEndpoint.Map(app);

ListMembersEndpoint.Map(app);
ChangeMemberRoleEndpoint.Map(app);

CreateInviteEndpoint.Map(app);
ListInvitesEndpoint.Map(app);
AcceptInviteEndpoint.Map(app);

CreateProjectEndpoint.Map(app);
ListProjectsEndpoint.Map(app);
GetProjectByIdEndpoint.Map(app);
DeleteProjectEndpoint.Map(app);

CreateTaskEndpoint.Map(app);
ListTasksByProjectEndpoint.Map(app);
UpdateTaskEndpoint.Map(app);
DeleteTaskEndpoint.Map(app);

CreateLabelEndpoint.Map(app);
ListLabelsEndpoint.Map(app);
AssignLabelEndpoint.Map(app);
UnassignLabelEndpoint.Map(app);

CreateCommentEndpoint.Map(app);
ListCommentsByTaskEndpoint.Map(app);

CreateAttachmentMetaEndpoint.Map(app);
ListAttachmentsByTaskEndpoint.Map(app);

CreateApiKeyEndpoint.Map(app);
ListApiKeysEndpoint.Map(app);
RevokeApiKeyEndpoint.Map(app);

LiveEndpoint.Map(app);
ReadyEndpoint.Map(app);

app.MapPrometheusScrapingEndpoint("/metrics")
    .AllowAnonymous();

app.Run();

public partial class Program
{
}
