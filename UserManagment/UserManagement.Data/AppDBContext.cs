using Microsoft.EntityFrameworkCore;

namespace UserManagement.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<UserSession> UserSessions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Department>(entity =>
            {
                entity.HasKey(d => d.Id);
                entity.Property(d => d.Name).IsRequired().HasMaxLength(100);
                entity.HasData(
                    new Department { Id = 1, Name = "Администрация и ИТ", Description = "Системные администраторы и руководство школы" },
                    new Department { Id = 2, Name = "Педагогический состав", Description = "Учителя-предметники" }
                );
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(u => u.Id);
                entity.Property(u => u.Name).IsRequired().HasMaxLength(100);
                entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
                entity.Property(u => u.Password).IsRequired().HasMaxLength(255);
                entity.Property(u => u.Role).IsRequired().HasMaxLength(50).HasDefaultValue("User");
                entity.HasIndex(u => u.Name).IsUnique();
                entity.HasIndex(u => u.Email).IsUnique();

                entity.HasOne(u => u.Department)
                      .WithMany(d => d.Users)
                      .HasForeignKey(u => u.DepartmentId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasData(
                    new User { Id = 1, Name = "admin", Email = "admin@example.com", Password = "admin_password_123", Role = "Admin", DepartmentId = 1, CreatedAt = new DateTime(2026, 1, 1, 10, 0, 0), IsActive = true },
                    new User { Id = 2, Name = "ivan_petrov", Email = "ivan@example.com", Password = "ivan_password_456", Role = "User", DepartmentId = 2, CreatedAt = new DateTime(2026, 1, 2, 14, 30, 0), IsActive = true }
                );
            });

            modelBuilder.Entity<UserSession>(entity =>
            {
                entity.HasKey(s => s.Id);
                entity.HasOne(s => s.User)
                      .WithMany(u => u.Sessions)
                      .HasForeignKey(s => s.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Action).IsRequired().HasMaxLength(100);
                entity.Property(a => a.Details).HasMaxLength(1000);
            });
        }
    }
}
    