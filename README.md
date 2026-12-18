# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Adı Soyadı:** Abdulsamet Özkan
- **Öğrenci Numarası** B231200023 
- **GitHub Bağlantısı:** https://github.com/Sametxz/web-programlama
- **Ders Grubu:** A Grubu

---

## 1. Proje Hakkında

Bu proje, 2026-2027 Güz Dönemi **Web Programlama** dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama ile:
- **Admin** rolündeki kullanıcılar klinikleri, çalışma saatlerini, hizmetleri (süre ve ücret bilgileriyle), veteriner hekimleri, hekimlerin verebildiği hizmetleri ve haftalık müsaitlik saatlerini yönetebilir; tüm randevuları görüntüleyip onaylayabilir/reddedebilir ve REST API tabanlı raporları inceleyebilir.
- **Veteriner** rolündeki hekimler yalnızca kendilerine gelen randevuları onaylayıp reddedebilir, tamamlanan randevular için muayene notu girebilir ve hastaların aşı kayıtlarını güncelleyebilir.
- **Üye (Hayvan Sahibi)** rolündeki kullanıcılar sisteme kayıt olup birden fazla evcil hayvan ekleyebilir (isteğe bağlı fotoğraf ile), aşı geçmişlerini takip edebilir, uygun saatlere randevu alabilir ve kendi randevularını yönetebilir.
- Üyeler adres çubuğunda `id` değiştirerek başka bir üyenin hayvanını, aşı kaydını veya randevusunu görüntüleyemez veya değiştiremez.
- **Ortak Servis Katmanı** (`RandevuServisi`, `AsiServisi`) sayesinde randevu çakışma kontrolü (hizmet süresi + hekim müsaitliği) ve aşı takvimi iş kuralları tek yerde yazılmıştır; MVC sayfaları, REST API ve MCP araçları aynı servisleri kullanır.

---

## 2. Kullanılan Teknolojiler

- ASP.NET Core MVC (`.NET 10 LTS`) & C#
- Entity Framework Core 10 (Code First, Migration, LINQ) + SQLite
- ASP.NET Core Identity (Rol Bazlı Yetkilendirme: `Admin`, `Veteriner`, `Uye`)
- REST API (DTO + HTTP durum kodları)
- `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calistirir"
    Veteriner ||--o{ VeterinerHizmet : "verebilir"
    Hizmet ||--o{ VeterinerHizmet : "kapsar"
    Veteriner ||--o{ VeterinerMusaitlik : "musaitlik"
    ApplicationUser ||--o{ EvcilHayvan : "sahiptir"
    ApplicationUser ||--o| Veteriner : "hesap"
    EvcilHayvan ||--o{ AsiKaydi : "asilar"
    EvcilHayvan ||--o{ Randevu : "randevular"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "icerir"

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeSpan AcilisSaati
        TimeSpan KapanisSaati
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }

    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Telefon
        string Email
        int KlinikId FK
        string KullaniciId FK
    }

    VeterinerHizmet {
        int VeterinerId PK, FK
        int HizmetId PK, FK
    }

    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeSpan BaslangicSaati
        TimeSpan BitisSaati
    }

    ApplicationUser {
        string Id PK
        string AdSoyad
        string Email
    }

    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateTime DogumTarihi
        double Kilo
        string FotoYolu
        string SahipId FK
    }

    AsiKaydi {
        int Id PK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
        string Notlar
        int EvcilHayvanId FK
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime TarihSaat
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string MuayeneNotu
    }
```

---

## 4. Hazır Kullanıcı Hesapları (Seed Data)

Uygulama ilk kez çalıştırıldığında roller, örnek klinik, hizmetler, veterinerler ve aşağıdaki hesaplar otomatik oluşturulur:

| Rol | E-Posta | Şifre |
|---|---|---|
| **Admin** | `b231200023@sakarya.edu.tr` | `sau` |
| **Veteriner** | `ayse.yilmaz@patidostlari.com` | `vet123` |
| **Veteriner** | `mehmet.kaya@patidostlari.com` | `vet123` |
| **Üye** | `ornek.uye@sakarya.edu.tr` | `uye123` |
| **Üye** | `ali.kaya@sakarya.edu.tr` | `uye123` |
| **Üye** | `elif.can@sakarya.edu.tr` | `uye123` |

---

## 5. REST API Uçları ve Örnek İstek/Cevap

Tüm API uçları Entity yerine DTO döner ve standart HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullanır.

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| `GET` | `/api/rapor/veterinerler?uzmanlik=` | Herkese açık | Tüm veterinerleri veya uzmanlığa göre filtrelenmiş listeyi döner |
| `GET` | `/api/rapor/uygun-hekimler?hizmetId=1&tarih=2026-12-21` | Herkese açık | Seçilen tarih ve hizmet için müsait hekim ve boş saatleri döner |
| `GET` | `/api/rapor/asi-gecmisi/{hayvanId}` | Giriş yapmış (sahiplik kontrollü) | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner |
| `GET` | `/api/rapor/hizmet-ciro` | Admin | Hizmet türüne göre randevu sayısı ve toplam ciro raporunu döner |
| `POST` | `/api/rapor/randevu` | Giriş yapmış | Ortak servis katmanı üzerinden yeni randevu oluşturur (`201 Created`) |

### Örnek İstek

```http
GET /api/rapor/uygun-hekimler?hizmetId=1&tarih=2026-12-21 HTTP/1.1
Host: localhost:5062
```

### Örnek Cevap (`200 OK`)

