using BrfOnline.Entities;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{

  // Tambahkan DbSet untuk entitas yang mau disimpan ke SQL Server, contoh:             
  // public DbSet<Model> Criteria => Set<>(Model);
  public DbSet<Users> Users => Set<Users>();
  public DbSet<UsersAuth> UsersAuth => Set<UsersAuth>();
  public DbSet<Roles> Roles => Set<Roles>();
  public DbSet<Departements> Departements => Set<Departements>();
  public DbSet<QuestionRatePriorities> QuestionRatePriorities => Set<QuestionRatePriorities>();
  public DbSet<RatePriorities> RatePriorities => Set<RatePriorities>();
  public DbSet<Announcement> Announcements => Set<Announcement>();
  public DbSet<Timeline> Timelines => Set<Timeline>();
  public DbSet<IBCDQuestion> IBCDQuestions => Set<IBCDQuestion>();
  public DbSet<IBCDQuestionOption> IBCDQuestionOptions => Set<IBCDQuestionOption>();
  public DbSet<IBCDAnswer> IBCDAnswers => Set<IBCDAnswer>();

  public DbSet<Brf> Brfs => Set<Brf>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<Roles>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.HasIndex(x => x.Code).IsUnique();
      entity.Property(x => x.Code).HasMaxLength(50);
      entity.Property(x => x.Name).HasMaxLength(150);
      entity.Property(x => x.Description).HasMaxLength(500);
    });

    modelBuilder.Entity<Departements>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.HasIndex(x => x.Code).IsUnique();
      entity.Property(x => x.Code).HasMaxLength(50);
      entity.Property(x => x.Name).HasMaxLength(150);
      entity.Property(x => x.Description).HasMaxLength(500);
    });

    modelBuilder.Entity<Users>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.Property(x => x.FullName).HasMaxLength(150);
      entity.Property(x => x.Description).HasMaxLength(500);

      entity.HasOne(x => x.Role)
                  .WithMany(r => r.Users)
                  .HasForeignKey(x => x.RoleId)
                  .OnDelete(DeleteBehavior.Restrict);

      entity.HasOne(x => x.Department)
                  .WithMany(d => d.Users)
                  .HasForeignKey(x => x.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);
    });

    modelBuilder.Entity<UsersAuth>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.HasIndex(x => x.Email).IsUnique();
      entity.Property(x => x.Email).HasMaxLength(256);
      entity.Property(x => x.Otp).HasMaxLength(16);

      entity.HasOne(x => x.User)
                  .WithOne(u => u.Auth)
                  .HasForeignKey<UsersAuth>(a => a.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
    });

    modelBuilder.Entity<QuestionRatePriorities>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.HasIndex(x => x.Question).IsUnique();
      entity.Property(x => x.Question).HasMaxLength(256);
    });

    modelBuilder.Entity<RatePriorities>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.HasIndex(x => new { x.BrfId, x.QuestionRatePriorityId }).IsUnique();
      entity.HasOne(x => x.Brf)
                  .WithMany()
                  .HasForeignKey(x => x.BrfId)
                  .OnDelete(DeleteBehavior.Cascade);
      entity.HasOne(x => x.QuestionRatePriority)
                  .WithMany()
                  .HasForeignKey(x => x.QuestionRatePriorityId)
                  .OnDelete(DeleteBehavior.Restrict);
    });

    modelBuilder.Entity<Announcement>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.Property(x => x.Title).HasMaxLength(200);
      entity.Property(x => x.Category).HasMaxLength(50);
      entity.Property(x => x.CreatedBy).HasMaxLength(150);
      entity.HasIndex(x => new { x.IsPublished, x.IsPinned, x.CreatedAt });
    });

    modelBuilder.Entity<Timeline>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.HasIndex(x => new { x.Sequence }).IsUnique();
      entity.Property(x => x.Question).HasMaxLength(200);
    });

    modelBuilder.Entity<IBCDQuestion>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.Property(x => x.Label).HasMaxLength(500);
      entity.Property(x => x.Description).HasMaxLength(500);
      entity.Property(x => x.Type)
                  .HasConversion<string>()
                  .HasMaxLength(30);
      entity.HasIndex(x => new { x.FormTemplateId, x.ParentQuestionId, x.OrderIndex });

      entity.HasOne(x => x.ParentQuestion)
                  .WithMany(x => x.SubQuestions)
                  .HasForeignKey(x => x.ParentQuestionId)
                  .OnDelete(DeleteBehavior.Restrict);
    });

    modelBuilder.Entity<IBCDQuestionOption>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.Property(x => x.Label).HasMaxLength(300);
      entity.HasIndex(x => new { x.IBCDQuestionId, x.OrderIndex });

      entity.HasOne(x => x.Question)
                  .WithMany(x => x.Options)
                  .HasForeignKey(x => x.IBCDQuestionId)
                  .OnDelete(DeleteBehavior.Cascade);
    });

    modelBuilder.Entity<IBCDAnswer>(entity =>
    {
      entity.HasKey(x => x.Id);
      entity.HasIndex(x => new { x.FormResponseId, x.IBCDQuestionId });

      entity.HasOne(x => x.Question)
                  .WithMany()
                  .HasForeignKey(x => x.IBCDQuestionId)
                  .OnDelete(DeleteBehavior.Restrict);

      entity.HasOne(x => x.SelectedOption)
                  .WithMany()
                  .HasForeignKey(x => x.SelectedOptionId)
                  .OnDelete(DeleteBehavior.Restrict);
    });
  }
}