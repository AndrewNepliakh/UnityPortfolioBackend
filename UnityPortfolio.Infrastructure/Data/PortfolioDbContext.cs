using Microsoft.EntityFrameworkCore;
using UnityPortfolio.Core.Entities;

namespace UnityPortfolio.Infrastructure.Data;

public class PortfolioDbContext(DbContextOptions<PortfolioDbContext> options) : DbContext(options)
{
    public DbSet<About> About { get; set; }
    public DbSet<Company> Companies { get; set; }
    public DbSet<Project> Projects { get; set; }
    public DbSet<Skill> Skills { get; set; }
    public DbSet<SkillCategory> SkillCategories { get; set; }
    public DbSet<Contact> Contacts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<Skill>()
            .HasOne<SkillCategory>()
            .WithMany()
            .HasForeignKey(skill => skill.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}