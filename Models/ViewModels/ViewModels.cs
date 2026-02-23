using System.ComponentModel.DataAnnotations;

namespace SupportTicketSystem.Models.ViewModels;

// ═══════════════════════════════════════════════════════════════════════════
// AUTH VIEW MODELS
// ═══════════════════════════════════════════════════════════════════════════

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}

public class RegisterViewModel
{
    [Required, MaxLength(100)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    [Compare("Password", ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Department { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════════
// TICKET VIEW MODELS
// ═══════════════════════════════════════════════════════════════════════════

public class CreateTicketViewModel
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public TicketCategory Category { get; set; } = TicketCategory.GeneralInquiry;
}

public class TicketDetailViewModel
{
    public Ticket Ticket { get; set; } = null!;
    public List<TicketComment> Comments { get; set; } = new();
    public List<TicketHistory> History { get; set; } = new();
    public string? NewComment { get; set; }
    public bool IsInternalComment { get; set; }
    public TicketStatus? NewStatus { get; set; }
    public string? AssignToUserId { get; set; }
    public List<ApplicationUser> AvailableAgents { get; set; } = new();
    public bool CanChangeStatus { get; set; }
    public bool CanAssign { get; set; }
    public bool CanComment { get; set; }
    public bool IsStaffView { get; set; }
}

public class TicketListViewModel
{
    public List<Ticket> Tickets { get; set; } = new();
    public string? StatusFilter { get; set; }
    public string? PriorityFilter { get; set; }
    public string? CategoryFilter { get; set; }
    public string? SearchTerm { get; set; }
    public string? SortBy { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalTickets { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════════
// DASHBOARD & ANALYTICS VIEW MODELS
// ═══════════════════════════════════════════════════════════════════════════

public class DashboardViewModel
{
    public int TotalTickets { get; set; }
    public int OpenTickets { get; set; }
    public int InProgressTickets { get; set; }
    public int ResolvedTickets { get; set; }
    public int ClosedTickets { get; set; }
    public int CriticalTickets { get; set; }
    public int UnassignedTickets { get; set; }
    public double AvgResolutionHours { get; set; }
    public List<Ticket> RecentTickets { get; set; } = new();
    public Dictionary<string, int> TicketsByCategory { get; set; } = new();
    public Dictionary<string, int> TicketsByPriority { get; set; } = new();
    public Dictionary<string, int> TicketsPerDay { get; set; } = new();   // last 7 days
    public List<AgentPerformance> AgentStats { get; set; } = new();
}

public class AgentPerformance
{
    public string AgentName { get; set; } = string.Empty;
    public int AssignedCount { get; set; }
    public int ResolvedCount { get; set; }
    public double AvgResolutionHours { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════════
// ADMIN VIEW MODELS
// ═══════════════════════════════════════════════════════════════════════════

public class UserManagementViewModel
{
    public List<UserWithRole> Users { get; set; } = new();
}

public class UserWithRole
{
    public ApplicationUser User { get; set; } = null!;
    public string Role { get; set; } = string.Empty;
}

public class EditUserViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
