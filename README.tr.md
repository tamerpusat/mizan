# Mizan

[![CI](https://github.com/tamerpusat/mizan/actions/workflows/ci.yml/badge.svg)](https://github.com/tamerpusat/mizan/actions/workflows/ci.yml) [English](README.md)

Mizan, defterini bir banka gibi tutan dijital bir cüzdan. Kullanıcılar farklı para birimlerinde cüzdan açıyor,
para yüklüyor ve birbirine para gönderiyor. Her ödeme deftere iki kez yazılıyor: bir kez gönderen, bir kez alıcı
için. Yazılanı sonradan kimse değiştiremiyor.

Adını muhasebedeki mizandan alıyor: hiçbir paranın kaybolmadığını gösteren hesaptan.

![Bakiyesi, hesap hareketleri ve gönderilmek üzere olan bir ödemesiyle cüzdan ekranı](docs/images/wallet-tr.png)

Uygulama .NET 10, PostgreSQL, Dapper, MediatR ve FluentValidation ile; uçtan uca testleri Java, Selenium,
Cucumber, TestNG ve Allure ile yazıldı.

## Çalıştırma

Docker yeterli.

```bash
docker compose up --build
```

<http://localhost:8080> adresini iki sekmede açıp her birinde bir hesap oluşturun. Her sekmenin kendi kullanıcısı
var, yani birinden diğerine para gönderebilirsiniz. Arayüz Türkçe açılıyor, üstteki düğmeyle İngilizceye
geçiyor.

- Yönetim ekranı için `operator@mizan.local` adresi ve `operator-password` parolasıyla giriş yapın.
- API belgeleri: <http://localhost:8080/docs>

## Neler ters gidebilirdi?

| Ne ters gidebilirdi? | Neden gitmiyor? | Kanıtı |
|---|---|---|
| İki ödeme aynı anda aynı parayı harcar | İki cüzdan da bakiyenin okunduğu andan para yer değiştirene kadar kilitli | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs) |
| İki kişi birbirine para gönderir ve iki ödeme sonsuza kadar birbirini bekler | Cüzdanlar hep aynı sırayla kilitleniyor | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs) |
| Bağlantı kopar, müşteri ödemeyi yeniden gönderir | Idempotency anahtarı ödemeyle birlikte kaydediliyor; ikinci deneme yalnızca ilkinin yanıtını alıyor | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs), [`payments.feature`](e2e/src/test/resources/features/payments.feature) |
| Bir hata yüzünden ödemenin yalnızca yarısı yazılır | PostgreSQL her commit'te kayıtları topluyor, toplam sıfır değilse reddediyor | [`LedgerRulesTests`](tests/Mizan.Ledger.IntegrationTests/Database/LedgerRulesTests.cs) |
| Biri SQL ile geçmişi değiştirir | Trigger'lar defterde değişikliğe ve silmeye izin vermiyor | [`LedgerRulesTests`](tests/Mizan.Ledger.IntegrationTests/Database/LedgerRulesTests.cs) |
| Uygulama, alıcıya haber veremeden çöker | Haber ödemeyle birlikte kaydediliyor. Arka plandaki işçi onu iletiyor, başaramazsa yeniden deniyor | [`OutboxTests`](tests/Mizan.Ledger.IntegrationTests/Outbox/OutboxTests.cs) |
| Herkes aynı anda ödeme yapar ve kimse yanıt alamaz | Uygulama yalnızca kısa sürede bitirebileceği kadar işi alıyor, diğerlerine hemen "bir saniye sonra yeniden dene" diyor | [`OverloadTests`](tests/Mizan.Ledger.IntegrationTests/Api/OverloadTests.cs), [yük testi](load/README.md) |

Bir gün yine de bir şey ters giderse gözden kaçmaz. Yönetim ekranı bütün defteri toplayıp her bakiyeyle
karşılaştırıyor:

![Mizanı ve bir cüzdanın işlemlerini gösteren yönetim ekranı](docs/images/back-office-tr.png)

## Mimari

Dışarıdan gelen herkes yalnızca gateway'e ulaşabiliyor. Web arayüzünü o sunuyor, gerisini ilgili servise iletiyor.

```mermaid
flowchart LR
    Tarayıcı --> Gateway --> Ledger --> db[(PostgreSQL)]
```

| Klasör | İçinde ne var? |
|---|---|
| [`Gateway`](src/Gateway) | Sade JavaScript ile yazılmış web arayüzü ve servislere giden yol |
| [`Ledger`](src/Ledger) | Defteri tutan servis: müşteriler, cüzdanlar, ödemeler |
| [`BuildingBlocks`](src/BuildingBlocks) | Her servisin ihtiyaç duyduğu ve iki kez yazılmaması gereken her şey: kullanım senaryolarını saran pipeline, transaction yönetimi, migration'lar, token'lar, ölçümler |

Ledger katmanlardan oluşuyor, her katman ayrı bir proje. Oklar "şuna bağımlı" anlamına geliyor. Para kuralları bütün
okların ucunda duruyor; ne veritabanından ne de HTTP'den haberi var.

```mermaid
flowchart LR
    Api --> Infrastructure --> Application
    Api --> Persistence --> Application
    Application --> Domain
```

