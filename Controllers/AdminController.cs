using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Data;
using SupportTicketSystem.Models;
using SupportTicketSystem.Models.ViewModels;

namespace SupportTicketSystem.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AdminController(AppDbContext db, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // ── User Management ──────────────────────────────────────────────────
    public async Task<IActionResult> Users()
    {
        var users = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
        var vm = new UserManagementViewModel();

        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            vm.Users.Add(new UserWithRole
            {
                User = u,
                Role = roles.FirstOrDefault() ?? "None"
            });
        }

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> EditUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var roles = await _userManager.GetRolesAsync(user);
        var vm = new EditUserViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email!,
            Department = user.Department,
            Role = roles.FirstOrDefault() ?? AppRoles.Client,
            IsActive = user.IsActive
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(EditUserViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null) return NotFound();

        user.FullName = model.FullName;
        user.Department = model.Department;
        user.IsActive = model.IsActive;
        await _userManager.UpdateAsync(user);

        // Update role
        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(model.Role))
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, model.Role);
        }

        TempData["Success"] = $"User {user.FullName} updated.";
        return RedirectToAction(nameof(Users));
    }

    // ── Analytics ─────────────────────────────────────────────────────────
    public async Task<IActionResult> Analytics()
    {
        var tickets = await _db.Tickets
            .Include(t => t.AssignedTo)
            .ToListAsync();

        var vm = new DashboardViewModel
        {
            TotalTickets = tickets.Count,
            OpenTickets = tickets.Count(t => t.Status == TicketStatus.Open),
            InProgressTickets = tickets.Count(t => t.Status == TicketStatus.InProgress),
            ResolvedTickets = tickets.Count(t => t.Status == TicketStatus.Resolved),
            ClosedTickets = tickets.Count(t => t.Status == TicketStatus.Closed),
            CriticalTickets = tickets.Count(t => t.Priority == TicketPriority.Critical),
            UnassignedTickets = tickets.Count(t => t.AssignedToId == null)
        };

        var resolved = tickets.Where(t => t.ResolvedAt.HasValue).ToList();
        vm.AvgResolutionHours = resolved.Any()
            ? Math.Round(resolved.Average(t => (t.ResolvedAt!.Value - t.CreatedAt).TotalHours), 1)
            : 0;

        vm.TicketsByCategory = tickets.GroupBy(t => t.Category.ToString())
            .ToDictionary(g => g.Key, g => g.Count());
        vm.TicketsByPriority = tickets.GroupBy(t => t.Priority.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        for (int i = 29; i >= 0; i--)
        {
            var date = DateTime.UtcNow.Date.AddDays(-i);
            vm.TicketsPerDay[date.ToString("MMM dd")] = tickets.Count(t => t.CreatedAt.Date == date);
        }

        var agents = await _userManager.GetUsersInRoleAsync(AppRoles.SupportAgent);
        foreach (var agent in agents)
        {
            var agentTickets = tickets.Where(t => t.AssignedToId == agent.Id).ToList();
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

        return View(vm);
    }
}
