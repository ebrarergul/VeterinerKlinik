using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

// yapay zeka asistanının çağırabildiği araçlar, kurallar sayfalarla aynı servislerde
[McpServerToolType]
public class KlinikAraclari(
    ApplicationDbContext db,
    RandevuServisi randevuServisi,
    HayvanServisi hayvanServisi,
    IHttpContextAccessor httpContextAccessor)
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    // istek hangi anahtarla geldiyse o kullanıcı
    private ClaimsPrincipal Kullanici => httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte verilen hizmetleri süre ve ücretleriyle listeler. Diğer araçlarda istenen hizmetId buradan bulunur.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = await db.Hizmetler
            .Include(h => h.Veterinerler)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        var metin = new StringBuilder("Hizmetler:\n");
        foreach (var h in hizmetler)
        {
            var hekimler = string.Join(", ", h.Veterinerler.Select(v => $"{v.AdSoyad} (veterinerId={v.Id})"));
            metin.AppendLine($"- hizmetId={h.Id}: {h.Ad}, {h.SureDakika} dk, {h.Ucret.ToString("N2", Turkce)} TL. Veren hekimler: {hekimler}");
        }
        return metin.ToString();
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen gün ve hizmet için boş olan hekimleri ve saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet numarası, hizmetleri_listele aracından bulunur.")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalı, örneğin 2026-12-21.";

        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return $"{hizmetId} numaralı hizmet bulunamadı. Hizmetleri görmek için hizmetleri_listele aracını kullanın.";

        var saatler = await randevuServisi.UygunSaatleriGetir(hizmetId, gun);
        if (saatler.Count == 0)
            return $"{gun.ToString("d MMMM yyyy dddd", Turkce)} günü {hizmet.Ad} için boş saat yok.";

        var metin = new StringBuilder($"{gun.ToString("d MMMM yyyy dddd", Turkce)} - {hizmet.Ad} ({hizmet.SureDakika} dk) için boş saatler:\n");
        foreach (var grup in saatler.GroupBy(s => new { s.VeterinerId, s.VeterinerAdi }))
        {
            var liste = string.Join(", ", grup.Select(s => s.Baslangic.ToString("HH:mm")));
            metin.AppendLine($"- {grup.Key.VeterinerAdi} (veterinerId={grup.Key.VeterinerId}): {liste}");
        }
        return metin.ToString();
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının evcil hayvanının yapılmış, yaklaşan ve geciken aşılarını döner. Örnek: Pamuk'un bir sonraki aşısı ne zaman?")]
    public async Task<string> AsiTakvimi(
        [Description("Hayvanın adı, örnek: Pamuk")] string hayvanAdi)
    {
        var hayvan = await HayvaniBul(hayvanAdi);
        if (hayvan == null)
            return $"\"{hayvanAdi}\" adında bir hayvanınız bulunamadı. Kayıtlı hayvanlarınız: {await HayvanAdlari()}";

        var takvim = await hayvanServisi.AsiTakvimiGetir(Kullanici, hayvan.Id);
        if (takvim == null)
            return "Hayvan bulunamadı.";

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var metin = new StringBuilder($"{takvim.Hayvan} için aşı takvimi:\n");

        metin.AppendLine("\nYaklaşan aşılar:");
        if (takvim.Yaklasanlar.Count == 0)
            metin.AppendLine("- Planlanmış aşı yok.");
        foreach (var a in takvim.Yaklasanlar)
        {
            var kalan = a.SonrakiDozTarihi!.Value.DayNumber - bugun.DayNumber;
            metin.AppendLine($"- {a.AsiAdi}: {a.SonrakiDozTarihi.Value.ToString("d MMMM yyyy", Turkce)} ({kalan} gün sonra)");
        }

        if (takvim.Gecikenler.Count > 0)
        {
            metin.AppendLine("\nGeciken aşılar:");
            foreach (var a in takvim.Gecikenler)
                metin.AppendLine($"- {a.AsiAdi}: {a.SonrakiDozTarihi!.Value.ToString("d MMMM yyyy", Turkce)} tarihinde yapılmalıydı");
        }

        metin.AppendLine("\nYapılan aşılar:");
        foreach (var a in takvim.Yapilanlar)
            metin.AppendLine($"- {a.AsiAdi}: {a.YapildigiTarih.ToString("d MMMM yyyy", Turkce)}");

        return metin.ToString();
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının hayvanı için 'Bekliyor' durumunda randevu oluşturur. Saat doluysa ya da hekimin mesaisi dışındaysa nedenini ve aynı gün boş saatleri açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Hayvanın adı, örnek: Pamuk")] string hayvanAdi,
        [Description("Hizmet numarası, hizmetleri_listele aracından bulunur.")] int hizmetId,
        [Description("Veteriner numarası, uygun_saatler aracından bulunur.")] int veterinerId,
        [Description("Randevu tarihi ve saati, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-21 10:30")] string tarihSaat)
    {
        if (!DateTime.TryParseExact(tarihSaat, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            return "Tarih ve saat yyyy-MM-dd HH:mm biçiminde olmalı, örneğin 2026-12-21 10:30.";

        var hayvan = await HayvaniBul(hayvanAdi);
        if (hayvan == null)
            return $"\"{hayvanAdi}\" adında bir hayvanınız bulunamadı. Kayıtlı hayvanlarınız: {await HayvanAdlari()}";

        // web sayfasının kullandığı metodun aynısı, çakışma kontrolü burada
        var sonuc = await randevuServisi.RandevuOlustur(Kullanici, hayvan.Id, hizmetId, veterinerId, baslangic);
        return sonuc.Basarili
            ? sonuc.Mesaj
            : "Randevu oluşturulamadı: " + sonuc.Mesaj;
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Kullanıcının randevularını tarih, hekim ve durum bilgisiyle listeler.")]
    public async Task<string> Randevularim()
    {
        var randevular = await randevuServisi.ErisilebilirRandevular(Kullanici)
            .OrderByDescending(r => r.Baslangic)
            .Take(20)
            .ToListAsync();

        if (randevular.Count == 0)
            return "Kayıtlı randevunuz yok.";

        var metin = new StringBuilder("Randevularınız:\n");
        foreach (var r in randevular)
            metin.AppendLine($"- {r.Baslangic.ToString("d MMMM yyyy HH:mm", Turkce)}: {r.Hayvan?.Ad}, {r.Hizmet?.Ad}, {r.Veteriner?.AdSoyad}, durum: {r.Durum.Metin()}");
        return metin.ToString();
    }

    // isim büyük/küçük harf fark etmeden, sadece kullanıcının erişebildiği hayvanlar içinde aranıyor
    private async Task<Hayvan?> HayvaniBul(string hayvanAdi)
    {
        var hayvanlar = await hayvanServisi.ErisilebilirHayvanlar(Kullanici).ToListAsync();
        return hayvanlar.FirstOrDefault(h => string.Equals(h.Ad.Trim(), hayvanAdi.Trim(), StringComparison.CurrentCultureIgnoreCase));
    }

    private async Task<string> HayvanAdlari()
    {
        var adlar = await hayvanServisi.ErisilebilirHayvanlar(Kullanici).Select(h => h.Ad).ToListAsync();
        return adlar.Count == 0 ? "(kayıtlı hayvan yok)" : string.Join(", ", adlar);
    }
}
