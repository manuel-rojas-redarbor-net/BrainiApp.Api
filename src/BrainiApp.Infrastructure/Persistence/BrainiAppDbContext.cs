using BrainiApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;

namespace BrainiApp.Infrastructure.Persistence;

public sealed class BrainiAppDbContext(DbContextOptions<BrainiAppDbContext> options) : DbContext(options)
{
    public DbSet<ErrorRecord> Errors => Set<ErrorRecord>();
    public DbSet<Configuration> Configurations => Set<Configuration>();
    public DbSet<ADRDecision> ADRDecisions => Set<ADRDecision>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMembership> ProjectsByUser => Set<ProjectMembership>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var stringsConverter = new ValueConverter<List<string>, string>(
            value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<List<string>>(value, (JsonSerializerOptions?)null) ?? new List<string>());
        var stringsComparer = new ValueComparer<List<string>>(
            (left, right) => left != null && right != null && left.SequenceEqual(right),
            value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
            value => value.ToList());

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.UserName).HasColumnType("char(50)").HasMaxLength(50).IsRequired();
            entity.Property(x => x.UserEmail).HasColumnType("char(150)").HasMaxLength(150).IsRequired();
            entity.Property(x => x.UserPassword).HasColumnType("nvarchar(512)").HasMaxLength(512).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(30).HasDefaultValue("User").IsRequired();
        });
        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("Projects");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProjectName).HasColumnType("char(100)").HasMaxLength(100).IsRequired();
            entity.Property(x => x.ProjectDescription).HasColumnType("char(200)").HasMaxLength(200).IsRequired();
        });
        modelBuilder.Entity<ProjectMembership>(entity =>
        {
            entity.ToTable("ProjectsByUser");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.UserId, x.ProjectId }).IsUnique();
        });
        modelBuilder.Entity<ErrorRecord>(entity =>
        {
            entity.ToTable("Errors");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ErrorTitle).HasMaxLength(150).IsUnicode(false).IsRequired();
            entity.Property(x => x.ErrorMessage).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.ErrorOrigin).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.RootCause).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.ErrorSolution).HasMaxLength(4000).IsUnicode(false).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(100).IsUnicode(false).IsRequired();
            entity.Property(x => x.Environment).HasMaxLength(200).IsUnicode(false);
            entity.Property(x => x.Tags).HasConversion(stringsConverter).Metadata.SetValueComparer(stringsComparer);
            entity.Property(x => x.RelatedEntries).HasConversion(stringsConverter).Metadata.SetValueComparer(stringsComparer);
            entity.Property(x => x.Tags).HasColumnType("nvarchar(max)");
            entity.Property(x => x.RelatedEntries).HasColumnType("nvarchar(max)");
            entity.Property(x => x.HistoryJson).HasColumnType("nvarchar(max)");
            entity.Property(x => x.RegistryUserName).HasMaxLength(50).IsUnicode(false).IsRequired();
            entity.Property(x => x.RegistryDate).HasColumnType("datetime");
        });

        modelBuilder.Entity<Configuration>(entity =>
        {
            entity.ToTable("Configurations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(150).IsUnicode(false).IsRequired();
            entity.Property(x => x.Context).HasMaxLength(4000).IsUnicode(false).IsRequired();
            entity.Property(x => x.Objective).HasMaxLength(4000).IsUnicode(false).IsRequired();
            entity.Property(x => x.Detail).HasMaxLength(8000).IsUnicode(false).IsRequired();
            entity.Property(x => x.Observation).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.Prerequisites).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.Instructions).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.Tags).HasConversion(stringsConverter).Metadata.SetValueComparer(stringsComparer);
            entity.Property(x => x.RelatedEntries).HasConversion(stringsConverter).Metadata.SetValueComparer(stringsComparer);
            entity.Property(x => x.Tags).HasColumnType("nvarchar(max)");
            entity.Property(x => x.RelatedEntries).HasColumnType("nvarchar(max)");
            entity.Property(x => x.HistoryJson).HasColumnType("nvarchar(max)");
            entity.Property(x => x.RegistryUserName).HasMaxLength(50).IsUnicode(false).IsRequired();
            entity.Property(x => x.RegistryDate).HasColumnType("datetime");
        });

        modelBuilder.Entity<ADRDecision>(entity =>
        {
            entity.ToTable("ADRDecisions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(150).IsUnicode(false).IsRequired();
            entity.Property(x => x.Analysis).HasMaxLength(8000).IsUnicode(false).IsRequired();
            entity.Property(x => x.DecisionTaken).HasMaxLength(4000).IsUnicode(false).IsRequired();
            entity.Property(x => x.Context).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.Alternatives).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.Consequences).HasMaxLength(4000).IsUnicode(false);
            entity.Property(x => x.Status).HasMaxLength(100).IsUnicode(false).IsRequired();
            entity.Property(x => x.Tags).HasConversion(stringsConverter).Metadata.SetValueComparer(stringsComparer);
            entity.Property(x => x.RelatedEntries).HasConversion(stringsConverter).Metadata.SetValueComparer(stringsComparer);
            entity.Property(x => x.Tags).HasColumnType("nvarchar(max)");
            entity.Property(x => x.RelatedEntries).HasColumnType("nvarchar(max)");
            entity.Property(x => x.HistoryJson).HasColumnType("nvarchar(max)");
            entity.Property(x => x.RegistryUserName).HasMaxLength(50).IsUnicode(false).IsRequired();
            entity.Property(x => x.RegistryDate).HasColumnType("datetime");
        });
    }
}
