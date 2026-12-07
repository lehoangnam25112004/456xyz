using _456xyz.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace _456xyz.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<Equipment> Equipment => Set<Equipment>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("RolePermissions");
            entity.HasIndex(permission => new
            {
                permission.RoleId,
                permission.ControllerName,
                permission.ActionName
            }).IsUnique();
            entity.HasOne(permission => permission.Role)
                .WithMany()
                .HasForeignKey(permission => permission.RoleId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("Warehouses");
            entity.HasIndex(warehouse => warehouse.Code).IsUnique();
            entity.HasData(
                new Warehouse
                {
                    Id = 1,
                    Code = "WH-HN-01",
                    Name = "Kho thiết bị Hà Nội",
                    Location = "Cầu Giấy, Hà Nội",
                    IsActive = true
                },
                new Warehouse
                {
                    Id = 2,
                    Code = "WH-HCM-01",
                    Name = "Kho thiết bị TP. Hồ Chí Minh",
                    Location = "Thủ Đức, TP. Hồ Chí Minh",
                    IsActive = true
                },
                new Warehouse
                {
                    Id = 3,
                    Code = "WH-DN-01",
                    Name = "Kho thiết bị Đà Nẵng",
                    Location = "Hải Châu, Đà Nẵng",
                    IsActive = false
                });
        });

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.ToTable("Equipment");
            entity.HasIndex(equipment => equipment.Code).IsUnique();
            entity.Property(equipment => equipment.UnitPrice).HasPrecision(18, 2);
            entity.HasOne(equipment => equipment.Warehouse)
                .WithMany(warehouse => warehouse.Equipment)
                .HasForeignKey(equipment => equipment.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
            entity.HasData(
                new Equipment
                {
                    Id = 1,
                    Code = "EQ-LAP-001",
                    Name = "ThinkPad E14",
                    Manufacturer = "Lenovo",
                    UnitPrice = 21990000m,
                    StockQuantity = 12,
                    WarehouseId = 1
                },
                new Equipment
                {
                    Id = 2,
                    Code = "EQ-MON-001",
                    Name = "UltraSharp U2424H",
                    Manufacturer = "Dell",
                    UnitPrice = 6790000m,
                    StockQuantity = 8,
                    WarehouseId = 1
                },
                new Equipment
                {
                    Id = 3,
                    Code = "EQ-PRN-001",
                    Name = "LaserJet Pro M404dn",
                    Manufacturer = "HP",
                    UnitPrice = 7290000m,
                    StockQuantity = 5,
                    WarehouseId = 2
                },
                new Equipment
                {
                    Id = 4,
                    Code = "EQ-NET-001",
                    Name = "Catalyst 1000",
                    Manufacturer = "Cisco",
                    UnitPrice = 15900000m,
                    StockQuantity = 3,
                    WarehouseId = 2
                },
                new Equipment
                {
                    Id = 5,
                    Code = "EQ-KEY-001",
                    Name = "MX Keys",
                    Manufacturer = "Logitech",
                    UnitPrice = 2690000m,
                    StockQuantity = 10,
                    WarehouseId = 3
                });
        });
    }
}
