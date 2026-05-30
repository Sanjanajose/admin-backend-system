using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;


namespace DAL.DataContext
{
    public class DBContext : DbContext
    {
        public DBContext()
        {

        }
        public class OptionBuild
        {
            public OptionBuild()
            {
                settings = new AppConfiguration();
                opsbuilder = new DbContextOptionsBuilder<DBContext>();
                opsbuilder.UseSqlServer(settings.sqlconnectionstring);
                dboptions = opsbuilder.Options;

            }
            public DbContextOptionsBuilder<DBContext> opsbuilder { get; set; }
            public DbContextOptions<DBContext> dboptions { get; set; }
            private AppConfiguration settings { get; set; }

        }
        public static OptionBuild ops = new OptionBuild();
        public DBContext(DbContextOptions<DBContext> options) : base(options)
        {

        }
        public DbSet<Categories> categories { get; set; }
        public DbSet<AdminUsers> adminusers { get; set; }
        public DbSet<articles> articles { get; set; }
        public DbSet<registeration> reg { get; set; }
        public DbSet<draft> drafts { get; set; }
        public DbSet<draftlist> draftl { get; set; }
        public DbSet<Logs> Logs { get; set; }

        public DbSet<Roles> Roles { get; set; }
        public DbSet<Abilities> Abilities { get; set; }

        public DbSet<RolesAbilities> RolesAbilities { get; set; }

        public DbSet<EmailLog> EmailLogs { get; set; }
        public DbSet<Orders> Orders { get; set; }
        public DbSet<OrderItems> OrderItems { get; set; }
        public DbSet<FreightSettings> FreightSettings { get; set; }
        public DbSet<Shipments> Shipments { get; set; }
        public DbSet<DownloadDocument> DownloadDocuments { get; set; }
        public DbSet<Translation> Translations { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Companies> Companies { get; set; }
        public DbSet<PaymentRequests> PaymentRequests { get; set; }
        public DbSet<OTPCodes> OTPCodes { get; set; }
        public DbSet<ResetPassword> ResetPassword { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure CreatedBy FK → SetNull on delete
            modelBuilder.Entity<registeration>()
                .HasOne(r => r.CreatedByUser)
                .WithMany()
                .HasForeignKey(r => r.CreatedBy)
                .OnDelete(DeleteBehavior.SetNull);

            //  Configure UpdatedBy FK → NoAction on delete
            modelBuilder.Entity<registeration>()
                .HasOne(r => r.UpdatedByUser)
                .WithMany()
                .HasForeignKey(r => r.UpdatedBy)
                .OnDelete(DeleteBehavior.NoAction);

            // Order → OrderItems (delete items if order is deleted)
            modelBuilder.Entity<OrderItems>()
                .HasOne(i => i.Orders)
                .WithMany()
                .HasForeignKey(i => i.OrdersId)
                .OnDelete(DeleteBehavior.Cascade);

            // Order → Shipments (restrict delete)
            modelBuilder.Entity<Shipments>()
                .HasOne(s => s.Orders)
                .WithMany()
                .HasForeignKey(s => s.OrdersId)
                .OnDelete(DeleteBehavior.Restrict);


            var converter = new ValueConverter<List<DAL.Entities.Version>, string>(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                v => JsonSerializer.Deserialize<List<DAL.Entities.Version>>(v, (JsonSerializerOptions)null) ?? new List<DAL.Entities.Version>()
            );

            modelBuilder.Entity<draftlist>()
                .Property(d => d.versions)
                .HasConversion(converter)
                .HasColumnType("nvarchar(max)");

            modelBuilder.Entity<FreightSettings>()
                .Property(f => f.Id)
                .ValueGeneratedOnAdd();


            var partsConverter = new ValueConverter<List<Part>, string>(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                v => JsonSerializer.Deserialize<List<Part>>(v, (JsonSerializerOptions)null) ?? new List<Part>()
            );

            modelBuilder.Entity<OrderItems>()
                .Property(o => o.Parts)
                .HasConversion(partsConverter)
                .HasColumnType("nvarchar(max)");

            modelBuilder.Entity<Translation>()
                .HasIndex(t => new { t.TranslationKey, t.LanguageCode })
                .IsUnique();

            modelBuilder.Entity<Translation>()
                .Property(t => t.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            modelBuilder.Entity<Translation>()
                .Property(t => t.UpdatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            // Configure DownloadDocument → registeration (User) FK → Cascade on delete
            modelBuilder.Entity<DownloadDocument>()
                .HasOne(d => d.User)
                .WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Add check constraint for DocumentScope (if supported by EF Core)
            modelBuilder.Entity<DownloadDocument>()
                .Property(d => d.DocumentScope)
                .HasDefaultValue("global")
                .HasMaxLength(10);

            // Add index for better query performance (only on DocumentScope)
            modelBuilder.Entity<DownloadDocument>()
                .HasIndex(d => d.DocumentScope);

            // Configure Notification → registeration (User) FK
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .HasPrincipalKey(r => r.id)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Logs → AdminUsers FK (optional, since AdminUsersId is nullable)
            modelBuilder.Entity<Logs>()
                .HasOne(l => l.AdminUsers)
                .WithMany(a => a.Logs)
                .HasForeignKey(l => l.AdminUsersId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false);

            // Configure Logs → registeration (RegUsers) FK using UserId column (optional)
            modelBuilder.Entity<Logs>()
                .HasOne(l => l.RegUsers)
                .WithMany(r => r.Logs)
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false);
        }


    }

}
