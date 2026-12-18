# UtaVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci no | Ad Soyad | Ders grubu |
|---|---|---|
| B241210070 | Umut Beyhatun | 1-A |
| B241210066 | Taha Arda Baş | 1-A |

- **Ders:** Web Programlama, 2026-2027 Güz
- **GitHub:** https://github.com/byhtnumt/Veterinerlik-Projesi

UtaVet, bir veteriner kliniğinin randevu ve hasta takibini yapan bir ASP.NET Core MVC uygulamasıdır.

- **Üyeler** evcil hayvanlarını kaydeder, aşı karnelerini izler, hekim ve boş saat seçerek randevu alır.
- **Veteriner hekimler** randevuları onaylar ya da reddeder, muayene sonrası not girer, hastalarının aşılarını işler.
- **Yönetici** hizmetleri, uzmanlık alanlarını, hekimleri ve tüm randevuları yönetir.

Aynı iş kuralları bir **REST API** ve yapay zekâ asistanlarının kullanabileceği bir **MCP sunucusu** üzerinden de sunulur.

---

## İçindekiler

1. [Ekran görüntüleri](#ekran-görüntüleri)
2. [Özellikler](#özellikler)
3. [Kullanılan teknolojiler](#kullanılan-teknolojiler)
4. [Mimari](#mimari)
5. [Veritabanı](#veritabanı)
6. [Güvenlik ve yetkilendirme](#güvenlik-ve-yetkilendirme)
7. [REST API](#rest-api)
8. [MCP sunucusu](#mcp-sunucusu)
9. [Kurulum](#kurulum)
10. [Kaynaklar](#kaynaklar)

---

## Ekran görüntüleri

| Ana sayfa | Randevu al (boş saatler jQuery ile gelir) |
|---|---|
| ![Ana sayfa](docs/ekranlar/01-ana-sayfa.jpg) | ![Randevu al](docs/ekranlar/02-randevu-al.jpg) |

| Hayvan detayı: aşı karnesi ve randevular | Randevularım |
|---|---|
| ![Hayvan detayı](docs/ekranlar/03-hayvan-detay.jpg) | ![Randevularım](docs/ekranlar/04-randevularim.jpg) |

| Hekim paneli: günlük ajanda, muayene notu, haftalık çalışma saatleri | Yönetim paneli |
|---|---|
| ![Hekim paneli](docs/ekranlar/05-hekim-paneli.jpg) | ![Yönetim paneli](docs/ekranlar/06-admin-panel.jpg) |

| Yönetim: filtreli randevu listesi | Yönetim: hekim formu (uzmanlık, hizmet, çalışma planı) |
|---|---|
| ![Admin randevular](docs/ekranlar/07-admin-randevular.jpg) | ![Hekim formu](docs/ekranlar/08-admin-veteriner-formu.jpg) |

| REST API belgesi (Swagger) | Mobil görünüm |
|---|---|
| ![Swagger](docs/ekranlar/09-swagger.jpg) | <img src="docs/ekranlar/10-mobil-randevularim.jpg" alt="Mobil" width="300"> |

| Üye: randevu değiştirme (hekim, gün, saat) | Üye: profil ve şifre değiştirme |
|---|---|
| ![Randevu değiştir](docs/ekranlar/14-randevu-degistir.jpg) | ![Profil](docs/ekranlar/13-profil.jpg) |

| Yönetim: ciro raporu (hizmete göre) | Yönetim: klinik ayarları |
|---|---|
| ![Ciro raporu](docs/ekranlar/16-admin-ciro-raporu.jpg) | ![Klinik ayarları](docs/ekranlar/15-admin-klinik-ayarlari.jpg) |

| Yönetim: aramalı üye listesi | |
|---|---|
| ![Üyeler](docs/ekranlar/17-admin-uyeler.jpg) | |

---

## Özellikler

### Rollere göre

| Rol | Yapabildikleri |
|---|---|
| **Ziyaretçi** | Hizmetleri ve hekimleri görür, üye olur. |
| **Üye** | Evcil hayvan ekler, düzenler ve siler (fotoğraflı). Aşı karnesini görür. Randevu alır, hekimini, gününü ya da saatini değiştirir ve iptal eder. Hekim notunu ve ret nedenini görür. 24 saat içindeki onaylı randevusu için Randevularım'da "Yaklaşıyor" uyarısı görür. Profilim sayfasında adını, soyadını ve telefonunu günceller; mevcut şifresini girerek şifresini değiştirir. |
| **Veteriner** | Günlük ajandasını ve haftalık çalışma saatlerini görür (saatleri admin belirler). Bekleyen randevularını onaylar ya da reddeder (isteğe bağlı nedenle). Saati gelen muayeneyi notla tamamlar. Hastalarının aşı kayıtlarını ekler, düzenler ve siler. |
| **Admin** | Panelde özet sayılar görür. Hizmet ve uzmanlık alanı CRUD işlemleri yapar. Hekim CRUD işlemlerini giriş hesabı, uzmanlıklar, hizmetler ve haftalık çalışma planıyla birlikte tek formda yapar. Tüm randevuları hekime, duruma ve tarihe göre filtreler; onaylar, reddeder, hekimini ve saatini değiştirir, siler. Klinik ayarlarında adı, adresi, telefonu ve açılış/kapanış saatlerini düzenler. Ciro raporunda hizmetlere göre randevu sayılarını ve ciroyu tarih aralığına göre görür. Üyeler sayfasında kayıtlı üyeleri hayvan ve randevu sayılarıyla görür, ad, soyad veya e-postaya göre arar. Tüm hastaları ve aşıları yönetir. |

### Randevu kuralları

Kurallar `Servisler/RandevuServisi.cs` dosyasında, tek bir yerde yazılıdır:

- **Boş saatler** 15 dakikada bir hesaplanır. Hekimin o günkü çalışma saatleri ile kliniğin açık olduğu saatlerin kesişimine bakılır. Hizmetin süresi bu aralığa sığmalıdır. Kliniğin saatlerini admin **Klinik ayarları** sayfasından değiştirir. Yeni saatlerin dışında kalan aktif randevular iptal edilmez; admin bunlar için uyarılır.
- **Çakışma kontrolü:** iki zaman aralığı `a1 < b2 && b1 < a2` ise çakışır. Bekleyen ve onaylanmış randevular saati doldurur. Reddedilen ya da iptal edilen randevu saati boşaltır.
- **Aynı hayvan** aynı saatlerde iki farklı hekimde randevu alamaz.
- **Zaman sınırları:** randevu en fazla 30 gün sonrasına alınabilir; geçmiş bir saate alınamaz.
- **Eşzamanlılık:** randevu oluşturma *Serializable* bir veritabanı işlemiyle yapılır. Aynı saate aynı anda gelen iki istekten yalnızca biri kaydedilir; diğerine "bu saat az önce doldu" mesajı döner. Bu, 6 paralel istekle test edildi: çift kayıt oluşmadı.
- **İptal:** üye, bekleyen ya da onaylanmış randevusunu en geç 24 saat önce iptal edebilir.
- **Değiştirme:** hekim, gün ve saat değiştirilebilir; hizmet değişmez. Yeni saat, oluşturmadaki aynı kontrollerden geçer. Randevunun kendi eski saati "dolu" sayılmaz, bu yüzden randevu 15 dakika kaydırılabilir.
  - Üye: kendi randevusunu, iptaldeki gibi en geç 24 saat önce değiştirir. Randevu yeniden **Bekliyor** durumuna geçer ve hekim yeni saati onaylar.
  - Admin: saati gelmemiş her bekleyen ya da onaylı randevuyu değiştirir; durum korunur.
- **Silme:** yalnızca admin silebilir. **Tamamlanmış** randevu silinemez, çünkü muayene notu hayvanın tıbbi geçmişinin parçasıdır.
- **Ücret ve süre** randevu anında randevuya kopyalanır. Hizmetin fiyatı sonradan değişse de eski randevular etkilenmez.

```mermaid
stateDiagram-v2
    [*] --> Bekliyor: Üye randevu alır
    Bekliyor --> Onaylandi: Hekim/Admin onaylar
    Bekliyor --> Reddedildi: Hekim/Admin reddeder (isteğe bağlı neden)
    Onaylandi --> Reddedildi: Hekim/Admin reddeder
    Bekliyor --> IptalEdildi: Üye iptal eder (≥ 24 saat önce)
    Onaylandi --> IptalEdildi: Üye iptal eder (≥ 24 saat önce)
    Onaylandi --> Bekliyor: Üye saati değiştirir (≥ 24 saat önce)
    Onaylandi --> Tamamlandi: Saati gelince hekim muayene notunu girer
```

### Aşı karnesi

Her aşı kaydının sonraki doz tarihine göre bir durumu vardır:

| Durum | Anlamı |
|---|---|
| Tek doz | Sonraki doz yok |
| Planlandı | Sonraki doz 30 günden daha ileride |
| Yaklaşıyor | Sonraki doz 30 gün içinde |
| Gecikti | Sonraki doz tarihi geçti |

### Doğrulama

- **İstemci tarafı:** jQuery Validation ve unobtrusive doğrulama.
- **Sunucu tarafı:**
  - Veri anotasyonları ve `IValidatableObject` (örnek kurallar: bitiş saati başlangıçtan sonra olmalı; doğum tarihi gelecekte olamaz).
  - Tüm hata mesajları Türkçedir. Model bağlama mesajları da Türkçeleştirildi.
  - Ondalık sayıların doğru okunması için ondalık ayırıcı nokta olan bir `tr-TR` kültürü kullanılır.

### jQuery ile yapılanlar

- Randevu formunda hizmet seçilince o hizmeti veren hekimler, gün seçilince boş saatler sayfa yenilenmeden yüklenir (`$.getJSON`).
- Silme ve ret işlemlerinde ortak Bootstrap modalı açılır.
- Fotoğraf seçilince önizleme gösterilir.
- Önemli işlemlerden önce onay sorulur; bilgi mesajları birkaç saniye sonra kaybolur.

---

## Kullanılan teknolojiler

| Katman | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC, **.NET 10** |
| Veritabanı | **PostgreSQL 18**, Entity Framework Core 10 (Code First, migration), Npgsql sağlayıcısı |
| Kimlik | ASP.NET Core Identity (3 rol), çerezle oturum; API ve MCP için **JWT Bearer** |
| Arayüz | Bootstrap 5, jQuery, jQuery Validation, Razor görünümleri |
| API belgesi | Swashbuckle (Swagger UI) |
| Yapay zekâ entegrasyonu | `ModelContextProtocol.AspNetCore` 2.4.1 (Streamable HTTP) |
| Birim testleri | xUnit, EF Core InMemory (`VetKlinik.Tests` projesi) |

---

## Mimari

```
VetKlinik/
├── Models/            Entity sınıfları (EvcilHayvan, Randevu, Veteriner, …) ve enum'lar
├── Data/              ApplicationDbContext, başlangıç verisi (roller + admin), Migrations/
├── Servisler/         İŞ KURALLARI: RandevuServisi, EvcilHayvanServisi, AsiServisi,
│                      VeterinerServisi, RaporServisi, FotografServisi, TokenServisi, IslemSonucu
├── Controllers/       MVC controller'ları (Home, Hesap, EvcilHayvan, Randevu, Hasta, Hekim)
│   └── Api/           REST API controller'ları
├── Areas/Admin/       Yönetim paneli (ayrı layout, [Authorize(Roles = "Admin")])
├── Mcp/               MCP araçları (UtaVetAraclari.cs)
├── Dtos/              API'nin aldığı ve döndürdüğü veri biçimleri
├── ViewModels/        Formlara özel modeller
├── ViewComponents/    Alt bilgideki klinik bilgisi (KlinikBilgisiViewComponent)
├── Views/             Razor görünümleri
├── Yardimcilar/       Türkçe tarih, para ve saat biçimlendirme
└── wwwroot/           CSS, JS, görseller; uploads/ (yüklenen fotoğraflar, depoya girmez)

VetKlinik.Tests/       xUnit birim testleri (randevu kuralları ve boş saatler)
```

**Tek servis, üç arayüz.** Bir randevu sitedeki formdan, REST API'den ya da bir yapay zekâ asistanından (MCP) gelebilir. Üçü de aynı `RandevuServisi.OlusturAsync` metodunu çağırır. Kurallar bir kez yazılır ve bir kez test edilir.

Servisler sonucu `IslemSonucu` türünde döndürür: `Tamam`, `Bulunamadi`, `Gecersiz` ya da `Cakisma`. Her arayüz bu sonucu kendine göre gösterir:

| Arayüz | Nasıl gösterir |
|---|---|
| MVC sayfası | Bilgi ya da hata mesajı |
| REST API | 200/201/204, 404, 400 ya da 409 durum kodu |
| MCP | `isError` ile Türkçe açıklama |

---

## Veritabanı

Veritabanı Code First yöntemiyle oluşturulur. Migration'lar `Data/Migrations` altındadır: `IdentityTablolari`, `ModellerEklendi`, `KullaniciAdSoyad`, `RandevuRetNedeni`, `KlinikAdiUtaVet`, `KlinikTelefon`. Uygulama açılırken bekleyen migration'lar otomatik uygulanır; roller ve admin hesabı oluşturulur. Klinik, hizmetler ve uzmanlık alanları başlangıç verisi olarak (`HasData`) eklenir.

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI |o--o| VETERINER : "giriş hesabı"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşı karnesi"
    EVCIL_HAYVAN ||--o{ RANDEVU : "alır"
    VETERINER ||--o{ RANDEVU : "verir"
    HIZMET ||--o{ RANDEVU : "türü"
    VETERINER ||--o{ CALISMA_SAATI : "haftalık plan"
    VETERINER ||--o{ VETERINER_UZMANLIKLARI : "uzmanlıkları"
    UZMANLIK ||--o{ VETERINER_UZMANLIKLARI : "hekimleri"
    VETERINER ||--o{ VETERINER_HIZMETLERI : "verdiği hizmetler"
    HIZMET ||--o{ VETERINER_HIZMETLERI : "veren hekimler"

    KULLANICI {
        string Id PK "AspNetUsers (Identity)"
        string Ad
        string Soyad
        string Email
        string PhoneNumber
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur "Kedi, Kopek, Kus, ... (metin olarak)"
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi "boş olabilir"
    }
    VETERINER {
        int Id PK
        string Unvan
        string Ad
        string Soyad
        string KullaniciId FK "benzersiz"
    }
    CALISMA_SAATI {
        int Id PK
        int VeterinerId FK
        int Gun "DayOfWeek"
        time Baslangic
        time Bitis
    }
    UZMANLIK {
        int Id PK
        string Ad
    }
    HIZMET {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        timestamp BaslangicZamani
        timestamp BitisZamani
        int SureDakika "randevu anındaki"
        decimal Ucret "randevu anındaki"
        int Durum
        string MuayeneNotu
        string RetNedeni
        timestamp OlusturulmaZamani
    }
    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    VETERINER_UZMANLIKLARI {
        int VeterinerId FK
        int UzmanlikId FK
    }
    VETERINER_HIZMETLERI {
        int VeterinerId FK
        int HizmetId FK
    }
```

**Silme davranışları**

| İlişki | Davranış | Neden |
|---|---|---|
| Hayvan → aşı ve randevu | Cascade | Ancak hayvanın aşı ya da randevu geçmişi varsa silme uygulama tarafından engellenir; tıbbi geçmiş korunur. |
| Randevu → hekim ve hizmet | Restrict | Randevusu olan hekim ya da hizmet silinemez. |
| Hekim → giriş hesabı | SetNull | Hesap silinirse hekim kaydı hesapsız kalır. |

`(VeterinerId, BaslangicZamani)` alanlarında çakışma sorgusunu hızlandıran bir indeks vardır.

---

## Güvenlik ve yetkilendirme

- **Roller:**
  - `[Authorize(Roles = ...)]` ile controller düzeyinde uygulanır.
  - Admin paneli ayrı bir Area'dır ve ortak `AdminController` taban sınıfı yalnızca Admin rolüne açıktır.
  - Yetkisiz erişim "Erişim engellendi" sayfasına yönlendirilir.
- **Başkasının verisi görülemez.**
  - Hayvan ve randevu sorguları her zaman giriş yapan kullanıcının Id'siyle filtrelenir (`e.SahipId == kullaniciId`). Adres çubuğunda id değiştirmek **404** verir; kaydın var olduğu bile belli olmaz.
  - Hekim yalnızca kendi randevularını yönetebilir. Hastalarını, yani kendisinde aktif randevusu olan hayvanları görebilir.
  - API ve MCP'de kullanıcı Id'si istekten değil, **imzalı token'ın içinden** okunur.
- **Formlar:** her POST'ta CSRF koruması (`[ValidateAntiForgeryToken]`) vardır. Giriş sonrası dönüş adresi `Url.IsLocalUrl` ile kontrol edilir; bu, açık yönlendirme açığını önler.
- **Hesap kilitleme:** 5 hatalı şifre denemesinden sonra hesap kısa süre kilitlenir. Kural hem sitede hem API'nin token ucunda geçerlidir.
- **Fotoğraf yükleme:**
  - Dosyanın uzantısına değil, ilk baytlarına (JPEG/PNG/WebP imzası) bakılır.
  - Boyut sınırı 2 MB'dır.
  - Dosya adı rastgele bir GUID ile değiştirilir.
- **Gizli bilgiler depoda yok.** Veritabanı şifresi ve JWT imza anahtarı **User Secrets** ile saklanır. `appsettings.json` dosyasında şifre bulunmaz.

---

## REST API

Belge ve deneme ekranı geliştirme ortamında `/swagger` adresindedir.

**Kullanım:**
1. `POST /api/hesap/token` ile token alın.
2. Swagger'da sağ üstteki **Authorize** düğmesine yapıştırın. Kendi istemcinizde token'ı `Authorization: Bearer {token}` başlığıyla gönderin.

### Uç noktalar

| Yöntem | Adres | Yetki | Açıklama |
|---|---|---|---|
| POST | `/api/hesap/token` | Herkes | E-posta ve şifreyle JWT alır |
| GET | `/api/hesap/ben` | Token | Token'ın sahibi |
| GET | `/api/hizmetler?ara=&enFazlaUcret=&enFazlaSure=&siralama=ucret&azalan=true` | Herkes | Filtreli ve sıralı hizmet listesi |
| GET | `/api/hizmetler/{id}` | Herkes | Tek bir hizmet |
| GET | `/api/veterinerler?hizmetId=&uzmanlik=&ara=` | Herkes | Hekimler (uzmanlık, hizmet, haftalık plan) |
| GET | `/api/veterinerler/{id}` | Herkes | Tek bir hekim |
| GET | `/api/veterinerler/{id}/uygun-saatler?hizmetId=&gun=` | Herkes | Boş başlangıç saatleri |
| GET | `/api/hayvanlar?tur=&ara=` | Üye | Kendi hayvanları |
| GET | `/api/hayvanlar/{id}` | Üye | Tek bir hayvan |
| POST | `/api/hayvanlar` | Üye | Hayvan ekler |
| PUT | `/api/hayvanlar/{id}` | Üye | Hayvanı günceller |
| DELETE | `/api/hayvanlar/{id}` | Üye | Hayvanı siler |
| GET | `/api/hayvanlar/{id}/asilar` | Üye | Aşı karnesi |
| GET | `/api/asi-takvimi?gun=60` | Üye | Yaklaşan ve geciken dozlar |
| GET | `/api/randevular?durum=&hayvanId=&baslangic=&bitis=` | Üye | Filtreli randevu listesi |
| GET | `/api/randevular/{id}` | Üye | Tek bir randevu |
| POST | `/api/randevular` | Üye | Randevu oluşturur |
| POST | `/api/randevular/{id}/iptal` | Üye | Randevuyu iptal eder |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro |

**LINQ ile filtreleme.** Sorgu adım adım kurulur ve yalnızca gönderilen filtreler `Where` olarak eklenir. Sorgu `ToListAsync` çağrısında tek bir SQL olarak çalışır. Örnek (`RandevularApiController`):

```csharp
var sorgu = randevular.UyeninRandevulari(KullaniciId);   // her zaman yalnızca bu üyenin randevuları
if (durum is not null)      sorgu = sorgu.Where(r => r.Durum == durum);
if (hayvanId is not null)   sorgu = sorgu.Where(r => r.EvcilHayvanId == hayvanId);
if (baslangic is not null)  sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value.ToDateTime(TimeOnly.MinValue));
var liste = await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
return Ok(liste.Select(RandevuDto.Olustur));             // entity değil DTO döner
```

**LINQ ile gruplama (ciro raporu).** `RaporServisi`, randevuları hizmete göre `GroupBy` ile gruplar. Sayımlar ve toplam veritabanında tek bir `GROUP BY` sorgusuyla hesaplanır. Ciro yalnızca **tamamlanan** randevuların, randevu anında kaydedilen ücretlerinden toplanır. Hiç randevusu olmayan hizmetler de raporda 0 ile görünür. Aynı rapor admin panelinde **Ciro raporu** sayfasında (`/Admin/Rapor`) tarih filtresiyle tablo olarak da gösterilir; sayfa ve API aynı servis metodunu (`HizmetRaporuAsync`) çağırdığı için rakamlar her zaman aynıdır.

```csharp
var gruplar = await randevular
    .GroupBy(r => r.HizmetId)
    .Select(g => new
    {
        HizmetId   = g.Key,
        Toplam     = g.Count(),
        Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
        Ciro       = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
    })
    .ToDictionaryAsync(x => x.HizmetId);
```

**Neden DTO?**
- Entity doğrudan döndürülseydi `SahipId` gibi iç alanlar dışarı sızar, ilişkiler JSON'da sonsuz döngü oluştururdu.
- DTO ile veritabanı değişse bile API'nin döndürdüğü veri biçimi sabit kalır.

### Durum kodları

| Kod | Ne zaman |
|---|---|
| 200 OK | Başarılı okuma |
| 201 Created | Kayıt oluştu; `Location` başlığı yeni kaydın adresini verir |
| 204 No Content | Güncelleme, silme ya da iptal başarılı |
| 400 Bad Request | Geçersiz veri; alan alan Türkçe hata (`ValidationProblemDetails`) |
| 401 Unauthorized | Token yok, geçersiz ya da süresi dolmuş; şifre yanlış |
| 403 Forbidden | Rol uygun değil (örneğin hekim token'ıyla üye uç noktası) |
| 404 Not Found | Kayıt yok ya da başka bir üyeye ait |
| 409 Conflict | İş kuralı engeli: saat dolu, iptal süresi geçmiş, geçmişi olan hayvan silinemez |

Hata gövdeleri standart **ProblemDetails** (RFC 9457) biçimindedir.

### Örnek istekler

```http
POST /api/hesap/token
Content-Type: application/json

{ "email": "uye@ornek.example", "sifre": "..." }
```
```json
{ "token": "eyJhbGciOiJIUzI1NiIs...", "gecerlilikSonuUtc": "2026-12-05T18:10:00Z", "adSoyad": "Deneme Üye", "roller": ["Uye"] }
```

```http
POST /api/randevular
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{ "evcilHayvanId": 5, "veterinerId": 2, "hizmetId": 2, "baslangic": "2026-12-07T15:00:00" }
```
```json
HTTP/1.1 201 Created
Location: /api/randevular/36

{ "id": 36, "evcilHayvanAdi": "Karabaş", "veterinerAdi": "Vet. Hekim Mehmet Demir", "hizmetAdi": "Aşı",
  "baslangic": "2026-12-07T15:00:00", "bitis": "2026-12-07T15:20:00", "ucret": 600.00,
  "durum": "Bekliyor", "iptalEdilebilir": true, "muayeneNotu": null, "retNedeni": null, ... }
```

Aynı saate ikinci bir istek gönderilirse:

```json
HTTP/1.1 409 Conflict

{ "title": "Çakışma", "status": 409, "detail": "Seçilen saat uygun değil. Lütfen listeden boş bir saat seçin." }
```

Ciro raporu (Admin token'ıyla):

```http
GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```
```json
HTTP/1.1 200 OK

{ "baslangic": "2026-12-01", "bitis": "2026-12-31", "toplamRandevu": 6, "toplamCiro": 750.00,
  "hizmetler": [
    { "hizmetId": 1, "hizmetAdi": "Muayene", "toplamRandevu": 5, "tamamlanan": 1, "bekleyenVeOnayli": 2, "iptalVeRet": 2, "ciro": 750.00 },
    { "hizmetId": 2, "hizmetAdi": "Aşı", "toplamRandevu": 1, "tamamlanan": 0, "bekleyenVeOnayli": 1, "iptalVeRet": 0, "ciro": 0.0 },
    ... ] }
```

Başlangıç bitişten sonraysa `400`, üye token'ıyla `403`, token olmadan `401` döner.

---

## MCP sunucusu

MCP (Model Context Protocol), Claude gibi bir yapay zekâ asistanının bir uygulamanın fonksiyonlarını **araç** olarak çağırmasını sağlayan açık bir protokoldür.

- **Adres:** sunucu web uygulamasının içinde, `/mcp` adresindedir (Streamable HTTP, durumsuz).
- **Yetki:** REST API'deki **JWT ile ve yalnızca Üye rolüyle** çalışır. Token yoksa 401, başka bir rol için 403 döner.
- **Veri erişimi:** araçlar REST API ile aynı servisleri kullanır. Asistan yalnızca token sahibinin verisini görür ve değiştirebilir.

### Araçlar (`Mcp/UtaVetAraclari.cs`)

| Araç | Açıklama | Veri yazar mı? |
|---|---|---|
| `hayvanlarim` | Üyenin hayvanları ve id'leri | Hayır |
| `hekimler_ve_hizmetler` | Hizmetler (süre, ücret); hekimlerin uzmanlıkları ve çalışma planları | Hayır |
| **`uygun_saatler`** | Hekim, hizmet ve gün için boş saatler | Hayır |
| **`asi_takvimi`** | Yaklaşan ve geciken aşı dozları | Hayır |
| `randevularim` | Randevular, durum filtresiyle | Hayır |
| **`randevu_olustur`** | Randevu oluşturur ("Bekliyor" durumunda) | **Evet** |
| `randevu_iptal` | Randevuyu iptal eder (24 saat kuralı) | **Evet** |

- **Açıklamalar:** her araç ve parametre `[Description]` ile Türkçe açıklanmıştır. Asistan hangi aracı ne zaman ve hangi sırayla çağıracağını bu metinlerden öğrenir.
- **Onay:** veri yazan araçlarda "kullanıcıdan onay almadan çağırmayın" uyarısı vardır.
- **Hatalar:** "saat dolu" gibi iş kuralı hataları istisna olarak değil, `isError` ile Türkçe mesaj olarak döner. Böylece asistan başka bir saat önerebilir.

### Bağlanma

1. Uygulamayı çalıştırın: `dotnet run --project VetKlinik`. Adres `http://localhost:5118` olur.
2. Bir üye hesabıyla token alın (PowerShell):
   ```powershell
   (Invoke-RestMethod -Method Post http://localhost:5118/api/hesap/token -ContentType 'application/json' `
     -Body '{"email":"uye@ornek.example","sifre":"..."}').token
   ```
3. Bağlantıyı kurun:
   - **Claude Code:**
     ```bash
     claude mcp add --transport http utavet http://localhost:5118/mcp --header "Authorization: Bearer TOKEN"
     ```
   - **Claude Desktop** (`claude_desktop_config.json`):
     ```json
     {
       "mcpServers": {
         "utavet": {
           "command": "npx",
           "args": ["mcp-remote", "http://localhost:5118/mcp", "--header", "Authorization:${AUTH}"],
           "env": { "AUTH": "Bearer TOKEN" }
         }
       }
     }
     ```
   - **MCP Inspector** (test aracı, `npx @modelcontextprotocol/inspector`): *Add Servers* → Transport `streamable-http`, URL `http://localhost:5118/mcp`; sunucu kartının *Settings → Custom Headers* bölümüne `Authorization: Bearer TOKEN` eklenir.

### MCP istemcisinden çağrı (MCP Inspector)

Üye `deneme@ornek.example` token'ıyla bağlanıldı ve araçlar Inspector'dan çağrıldı.

| `asi_takvimi(gun: 60)` — okuyan araç | `randevu_olustur(3, 1, 1, "2026-12-18", "10:30")` — veri yazan araç |
|---|---|
| ![asi_takvimi](docs/ekranlar/11-mcp-asi-takvimi.png) | ![randevu_olustur](docs/ekranlar/12-mcp-randevu-olustur.png) |
| Pamuk'un gecikmiş ve yaklaşan aşı dozları döner. | Randevu "Bekliyor" durumunda oluşur. Bitiş saati hizmet süresinden (30 dk) hesaplanır. Randevuya 24 saatten az kaldığı için `iptalEdilebilir: false` gelir. |

### Örnek senaryo

> **Kullanıcı:** Karabaş için pazartesi Mehmet Bey'den aşı randevusu al, öğleden sonra olsun.
>
> **Asistan:**
> 1. `hayvanlarim` ile Karabaş'ın id'sini bulur (5).
> 2. `hekimler_ve_hizmetler` ile Mehmet Demir'i (2) ve Aşı hizmetini (2) bulur.
> 3. `uygun_saatler(2, 2, "2026-12-07")` ile boş saatleri alır ve "13:00, 13:15, …, 16:30 boş; 15:00 uygun mu?" diye sorar.
> 4. Kullanıcı onaylayınca `randevu_olustur(5, 2, 2, "2026-12-07", "15:00")` ile randevuyu oluşturur. Randevu "Bekliyor" durumunda açılır ve hekim onayına düşer.

---

## Kurulum

### Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 16 veya üzeri (proje PostgreSQL 18 ile geliştirildi)

### Adımlar

```bash
git clone https://github.com/byhtnumt/Veterinerlik-Projesi.git
cd Veterinerlik-Projesi

# 1) Veritabanı bağlantısı (şifre depoya girmez, User Secrets'ta saklanır)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=vetklinik;Username=postgres;Password=ŞİFRENİZ" --project VetKlinik

# 2) JWT imza anahtarı (en az 32 karakter). Girilmezse uygulama her açılışta geçici bir anahtar üretir.
dotnet user-secrets set "Jwt:Anahtar" "en-az-32-karakterlik-rastgele-bir-metin-buraya" --project VetKlinik

# 3) Çalıştırma. Migration'lar ve başlangıç verisi (roller, admin, hizmetler) açılışta otomatik uygulanır.
dotnet run --project VetKlinik
```

İsterseniz migration'ları elle de uygulayabilirsiniz: `dotnet tool restore`, ardından `dotnet ef database update --project VetKlinik`.

### Birim testleri

`VetKlinik.Tests` projesi (xUnit) `RandevuServisi`'ndeki randevu kurallarını sınar. Testler PostgreSQL gerektirmez: boş saat testleri EF Core'un bellek içi (InMemory) veritabanıyla, sitenin kullandığı servis koduyla çalışır.

```bash
dotnet test VetKlinik.Tests
```

Toplam **49 test** vardır ve hepsi geçer.

| Kural | Sınanan durumlar |
|---|---|
| `Cakisir` | Kısmen üst üste, iç içe, aynı aralık → çakışır; uç uca (10:00–10:30 ile 10:30–11:00) ve aralıklı → çakışmaz |
| `IptalEdilebilir`, `UyeDegistirebilir` | Bekleyen/onaylı ve 24 saatten fazla kalmış → evet; 24 saatten az kalmış ya da reddedilmiş/tamamlanmış/iptal edilmiş → hayır |
| `AdminDegistirebilir` | Admin için 24 saat sınırı yok; saati geçmiş ya da reddedilmiş randevu değiştirilemez |
| `Silinebilir` | Muayene notlu (tamamlanmış) randevu silinemez |
| `Tamamlanabilir` | Yalnızca onaylı ve saati gelmiş randevu |
| `YaklasanMi` | 24 saat içindeki onaylı randevu; iptal edilebilir randevuyla hiçbir zaman aynı anda doğru olmaz |
| `UygunSaatlerAsync` (boş saatler) | Hekim saati ile klinik saatinin kesişimi; 15 dakikalık adım; hizmet süresi mesai bitimini aşmaz; hekimin çalışmadığı gün ve vermediği hizmet → boş; dolu ve çakışan saatler çıkarılır; bekleyen/onaylı randevu saati tutar, reddedilen/iptal edilen boşaltır; başka hekimin randevusu etkilemez; değiştirilen randevu kendi saatini boşaltır; yalnızca bugün ile 30 gün sonrası arası; bugünün geçmiş saatleri verilmez |
| `UygunSaatleriSorgulaAsync` (API/MCP) | Olmayan hekim → `Bulunamadi` (404); aralık dışı gün → `Gecersiz` (400); geçerli istek → süre ve saatler (200) |

### İlk giriş

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `b241210070@sakarya.edu.tr` | `sau` |

Diğer hesaplar şöyle oluşturulur:
- **Veteriner hesapları** Yönetim paneli → Veterinerler → *Yeni hekim* formundan açılır. Giriş e-postası ve şifre bu formda belirlenir.
- **Üyeler** sitedeki *Üye ol* sayfasından kaydolur.

---

## Kaynaklar

- ASP.NET Core belgeleri: <https://learn.microsoft.com/aspnet/core>
- Entity Framework Core ve Npgsql: <https://learn.microsoft.com/ef/core>, <https://www.npgsql.org/efcore>
- Model Context Protocol ve C# SDK: <https://modelcontextprotocol.io>, <https://github.com/modelcontextprotocol/csharp-sdk>
- Bootstrap 5: <https://getbootstrap.com> · jQuery: <https://jquery.com>
- Fotoğraflar: Veterinarian Pet Alliance, Wikimedia Commons, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0). Tam liste sitedeki *Kaynaklar* sayfasındadır (`/Home/Kaynaklar`).
- Tasarım: renk ve stil anlayışı caddeveteriner.com.tr sitesinden esinlenilmiştir; içerik kopyalanmamıştır.
