using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupportTicketSystem.Models;

/// <summary>
/// Represents a comment or reply on a ticket — visible to agents and the client who created it.
/// </summary>
public class TicketComment
{
    [Key]
    public int CommentId { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    /// <summary>If true the comment is only visible to agents and admins (not the client).</summary>
    public bool IsInternal { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ── Foreign Keys ──────────────────────────────────────────────────────
    public int TicketId { get; set; }

    [ForeignKey(nameof(TicketId))]
    public Ticket Ticket { get; set; } = null!;

    [Required]
    public string AuthorId { get; set; } = string.Empty;

    [ForeignKey(nameof(AuthorId))]
    public ApplicationUser Author { get; set; } = null!;
}
