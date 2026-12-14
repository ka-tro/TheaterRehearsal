using TheaterRehearsal.Models;
using Microsoft.EntityFrameworkCore;

namespace TheaterRehearsal.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<Director> Directors => Set<Director>();
        public DbSet<Actor> Actors => Set<Actor>();
        public DbSet<UnavailableSlot> UnavailableSlots => Set<UnavailableSlot>();
        public DbSet<Rehearsal> Rehearsals => Set<Rehearsal>();
        public DbSet<RehearsalActor> RehearsalActors => Set<RehearsalActor>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<RehearsalActor>()
                .HasKey(ra => new { ra.RehearsalId, ra.ActorId });
            modelBuilder.Entity<RehearsalActor>()
                .HasOne(ra => ra.Rehearsal)
                .WithMany(r => r.RehearsalActors)
                .HasForeignKey(ra => ra.RehearsalId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<RehearsalActor>()
                .HasOne(ra => ra.Actor)
                .WithMany(a => a.RehearsalActors)
                .HasForeignKey(ra => ra.ActorId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Director>().HasData(
                new Director { Id = 1, Name = "John Doe", Email = "kovalchuk@theater.ua", Surname = "Doe", PhoneNumber= "0671234567" },
                new Director { Id = 2, Name = "Jane Smith", Email = "jane.smith@theater.ua", Surname = "Smith", PhoneNumber= "0677654321" }
            );
            modelBuilder.Entity<Actor>().HasData(
                new Actor { 
                    Id = 1, 
                    Name = "Actor One", 
                    Surname = "Surname One", 
                    Role = "Role One", 
                    IsActive = true },
                new Actor { 
                    Id = 2, 
                    Name = "Actor Two", 
                    Surname = "Surname Two", 
                    Role = "Role Two", 
                    IsActive = true }
            );
            modelBuilder.Entity<UnavailableSlot>().HasData(
    new UnavailableSlot
    {
        Id = 1,
        DirectorId = 1,
        StartTime = new DateTime(2026, 12, 10, 10, 0, 0),
        EndTime = new DateTime(2026, 12, 10, 12, 0, 0),
        Reason = "Худ рада театру"
    },
    new UnavailableSlot
    {
        Id = 2,
        ActorId = 1,
        StartTime = new DateTime(2026, 12, 10, 14, 0, 0),
        EndTime = new DateTime(2026, 12, 10, 16, 0, 0),
        Reason = "Озвучування вистави"
    }
);
        }
    }
}
