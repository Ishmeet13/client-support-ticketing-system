using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace SupportTicketSystem.Models;

/// <summary>
/// Extends ASP.NET Identity user with profile fields used across the ticketing system.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Department { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<Ticket> CreatedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
}

/// <summary>
/// Static role name constants used for authorization throughout the app.
/// </summary>
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string SupportAgent = "SupportAgent";
    public const string Client = "Client";

    public static readonly string[] All = { Admin, SupportAgent, Client };
}
