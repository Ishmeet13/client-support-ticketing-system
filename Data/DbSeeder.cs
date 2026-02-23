using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Models;

namespace SupportTicketSystem.Data;

/// <summary>
/// Seeds roles, demo users, and 500+ simulated tickets on first run.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<AppDbContext>();

        await db.Database.EnsureCreatedAsync();

        // ── 1. Roles ──────────────────────────────────────────────────────
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // ── 2. Demo Users ─────────────────────────────────────────────────
        var admin = await EnsureUser(userManager, "admin@tickets.com",  "Admin@123",  "Sarah Chen",      "IT Administration", AppRoles.Admin);
        var agent1 = await EnsureUser(userManager, "agent1@tickets.com", "Agent@123",  "James Rodriguez", "Support Team",      AppRoles.SupportAgent);
        var agent2 = await EnsureUser(userManager, "agent2@tickets.com", "Agent@123",  "Priya Sharma",    "Support Team",      AppRoles.SupportAgent);
        var agent3 = await EnsureUser(userManager, "agent3@tickets.com", "Agent@123",  "Mike O'Brien",    "Support Team",      AppRoles.SupportAgent);
        var client1 = await EnsureUser(userManager, "client1@tickets.com","Client@123", "Emily Watson",   "Marketing",         AppRoles.Client);
        var client2 = await EnsureUser(userManager, "client2@tickets.com","Client@123", "David Kim",      "Sales",             AppRoles.Client);
        var client3 = await EnsureUser(userManager, "client3@tickets.com","Client@123", "Lisa Park",      "Finance",           AppRoles.Client);

        // ── 3. Seed 500+ tickets if empty ─────────────────────────────────
        if (!await db.Tickets.AnyAsync())
        {
            var agents = new[] { agent1, agent2, agent3 };
            var clients = new[] { client1, client2, client3 };
            var rng = new Random(42); // deterministic seed

            var titles = new[]
            {
                "Cannot access email", "Password reset not working", "VPN connection drops",
                "Slow application performance", "Printer not responding", "Software license expired",
                "New laptop request", "Monitor flickering issue", "Keyboard shortcut not working",
                "Meeting room booking error", "File sharing permissions", "Browser crashes frequently",
                "Outlook calendar sync issue", "Two-factor auth problem", "Wi-Fi connectivity issue",
                "Desktop icon missing", "Application installation request", "Data export failing",
                "Report generation error", "Dashboard not loading", "Database timeout error",
                "API integration issue", "Mobile app crashing", "Billing discrepancy found",
                "Account locked out", "Feature request: dark mode", "Excel macro broken",
                "Teams call quality poor", "Backup restoration needed", "Security alert notification",
                "Disk space running low", "USB device not recognized", "Screen resolution issue",
                "Permission denied on shared drive", "CRM data not syncing", "Invoice template update",
                "Onboarding access setup", "Remote desktop connection issue", "Cloud storage quota",
                "Automated report schedule"
            };

            var descriptions = new[]
            {
                "I've been experiencing this issue since yesterday morning. Tried restarting but it persists.",
                "This started after the latest system update. Need urgent assistance as it blocks my work.",
                "Intermittent issue that occurs roughly every 2 hours. Attached screenshots for reference.",
                "This has been a recurring problem for the past week. Previous ticket was closed prematurely.",
                "Critical for upcoming client presentation tomorrow. Please prioritize.",
                "Multiple team members are experiencing the same issue. Seems to be a widespread problem.",
                "Followed the troubleshooting guide but none of the steps resolved it.",
                "This worked fine last week. No configuration changes were made on our end.",
                "Need this resolved before end of quarter deadline. Impact: 15+ users affected.",
                "Error message: 'Connection timed out'. Happens consistently at the same time each day."
            };

            var tickets = new List<Ticket>();
            int ticketNum = 1;

            for (int i = 0; i < 520; i++)
            {
                var client = clients[rng.Next(clients.Length)];
                var daysAgo = rng.Next(0, 90);
                var createdAt = DateTime.UtcNow.AddDays(-daysAgo).AddHours(rng.Next(8, 18)).AddMinutes(rng.Next(0, 60));
                var status = (TicketStatus)rng.Next(0, 5);
                var priority = (TicketPriority)rng.Next(0, 4);
                var category = (TicketCategory)rng.Next(0, 6);

                var ticket = new Ticket
                {
                    TicketNumber = $"TKT-{ticketNum:D5}",
                    Title = titles[rng.Next(titles.Length)],
                    Description = descriptions[rng.Next(descriptions.Length)],
                    Status = status,
                    Priority = priority,
                    Category = category,
                    CreatedAt = createdAt,
                    UpdatedAt = createdAt.AddHours(rng.Next(1, 72)),
                    CreatedById = client.Id,
                    AssignedToId = status != TicketStatus.Open ? agents[rng.Next(agents.Length)].Id : null,
                    ResolvedAt = status >= TicketStatus.Resolved ? createdAt.AddHours(rng.Next(2, 120)) : null,
                    ClosedAt = status == TicketStatus.Closed ? createdAt.AddHours(rng.Next(24, 168)) : null,
                };

                tickets.Add(ticket);
                ticketNum++;
            }

            db.Tickets.AddRange(tickets);
            await db.SaveChangesAsync();

            // Add sample history entries for status changes
            var savedTickets = await db.Tickets.ToListAsync();
            var historyEntries = new List<TicketHistory>();

            foreach (var t in savedTickets.Where(t => t.Status != TicketStatus.Open).Take(300))
            {
                historyEntries.Add(new TicketHistory
                {
                    TicketId = t.TicketId,
                    Action = "Status Changed",
                    OldValue = "Open",
                    NewValue = t.Status.ToString(),
                    ChangedById = t.AssignedToId ?? admin.Id,
                    Timestamp = t.CreatedAt.AddHours(rng.Next(1, 24))
                });

                if (t.AssignedToId != null)
                {
                    historyEntries.Add(new TicketHistory
                    {
                        TicketId = t.TicketId,
                        Action = "Assigned",
                        OldValue = "Unassigned",
                        NewValue = agents.First(a => a.Id == t.AssignedToId).FullName,
                        ChangedById = admin.Id,
                        Timestamp = t.CreatedAt.AddMinutes(rng.Next(10, 120))
                    });
                }
            }

            db.TicketHistories.AddRange(historyEntries);

            // Add sample comments
            var comments = new List<TicketComment>();
            foreach (var t in savedTickets.Where(t => t.Status >= TicketStatus.InProgress).Take(200))
            {
                comments.Add(new TicketComment
                {
                    TicketId = t.TicketId,
                    Content = "Looking into this issue. Will update shortly.",
                    AuthorId = t.AssignedToId ?? agent1.Id,
                    CreatedAt = t.CreatedAt.AddHours(rng.Next(1, 12))
                });

                if (t.Status >= TicketStatus.Resolved)
                {
                    comments.Add(new TicketComment
                    {
                        TicketId = t.TicketId,
                        Content = "Issue has been identified and resolved. Please verify on your end.",
                        AuthorId = t.AssignedToId ?? agent1.Id,
                        CreatedAt = t.CreatedAt.AddHours(rng.Next(12, 48))
                    });
                }
            }

            db.TicketComments.AddRange(comments);
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUser(
        UserManager<ApplicationUser> userManager,
        string email, string password, string fullName, string dept, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                Department = dept,
                EmailConfirmed = true
            };
            await userManager.CreateAsync(user, password);
            await userManager.AddToRoleAsync(user, role);
        }
        return user;
    }
}
