using Microsoft.EntityFrameworkCore;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Profile> Profiles => Set<Profile>();
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();
        public DbSet<Drive> Drives => Set<Drive>();
        public DbSet<RideParticipant> RideParticipants => Set<RideParticipant>();
        public DbSet<Strike> Strikes => Set<Strike>();
        public DbSet<Rating> Ratings => Set<Rating>();              

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            // Users
            mb.Entity<User>(e =>
            {
                e.ToTable("Users");
                e.HasKey(x => x.Id);
                e.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
                e.Property(x => x.PasswordHash).IsRequired().HasColumnType("varbinary(max)");
                e.Property(x => x.EncryptedId).IsRequired().HasColumnType("varbinary(max)");      
                e.HasIndex(x => x.PhoneNumber).IsUnique();

                e.HasMany(u => u.Vehicles)
        .WithOne(v => v.User)
        .HasForeignKey(v => v.UserId)
        .HasPrincipalKey(u => u.Id)
        .OnDelete(DeleteBehavior.Cascade);
            });

            // Profiles (1:1 with Users via shared PK = UserId)
            mb.Entity<Profile>(e =>
            {
                e.ToTable("Profiles");
                e.HasKey(x => x.UserId);
                e.Property(p => p.UserId).ValueGeneratedNever();
                e.Property(x => x.FullName).HasMaxLength(100).IsRequired();
                e.Property(x => x.ProfilePhotoUrl).HasMaxLength(400);
                e.Property(x => x.IdScanAccepted).IsRequired();
                e.Property(x => x.LicenseScanAccepted).IsRequired();

                e.HasOne(x => x.User)
                 .WithOne(u => u.Profile)
                 .HasForeignKey<Profile>(x => x.UserId)
                 .HasPrincipalKey<User>(u => u.Id)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasMany(p => p.Vehicles)
         .WithOne()                               
         .HasForeignKey(v => v.UserId)               
         .HasPrincipalKey(p => p.UserId);
            });

            // Vehicles (many:1 Users)
            mb.Entity<Vehicle>(e =>
            {
                e.ToTable("Vehicles");
                e.HasKey(x => x.VehicleId);

                e.Property(x => x.Make).HasMaxLength(50).IsRequired();
                e.Property(x => x.Model).HasMaxLength(50).IsRequired();
                e.Property(x => x.Color).HasMaxLength(30).IsRequired();
                e.Property(x => x.LicensePlate).HasMaxLength(32).IsRequired();

                e.HasOne(x => x.User)
         .WithMany(u => u.Vehicles)
         .HasForeignKey(x => x.UserId)
         .HasPrincipalKey(u => u.Id)
         .OnDelete(DeleteBehavior.Cascade);

                // One vehicle per license plate per user
                e.HasIndex(x => new { x.UserId, x.LicensePlate }).IsUnique();
            });

            // Drives
            mb.Entity<Drive>(e =>
            {
                e.ToTable("Drives", t =>
                {
                    t.HasCheckConstraint("CK_Drives_Seats_Pos", "Seats >= 0");
                    t.HasCheckConstraint("CK_Drives_Toll_NonNeg", "Toll  >= 0");
                });

                e.HasKey(x => x.Id);
                e.Property(x => x.StartLocation).HasMaxLength(255).IsRequired();
                e.Property(x => x.Destination).HasMaxLength(255).IsRequired();
                e.Property(x => x.DepartureTimeUtc).IsRequired();
                e.Property(x => x.Seats).IsRequired();
                e.Property(x => x.Toll).HasColumnType("decimal(10,2)");

                e.HasOne(x => x.Driver).WithMany(u => u.Drives)
                    .HasForeignKey(x => x.DriverId)
                    .HasPrincipalKey(u => u.Id)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasOne(x => x.Vehicle).WithMany()
                    .HasForeignKey(x => x.VehicleId)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasIndex(x => new { x.DriverId, x.DepartureTimeUtc });
            });


            // RideParticipants (many:1 Drive, many:1 User)
            mb.Entity<RideParticipant>(e =>
            {
                e.ToTable("RideParticipants");
                e.HasKey(x => x.Id);

                e.HasOne(x => x.Drive)
                 .WithMany(d => d.Participants)
                 .HasForeignKey(x => x.DriveId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.User)
                 .WithMany(u => u.RideParticipations)
                 .HasForeignKey(x => x.UserId)
                 .HasPrincipalKey(u => u.Id)
                 .OnDelete(DeleteBehavior.Cascade);

                // prevent duplicate join per (DriveId, UserId)
                e.HasIndex(x => new { x.DriveId, x.UserId }).IsUnique();
            });

            // Strikes (1:1 with Users via shared PK = UserId)
            mb.Entity<Strike>(e =>
            {
                e.ToTable("Strikes");
                e.HasKey(x => x.UserId);
                e.Property(x => x.UserId).ValueGeneratedNever();


                e.HasOne(x => x.User)
         .WithOne(u => u.Strike)
         .HasForeignKey<Strike>(x => x.UserId)
         .HasPrincipalKey<User>(u => u.Id)
         .OnDelete(DeleteBehavior.Cascade);
            });

            // Ratings aggregate (1:1 with Users; AvgRating computed in SQL)
            mb.Entity<Rating>(e =>
            {
                e.ToTable("Ratings"); // matches your table name
                e.HasKey(x => x.UserId);
                e.Property(x => x.UserId).ValueGeneratedNever();

                e.HasOne(x => x.User)
                 .WithOne(u => u.Rating)
                 .HasForeignKey<Rating>(x => x.UserId)
                 .HasPrincipalKey<User>(u => u.Id)
                 .OnDelete(DeleteBehavior.Cascade);

                e.Property(x => x.RatingCount).IsRequired();
                e.Property(x => x.RatingSum).IsRequired();

                // Computed persisted column in DB
                e.Property(x => x.AvgRating)
                 .HasColumnType("decimal(9,2)")
                 .HasComputedColumnSql(
                     "CAST([RatingSum] AS DECIMAL(9,2)) / NULLIF([RatingCount], 0)",
                     stored: true);
            });
        }
    }
}
