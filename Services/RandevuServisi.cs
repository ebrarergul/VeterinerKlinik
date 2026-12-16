using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public record UygunSaat(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);

public record RandevuSonucu(bool Basarili, string Mesaj, Randevu? Randevu = null);

// randevu kuralları tek yerde: sayfalar, api ve mcp araçları hep bu sınıfı çağırıyor
public class RandevuServisi(ApplicationDbContext db, HayvanServisi hayvanServisi)
{
    // boş saatler 15 dakikalık aralıklarla listeleniyor
    private const int AdimDakika = 15;

    public async Task<List<UygunSaat>> UygunSaatleriGetir(int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null)
    {
        var hizmet = await db.Hizmetler
            .Include(h => h.Veterinerler)
            .ThenInclude(v => v.CalismaSaatleri)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null)
            return [];

        // sadece bu hizmeti verebilen hekimler
        var veterinerler = hizmet.Veterinerler
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .OrderBy(v => v.AdSoyad)
            .ToList();

        var idler = veterinerler.Select(v => v.Id).ToList();
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        // reddedilen ve iptal edilen randevular saati meşgul etmez
        var doluRandevular = await db.Randevular
            .Where(r => idler.Contains(r.VeterinerId)
                     && r.Id != haricRandevuId
                     && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi
                     && r.Baslangic < gunSonu && r.Bitis > gunBasi)
            .ToListAsync();

        var simdi = DateTime.Now;
        var sonuc = new List<UygunSaat>();

        foreach (var veteriner in veterinerler)
        {
            foreach (var aralik in veteriner.CalismaSaatleri.Where(c => c.Gun == tarih.DayOfWeek).OrderBy(c => c.Baslangic))
            {
                var aralikSonu = tarih.ToDateTime(aralik.Bitis);

                // hizmetin süresi çalışma saatinin sonunu geçmeyecek şekilde ilerliyorum
                for (var baslangic = tarih.ToDateTime(aralik.Baslangic);
                     baslangic.AddMinutes(hizmet.SureDakika) <= aralikSonu;
                     baslangic = baslangic.AddMinutes(AdimDakika))
                {
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                    if (baslangic <= simdi)
                        continue;

                    var cakisiyor = doluRandevular.Any(r => r.VeterinerId == veteriner.Id
                                                         && baslangic < r.Bitis && r.Baslangic < bitis);
                    if (!cakisiyor)
                        sonuc.Add(new UygunSaat(veteriner.Id, veteriner.AdSoyad, baslangic, bitis));
                }
            }
        }

