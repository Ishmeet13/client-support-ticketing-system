using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Data;
using SupportTicketSystem.Models;
using SupportTicketSystem.Models.ViewModels;

namespace SupportTicketSystem.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        var roles = await _userManager.GetRolesAsync(user);
        var isClient = roles.Contains(AppRoles.Client);

        // Base query — clients see only their own tickets
        IQueryable<Ticket> query = _db.Tickets;
        if (isClient)
            query = query.Where(t => t.CreatedById == user.Id);

        var allTickets = await query.ToListAsync();

        var vm = new DashboardViewModel
        {
            TotalTickets = allTickets.Count,
            OpenTickets = allTickets.Count(t => t.Status == TicketStatus.Open),
            InProgressTickets = allTickets.Count(t => t.Status == TicketStatus.InProgress),
            ResolvedTickets = allTickets.Count(t => t.Status == TicketStatus.Resolved),
            ClosedTickets = allTickets.Count(t => t.Status == TicketStatus.Closed),
            CriticalTickets = allTickets.Count(t => t.Priority == TicketPriority.Critical && t.Status < TicketStatus.Resolved),
            UnassignedTickets = allTickets.Count(t => t.AssignedToId == null && t.Status == TicketStatus.Open),
            RecentTickets = await query
                .Include(t => t.CreatedBy)
                .Include(t => t.AssignedTo)
                .OrderByDescending(t => t.CreatedAt)
                .Take(10)
                .ToListAsync()
        };

        // Average resolution time
        var resolved = allTickets.Where(t => t.ResolvedAt.HasValue).ToList();
        vm.AvgResolutionHours = resolved.Any()
            ? Math.Round(resolved.Average(t => (t.ResolvedAt!.Value - t.CreatedAt).TotalHours), 1)
            : 0;

        // Tickets by category
        vm.TicketsByCategory = allTickets
            .GroupBy(t => t.Category.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        // Tickets by priority
        vm.TicketsByPriority = allTickets
            .GroupBy(t => t.Priority.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        // Tickets per day (last 7 days)
        for (int i = 6; i >= 0; i--)
        {
            var date = DateTime.UtcNow.Date.AddDays(-i);
            var label = date.ToString("MMM dd");
            vm.TicketsPerDay[label] = allTickets.Count(t => t.CreatedAt.Date == date);
        }

        // Agent performance (admin/agent only)
        if (!isClient)
        {
            var agentUsers = await _userManager.GetUsersInRoleAsync(AppRoles.SupportAgent);
            foreach (var agent in agentUsers)
            {
                var agentTickets = allTickets.Where(t => t.AssignedToId == agent.Id).ToList();
                var agentResolved = agentTickets.Where(t => t.ResolvedAt.HasValue).ToList();

                vm.AgentStats.Add(new AgentPerformance
                {
                    AgentName = agent.FullName,
                    AssignedCount = agentTickets.Count,
                    ResolvedCount = agentResolved.Count,
                    AvgResolutionHours = agentResolved.Any()
                        ? Math.Round(agentResolved.Average(t => (t.ResolvedAt!.Value - t.CreatedAt).TotalHours), 1)
                        : 0
                });
            }
        }

        ViewBag.UserRole = roles.FirstOrDefault() ?? "Client";
        ViewBag.UserName = user.FullName;
        return View(vm);
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
