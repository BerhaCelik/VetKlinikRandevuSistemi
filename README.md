# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210099
- **Ad Soyad:** Berha Çelik
- **Ders Grubu:** 1/B
- **GitHub:** https://github.com/BerhaCelik/VetKlinikRandevuSistemi

> Web Programlama dersi 2026-2027 Güz dönemi proje ödevi.

## 1. Projenin Tanıtımı

Uygulama; veteriner kliniklerinin hizmetlerini, hekimlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yönetir. Aynı iş kuralları üç farklı yoldan kullanılabilir: **MVC sayfaları**, **REST API** ve yapay zekâ asistanlarının çağırabildiği bir **MCP sunucusu**.

### Roller

| Rol | Yapabilecekleri |
|---|---|
| **Admin** | Klinik, hizmet, veteriner CRUD; müsaitlik tanımı; tüm randevuları onaylama/reddetme; raporlar |
| **Veteriner** | Yalnızca kendi randevularını görür, onaylar veya reddeder, muayene notu girer |
| **Üye** (hayvan sahibi) | Kayıt olur, evcil hayvan ve aşı kaydı yönetir, randevu alır/iptal eder, yalnızca kendi verisini görür |

### Öne Çıkan Özellikler

- Randevu çakışma kontrolü **hizmet süresi dahil** yapılır (hekim müsaitliği, klinik çalışma saatleri, hekimin ve hayvanın diğer randevuları).
- Randevu "Bekliyor" durumunda oluşur; Admin veya ilgili veteriner onaylar/reddeder, onaylanan randevu muayene notuyla tamamlanır.
- Randevu anındaki süre ve ücret randevuya kopyalanır, hizmet fiyatı sonradan değişse eski kayıtlar bozulmaz.
- Doğrulama hem istemci (jQuery Validation) hem sunucu tarafında yapılır.
- Bir üye, adres çubuğunda `id` değiştirerek başkasının hayvanına, aşısına veya randevusuna erişemez (sahiplik filtresi, bulunamazsa **404**).
- İş kuralları `Services` katmanında tek yerde yazılmıştır; MVC, REST API ve MCP aynı servisleri kullanır.

### Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code First, Migration, SQLite), LINQ, ASP.NET Core Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery.

### Çalıştırma

```bash
git clone https://github.com/BerhaCelik/VetKlinikRandevuSistemi.git
cd VetKlinikRandevuSistemi
dotnet run --project src/VetKlinik.Web
```

