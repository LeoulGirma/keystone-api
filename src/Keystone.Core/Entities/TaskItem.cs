using Keystone.Core.Abstractions;
using TaskStatus = Keystone.Core.Enums.TaskStatus;
using TaskPriority = Keystone.Core.Enums.TaskPriority;

namespace Keystone.Core.Entities;

public class TaskItem : ISoftDeletable
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskStatus Status { get; set; }
    public TaskPriority Priority { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<TaskLabel> TaskLabels { get; set; } = new List<TaskLabel>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<AttachmentMeta> Attachments { get; set; } = new List<AttachmentMeta>();
}
