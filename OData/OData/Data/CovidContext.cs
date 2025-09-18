using Microsoft.EntityFrameworkCore;
using OData.Models;

namespace OData.Data
{
    public class CovidContext : DbContext
    {
        public CovidContext(DbContextOptions<CovidContext> options) : base(options) { }

        public DbSet<Country> Countries => Set<Country>();
        public DbSet<CaseRecord> CaseRecords => Set<CaseRecord>();
        public DbSet<Province> Provinces => Set<Province>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Country>(entity =>
            {
                entity.ToTable("Countries");
                entity.HasKey(c => c.CountryId);
                entity.Property(c => c.Name).IsRequired();
                entity.Property(c => c.Iso3).IsRequired(false); // explicitly optional
                entity.HasIndex(c => c.Name).IsUnique();
                entity.HasMany(c => c.Provinces).WithOne(p => p.Country).HasForeignKey(p => p.CountryId);
                entity.HasMany(c => c.Cases).WithOne(ca => ca.Country).HasForeignKey(ca => ca.CountryId);
            });

            modelBuilder.Entity<Province>(entity =>
            {
                entity.ToTable("Provinces");
                entity.HasKey(p => p.ProvinceId);
                entity.Property(p => p.Name).IsRequired();
                entity.HasIndex(p => new { p.CountryId, p.Name }).IsUnique();
                entity.HasMany(p => p.Cases).WithOne(c => c.Province).HasForeignKey(c => c.ProvinceId).IsRequired(false);
            });

            modelBuilder.Entity<CaseRecord>(entity =>
            {
                entity.ToTable("CaseRecords");
                entity.HasKey(c => c.CaseRecordId);
                entity.HasOne(c => c.Country).WithMany(cn => cn.Cases).HasForeignKey(c => c.CountryId);
                entity.HasOne(c => c.Province).WithMany(p => p.Cases).HasForeignKey(c => c.ProvinceId);
                entity.HasIndex(c => new { c.CountryId, c.ProvinceId, c.Date }).IsUnique();
            });
        }
    }
}