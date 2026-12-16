# Emlak Otomasyonu

Emlak ofislerinin **gayrimenkul portföyü, müşteri kayıtları, gösterim randevuları** ve **yapay zeka destekli danışmanlık süreçlerini** tek bir merkezden yönetebilmesi için **C# .NET 10 Windows Forms** ve **DevExpress v26.1** ile geliştirilmiş modern bir masaüstü uygulamasıdır.

---

## 1. Proje Hakkında

**Emlak Otomasyonu**, nesne yönelimli programlama (OOP) ilkeleri ve katmanlı mimari yaklaşımı esas alınarak tasarlanmış dönem projesidir. Uygulama; portföy takibi, müşteri ilişkileri, randevu planlama, Excel/PDF raporlama ve Google Gemini API destekli yapay zeka asistanı özelliklerini modern **DevExpress WXI** arayüzü ile bir araya getirir.

Veriler yerel **SQLite** veritabanında saklanır; ilk çalıştırmada veritabanı tabloları ve gerçekçi Türkçe örnek veriler (seed data) otomatik olarak oluşturulur.

---

## 2. Temel Özellikler

### Özet (Dashboard) Ekranı
- **Toplam İlan**, **Aktif İlan**, **Toplam Müşteri** ve **Yaklaşan Randevu** sayılarını alt kırılımlarıyla gösteren KPI istatistik kartları.
- Hızlı işlem butonları (**+ Yeni İlan**, **+ Yeni Müşteri**, **+ Yeni Randevu**).
- Çift tıklanarak düzenlenebilen **Son Eklenen İlanlar** özet tablosu.

### İlan, Müşteri ve Randevu Yönetimi
- **İlan Yönetimi:** Tam CRUD (Ekle, Listele, Güncelle, Sil), serbest metin arama; şehir, ilan türü (*Satılık/Kiralık*) ve durum (*Aktif/Satıldı/Kiralandı*) bazlı filtreleme. Fiyat ve metrekare için kapsüllü doğrulama kuralları.
- **Müşteri Yönetimi:** Alıcı, Satıcı ve Kiracı kayıtları için tam CRUD, arama ve müşteri türü filtreleme; telefon/e-posta format doğrulaması ve bağlı ilan/randevu silme koruması.
- **Randevu Yönetimi:** Müşteri ve ilan eşleştirmeli randevu planlama, durum (*Planlandı/Tamamlandı/İptal*) ve opsiyonel tarih aralığı filtreleme; geçmiş tarih ve aynı gayrimenkul için ±30 dakikalık çakışma kontrolü.
- Salt okunur DevExpress `GridControl` / `GridView` tabloları, tamamen Türkçe sütun başlıkları ve tüm bildirim/onaylarda `XtraMessageBox` kullanımı.

### Excel ve PDF Dışa Aktarma
- İlan Yönetimi ekranındaki filtrelenmiş veya tüm kayıtların tek tıkla **Excel (`.xlsx`)** ve **PDF (`.pdf`)** formatlarında dışa aktarılması (`SaveFileDialog` + `GridView.ExportToXlsx` / `ExportToPdf`).

### Google Gemini API Entegrasyonu (Yapay Zeka Asistanı)
- **Akıllı Portföy Eşleştirme ve Öneri:** Sol menüdeki **Yapay Zeka Asistanı** sekmesinde serbest Türkçe metinle girilen müşteri kriterleri (ör. *"İstanbul'da 8 milyon TL altı, 3+1 satılık daire arıyorum"*) aktif ilanlarla karşılaştırılır; genel danışman değerlendirmesi, `%` uyum puanı ve öneri gerekçeleriyle en uygun ilanlar sunulur.
- **Otomatik İlan Açıklaması Üretme:** İlan ekleme/düzenleme ekranındaki **"AI ile Açıklama Üret"** butonu ile başlık, tür, konum, alan, oda sayısı ve fiyat bilgilerinden profesyonel Türkçe ilan açıklaması otomatik oluşturulur.
- **Dinamik ve Hızlı Model Yönetimi:** Öncelikli hızlı Gemini modelleri (`gemini-3.5-flash-lite`, `gemini-3.8-flash`) otomatik denenir, ilk çalışan model `static` önbelleğe sabitlenir ve sonraki tüm istekler doğrudan o modele yönlendirilir.

### Hata Toleranslı Çevrimdışı Yedek (Fallback) Motoru
- `appsettings.json` içinde API anahtarı tanımlı olmadığında, internet bağlantısı kesildiğinde veya Gemini API sunucu yoğunluğu/kota hatası yaşandığında uygulama **kesinlikle çökmez**.
- Kullanıcı nazikçe bilgilendirilir ve yerel kural tabanlı akıllı algoritma devreye girerek hem profesyonel ilan açıklaması üretir hem de bütçe, şehir/ilçe, oda sayısı, tür ve anahtar kelimelere göre aktif ilanları puanlayıp önerir.

---

## 3. Kullanılan Teknolojiler

| Kategori | Teknoloji |
| :--- | :--- |
| **Programlama Dili** | C# |
| **Platform** | .NET 10 (LTS) — `net10.0-windows` |
| **Masaüstü Arayüzü** | Windows Forms + DevExpress WinForms v26.1 (`WXI` Teması) |
| **Veritabanı** | SQLite |
| **ORM / Veri Erişimi** | Entity Framework Core (`Microsoft.EntityFrameworkCore.Sqlite`) |
| **Konfigürasyon** | `Microsoft.Extensions.Configuration.Json` (`appsettings.json`) |
| **Yapay Zeka** | Google Gemini REST API (`HttpClient` + `System.Text.Json`) + Yerel Fallback Motoru |

---

## 4. Katmanlı Mimari ve Klasör Yapısı

