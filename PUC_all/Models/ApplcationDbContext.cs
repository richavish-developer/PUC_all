using Microsoft.EntityFrameworkCore;
using PUC_all.Models;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Login> Login { get; set; }
    public DbSet<SmsLog> SmsLog { get; set; }
    public DbSet<WhatsAppMessageLog> WhatsAppMessageLog { get; set; }

    public DbSet<ReminderSetting> ReminderSettings { get; set; }

    public DbSet<Vehicle> Vehicles { get; set; }
    public DbSet<Insurance> Insurances { get; set; }

    public DbSet<VehicleDto> VehiclesDto { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Login>().HasKey(l => l.Id);

        modelBuilder.Entity<SmsLog>().HasKey(s => s.Id);

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("Vehicles", "dbo");
            entity.HasKey(v => v.VehicleId);

            entity.Property(v => v.VehicleId).HasColumnName("VehicleId");
            entity.Property(v => v.ClientId).HasColumnName("ClientId"); 
            entity.Property(v => v.MobileNo).HasColumnName("MobileNo");
            entity.Property(v => v.StartDate).HasColumnName("StartDate");
            entity.Property(v => v.Month).HasColumnName("Month");
            entity.Property(v => v.ReminderDate).HasColumnName("ReminderDate");
            entity.Property(v => v.EndDate).HasColumnName("EndDate");
            entity.Property(v => v.Name).HasColumnName("Name");
            entity.Property(v => v.VehicleNo).HasColumnName("VehicleNo");
            entity.Property(v => v.UserName).HasColumnName("UserName");

            entity.HasIndex(v => v.ClientId);
            entity.HasIndex(v => new { v.ClientId, v.VehicleNo });
        });

        modelBuilder.Entity<Insurance>(entity =>
        {
            entity.ToTable("Insurances", "dbo");
            entity.HasKey(i => i.InsuranceId);

            entity.Property(i => i.InsuranceId).HasColumnName("InsuranceId");
            entity.Property(i => i.ClientId).HasColumnName("ClientId");

            // Add other insurance properties here as needed

            // ✅ Index for performance
            entity.HasIndex(i => i.ClientId);
        });

        // ✅ DTO (no table mapping)
        modelBuilder.Entity<VehicleDto>(entity =>
        {
            entity.HasNoKey();
            entity.ToView(null);
        });
    }
}