Uygulama `http://localhost:5193` adresinde açılır. SQLite veritabanı ilk çalıştırmada otomatik oluşturulur (migration'lar açılışta uygulanır) ve roller ile admin hesabı eklenir.

| Hesap | E-posta | Parola |
|---|---|---|
| Admin | B241210099@sakarya.edu.tr | sau |
| Veteriner | Admin panelinden oluşturulur | - |
| Üye | "Üye Ol" sayfasından kayıt olunur | - |

Depoda parola, bağlantı dizesi parolası veya API anahtarı bulunmaz. SQLite bağlantı dizesi parola içermez, veritabanı dosyası (`*.db`) ve yüklenen fotoğraflar `.gitignore` ile dışarıda tutulur.

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : sunar
    KLINIK ||--o{ VETERINER : calistirir
    VETERINER }o--o{ HIZMET : verebilir
    VETERINER ||--o{ VETERINER_MUSAITLIK : tanimlar
    APPLICATION_USER ||--o{ EVCIL_HAYVAN : sahiptir
    APPLICATION_USER ||--o{ ERISIM_ANAHTARI : olusturur
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : sahiptir
    EVCIL_HAYVAN ||--o{ RANDEVU : icin
    HIZMET ||--o{ RANDEVU : konusu
    VETERINER ||--o{ RANDEVU : verir

    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time CalismaBaslangic
        time CalismaBitis
    }
    HIZMET {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id PK
        int KlinikId FK
        string AdSoyad
        string UzmanlikAlanlari
        string KullaniciId FK
    }
    VETERINER_MUSAITLIK {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EVCIL_HAYVAN {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime BaslangicZamani
        datetime BitisZamani
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
    ERISIM_ANAHTARI {
        int Id PK
        string KullaniciId FK
        string Ad
        string AnahtarHash
        bool Iptal
    }
```

- **Veteriner - Hizmet** ilişkisi çoktan çoğadır (bir hekim birden fazla hizmet verebilir).
- **Randevu**, süre ve ücreti hizmetten kopyalayarak saklar.
- Hayvan sahibi ve veteriner hesapları ASP.NET Core Identity tablolarındaki kullanıcılara bağlıdır.
- **ErisimAnahtari** tablosu MCP için kullanıcıya özel anahtarların yalnızca **SHA-256 özetini** tutar, anahtarın kendisi saklanmaz.

## 3. Ekran Görüntüleri

| | |
|---|---|
| **Üye Ol / Giriş** | ![Kayıt](docs/ekranlar/kayit.png) |
| **Klinik ve Hizmet yönetimi (Admin)** | ![Klinik](docs/ekranlar/klinik.png) ![Hizmet](docs/ekranlar/hizmet.png) |
| **Veteriner ve müsaitlik (Admin)** | ![Veteriner](docs/ekranlar/veteriner.png) ![Müsaitlik](docs/ekranlar/musaitlik.png) |
| **Evcil hayvan ve aşı kayıtları (Üye)** | ![Hayvan](docs/ekranlar/hayvan.png) ![Aşı](docs/ekranlar/asi.png) |
| **Randevu alma (uygun saatler)** | ![Randevu Al](docs/ekranlar/randevu-al.png) |
| **Randevu onayı ve muayene notu (Veteriner)** | ![Onay](docs/ekranlar/randevu-onay.png) ![Not](docs/ekranlar/muayene-notu.png) |
| **Yetki testi (başkasının kaydı: 404)** | ![404](docs/ekranlar/yetki-404.png) |
| **Hizmet raporu (REST API ile)** | ![Rapor](docs/ekranlar/rapor.png) |

## 4. REST API

Tüm uçlar oturum çerezi ile korunur. Yanıtlar **DTO** döndürür (entity değil). Hatalarda uygun durum kodu ve `application/problem+json` gövdesi döner.

| Uç | Yetki | Açıklama | Durum kodları |
|---|---|---|---|
| `GET /api/veterinerler?klinikId=&uzmanlik=&hizmetId=` | Giriş yapmış | Hekimleri LINQ ile filtreleyerek listeler | 200, 401 |
| `GET /api/veterinerler/{id}` | Giriş yapmış | Tek hekim | 200, 404 |
| `GET /api/hizmetler/{id}/uygun-veterinerler?tarih=yyyy-MM-dd` | Üye, Admin | Seçilen gün ve hizmet için uygun hekim ve saatler | 200, 400, 404 |
| `GET /api/evcil-hayvanlar/{id}/asi-takvimi` | Üye, Admin | Aşı geçmişi, yaklaşan ve gecikmiş aşılar | 200, 404 |
| `GET /api/randevular` | Giriş yapmış | Rolüne göre görebildiği randevular | 200 |
| `GET /api/randevular/{id}` | Giriş yapmış | Tek randevu | 200, 404 |
| `POST /api/randevular` | Üye, Admin | Randevu oluşturur ("Bekliyor") | 201, 400, 404 |
| `GET /api/raporlar/hizmet-ozeti?baslangic=&bitis=` | Admin | Hizmete göre randevu sayısı ve ciro | 200, 400, 403 |

### Örnek istek ve cevap

`GET /api/veterinerler?uzmanlik=cerrahi`

```json
[
  {
    "id": 2,
    "adSoyad": "Abdullah Asya",
    "uzmanlikAlanlari": "Küçük Hayvan",
    "klinikId": 2,
    "klinikAd": "BENEK",
    "hizmetler": [
      "Muayene",
      "Aşı"
    ]
  },
  {
    "id": 1,
    "adSoyad": "Cafer Akkaya",
    "uzmanlikAlanlari": null,
    "klinikId": 1,
    "klinikAd": "BRH",
    "hizmetler": [
      "Aşı"
    ]
  }
]
```

`POST /api/randevular`

```json
[
  {
    "veterinerId": 1,
    "veterinerAd": "Cafer Akkaya",
    "saatler": [
      "09:00",
      "09:15",
      "09:30",
      "09:45",
      "10:00",
      "10:15",
      "10:30",
      "10:45",
      "11:15",
      "11:30",
      "11:45",
      "12:00",
      "12:15",
      "12:30",
      "12:45",
      "13:00",
      "13:15",
      "13:30",
      "13:45",
      "14:00",
      "14:15",
      "14:30",
      "14:45",
      "15:00",
      "15:15",
      "15:30",
      "15:45",
      "16:00",
      "16:15",
      "16:30",
      "16:45"
    ]
  }
]
```

Yanıt `201 Created`:

```json
{
  "id": 7,
  "evcilHayvanId": 1,
  "hayvanAdi": "max",
  "hizmetId": 1,
  "hizmetAdi": "Muayene",
  "veterinerId": 1,
  "veterinerAdi": "[HEKİM ADI]",
  "baslangic": "2026-12-21T10:00:00",
  "bitis": "2026-12-21T10:30:00",
  "sureDakika": 30,
  "ucret": 500.00,
  "durum": "Bekliyor",
  "muayeneNotu": null
}
```


> Ciro, yalnızca **tamamlanan** randevuların ücret toplamıdır. Reddedilen ve iptal edilen randevular rapora girmez.

## 5. MCP (Model Context Protocol) Sunucusu

MCP sunucusu `http://localhost:5193/mcp` adresinde (Streamable HTTP) çalışır ve `ModelContextProtocol.AspNetCore` paketiyle yazılmıştır. Araçlar, MVC ve REST API ile **aynı servis katmanını** (`IRandevuService`, `IAsiService`) kullanır.

| Araç | Parametreler | Tür | Açıklama |
|---|---|---|---|
| `hizmetleri_listele` | - | Okuma | Hizmetleri (id, ad, süre, ücret, klinik) listeler |
| `evcil_hayvanlarim` | - | Okuma | Kullanıcının evcil hayvanlarını listeler |
| `uygun_saatler` | `hizmetId`, `tarih` | Okuma | O gün boş olan hekim ve saatleri listeler |
| `asi_takvimi` | `hayvanAdi` | Okuma | Hayvanın geçmiş, yaklaşan ve gecikmiş aşıları |
| `randevularim` | - | Okuma | Kullanıcının randevuları |
| `randevu_olustur` | `evcilHayvanId`, `hizmetId`, `veterinerId`, `baslangic` | **Yazma** | "Bekliyor" durumunda randevu oluşturur, çakışma varsa nedenini açıklar |

### Yetkilendirme

- `/mcp` ucu yetkisiz isteklere **401** döner.
- Her kullanıcı "MCP Anahtarım" sayfasından kendine ait bir **erişim anahtarı** üretir. Anahtar yalnızca bir kez gösterilir, veritabanında SHA-256 özeti saklanır ve istendiğinde iptal edilebilir.
- İstemci anahtarı `Authorization: Bearer <anahtar>` başlığıyla gönderir.
- Araçlar yalnızca anahtarın sahibi olan kullanıcının verisini döndürür. Admin anahtarı da dahil olmak üzere MCP üzerinden başkasının hayvanına veya randevusuna erişilemez, bulunamayan kayıtlar için aynı "bulunamadı" yanıtı verilir.

### MCP istemcisinden çağrı

MCP Inspector ile test edilmiştir:

```bash
npx @modelcontextprotocol/inspector
```

Transport: Streamable HTTP, URL: `http://localhost:5193/mcp`, başlık: `Authorization: Bearer <anahtar>`.

| | |
|---|---|
| **Araç listesi** | ![Araçlar](docs/ekranlar/mcp-araclar.png) |
| **asi_takvimi çağrısı** | ![Aşı](docs/ekranlar/mcp-asi.png) |
| **randevu_olustur çağrısı** | ![Randevu](docs/ekranlar/mcp-randevu.png) |

## 6. Proje Yapısı

```
src/VetKlinik.Web
├── Controllers/        MVC controller'ları (Api/ altında REST API)
├── Data/               AppDbContext, DbSeeder, sahiplik filtresi
├── Dtos/               REST API DTO'ları
├── Mcp/                MCP araçları ve erişim anahtarı doğrulaması
├── Migrations/         EF Core migration'ları
├── Models/             Varlık sınıfları
├── Services/           İş kuralları (randevu, aşı takvimi)
├── ViewModels/         Form modelleri
└── Views/              Razor görünümleri (Bootstrap 5)
```

## 7. Bilinen Sınırlamalar

- Aynı anda gelen iki randevu isteği için veritabanı düzeyinde kilit kullanılmamıştır (yarış durumu teorik olarak mümkündür).
- SQLite `decimal` toplamayı desteklemediği için ciro raporunda toplama bellekte LINQ ile yapılır.
- Doğrulama mesajlarının bir kısmı çerçevenin varsayılan (İngilizce) metinlerini kullanır.
