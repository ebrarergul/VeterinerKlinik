# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci No:** B241200022
**Ad Soyad:** Hatice Ebrar Ergül
**Ders Grubu:** A
**GitHub:** https://github.com/ebrarergul/VeterinerKlinik

---

## Proje Hakkında

Web Programlama dersi (2026-2027 Güz) proje ödevi.

ASP.NET Core MVC ile geliştirilen bu uygulamada bir veteriner kliniğinin hizmetleri, veteriner hekimler, evcil hayvanlar, aşı kayıtları ve randevular yönetilir. Hayvan sahipleri üye olup hayvanlarını kaydedebilir ve uygun hekim ile saate randevu alabilir. Randevular önce "Bekliyor" durumunda oluşur, admin ya da ilgili veteriner onaylar veya reddeder. Saati geçen onaylı randevuya veteriner muayene notu girince randevu tamamlanır.

Uygulama ayrıca bir REST API ve yapay zeka asistanlarının (Claude Desktop, VS Code vb.) bağlanabileceği bir MCP sunucusu içerir. Sayfalar, API ve MCP araçları aynı servis katmanını (`HayvanServisi`, `RandevuServisi`) kullanır, böylece yetki ve çakışma kuralları her yerde aynı çalışır.

### Özellikler

- **Klinik ve hizmetler:** Klinik bilgileri, çalışma saatleri, hizmetlerin süresi ve ücreti
- **Veterinerler:** Uzmanlık alanları, verebildiği hizmetler ve haftalık müsaitlik saatleri
- **Evcil hayvanlar:** Tür, ırk, doğum tarihi, kilo ve isteğe bağlı fotoğraf
- **Aşı kartı:** Yapılan aşılar, sonraki doz tarihi, yaklaşan ve geciken aşı uyarıları
- **Randevu:** Hizmet süresine göre boş saatlerin listelenmesi, hekim ve hayvan için çakışma kontrolü, çakışmada aynı gün için alternatif saat önerisi
- **Onay akışı:** Bekliyor → Onaylandı / Reddedildi → Tamamlandı, üye tarafından iptal
- **Veteriner paneli:** Onay bekleyenler, yaklaşan randevular ve muayene notu girişi
- **Yönetim paneli:** Günlük özet, onay bekleyen randevular, hizmet bazlı randevu ve ciro raporu
- **Doğrulama:** Formlarda hem istemci (jQuery Validation) hem sunucu tarafı (Data Annotations) kontrolü, Türkçe hata mesajları
- **Yetki:** Adres çubuğunda id değiştirilerek başka bir üyenin hayvanı ya da randevusu açılamaz, 404 döner

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10)
- C#
- SQLite
- Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity
- ModelContextProtocol.AspNetCore
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Roller

| Rol | Yetkiler |
|---|---|
| Admin | Klinik, hizmet, uzmanlık ve veteriner yönetimi, tüm randevuları görme, onaylama/reddetme, raporlar |
| Veteriner | Kendi randevularını onaylama/reddetme, muayene notu girme, hastalarının aşı kayıtları |
| Üye | Evcil hayvan ekleme, aşı kartını takip etme, randevu alma, değiştirme ve iptal etme |

## Kurulum ve Çalıştırma

.NET 10 SDK yüklü olmalıdır.

```bash
git clone https://github.com/ebrarergul/VeterinerKlinik.git
cd VeterinerKlinik
dotnet run
```

Uygulama `http://localhost:5186` adresinde açılır. İlk çalıştırmada migration'lar uygulanır ve örnek veriler (klinik, hizmetler, veterinerler, bir üye ve hayvanları) eklenir.

### Örnek Hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b241200022@sakarya.edu.tr | sau |
| Veteriner | ayse.demir@pativet.com | vet123 |
| Veteriner | mehmet.kaya@pativet.com | vet123 |
| Veteriner | zeynep.arslan@pativet.com | vet123 |
| Üye | elif.yilmaz@pativet.com | uye123 |

Yeni üyeler kayıt sayfasından hesap açabilir.

## ER Diyagramı

