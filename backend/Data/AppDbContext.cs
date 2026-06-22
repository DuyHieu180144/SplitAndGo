using Microsoft.EntityFrameworkCore;
using SplitAndGo.API.Models;

namespace SplitAndGo.API.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<PaymentInfo> PaymentInfos => Set<PaymentInfo>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<TripMember> TripMembers => Set<TripMember>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseMember> ExpenseMembers => Set<ExpenseMember>();
    public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── User ────────────────────────────────────────────────────────────
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasIndex(u => u.GoogleId).IsUnique();

            entity.Property(u => u.Role)
                  .HasConversion<string>();

            entity.Property(u => u.UpdatedAt)
                  .ValueGeneratedOnAddOrUpdate();
        });

        // ── PaymentInfo ──────────────────────────────────────────────────────
        modelBuilder.Entity<PaymentInfo>(entity =>
        {
            // Unique: one PaymentInfo per User
            entity.HasIndex(p => p.UserId).IsUnique();

            entity.Property(p => p.Type)
                  .HasConversion<string>();

            entity.Property(p => p.UpdatedAt)
                  .ValueGeneratedOnAddOrUpdate();

            entity.HasOne(p => p.User)
                  .WithOne(u => u.PaymentInfo)
                  .HasForeignKey<PaymentInfo>(p => p.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Trip ─────────────────────────────────────────────────────────────
        modelBuilder.Entity<Trip>(entity =>
        {
            entity.Property(t => t.Status)
                  .HasConversion<string>();

            entity.Property(t => t.UpdatedAt)
                  .ValueGeneratedOnAddOrUpdate();

            entity.HasOne(t => t.Owner)
                  .WithMany(u => u.OwnedTrips)
                  .HasForeignKey(t => t.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ── TripMember ────────────────────────────────────────────────────────
        modelBuilder.Entity<TripMember>(entity =>
        {
            entity.Property(m => m.MemberType)
                  .HasConversion<string>();

            entity.Property(m => m.InvitationStatus)
                  .HasConversion<string>();

            entity.Property(m => m.PaymentStatus)
                  .HasConversion<string>();

            // Unique: a registered user can appear only once per trip
            entity.HasIndex(m => new { m.TripId, m.UserId })
                  .IsUnique()
                  .HasFilter("`user_id` IS NOT NULL");

            entity.HasOne(m => m.Trip)
                  .WithMany(t => t.Members)
                  .HasForeignKey(m => m.TripId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.User)
                  .WithMany(u => u.TripMemberships)
                  .HasForeignKey(m => m.UserId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // ── Expense ───────────────────────────────────────────────────────────
        modelBuilder.Entity<Expense>(entity =>
        {
            entity.Property(e => e.UpdatedAt)
                  .ValueGeneratedOnAddOrUpdate();

            entity.HasOne(e => e.Trip)
                  .WithMany(t => t.Expenses)
                  .HasForeignKey(e => e.TripId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Creator)
                  .WithMany(u => u.CreatedExpenses)
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ── ExpenseMember ─────────────────────────────────────────────────────
        modelBuilder.Entity<ExpenseMember>(entity =>
        {
            // Unique: a trip member appears at most once per expense
            entity.HasIndex(em => new { em.ExpenseId, em.TripMemberId }).IsUnique();

            entity.HasOne(em => em.Expense)
                  .WithMany(e => e.Members)
                  .HasForeignKey(em => em.ExpenseId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(em => em.TripMember)
                  .WithMany(m => m.ExpenseAllocations)
                  .HasForeignKey(em => em.TripMemberId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ── PaymentRecord ─────────────────────────────────────────────────────
        modelBuilder.Entity<PaymentRecord>(entity =>
        {
            // Unique: one payment record per member per trip
            entity.HasIndex(pr => new { pr.TripId, pr.TripMemberId }).IsUnique();

            entity.HasOne(pr => pr.Trip)
                  .WithMany(t => t.PaymentRecords)
                  .HasForeignKey(pr => pr.TripId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(pr => pr.TripMember)
                  .WithOne(m => m.PaymentRecord)
                  .HasForeignKey<PaymentRecord>(pr => pr.TripMemberId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(pr => pr.ConfirmedByUser)
                  .WithMany(u => u.ConfirmedPayments)
                  .HasForeignKey(pr => pr.ConfirmedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });
        // ── RefreshToken ──────────────────────────────────────────────────────
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasOne(rt => rt.User)
                  .WithMany(u => u.RefreshTokens)
                  .HasForeignKey(rt => rt.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
