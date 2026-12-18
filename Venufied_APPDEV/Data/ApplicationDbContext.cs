using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
        public DbSet<Venue> Venues => Set<Venue>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<BookingEquipment> BookingEquipments => Set<BookingEquipment>();
        public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserAccount>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<UserAccount>()
                .HasIndex(u => u.IdNumber)
                .IsUnique();

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.UserAccount)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Venue)
                .WithMany(v => v.Bookings)
                .HasForeignKey(b => b.VenueId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BookingEquipment>()
                .HasOne(e => e.Booking)
                .WithMany(b => b.EquipmentItems)
                .HasForeignKey(e => e.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CalendarEvent>()
                .HasOne(c => c.Venue)
                .WithMany()
                .HasForeignKey(c => c.VenueId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.UserAccount)
                .WithMany()
                .HasForeignKey(n => n.UserAccountId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ChatMessage>()
                .HasOne(c => c.UserAccount)
                .WithMany()
                .HasForeignKey(c => c.UserAccountId)
                .OnDelete(DeleteBehavior.Cascade);

            // Fast lookup of one user's most recent messages
            modelBuilder.Entity<ChatMessage>()
                .HasIndex(c => new { c.UserAccountId, c.Id });
        }
    }
}