using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
	public DbSet<ErisimAnahtari> ErisimAnahtarlari => Set<ErisimAnahtari>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<ErisimAnahtari>().HasIndex(a => a.AnahtarHash).IsUnique();

        modelBuilder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        modelBuilder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
        modelBuilder.Entity<EvcilHayvan>().Property(e => e.Kilo).HasPrecision(6, 2);

        // Geçmiş randevular bozulmasın diye hizmet/veteriner silinirken zincirleme silme yapılmaz
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet).WithMany(h => h.Randevular)
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
    }
}