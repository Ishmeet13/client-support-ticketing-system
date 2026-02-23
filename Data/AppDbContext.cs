using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Models;

namespace SupportTicketSystem.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ── Ticket ────────────────────────────────────────────────────────
        builder.Entity<Ticket>(e =>
        {
            e.HasIndex(t => t.TicketNumber).IsUnique();
            e.HasIndex(t => t.Status);
            e.HasIndex(t => t.Priority);
            e.HasIndex(t => t.CreatedAt);

            e.HasOne(t => t.CreatedBy)
             .WithMany(u => u.CreatedTickets)
             .HasForeignKey(t => t.CreatedById)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(t => t.AssignedTo)
             .WithMany(u => u.AssignedTickets)
             .HasForeignKey(t => t.AssignedToId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // ── Comment ───────────────────────────────────────────────────────
        builder.Entity<TicketComment>(e =>
        {
            e.HasOne(c => c.Ticket)
             .WithMany(t => t.Comments)
             .HasForeignKey(c => c.TicketId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(c => c.Author)
             .WithMany(u => u.Comments)
             .HasForeignKey(c => c.AuthorId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── History ───────────────────────────────────────────────────────
        builder.Entity<TicketHistory>(e =>
        {
            e.HasIndex(h => h.Timestamp);

            e.HasOne(h => h.Ticket)
             .WithMany(t => t.History)
             .HasForeignKey(h => h.TicketId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(h => h.ChangedBy)
             .WithMany()
             .HasForeignKey(h => h.ChangedById)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
