using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupportTicketSystem.Models;

// ── Enums ─────────────────────────────────────────────────────────────────

public enum TicketStatus
{
    [Display(Name = "Open")]           Open = 0,
    [Display(Name = "In Progress")]    InProgress = 1,
    [Display(Name = "Awaiting Client")]AwaitingClient = 2,
    [Display(Name = "Resolved")]       Resolved = 3,
    [Display(Name = "Closed")]         Closed = 4
}

public enum TicketPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum TicketCategory
{
    [Display(Name = "General Inquiry")]   GeneralInquiry = 0,
    [Display(Name = "Technical Issue")]   TechnicalIssue = 1,
    [Display(Name = "Billing")]           Billing = 2,
    [Display(Name = "Account Access")]    AccountAccess = 3,
    [Display(Name = "Feature Request")]   FeatureRequest = 4,
    [Display(Name = "Bug Report")]        BugReport = 5
}

// ── Ticket Entity ─────────────────────────────────────────────────────────

public class Ticket
{
    [Key]
    public int TicketId { get; set; }

    [Required, MaxLength(10)]
    public string TicketNumber { get; set; } = string.Empty; // e.g. TKT-00001

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public TicketCategory Category { get; set; } = TicketCategory.GeneralInquiry;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ResolvedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    // ── Foreign Keys ──────────────────────────────────────────────────────

    [Required]
    public string CreatedById { get; set; } = string.Empty;

    [ForeignKey(nameof(CreatedById))]
    public ApplicationUser CreatedBy { get; set; } = null!;

    public string? AssignedToId { get; set; }

    [ForeignKey(nameof(AssignedToId))]
    public ApplicationUser? AssignedTo { get; set; }

    // ── Navigation ────────────────────────────────────────────────────────

    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
    public ICollection<TicketHistory> History { get; set; } = new List<TicketHistory>();
}
