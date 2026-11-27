using Microsoft.EntityFrameworkCore;
using PersonaUX.Api.Models;

namespace PersonaUX.Api.Data;

public class PersonaUxDbContext(DbContextOptions<PersonaUxDbContext> options) : DbContext(options) {
 public DbSet<UserAccount> Users => Set<UserAccount>();
 public DbSet<Persona> Personas => Set<Persona>();
 public DbSet<Journey> Journeys => Set<Journey>();
 public DbSet<TestRun> TestRuns => Set<TestRun>();
 public DbSet<Finding> Findings => Set<Finding>();
 public DbSet<Screenshot> Screenshots => Set<Screenshot>();
 public DbSet<ReplayEvent> ReplayEvents => Set<ReplayEvent>();
 public DbSet<VersionSnapshot> Versions => Set<VersionSnapshot>();
 public DbSet<Review> Reviews => Set<Review>();
 public DbSet<ReviewComment> ReviewComments => Set<ReviewComment>();
 public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();

 protected override void OnModelCreating(ModelBuilder b) {
  b.Entity<TestRun>().HasMany(r=>r.Findings).WithOne().HasForeignKey(f=>f.TestRunId);
  b.Entity<TestRun>().HasMany(r=>r.Events).WithOne().HasForeignKey(e=>e.TestRunId);
  b.Entity<TestRun>().HasMany(r=>r.Screenshots).WithOne().HasForeignKey(s=>s.TestRunId);
  b.Entity<Finding>().HasMany(f=>f.Comments).WithOne().HasForeignKey(c=>c.FindingId);
  b.Entity<UserAccount>().HasIndex(u=>u.Email).IsUnique();
 }
}