```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : sunar
    KLINIK ||--o{ VETERINER : calisir
    VETERINER }o--o{ HIZMET : "verebildigi hizmetler"
    VETERINER }o--o{ UZMANLIK : "uzmanlik alanlari"
    VETERINER ||--o{ CALISMA_SAATI : musaitlik
    VETERINER }o--o| KULLANICI : "giris hesabi"
    KULLANICI ||--o{ HAYVAN : sahibi
    HAYVAN ||--o{ ASI_KAYDI : asilar
    HAYVAN ||--o{ RANDEVU : randevular
    HIZMET ||--o{ RANDEVU : "hizmet"
    VETERINER ||--o{ RANDEVU : "hekim"

    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    UZMANLIK {
        int Id PK
        string Ad
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string Telefon
        int KlinikId FK
        string KullaniciId FK
    }
    CALISMA_SAATI {
        int Id PK
        int VeterinerId FK
        string Gun
        time Baslangic
        time Bitis
    }
    KULLANICI {
        string Id PK
        string Email
        string AdSoyad
        string McpAnahtarOzeti
    }
    HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string FotografYolu
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int HayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int HayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        datetime Bitis
        decimal Ucret
        string Durum
        string MuayeneNotu
        datetime OlusturulmaTarihi
    }
```

`KULLANICI` tablosu Identity'nin `AspNetUsers` tablosudur. Roller `AspNetRoles` ve `AspNetUserRoles` tablolarında tutulur. Veteriner-hizmet ve veteriner-uzmanlık ilişkileri `VeterinerHizmetleri` ve `VeterinerUzmanliklari` ara tablolarıyla kurulur. Randevudaki ücret, randevu alındığı andaki hizmet ücretidir; hizmetin fiyatı sonradan değişse de eski randevular etkilenmez.

## Ekran Görüntüleri

### Ana sayfa

| Ziyaretçi | Üye girişinden sonra |
|---|---|
| ![Ana sayfa](docs/01-ana-sayfa.jpg) | ![Üye ana sayfası](docs/02-uye-ana-sayfa.jpg) |

### Hayvanlarım ve aşı kartı

| Hayvan listesi | Hayvan detayı ve aşı kartı |
|---|---|
| ![Hayvanlarım](docs/03-hayvanlarim.jpg) | ![Hayvan detayı](docs/04-hayvan-detay.jpg) |

### Randevu alma ve randevularım

Hizmet ve tarih seçildiğinde hekimlerin boş saatleri hizmet süresine göre hesaplanıp listelenir.

| Randevu al | Randevularım |
|---|---|
| ![Randevu al](docs/05-randevu-al.jpg) | ![Randevularım](docs/06-randevularim.jpg) |

### Yönetim

| Yönetim paneli | Tüm randevular |
|---|---|
| ![Yönetim paneli](docs/08-yonetim-paneli.jpg) | ![Randevu yönetimi](docs/09-randevu-yonetimi.jpg) |

| Veterinerler | Veteriner paneli |
|---|---|
| ![Veterinerler](docs/10-veterinerler.jpg) | ![Veteriner paneli](docs/11-veteriner-paneli.jpg) |

## REST API

API uçları JSON döndürür ve veritabanı nesneleri yerine DTO sınıfları kullanılır (`Dtos/` klasörü). Filtreleme LINQ ile yapılır. Oturum gerektiren uçlarda giriş yapılmamışsa `401`, rol yetmiyorsa `403` döner. Hata cevapları `{ "mesaj": "..." }` biçimindedir.

| Metot | Adres | Açıklama | Yetki | Kodlar |
|---|---|---|---|---|
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | Veterinerler, uzmanlık ya da hizmete göre filtreli | Herkes | 200 |
| GET | `/api/veterinerler/{id}` | Tek veteriner | Herkes | 200, 404 |
| GET | `/api/randevular/uygun-hekimler?hizmetId=&tarih=` | Seçilen gün ve hizmet için boş hekim ve saatler | Herkes | 200, 400, 404 |
| GET | `/api/randevular?durum=` | Giriş yapan kullanıcının erişebildiği randevular | Giriş | 200, 400 |
| GET | `/api/randevular/{id}` | Tek randevu | Giriş | 200, 404 |
| POST | `/api/randevular` | Yeni randevu (Bekliyor durumunda) | Üye, Admin | 201, 400 |
| GET | `/api/hayvanlar/{id}/asi-takvimi` | Hayvanın yapılan, yaklaşan ve geciken aşıları | Giriş | 200, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Hizmet bazlı randevu sayısı ve ciro | Admin | 200, 400 |

