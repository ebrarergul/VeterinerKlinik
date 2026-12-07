using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<Kullanici>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Hayvan> Hayvanlar => Set<Hayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // identity tabloları için bu satır şart
        base.OnModelCreating(builder);

        // sqlite'ta decimal tipi yok, toplama ve sıralama yapabilmek için double olarak saklıyorum
        builder.Entity<Hizmet>().Property(h => h.Ucret).HasConversion<double>();
        builder.Entity<Randevu>().Property(r => r.Ucret).HasConversion<double>();

        // durum veritabanında sayı yerine yazı olarak dursun, okuması kolay olsun
        builder.Entity<Randevu>().Property(r => r.Durum).HasConversion<string>().HasMaxLength(20);

        // veteriner - hizmet ve veteriner - uzmanlık çoka çok ilişki
        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        builder.Entity<Veteriner>()
            .HasMany(v => v.Uzmanliklar)
            .WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        // kliniğe bağlı hizmet ya da veteriner varken klinik silinemesin
        builder.Entity<Hizmet>()
            .HasOne(h => h.Klinik)
            .WithMany(k => k.Hizmetler)
            .HasForeignKey(h => h.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veteriner>()
            .HasOne(v => v.Klinik)
            .WithMany(k => k.Veterinerler)
            .HasForeignKey(v => v.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        // hesap silinirse veteriner kaydı kalsın, sadece bağlantı kopsun
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Hayvan>()
            .HasOne(h => h.Sahip)
            .WithMany(k => k.Hayvanlar)
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // hayvan silinince aşı kayıtları ve randevuları da silinir
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.Hayvan)
            .WithMany(h => h.AsiKayitlari)
            .HasForeignKey(a => a.HayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hayvan)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.HayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // randevusu olan hizmet ya da veteriner silinemez
        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CalismaSaati>()
            .HasOne(c => c.Veteriner)
            .WithMany(v => v.CalismaSaatleri)
            .HasForeignKey(c => c.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        // çakışma sorgusu hep veteriner + tarih üzerinden çalışıyor
        builder.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.Baslangic });
    }
}
