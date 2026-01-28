using Keystone.Core.Enums;

namespace Keystone.Core.Entities;

public class Membership
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public OrgRole Role { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}