Üye yalnızca kendi hayvanlarını ve randevularını görür, veteriner kendi randevularını görür. Başka bir kullanıcıya ait bir id istendiğinde kayıt yokmuş gibi `404` döner.

### Örnekler

**Uzmanlığa göre veteriner listesi**

```http
GET /api/veterinerler?uzmanlik=Cerrahi
```

```json
200 OK
[
  {
    "id": 2,
    "adSoyad": "Dr. Mehmet Kaya",
    "telefon": "0533 222 33 44",
    "klinik": "Pati Veteriner Kliniği",
    "uzmanliklar": ["Küçük Hayvan", "Cerrahi"],
    "hizmetler": ["Genel Muayene", "Kısırlaştırma", "Diş Temizliği"]
  }
]
```

**Olmayan kayıt**

```http
GET /api/veterinerler/99
```

```json
404 Not Found
{ "mesaj": "99 numaralı veteriner bulunamadı." }
```

**Boş hekim ve saatler**

```http
GET /api/randevular/uygun-hekimler?hizmetId=2&tarih=2026-12-21
```

```json
200 OK
[
  {
    "veterinerId": 1,
    "adSoyad": "Dr. Ayşe Demir",
    "bosSaatler": ["09:00", "09:15", "09:30", "09:45", "10:15", "10:30", "..."]
  },
  {
    "veterinerId": 3,
    "adSoyad": "Dr. Zeynep Arslan",
    "bosSaatler": ["09:00", "09:15", "09:30", "09:45", "10:00", "..."]
  }
]
```

Geçmiş bir tarih gönderilirse:

```json
400 Bad Request
{ "mesaj": "Geçmiş bir tarih için sorgu yapılamaz." }
```

**Randevu oluşturma**

```http
POST /api/randevular
Content-Type: application/json

{
  "hayvanId": 2,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-22T11:00:00"
}
```

```json
201 Created
Location: /api/randevular/11

{
  "id": 11,
  "hayvan": "Karabaş",
  "hizmet": "Genel Muayene",
  "veteriner": "Dr. Ayşe Demir",
  "baslangic": "2026-12-22T11:00:00",
  "bitis": "2026-12-22T11:30:00",
  "ucret": 500,
  "durum": "Bekliyor",
  "muayeneNotu": null
}
```

Seçilen saat doluysa çakışmanın nedeni ve aynı gün için boş saatler döner:

```json
400 Bad Request
{
  "mesaj": "Dr. Ayşe Demir 10:00 - 10:15 arasında başka bir randevuda (Aşı Uygulaması). Seçtiğiniz Aşı Uygulaması 15 dakika sürdüğü için bu saate sığmıyor. Aynı gün uygun saatler: 09:00, 09:15, 09:30."
}
```

Zorunlu alanlar eksikse:

```json
400 Bad Request
{
  "mesaj": "Gönderilen bilgiler eksik ya da hatalı.",
  "hatalar": {
    "HayvanId": ["hayvanId zorunlu."],
    "VeterinerId": ["veterinerId zorunlu."],
    "Baslangic": ["baslangic zorunlu."]
  }
}
```

**Aşı takvimi**

```http
GET /api/hayvanlar/1/asi-takvimi
```

```json
200 OK
{
  "hayvanId": 1,
  "hayvan": "Pamuk",
  "yapilanlar": [
    { "id": 6, "asiAdi": "Kuduz", "yapildigiTarih": "2026-12-10", "sonrakiDozTarihi": null },
    { "id": 2, "asiAdi": "Karma Aşı", "yapildigiTarih": "2026-10-11", "sonrakiDozTarihi": "2027-10-11" }
  ],
  "yaklasanlar": [
    { "id": 3, "asiAdi": "İç Parazit", "yapildigiTarih": "2026-09-21", "sonrakiDozTarihi": "2026-12-20" }
  ],
  "gecikenler": []
}
```

Başka bir üyenin hayvanı ya da olmayan bir id için:

