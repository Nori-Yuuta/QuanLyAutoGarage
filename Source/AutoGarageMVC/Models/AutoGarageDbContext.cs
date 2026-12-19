namespace AutoGarageMVC.Models;

using AutoGarageMVC.Models.Entities;
using Microsoft.EntityFrameworkCore;

public class AutoGarageDbContext : DbContext
{
    public AutoGarageDbContext(DbContextOptions<AutoGarageDbContext> o) : base(o) { }

    public DbSet<Car> Cars => Set<Car>();
    public DbSet<Accessory> Accessories => Set<Accessory>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<News> News => Set<News>();
    public DbSet<TestDriveBooking> TestDriveBookings => Set<TestDriveBooking>();
    public DbSet<ServiceAppointment> ServiceAppointments => Set<ServiceAppointment>();
    public DbSet<TradeInValuation> TradeInValuations => Set<TradeInValuation>();
    public DbSet<ServiceHistoryRecord> ServiceHistoryRecords => Set<ServiceHistoryRecord>();
    public DbSet<CustomerLead> CustomerLeads => Set<CustomerLead>();
    public DbSet<CarDepositBooking> CarDepositBookings => Set<CarDepositBooking>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<Dealer> Dealers => Set<Dealer>();
    public DbSet<VehicleUnit> VehicleUnits => Set<VehicleUnit>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        mb.Entity<User>().HasIndex(u => u.Email).IsUnique();
        mb.Entity<Order>().HasIndex(o => o.OrderCode).IsUnique();
        mb.Entity<ChatMessage>().HasIndex(m => m.SessionId);
        mb.Entity<ProductReview>().HasIndex(r => new { r.ItemType, r.ItemId });
        mb.Entity<WishlistItem>().HasIndex(w => new { w.UserId, w.ItemType, w.ItemId }).IsUnique();

        // User - ProductReviews (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.ProductReviews)
            .WithOne(r => r.User!)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // User - WishlistItems (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.WishlistItems)
            .WithOne(w => w.User!)
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // User - Orders (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.Orders)
            .WithOne(o => o.User!)
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Order - OrderItems (1 - N)
        mb.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne(i => i.Order!)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Accessory - OrderItems (1 - N)
        mb.Entity<Accessory>()
            .HasMany(a => a.OrderItems)
            .WithOne(i => i.Accessory!)
            .HasForeignKey(i => i.AccessoryId)
            .OnDelete(DeleteBehavior.SetNull);

        // User - ChatMessages (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.ChatMessages)
            .WithOne(m => m.User!)
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // User - News (1 - N Author)
        mb.Entity<User>()
            .HasMany(u => u.NewsArticles)
            .WithOne(n => n.Author!)
            .HasForeignKey(n => n.AuthorId)
            .OnDelete(DeleteBehavior.SetNull);

        // User - Notifications (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.Notifications)
            .WithOne(n => n.User!)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // User - TestDriveBookings (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.TestDriveBookings)
            .WithOne(b => b.User!)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Car - TestDriveBookings (1 - N)
        mb.Entity<Car>()
            .HasMany(c => c.TestDriveBookings)
            .WithOne(b => b.Car!)
            .HasForeignKey(b => b.CarId)
            .OnDelete(DeleteBehavior.SetNull);

        // User - ServiceAppointments (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.ServiceAppointments)
            .WithOne(s => s.User!)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // User - TradeInValuations (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.TradeInValuations)
            .WithOne(t => t.User!)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // User - CarDepositBookings (1 - N)
        mb.Entity<User>()
            .HasMany(u => u.CarDepositBookings)
            .WithOne(d => d.User!)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Car - CarDepositBookings (1 - N)
        mb.Entity<Car>()
            .HasMany(c => c.CarDepositBookings)
            .WithOne(d => d.Car!)
            .HasForeignKey(d => d.CarId)
            .OnDelete(DeleteBehavior.SetNull);

        // User / ServiceAppointment - ServiceHistoryRecords (1 - N)
        mb.Entity<ServiceHistoryRecord>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        mb.Entity<ServiceHistoryRecord>()
            .HasOne(r => r.ServiceAppointment)
            .WithMany()
            .HasForeignKey(r => r.ServiceAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        // User / Car - CustomerLeads (1 - N)
        mb.Entity<CustomerLead>()
            .HasOne(l => l.User)
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        mb.Entity<CustomerLead>()
            .HasOne(l => l.Car)
            .WithMany()
            .HasForeignKey(l => l.CarId)
            .OnDelete(DeleteBehavior.SetNull);

        // Business Indexes for High Performance Lookup
        mb.Entity<Event>().HasIndex(e => e.Code);
        mb.Entity<VehicleUnit>().HasIndex(v => v.VinNumber).IsUnique();
        mb.Entity<VehicleUnit>()
            .HasOne(v => v.Car)
            .WithMany()
            .HasForeignKey(v => v.CarId)
            .OnDelete(DeleteBehavior.Cascade);
        mb.Entity<VehicleUnit>()
            .HasOne(v => v.Dealer)
            .WithMany()
            .HasForeignKey(v => v.DealerId)
            .OnDelete(DeleteBehavior.SetNull);
        mb.Entity<VehicleUnit>()
            .HasOne(v => v.CarDepositBooking)
            .WithMany()
            .HasForeignKey(v => v.CarDepositBookingId)
            .OnDelete(DeleteBehavior.NoAction);
        mb.Entity<CarDepositBooking>().HasIndex(d => d.DepositCode).IsUnique();
        mb.Entity<ServiceHistoryRecord>().HasIndex(r => r.LicensePlate);
        mb.Entity<ServiceHistoryRecord>().HasIndex(r => r.VinNumber);
        mb.Entity<ServiceAppointment>().HasIndex(s => s.LicensePlate);
        mb.Entity<CustomerLead>().HasIndex(l => l.PhoneNumber);
        mb.Entity<CustomerLead>().HasIndex(l => l.Stage);

        // Precision configurations
        mb.Entity<Car>().Property(c => c.PriceNumeric).HasColumnType("decimal(18,2)");
        mb.Entity<Order>().Property(o => o.Subtotal).HasColumnType("decimal(18,2)");
        mb.Entity<Order>().Property(o => o.Shipping).HasColumnType("decimal(18,2)");
        mb.Entity<Order>().Property(o => o.Discount).HasColumnType("decimal(18,2)");
        mb.Entity<Order>().Property(o => o.Total).HasColumnType("decimal(18,2)");
        mb.Entity<OrderItem>().Property(i => i.Price).HasColumnType("decimal(18,2)");
        mb.Entity<CarDepositBooking>().Property(d => d.DepositAmount).HasColumnType("decimal(18,2)");
        mb.Entity<CarDepositBooking>().Property(d => d.RemainingAmount).HasColumnType("decimal(18,2)");
        mb.Entity<CarDepositBooking>().Property(d => d.TradeInDeduction).HasColumnType("decimal(18,2)");
        mb.Entity<CustomerLead>().Property(l => l.ExpectedValue).HasColumnType("decimal(18,2)");
        mb.Entity<ServiceHistoryRecord>().Property(r => r.TotalCost).HasColumnType("decimal(18,2)");
        mb.Entity<TradeInValuation>().Property(t => t.EstimatedPrice).HasColumnType("decimal(18,2)");
    }
}
