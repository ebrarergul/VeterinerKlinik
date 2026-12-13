using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// uygulama ilk açıldığında roller, admin hesabı ve deneme verileri ekleniyor
public static class VeriTohumlama
{
    public static async Task CalistirAsync(IServiceProvider servisler)
    {
        var db = servisler.GetRequiredService<ApplicationDbContext>();
        var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<Kullanici>>();

        // uygulanmamış migration varsa uygula
        await db.Database.MigrateAsync();

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        await KullaniciOlustur(kullaniciYoneticisi, "b241200022@sakarya.edu.tr", "sau", "Admin", Roller.Admin);

        // örnek veriler sadece veritabanı boşken eklensin
        if (await db.Klinikler.AnyAsync())
        {
            await OrnekRandevulariEkle(db);
            return;
        }

        var klinik = new Klinik
        {
            Ad = "Pati Veteriner Kliniği",
            Adres = "Serdivan, Sakarya",
            Telefon = "0264 555 12 34",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(19, 0)
        };

        var kucukHayvan = new Uzmanlik { Ad = "Küçük Hayvan" };
        var egzotik = new Uzmanlik { Ad = "Egzotik Hayvan" };
        var cerrahi = new Uzmanlik { Ad = "Cerrahi" };
        var dermatoloji = new Uzmanlik { Ad = "Dermatoloji" };
        var dahiliye = new Uzmanlik { Ad = "Dahiliye" };
        db.Uzmanliklar.AddRange(kucukHayvan, egzotik, cerrahi, dermatoloji, dahiliye);

        var muayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500, Klinik = klinik, Aciklama = "Genel sağlık kontrolü" };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 350, Klinik = klinik };
        var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 4000, Klinik = klinik, Aciklama = "Ameliyat öncesi 8 saat açlık gerekir" };
        var disTemizligi = new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2000, Klinik = klinik };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 800, Klinik = klinik };
        var deri = new Hizmet { Ad = "Deri Muayenesi", SureDakika = 30, Ucret = 650, Klinik = klinik };
        db.Hizmetler.AddRange(muayene, asi, kisirlastirma, disTemizligi, tiras, deri);

        var ayseHesap = await KullaniciOlustur(kullaniciYoneticisi, "ayse.demir@pativet.com", "vet123", "Ayşe Demir", Roller.Veteriner);
        var mehmetHesap = await KullaniciOlustur(kullaniciYoneticisi, "mehmet.kaya@pativet.com", "vet123", "Mehmet Kaya", Roller.Veteriner);
        var zeynepHesap = await KullaniciOlustur(kullaniciYoneticisi, "zeynep.arslan@pativet.com", "vet123", "Zeynep Arslan", Roller.Veteriner);

        var ayse = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Demir",
            Telefon = "0532 111 22 33",
            Klinik = klinik,
            KullaniciId = ayseHesap.Id,
            Uzmanliklar = { kucukHayvan, dahiliye },
            Hizmetler = { muayene, asi, tiras },
            CalismaSaatleri = HaftaIci(new TimeOnly(9, 0), new TimeOnly(17, 0))
        };

        var mehmet = new Veteriner
        {
            AdSoyad = "Dr. Mehmet Kaya",
            Telefon = "0533 222 33 44",
            Klinik = klinik,
            KullaniciId = mehmetHesap.Id,
            Uzmanliklar = { cerrahi, kucukHayvan },
            Hizmetler = { muayene, kisirlastirma, disTemizligi },
            CalismaSaatleri = HaftaIci(new TimeOnly(10, 0), new TimeOnly(18, 0))
        };

        // zeynep hanım yarı zamanlı, cumartesi de geliyor
        var zeynep = new Veteriner
        {
            AdSoyad = "Dr. Zeynep Arslan",
            Telefon = "0534 333 44 55",
            Klinik = klinik,
            KullaniciId = zeynepHesap.Id,
            Uzmanliklar = { egzotik, dermatoloji },
            Hizmetler = { muayene, asi, deri },
            CalismaSaatleri =
            {
                new CalismaSaati { Gun = DayOfWeek.Monday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(13, 0) },
                new CalismaSaati { Gun = DayOfWeek.Wednesday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(13, 0) },
                new CalismaSaati { Gun = DayOfWeek.Friday, Baslangic = new TimeOnly(13, 0), Bitis = new TimeOnly(19, 0) },
                new CalismaSaati { Gun = DayOfWeek.Saturday, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(14, 0) }
            }
        };
        db.Veterinerler.AddRange(ayse, mehmet, zeynep);

        // deneme için bir üye ve hayvanları
        var uye = await KullaniciOlustur(kullaniciYoneticisi, "elif.yilmaz@pativet.com", "uye123", "Elif Yılmaz", Roller.Uye);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var pamuk = new Hayvan
        {
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "Van Kedisi",
            DogumTarihi = bugun.AddYears(-3).AddMonths(-2),
            Kilo = 4.2,
            SahipId = uye.Id,
            AsiKayitlari =
            {
                new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddDays(-330), SonrakiDozTarihi = bugun.AddDays(35) },
                new AsiKaydi { AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddDays(-60), SonrakiDozTarihi = bugun.AddDays(305) },
                new AsiKaydi { AsiAdi = "İç Parazit", YapildigiTarih = bugun.AddDays(-80), SonrakiDozTarihi = bugun.AddDays(10) }
            }
        };

        var karabas = new Hayvan
        {
            Ad = "Karabaş",
            Tur = "Köpek",
            Irk = "Golden Retriever",
            DogumTarihi = bugun.AddYears(-6),
            Kilo = 28.5,
            SahipId = uye.Id,
            AsiKayitlari =
            {
                new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddDays(-200), SonrakiDozTarihi = bugun.AddDays(165) },
                new AsiKaydi { AsiAdi = "Lyme", YapildigiTarih = bugun.AddDays(-400) }
            }
        };
        db.Hayvanlar.AddRange(pamuk, karabas);

        await db.SaveChangesAsync();
        await OrnekRandevulariEkle(db);
    }

    // panellerde gösterilecek kayıt olsun diye geçmiş tarihli birkaç randevu
    private static async Task OrnekRandevulariEkle(ApplicationDbContext db)
    {
        if (await db.Randevular.AnyAsync(r => r.Baslangic < DateTime.Now))
            return;

        var pamuk = await db.Hayvanlar.FirstOrDefaultAsync(h => h.Ad == "Pamuk");
        var karabas = await db.Hayvanlar.FirstOrDefaultAsync(h => h.Ad == "Karabaş");
        var ayse = await db.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad == "Dr. Ayşe Demir");
        var mehmet = await db.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad == "Dr. Mehmet Kaya");
        var muayene = await db.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Genel Muayene");
        var asi = await db.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Aşı Uygulaması");
        var disTemizligi = await db.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Diş Temizliği");

        if (pamuk == null || karabas == null || ayse == null || mehmet == null
            || muayene == null || asi == null || disTemizligi == null)
            return;

        db.Randevular.AddRange(
            GecmisRandevu(pamuk, muayene, ayse, GecmisGun(20, 10), RandevuDurumu.Tamamlandi,
                "Genel durumu iyi. Mevsimsel tüy dökülmesi var, omega-3 takviyesi önerildi."),
            GecmisRandevu(pamuk, asi, ayse, GecmisGun(60, 11), RandevuDurumu.Tamamlandi,
                "Karma aşı yapıldı, aşı sonrası reaksiyon gözlenmedi."),
            GecmisRandevu(karabas, disTemizligi, mehmet, GecmisGun(1, 14), RandevuDurumu.Onaylandi, null),
            GecmisRandevu(karabas, muayene, mehmet, GecmisGun(30, 15), RandevuDurumu.Reddedildi, null));

        await db.SaveChangesAsync();
    }

    private static Randevu GecmisRandevu(Hayvan hayvan, Hizmet hizmet, Veteriner veteriner, DateTime baslangic, RandevuDurumu durum, string? not)
    {
        return new Randevu
        {
            Hayvan = hayvan,
            Hizmet = hizmet,
            Veteriner = veteriner,
            Baslangic = baslangic,
            Bitis = baslangic.AddMinutes(hizmet.SureDakika),
            Ucret = hizmet.Ucret,
            Durum = durum,
            MuayeneNotu = not,
            OlusturulmaTarihi = baslangic.AddDays(-3)
        };
    }

    // hafta sonuna denk gelirse cumaya çekiyorum
    private static DateTime GecmisGun(int kacGunOnce, int saat)
    {
        var gun = DateTime.Today.AddDays(-kacGunOnce);
        while (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            gun = gun.AddDays(-1);
        return gun.AddHours(saat);
    }

    private static async Task<Kullanici> KullaniciOlustur(UserManager<Kullanici> yonetici, string email, string sifre, string adSoyad, string rol)
    {
        var kullanici = await yonetici.FindByEmailAsync(email);
        if (kullanici == null)
        {
            kullanici = new Kullanici { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = adSoyad };
            var sonuc = await yonetici.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new Exception($"{email} oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        if (!await yonetici.IsInRoleAsync(kullanici, rol))
            await yonetici.AddToRoleAsync(kullanici, rol);

        return kullanici;
    }

    private static List<CalismaSaati> HaftaIci(TimeOnly baslangic, TimeOnly bitis)
    {
        var gunler = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        return gunler.Select(g => new CalismaSaati { Gun = g, Baslangic = baslangic, Bitis = bitis }).ToList();
    }
}