```json
404 Not Found
{ "mesaj": "Hayvan bulunamadı." }
```

**Hizmet raporu (admin)**

```http
GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
```

```json
200 OK
[
  { "hizmet": "Diş Temizliği", "randevuSayisi": 1, "tamamlananSayisi": 1, "ciro": 2000 },
  { "hizmet": "Aşı Uygulaması", "randevuSayisi": 3, "tamamlananSayisi": 0, "ciro": 0 },
  { "hizmet": "Genel Muayene", "randevuSayisi": 2, "tamamlananSayisi": 0, "ciro": 0 }
]
```

İptal edilen ve reddedilen randevular rapora girmez, ciroya yalnızca tamamlanan randevular katılır. Bitiş tarihi başlangıçtan önceyse:

```json
400 Bad Request
{ "mesaj": "Bitiş tarihi başlangıçtan önce olamaz." }
```

## MCP Sunucusu

Uygulama `http://localhost:5186/mcp` adresinde Streamable HTTP üzerinden çalışan bir MCP sunucusu içerir. Claude Desktop, VS Code veya MCP Inspector gibi bir istemci bu adrese bağlanarak kullanıcının hayvanları ve randevuları hakkında soru sorabilir, randevu oluşturabilir.

### Araçlar

| Araç | Parametreler | Açıklama |
|---|---|---|
| `hizmetleri_listele` | - | Klinikteki hizmetler, süreleri ve ücretleri |
| `uygun_saatler` | `hizmetId`, `tarih` | Seçilen gün ve hizmet için boş hekimler ve saatler |
| `asi_takvimi` | `hayvanAdi` | Hayvanın yapılan, yaklaşan ve geciken aşıları |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` | "Bekliyor" durumunda randevu oluşturur (veri yazan araç), çakışma varsa nedenini ve boş saatleri söyler |
| `randevularim` | - | Kullanıcının randevuları ve durumları |

### Yetkilendirme

Her kullanıcı **Asistan Bağlantısı** sayfasından kendine ait bir anahtar oluşturur. Anahtar yalnızca oluşturulduğu anda bir kez gösterilir, veritabanında anahtarın kendisi değil SHA-256 özeti saklanır. İstemci her istekte bu anahtarı `Authorization: Bearer <anahtar>` başlığıyla gönderir. Anahtarsız ya da geçersiz anahtarla gelen istekler `401` ile reddedilir.

Araçlar anahtarın sahibi olan kullanıcı adına çalışır ve sayfalarla aynı servis katmanını kullanır. Bu yüzden bir üye asistan üzerinden de yalnızca kendi hayvanlarını ve randevularını görebilir, başka bir üyenin hayvanının adını yazsa bile sonuç alamaz.

![Asistan bağlantısı sayfası](docs/07-asistan-baglantisi.jpg)

### İstemci ayarı

VS Code için `.vscode/mcp.json` örneği:

```json
{
  "servers": {
    "pati-veteriner": {
      "type": "http",
      "url": "http://localhost:5186/mcp",
      "headers": { "Authorization": "Bearer <anahtar>" }
    }
  }
}
```

### MCP Inspector ile çağrı

Aşağıdaki görüntülerde MCP Inspector üye hesabının anahtarıyla sunucuya bağlanmış, 5 aracı listelemiş ve iki aracı çağırmıştır.

`asi_takvimi` aracı ile Pamuk'un aşı takvimi:

![MCP asi_takvimi çağrısı](docs/12-mcp-asi-takvimi.jpg)

`randevu_olustur` aracı ile yeni randevu talebi:

![MCP randevu_olustur çağrısı](docs/13-mcp-randevu-olustur.jpg)

## Proje Yapısı

```
Controllers/        MVC sayfaları
Controllers/Api/    REST API uçları
Data/               DbContext, migration'lar, roller, örnek veriler
Dtos/               API'nin döndürdüğü sınıflar
Mcp/                MCP araçları ve anahtar doğrulama
Models/             Varlık sınıfları ve görünüm modelleri
Services/           Sayfa, API ve MCP'nin ortak kullandığı servisler
Views/              Razor görünümleri
wwwroot/            CSS, JavaScript ve kütüphaneler
docs/               README ekran görüntüleri
```