        return sonuc;
    }

    public async Task<RandevuSonucu> RandevuOlustur(ClaimsPrincipal kullanici, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        var hayvan = await hayvanServisi.HayvanGetir(kullanici, hayvanId);
        if (hayvan == null || !hayvanServisi.BilgileriDuzenleyebilir(kullanici, hayvan))
            return new(false, "Hayvan bulunamadı.");

        var kontrol = await UygunlukKontrolu(hayvan, hizmetId, veterinerId, baslangic, haricRandevuId: null);
        if (kontrol.Hata != null)
            return new(false, kontrol.Hata);

        var randevu = new Randevu
        {
            HayvanId = hayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = kontrol.Baslangic,
            Bitis = kontrol.Bitis,
            Ucret = kontrol.Hizmet!.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturulmaTarihi = DateTime.Now
        };

        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();

        return new(true, $"{hayvan.Ad} için {randevu.Baslangic:dd.MM.yyyy HH\\:mm} tarihine {kontrol.Veteriner!.AdSoyad} ile {kontrol.Hizmet.Ad} randevusu oluşturuldu. Onay bekliyor.", randevu);
    }

    // saat, hekim ya da hizmet değişince randevu yeniden onaya düşüyor
    public async Task<RandevuSonucu> RandevuGuncelle(ClaimsPrincipal kullanici, int randevuId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        var randevu = await ErisilebilirRandevular(kullanici).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return new(false, "Randevu bulunamadı.");

        var hayvan = await hayvanServisi.HayvanGetir(kullanici, randevu.HayvanId);
        if (hayvan == null || !hayvanServisi.BilgileriDuzenleyebilir(kullanici, hayvan))
            return new(false, "Bu randevuyu değiştirme yetkiniz yok.");

        if (!Degistirilebilir(randevu))
            return new(false, $"{randevu.Durum.Metin()} durumundaki ya da saati geçmiş randevu değiştirilemez.");

        // kendi eski saati çakışma sayılmasın diye bu randevuyu hariç tutuyorum
        var kontrol = await UygunlukKontrolu(hayvan, hizmetId, veterinerId, baslangic, haricRandevuId: randevuId);
        if (kontrol.Hata != null)
            return new(false, kontrol.Hata);

        randevu.HizmetId = hizmetId;
        randevu.VeterinerId = veterinerId;
        randevu.Baslangic = kontrol.Baslangic;
        randevu.Bitis = kontrol.Bitis;
        randevu.Ucret = kontrol.Hizmet!.Ucret;
        randevu.Durum = RandevuDurumu.Bekliyor;
        await db.SaveChangesAsync();

        return new(true, $"Randevu {randevu.Baslangic:dd.MM.yyyy HH\\:mm} olarak güncellendi ve tekrar onaya gönderildi.", randevu);
    }

    // kalıcı silme sadece admin için, üyeler iptal ediyor
    public async Task<RandevuSonucu> RandevuSil(ClaimsPrincipal kullanici, int randevuId)
    {
        if (!kullanici.IsInRole(Roller.Admin))
            return new(false, "Randevu silme yetkiniz yok.");

        var randevu = await db.Randevular.FindAsync(randevuId);
        if (randevu == null)
            return new(false, "Randevu bulunamadı.");

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        return new(true, "Randevu kalıcı olarak silindi.");
    }

    public static bool Degistirilebilir(Randevu randevu) =>
        randevu.Baslangic > DateTime.Now
        && (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi);

    private record UygunlukSonucu(string? Hata, Hizmet? Hizmet, Veteriner? Veteriner, DateTime Baslangic, DateTime Bitis);

    // oluşturma ve güncellemenin ortak kuralları
    private async Task<UygunlukSonucu> UygunlukKontrolu(Hayvan hayvan, int hizmetId, int veterinerId, DateTime baslangic, int? haricRandevuId)
    {
        UygunlukSonucu Hata(string mesaj) => new(mesaj, null, null, baslangic, baslangic);

        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return Hata("Hizmet bulunamadı.");

        var veteriner = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.CalismaSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null)
            return Hata("Veteriner bulunamadı.");

        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            return Hata($"{veteriner.AdSoyad} \"{hizmet.Ad}\" hizmetini vermiyor.");

        // saniyeleri sıfırla, 14:00:37 gibi saatler gelmesin
        baslangic = new DateTime(baslangic.Year, baslangic.Month, baslangic.Day, baslangic.Hour, baslangic.Minute, 0);
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        if (baslangic <= DateTime.Now)
            return Hata("Geçmiş bir saate randevu alınamaz.");

        // hizmet süresinin tamamı hekimin çalışma saatleri içinde kalmalı
        var gun = DateOnly.FromDateTime(baslangic);
        var bas = TimeOnly.FromDateTime(baslangic);
        var bit = TimeOnly.FromDateTime(bitis);
        var mesaideMi = bitis.Date == baslangic.Date
                     && veteriner.CalismaSaatleri.Any(c => c.Gun == baslangic.DayOfWeek && c.Baslangic <= bas && bit <= c.Bitis);
        if (!mesaideMi)
            return Hata($"{veteriner.AdSoyad} {baslangic:dd.MM.yyyy} {bas:HH\\:mm} - {bit:HH\\:mm} arasında çalışmıyor. "
                        + await AlternatifMetni(hizmetId, gun, veterinerId, haricRandevuId));

        // iki aralık çakışır: biri bitmeden diğeri başlıyorsa
        var hekimCakismasi = await db.Randevular
            .Include(r => r.Hizmet)
            .Where(r => r.VeterinerId == veterinerId
                     && r.Id != haricRandevuId
                     && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi
                     && baslangic < r.Bitis && r.Baslangic < bitis)
            .FirstOrDefaultAsync();
        if (hekimCakismasi != null)
            return Hata($"{veteriner.AdSoyad} {hekimCakismasi.Baslangic:HH\\:mm} - {hekimCakismasi.Bitis:HH\\:mm} arasında başka bir randevuda " +
                        $"({hekimCakismasi.Hizmet?.Ad}). Seçtiğiniz {hizmet.Ad} {hizmet.SureDakika} dakika sürdüğü için bu saate sığmıyor. " +
                        await AlternatifMetni(hizmetId, gun, veterinerId, haricRandevuId));

        // aynı hayvan aynı anda iki yerde olamaz
        var hayvanCakismasi = await db.Randevular
            .AnyAsync(r => r.HayvanId == hayvan.Id
                        && r.Id != haricRandevuId
                        && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi
                        && baslangic < r.Bitis && r.Baslangic < bitis);
        if (hayvanCakismasi)
            return Hata($"{hayvan.Ad} için bu saatlerde zaten bir randevu var.");

        return new(null, hizmet, veteriner, baslangic, bitis);
    }

    // kullanıcının görebileceği randevular, hayvanlardaki mantığın aynısı
    public IQueryable<Randevu> ErisilebilirRandevular(ClaimsPrincipal kullanici)
    {
        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        var sorgu = db.Randevular
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (kullanici.IsInRole(Roller.Admin))
            return sorgu;

        if (kullanici.IsInRole(Roller.Veteriner))
            return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);

        return sorgu.Where(r => r.Hayvan!.SahipId == kullaniciId);
    }

    // hayvan sahibi kendi randevusunu, admin her randevuyu iptal edebilir
    public async Task<RandevuSonucu> RandevuIptalEt(ClaimsPrincipal kullanici, int randevuId)
    {
        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        var randevu = await ErisilebilirRandevular(kullanici).FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu == null)
            return new(false, "Randevu bulunamadı.");

        if (!kullanici.IsInRole(Roller.Admin) && randevu.Hayvan!.SahipId != kullaniciId)
            return new(false, "Bu randevuyu iptal etme yetkiniz yok.");

        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return new(false, $"{randevu.Durum.Metin()} durumundaki randevu iptal edilemez.");

        if (randevu.Baslangic <= DateTime.Now)
            return new(false, "Başlamış veya geçmiş bir randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();

        return new(true, $"{randevu.Baslangic:dd.MM.yyyy HH\\:mm} tarihli randevu iptal edildi.", randevu);
    }

    // onay / red / tamamlama sadece admin ve randevunun kendi hekimi tarafından yapılabilir
    public async Task<RandevuSonucu> DurumDegistir(ClaimsPrincipal kullanici, int randevuId, RandevuDurumu yeniDurum, string? muayeneNotu = null)
    {
        var randevu = await ErisilebilirRandevular(kullanici).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return new(false, "Randevu bulunamadı.");

        if (!kullanici.IsInRole(Roller.Admin) && !kullanici.IsInRole(Roller.Veteriner))
            return new(false, "Randevu durumunu değiştirme yetkiniz yok.");

        var eski = randevu.Durum;
        var simdi = DateTime.Now;

        // hangi durumdan hangisine geçilebileceğini burada sınırlıyorum
        string? hata = yeniDurum switch
        {
            RandevuDurumu.Onaylandi when eski != RandevuDurumu.Bekliyor
                => "Sadece bekleyen randevular onaylanabilir.",
            RandevuDurumu.Onaylandi when randevu.Baslangic <= simdi
                => "Saati geçmiş bir randevu onaylanamaz.",
            RandevuDurumu.Reddedildi when eski is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi)
                => $"{eski.Metin()} durumundaki randevu reddedilemez.",
            RandevuDurumu.Tamamlandi when eski is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi)
                => "Sadece onaylanmış randevular tamamlanabilir.",
            RandevuDurumu.Tamamlandi when randevu.Baslangic > simdi
                => "Randevu saati gelmeden muayene tamamlanamaz.",
            RandevuDurumu.Bekliyor or RandevuDurumu.IptalEdildi
                => "Bu işlem buradan yapılamaz.",
            _ => null
        };
        if (hata != null)
            return new(false, hata);

        randevu.Durum = yeniDurum;
        if (yeniDurum == RandevuDurumu.Tamamlandi)
            randevu.MuayeneNotu = string.IsNullOrWhiteSpace(muayeneNotu) ? null : muayeneNotu.Trim();

        await db.SaveChangesAsync();

        var mesaj = yeniDurum switch
        {
            RandevuDurumu.Onaylandi => "onaylandı",
            RandevuDurumu.Reddedildi => "reddedildi",
            _ => "tamamlandı, muayene notu kaydedildi"
        };
        return new(true, $"{randevu.Hayvan?.Ad} - {randevu.Baslangic:dd.MM.yyyy HH\\:mm} randevusu {mesaj}.", randevu);
    }

    // çakışma olduğunda kullanıcıya aynı gün için birkaç boş saat öneriyorum
    private async Task<string> AlternatifMetni(int hizmetId, DateOnly tarih, int veterinerId, int? haricRandevuId = null)
    {
        var bosSaatler = (await UygunSaatleriGetir(hizmetId, tarih, veterinerId, haricRandevuId)).Take(3).ToList();
        if (bosSaatler.Count == 0)
            return "Bu hekimin o gün için uygun saati kalmadı.";

        return "Aynı gün uygun saatler: " + string.Join(", ", bosSaatler.Select(s => s.Baslangic.ToString("HH:mm"))) + ".";
    }
}
