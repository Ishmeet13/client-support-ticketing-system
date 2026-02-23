using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Data;
using SupportTicketSystem.Models;
using SupportTicketSystem.Models.ViewModels;

namespace SupportTicketSystem.Controllers;

[Authorize]
public class TicketsController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private const int PageSize = 15;

    public TicketsController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // ══════════════════════════════════════════════════════════════════════
    // LIST — with filtering, searching, sorting, pagination
    // ══════════════════════════════════════════════════════════════════════
    public async Task<IActionResult> Index(
        string? status, string? priority, string? category,
        string? search, string? sort, int page = 1)
    {
        var user = await _userManager.GetUserAsync(User);
        var roles = await _userManager.GetRolesAsync(user!);
        var isClient = roles.Contains(AppRoles.Client);

        IQueryable<Ticket> query = _db.Tickets
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo);

        // Clients see only their tickets; agents see assigned + unassigned
        if (isClient)
            query = query.Where(t => t.CreatedById == user!.Id);
        else if (roles.Contains(AppRoles.SupportAgent))
            query = query.Where(t => t.AssignedToId == user!.Id || t.AssignedToId == null);

        // Filters
        if (Enum.TryParse<TicketStatus>(status, out var s))
            query = query.Where(t => t.Status == s);
        if (Enum.TryParse<TicketPriority>(priority, out var p))
            query = query.Where(t => t.Priority == p);
        if (Enum.TryParse<TicketCategory>(category, out var c))
            query = query.Where(t => t.Category == c);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t =>
                t.Title.Contains(search) || t.TicketNumber.Contains(search) || t.Description.Contains(search));

        // Sort
        query = sort switch
        {
            "oldest"   => query.OrderBy(t => t.CreatedAt),
            "priority" => query.OrderByDescending(t => t.Priority).ThenByDescending(t => t.CreatedAt),
            "status"   => query.OrderBy(t => t.Status).ThenByDescending(t => t.CreatedAt),
            "updated"  => query.OrderByDescending(t => t.UpdatedAt),
            _          => query.OrderByDescending(t => t.CreatedAt)
        };

        var total = await query.CountAsync();
        var tickets = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

        var vm = new TicketListViewModel
        {
            Tickets = tickets,
            StatusFilter = status,
            PriorityFilter = priority,
            CategoryFilter = category,
            SearchTerm = search,
            SortBy = sort,
            CurrentPage = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalTickets = total
        };

        ViewBag.UserRole = roles.FirstOrDefault();
        return View(vm);
    }

    // ══════════════════════════════════════════════════════════════════════
    // CREATE
    // ══════════════════════════════════════════════════════════════════════
    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTicketViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.GetUserAsync(User);
        var nextNum = (await _db.Tickets.CountAsync()) + 1;

        var ticket = new Ticket
        {
            TicketNumber = $"TKT-{nextNum:D5}",
            Title = model.Title,
            Description = model.Description,
            Priority = model.Priority,
            Category = model.Category,
            CreatedById = user!.Id,
            Status = TicketStatus.Open
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        // Record creation in history
        _db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.TicketId,
            Action = "Ticket Created",
            NewValue = "Open",
            ChangedById = user.Id
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Ticket {ticket.TicketNumber} created successfully.";
        return RedirectToAction(nameof(Details), new { id = ticket.TicketId });
    }

    // ══════════════════════════════════════════════════════════════════════
    // DETAILS — view ticket, comments, history, actions
    // ══════════════════════════════════════════════════════════════════════
    public async Task<IActionResult> Details(int id)
    {
        var ticket = await _db.Tickets
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .FirstOrDefaultAsync(t => t.TicketId == id);

        if (ticket == null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        var roles = await _userManager.GetRolesAsync(user!);
        var isClient = roles.Contains(AppRoles.Client);
        var isStaff = roles.Contains(AppRoles.Admin) || roles.Contains(AppRoles.SupportAgent);

        // Clients can only see their own tickets
        if (isClient && ticket.CreatedById != user!.Id)
            return Forbid();

        var comments = await _db.TicketComments
            .Include(c => c.Author)
            .Where(c => c.TicketId == id)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();

        // Hide internal comments from clients
        if (isClient)
            comments = comments.Where(c => !c.IsInternal).ToList();

        var history = await _db.TicketHistories
            .Include(h => h.ChangedBy)
            .Where(h => h.TicketId == id)
            .OrderByDescending(h => h.Timestamp)
            .ToListAsync();

        var agents = isStaff
            ? (await _userManager.GetUsersInRoleAsync(AppRoles.SupportAgent)).ToList()
            : new List<ApplicationUser>();

        var vm = new TicketDetailViewModel
        {
            Ticket = ticket,
            Comments = comments,
            History = history,
            AvailableAgents = agents,
            CanChangeStatus = isStaff,
            CanAssign = roles.Contains(AppRoles.Admin),
            CanComment = true,
            IsStaffView = isStaff
        };

        ViewBag.UserRole = roles.FirstOrDefault();
        return View(vm);
    }

    // ══════════════════════════════════════════════════════════════════════
    // UPDATE STATUS (POST)
    // ══════════════════════════════════════════════════════════════════════
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.SupportAgent}")]
    public async Task<IActionResult> UpdateStatus(int ticketId, TicketStatus newStatus)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket == null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        var oldStatus = ticket.Status;

        // Validate workflow transitions
        if (!IsValidTransition(oldStatus, newStatus))
        {
            TempData["Error"] = $"Cannot transition from {oldStatus} to {newStatus}.";
            return RedirectToAction(nameof(Details), new { id = ticketId });
        }

        ticket.Status = newStatus;
        ticket.UpdatedAt = DateTime.UtcNow;
        if (newStatus == TicketStatus.Resolved) ticket.ResolvedAt = DateTime.UtcNow;
        if (newStatus == TicketStatus.Closed) ticket.ClosedAt = DateTime.UtcNow;

        _db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticketId,
            Action = "Status Changed",
            OldValue = oldStatus.ToString(),
            NewValue = newStatus.ToString(),
            ChangedById = user!.Id
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Status updated to {newStatus}.";
        return RedirectToAction(nameof(Details), new { id = ticketId });
    }

    // ══════════════════════════════════════════════════════════════════════
    // ASSIGN TICKET (POST)
    // ══════════════════════════════════════════════════════════════════════
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Assign(int ticketId, string agentId)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket == null) return NotFound();

        var agent = await _userManager.FindByIdAsync(agentId);
        var user = await _userManager.GetUserAsync(User);
        var oldAssignee = ticket.AssignedToId != null
            ? (await _userManager.FindByIdAsync(ticket.AssignedToId))?.FullName ?? "Unassigned"
            : "Unassigned";

        ticket.AssignedToId = agentId;
        ticket.UpdatedAt = DateTime.UtcNow;

        // Auto-move to InProgress if still Open
        if (ticket.Status == TicketStatus.Open)
            ticket.Status = TicketStatus.InProgress;

        _db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticketId,
            Action = "Assigned",
            OldValue = oldAssignee,
            NewValue = agent?.FullName ?? "Unknown",
            ChangedById = user!.Id
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Ticket assigned to {agent?.FullName}.";
        return RedirectToAction(nameof(Details), new { id = ticketId });
    }

    // ══════════════════════════════════════════════════════════════════════
    // ADD COMMENT (POST)
    // ══════════════════════════════════════════════════════════════════════
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int ticketId, string content, bool isInternal = false)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Comment cannot be empty.";
            return RedirectToAction(nameof(Details), new { id = ticketId });
        }

        var user = await _userManager.GetUserAsync(User);
        var roles = await _userManager.GetRolesAsync(user!);

        // Only staff can post internal comments
        if (isInternal && roles.Contains(AppRoles.Client))
            isInternal = false;

        _db.TicketComments.Add(new TicketComment
        {
            TicketId = ticketId,
            Content = content,
            IsInternal = isInternal,
            AuthorId = user!.Id
        });

        // Update ticket timestamp
        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket != null) ticket.UpdatedAt = DateTime.UtcNow;

        _db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticketId,
            Action = isInternal ? "Internal Note Added" : "Comment Added",
            ChangedById = user.Id,
            Notes = content.Length > 100 ? content[..100] + "..." : content
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Comment added.";
        return RedirectToAction(nameof(Details), new { id = ticketId });
    }

    // ── Status workflow validation ────────────────────────────────────────
    private static bool IsValidTransition(TicketStatus from, TicketStatus to)
    {
        return (from, to) switch
        {
            (TicketStatus.Open, TicketStatus.InProgress) => true,
            (TicketStatus.Open, TicketStatus.Closed) => true,
            (TicketStatus.InProgress, TicketStatus.AwaitingClient) => true,
            (TicketStatus.InProgress, TicketStatus.Resolved) => true,
            (TicketStatus.InProgress, TicketStatus.Open) => true,        // re-open
            (TicketStatus.AwaitingClient, TicketStatus.InProgress) => true,
            (TicketStatus.AwaitingClient, TicketStatus.Resolved) => true,
            (TicketStatus.Resolved, TicketStatus.Closed) => true,
            (TicketStatus.Resolved, TicketStatus.InProgress) => true,    // re-open
            (TicketStatus.Closed, TicketStatus.Open) => true,            // re-open
            _ => false
        };
    }
}
