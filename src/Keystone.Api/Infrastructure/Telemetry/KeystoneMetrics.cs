using System.Diagnostics.Metrics;

namespace Keystone.Api.Infrastructure.Telemetry;

public static class KeystoneMetrics
{
    public const string MeterName = "Keystone";

    private static readonly Meter Meter = new(MeterName);

    public static readonly Counter<long> InvitesAccepted =
        Meter.CreateCounter<long>("keystone.invites.accepted");

    public static readonly Counter<long> ProjectsCreated =
        Meter.CreateCounter<long>("keystone.projects.created");

    public static readonly Counter<long> ApiKeysCreated =
        Meter.CreateCounter<long>("keystone.apikeys.created");
}
