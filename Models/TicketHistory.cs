using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupportTicketSystem.Models;

/// <summary>
/// Immutable audit log — every status change, assignment, or priority update is recorded here.
/// </summary>
public class TicketHistory
{
    [Key]
    public int HistoryId { get; set; }

    [Required, MaxLength(100)]
    public string Action { get; set; } = string.Empty; // e.g. "Status Changed", "Assigned"

    [MaxLength(100)]
    public string? OldValue { get; set; }

    [MaxLength(100)]
    public string? NewValue { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // ── Foreign Keys ──────────────────────────────────────────────────────

    public int TicketId { get; set; }

    [ForeignKey(nameof(TicketId))]
    public Ticket Ticket { get; set; } = null!;

    [Required]
    public string ChangedById { get; set; } = string.Empty;

    [ForeignKey(nameof(ChangedById))]
    public ApplicationUser ChangedBy { get; set; } = null!;
}
