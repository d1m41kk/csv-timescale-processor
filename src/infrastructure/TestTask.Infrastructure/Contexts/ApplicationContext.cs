using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TestTask.Application.Models.Entities;
using TestTask.Application.Models.Options;

namespace TestTask.Infrastructure.Contexts;

public class ApplicationContext : DbContext
{
    private readonly DbOptions _options;
    
    public ApplicationContext(IOptions<DbOptions> dbOptions, DbContextOptions<ApplicationContext> options) : base(options)
    {
        _options = dbOptions.Value;
    }

    public DbSet<ValueRecord> ValueRecords { get; set; }
    public DbSet<ResultRecord> ResultRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ValueRecord>(entity =>
        {
            entity.ToTable("value_records");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id)
                .HasColumnType("bigint")
                .UseIdentityAlwaysColumn();
            entity.Property(e => e.FileName)
                .HasColumnType("varchar(255)")
                .IsRequired();

            entity.Property(e => e.StartDate)
                .HasColumnType("timestamptz")
                .IsRequired();

            entity.Property(e => e.ExecutionTime)
                .HasColumnType("double precision")
                .IsRequired();

            entity.Property(e => e.Value)
                .HasColumnType("double precision")
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamptz")
                .HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<ResultRecord>(entity =>
        {
            entity.ToTable("result_records");entity.Property(e => e.Id)
                .HasColumnType("bigint")
                .UseIdentityAlwaysColumn();
            
            entity.Property(e => e.FileName)
                .HasColumnType("varchar(255)")
                .IsRequired();
            
            entity.Property(e => e.StartDate)
                .HasColumnType("timestamptz")
                .IsRequired();
            
            entity.Property(e => e.DeltaTimeSeconds)
                .HasColumnType("double precision")
                .IsRequired();
            
            entity.Property(e => e.AverageExecutionTime)
                .HasColumnType("double precision")
                .IsRequired();
            
            entity.Property(e => e.AverageValue)
                .HasColumnType("double precision")
                .IsRequired();
            
            entity.Property(e => e.MedianValue)
                .HasColumnType("double precision")
                .IsRequired();
            
            entity.Property(e => e.MaxValue)
                .HasColumnType("double precision")
                .IsRequired();
            
            entity.Property(e => e.MinValue)
                .HasColumnType("double precision")
                .IsRequired();
            
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamptz")
                .HasDefaultValueSql("now()");
            
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("timestamptz")
                .HasDefaultValueSql("now()");
        });
        
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSnakeCaseNamingConvention();
    }
}