Proje; sorumlulukların ayrılması (Separation of Concerns) ve OOP ilkelerini (soyut sınıf, kalıtım, kapsülleme, çok biçimlilik, generic arayüz) net şekilde yansıtacak biçimde katmanlara ayrılmıştır:

```text
EmlakOtomasyonu/
├── .gitignore
├── EmlakOtomasyonu.slnx
├── README.md
└── EmlakOtomasyonu/
    ├── Program.cs                     # Uygulama giriş noktası, DevExpress teması ve DbInitializer çağrısı
    ├── Form1.cs                       # Ana ekran (Dashboard, İlan, Müşteri, Randevu, Yapay Zeka Asistanı)
    ├── EmlakOtomasyonu.csproj         # Proje ve NuGet paket tanımları
    ├── appsettings.example.json       # Konfigürasyon şablon dosyası
    ├── Entities/                      # Varlık modelleri (OOP: Abstract BaseEntity, kalıtım, kapsülleme, enumlar)
    │   ├── BaseEntity.cs
    │   ├── Enums.cs
    │   ├── Property.cs
    │   ├── Customer.cs
    │   └── Appointment.cs
    ├── Interfaces/                    # Generic repository sözleşmesi
    │   └── IRepository.cs
    ├── DataAccess/                    # EF Core DbContext, generic repository ve seed data başlatıcı
    │   ├── EmlakDbContext.cs
    │   ├── EfRepository.cs
    │   └── DbInitializer.cs
    ├── Business/                      # İş kuralları, doğrulama, CRUD ve filtreleme servisleri
    │   ├── ServiceResult.cs
    │   ├── PropertyService.cs
    │   ├── CustomerService.cs
    │   └── AppointmentService.cs
    ├── Services/                      # Uygulama konfigürasyonu ve Yapay Zeka servisi
    │   ├── AppConfig.cs
    │   └── AiAssistantService.cs
    └── Forms/                         # DevExpress XtraForm ekleme/düzenleme formları ve UI yardımcıları
        ├── PropertyEditForm.cs
        ├── CustomerEditForm.cs
        ├── AppointmentEditForm.cs
        └── UiHelpers.cs
```

- **`Entities/`:** Tüm sınıfların türediği soyut `BaseEntity` sınıfı (`GetSummary()` ile çok biçimlilik), negatif fiyat / geçersiz alan engelleyen kapsüllü `Property`, `Customer`, `Appointment` sınıfları ve domain `enum` tanımları.
- **`Interfaces/`:** `where T : BaseEntity` kısıtına sahip generic `IRepository<T>` arayüzü.
- **`DataAccess/`:** 1-N ilişkileri (`DeleteBehavior.Restrict`) yapılandıran `EmlakDbContext`, `IRepository<T>` uygulayan `EfRepository<T>` ve veritabanını örnek verilerle başlatan `DbInitializer`.
- **`Business/`:** Girdi doğrulaması, iş kuralları (randevu çakışma ve ilişkili kayıt silme korumaları), `try/catch` hata yönetimi ve `ServiceResult` yapısını barındıran servisler.
- **`Services/`:** `appsettings.json` okuyucusu (`AppConfig`) ve Gemini API + çevrimdışı yedek motorunu içeren `AiAssistantService`.
- **`Forms/`:** DevExpress kontrolleriyle (`TextEdit`, `SpinEdit`, `ComboBoxEdit`, `LookUpEdit`, `DateEdit`, `MemoEdit`) hazırlanmış ekleme/düzenleme diyalogları ve Türkçe görünüm yardımcıları.

---

## 5. Kurulum ve Çalıştırma

### Gereksinimler
- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- Visual Studio 2022 / 2026 (`.NET Masaüstü Geliştirme` iş yükü ile)
- DevExpress WinForms v26.1 NuGet erişimi / kurulumu

### Adım 1: Repoyu Klonlama ve Açma
```bash
git clone <repo-url>
cd EmlakOtomasyonu
```
Ardından `EmlakOtomasyonu.slnx` dosyasını Visual Studio ile açın ve NuGet paketlerinin geri yüklenmesini bekleyin (veya terminalden `dotnet restore` çalıştırın).

### Adım 2: `appsettings.json` Yapılandırması (İsteğe Bağlı AI Anahtarı)
Güvenlik gereği `appsettings.json` dosyası `.gitignore` tarafından hariç tutulmuştur ve repoda yer almaz. Şablon olarak `EmlakOtomasyonu/appsettings.example.json` dosyasını kopyalayıp aynı klasörde `appsettings.json` adıyla oluşturun ve Google Gemini API anahtarınızı ekleyin:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=emlak_otomasyonu.db"
  },
  "GeminiApiKey": "BURAYA_GEMINI_API_ANAHTARINIZI_YAZIN"
}
```

> **Not:** `appsettings.json` dosyasını oluşturmasanız veya `GeminiApiKey` alanını boş bıraksanız bile uygulama sorunsuz çalışır. Bu durumda veritabanı için varsayılan `Data Source=emlak_otomasyonu.db` bağlantısı, yapay zeka özellikleri için ise yerel akıllı yedek (fallback) motoru otomatik olarak devreye girer.

### Adım 3: Uygulamayı Çalıştırma
Visual Studio üzerinden **F5** ile başlatabilir veya terminalden çalıştırabilirsiniz:

```bash
dotnet run --project EmlakOtomasyonu/EmlakOtomasyonu.csproj
```

İlk çalıştırmada `DbInitializer` otomatik olarak yerel SQLite veritabanını (`emlak_otomasyonu.db`) oluşturur ve uygulamayı hemen deneyebilmeniz için Türkçe örnek verileri (**6 müşteri, 8 ilan ve 5 randevu**) tabloya ekler.