```json
[
  {
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ayşe Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan ve İç Hastalıkları",
    "hizmetAdi": "Genel Muayene",
    "sureDakika": 30,
    "uygunSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00", "11:30", "12:00", "12:30", "13:00", "13:30", "14:00", "14:30", "15:00", "15:30", "16:00", "16:30"]
  },
  {
    "veterinerId": 2,
    "veterinerAdSoyad": "Dr. Mehmet Kaya",
    "uzmanlikAlani": "Cerrahi ve Diş Hekimliği",
    "hizmetAdi": "Genel Muayene",
    "sureDakika": 30,
    "uygunSaatler": ["10:00", "10:30", "11:00", "11:30", "12:00", "12:30", "13:00", "13:30", "14:00", "14:30", "15:00", "15:30", "16:00", "16:30", "17:00", "17:30"]
  }
]
```

---

## 6. MCP (Model Context Protocol) Sunucusu

Uygulama `/mcp` adresinden **Streamable HTTP** üzerinden çalışan bir MCP sunucusu sunar.

### Yetkilendirme
- `/mcp` ucu `McpYetki` politikası ile korunur (`401 Unauthorized`).
- Giriş yapan kullanıcılar üst menüdeki **MCP Anahtarım** sayfasından kişisel token'larını (`Authorization: Bearer <anahtar>`) tek tıkla kopyalayabilir veya yenileyebilir. (İsteğe bağlı olarak `Basic` kimlik doğrulaması da desteklenir.)
- Araçlar `IHttpContextAccessor` üzerinden giriş yapmış kullanıcının kimliğini okur ve yalnızca o kullanıcıya ait verileri döndürür.

### Sunulan Araçlar

1. **`uygun_saatler(hizmetId, tarih)`**: Seçilen hizmet ve tarih (`yyyy-MM-dd`) için boş olan hekim ve saatleri listeler.
2. **`asi_takvimi(hayvanAdi)`**: Giriş yapmış kullanıcının belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşıları döner.
3. **`randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)`** *(Veri yazan araç)*: Evcil hayvan için `"Bekliyor"` durumunda randevu oluşturur; hekim müsait değilse veya saat çakışması varsa nedenini açıklar.

### MCP Inspector ile Test Etme

1. Uygulamayı başlatın:
   ```bash
   dotnet run --project VeterinerKlinigi
   ```
2. MCP Inspector'ı çalıştırın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
3. **Transport Type:** `Streamable HTTP`, **URL:** `http://localhost:5062/mcp` seçin.
4. **Custom Headers** kısmına örnek üye (`ornek.uye@sakarya.edu.tr:uye123`) için Basic Auth başlığını ekleyin:
   ```
   Authorization: Basic b3JuZWsudXllQHNha2FyeWEuZWR1LnRyOnV5ZTEyMw==
   ```
5. **Connect** butonuna basıp **Tools** sekmesinden `uygun_saatler`, `asi_takvimi` (`hayvanAdi: "Pamuk"`) ve `randevu_olustur` araçlarını çağırabilirsiniz.

---

<img width="1864" height="873" alt="image" src="https://github.com/user-attachments/assets/7b6fac3f-3655-42bf-8904-7397c873dd82" />

## 7. Uygulama Ekran Görüntüleri

### Müşteri Paneli
<img width="1105" height="957" alt="image" src="https://github.com/user-attachments/assets/2c572269-b108-445f-9e0b-99ff7c498b63" />
<img width="1091" height="960" alt="image" src="https://github.com/user-attachments/assets/2e63c4e1-5d98-4890-a23a-c67ced3ccec2" />
<img width="1088" height="964" alt="image" src="https://github.com/user-attachments/assets/3dcfce88-c97b-4010-8e6d-512e30450a86" />
<img width="1079" height="960" alt="image" src="https://github.com/user-attachments/assets/5991dc42-0352-43a2-ba4f-6a42408f4b11" />

### Veteriner Paneli
<img width="1093" height="959" alt="image" src="https://github.com/user-attachments/assets/5fd71087-4bc0-470e-8c1a-af3c39ac201d" />
<img width="1086" height="962" alt="image" src="https://github.com/user-attachments/assets/4e04cc02-f966-4a28-8f78-6815944fd78f" />
<img width="1071" height="958" alt="image" src="https://github.com/user-attachments/assets/821a0739-eaf5-41ab-bb41-2c7583ec0aee" />

### Admin Paneli
<img width="1084" height="957" alt="image" src="https://github.com/user-attachments/assets/8eec6038-7a38-42dd-9f9b-387551100e0a" />
<img width="1076" height="958" alt="image" src="https://github.com/user-attachments/assets/8eda9906-0316-458f-8ce2-cb4e46e0bbf6" />
<img width="1073" height="960" alt="image" src="https://github.com/user-attachments/assets/fd98349e-fc0f-4fde-9018-22ae5e4a7323" />
<img width="1089" height="959" alt="image" src="https://github.com/user-attachments/assets/3437e6d5-f34a-415c-a2bb-7a616dc534bb" />


## 8. Kurulum ve Çalıştırma

```bash
git clone https://github.com/Sametxz/web-programlama.git
cd web-programlama
dotnet restore
dotnet run --project VeterinerKlinigi
```

Uygulama açıldığında EF Core migration'ları ve başlangıç verileri SQLite veritabanına (`veteriner.db`) otomatik olarak uygulanır ve varsayılan olarak `http://localhost:5062` adresinde çalışır.
