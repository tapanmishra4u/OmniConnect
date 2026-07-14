using Microsoft.EntityFrameworkCore;
using OmniConnect.Core.Entities;

namespace OmniConnect.Infrastructure.Data
{
    public class OmniConnectContext : DbContext
    {
        public OmniConnectContext(DbContextOptions<OmniConnectContext> options) : base(options)
        {
        }

        public DbSet<Tenant> Tenants { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<WebhookUsage> WebhookUsages { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<MessageTemplate> MessageTemplates { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Tenant configuration
            modelBuilder.Entity<Tenant>()
                .HasIndex(t => t.ApiKey)
                .IsUnique();

            modelBuilder.Entity<Tenant>()
                .Property(t => t.Credits)
                .HasColumnType("decimal(18,2)");

            // Message configuration
            modelBuilder.Entity<Message>()
                .Property(m => m.Status)
                .HasConversion<string>();

            modelBuilder.Entity<Message>()
                .Property(m => m.Type)
                .HasConversion<string>();

            // Performance indexes
            modelBuilder.Entity<Message>()
                .HasIndex(m => new { m.TenantId, m.CreatedAt })
                .HasDatabaseName("IX_Messages_TenantId_CreatedAt");

            modelBuilder.Entity<Message>()
                .HasIndex(m => m.Status)
                .HasDatabaseName("IX_Messages_Status");

            modelBuilder.Entity<Message>()
                .HasIndex(m => m.Type)
                .HasDatabaseName("IX_Messages_Type");

            modelBuilder.Entity<Transaction>()
                .HasIndex(t => new { t.TenantId, t.CreatedAt })
                .HasDatabaseName("IX_Transactions_TenantId_CreatedAt");

            modelBuilder.Entity<WebhookUsage>()
                .HasIndex(w => new { w.TenantId, w.CreatedAt })
                .HasDatabaseName("IX_WebhookUsages_TenantId_CreatedAt");

            // Transaction configuration
            modelBuilder.Entity<Transaction>()
                .Property(t => t.Amount)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Transaction>()
                .Property(t => t.Type)
                .HasConversion<string>();

            // Relationships
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Tenant)
                .WithMany(t => t.Messages)
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Tenant)
                .WithMany(tn => tn.Transactions)
                .HasForeignKey(t => t.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
