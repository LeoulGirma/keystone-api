using Keystone.Core.Abstractions;

namespace Keystone.Core.Entities;

public class Organization : ISoftDeletable
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<Membership> Memberships { get; set; } = new List<Membership>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
    public ICollection<Invite> Invites { get; set; } = new List<Invite>();
    public ICollection<Label> Labels { get; set; } = new List<Label>();
    public ICollection<ApiKey> ApiKeys { get; set; } = new List<ApiKey>();
}