| Proje | İçinde ne var? |
|---|---|
| [`Domain`](src/Ledger/Mizan.Ledger.Domain) | Kurallar: bir transfer ne zaman yapılabilir, deftere hangi kayıtları yazar |
| [`Application`](src/Ledger/Mizan.Ledger.Application) | Her kullanım senaryosu için bir klasör: command veya query, validator ve handler |
| [`Persistence`](src/Ledger/Mizan.Ledger.Persistence) | Data Access Layer: repository'ler, migration'lar ve her sorgu için ayrı bir `.sql` dosyası |
| [`Infrastructure`](src/Ledger/Mizan.Ledger.Infrastructure) | Token'ların anahtarı, parola özetleri ve outbox'ı işleyen arka plan işçisi |
| [`Api`](src/Ledger/Mizan.Ledger.Api) | Endpoint'ler |

Her istek aynı MediatR pipeline'ından geçiyor:

```mermaid
flowchart LR
    Telemetry --> Logging --> Validation --> Transaction --> Idempotency --> Handler
```

Bu yüzden bir handler'da yalnızca kendi işi var. Koda
[`TransferMoneyHandler`](src/Ledger/Mizan.Ledger.Application/Payments/TransferMoney/TransferMoneyHandler.cs) ile başlamak iyi
bir fikir.

Neden böyle yapıldığı, başka hangi yolların olduğu ve seçilen yolun bedeli
[on üç kısa karar kaydında](docs/adr/README.md) yazılı (İngilizce).

## Şu anda ne yapıyor?

```bash
docker compose --profile monitoring up --build
```

Bu komut Grafana'yı da başlatıyor: <http://localhost:3000>. Pano, ödemelerin ne kadar sürdüğünü, kaçının neden
reddedildiğini ve haberlerin ne kadar geciktiğini gösteriyor. *How long a payment takes* grafiğindeki her nokta bir
ödeme ve tıklayınca o ödemenin izini açıyor: alıcısına giden habere kadar, sorgu sorgu.

![6 ms süren bir ödemenin izi: sorguları ve alıcısına giden haber](docs/images/trace.png)

Yedi alarm nöbet tutuyor. Her birinin [müdahale rehberinde](docs/runbook.md) (İngilizce) ne yapılacağını anlatan bir
bölümü var. Ölçümler OpenTelemetry ile yapılıyor, yani Grafana'nın yerine başka herhangi bir ürün de geçebilir.

## Ne kadar yük kaldırıyor?

[Yük testi](load/README.md) (belgesi İngilizce) yüzlerce müşteriye aynı anda ödeme yaptırıyor, sonra her bakiyeyi
tek tek kontrol ediyor. İlk sürüm bu testten sağ çıkamadı. Neyin yanlış olduğunu ve o günden beri neyin değiştiğini
[12 numaralı karar kaydı](docs/adr/0012-load-test.md) anlatıyor:

| | İlk sürüm | Şimdi |
|---|---|---|
| Bir şeyler aksayana kadar saniyedeki ödeme sayısı | 180 | 400 |
| Saniyede 100 ödemede, ödemelerin %95'inin bittiği süre | 17 ms | 8 ms |
| Saniyede 600 ödeme gelirse | Herkes on saniyeden uzun bekliyor | Yanıtların %95'i 0,25 saniyede geliyor. Fazla gelenlerden hemen, bir saniye sonra yeniden denemeleri isteniyor |
| On saniyede 300 kişi kaydolursa | Diğerlerinin ödemeleri beş saniye sürüyor | Diğerlerinin ödemeleri 13 ms sürüyor |

Bütün iş dört işlemci çekirdeğine düştü: uygulama, PostgreSQL, Grafana ve yük testinin kendisi. Yük, bazı istekler
geri çevrilene kadar artarken pano böyle görünüyor:

![Saniyede 442 ödemede pano: ödemelerin %95'i 88 ms'den kısa sürüyor](docs/images/dashboard.png)

## Testler

| Testler | Sayısı | Gerekenler |
|---|---|---|
| Birim testleri | 73 | hiçbir şey |
| Servisleri ve katmanları birbirinden ayrı tutan mimari testleri | 18 | hiçbir şey |
| Gateway testleri | 10 | hiçbir şey |
| Gerçek PostgreSQL ile entegrasyon testleri | 65 | Docker |
| Uçtan uca senaryolar; Chrome ve Firefox'ta, Türkçe ve İngilizce | 48 | Docker ve Java 21 |

İlk dördünü .NET 10 SDK ile şu komut çalıştırıyor:

```bash
dotnet test
```

[Uçtan uca testler](e2e/README.md) (belgesi İngilizce) ekranları onaylanmış resimlerle karşılaştırıyor,
erişilebilirliği denetliyor ve ödemenin tam ortasında bağlantıyı koparıyor. GitHub Actions her push'ta hepsini
çalıştırıyor, yük testinin küçük bir sürümünü de.

## Eksikler

- Para bir tıkla yükleniyor. Gerçekte paranın geldiğini bir ödeme kuruluşu bildirirdi.
- Para çekilemiyor.
- Idempotency anahtarları hiç silinmiyor. Eskilerini gece çalışan bir iş temizlemeli.
- Erişim token'ı bir saat boyunca tarayıcı sekmesinde duruyor. `HttpOnly` bir çerez, sayfaya sızan betiklerin
  erişemeyeceği bir yer olurdu. O güne kadar sıkı bir Content Security Policy böyle betiklerin çalışmasını
  engelliyor.

## Lisans

[MIT](LICENSE)
