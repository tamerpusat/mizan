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
| İki ödeme aynı anda aynı parayı harcar | İki cüzdan da bakiyenin okunduğu andan para yer değiştirene kadar kilitli | [`ConcurrencyTests`](tests/Mizan.IntegrationTests/Api/ConcurrencyTests.cs) |
| İki kişi birbirine para gönderir ve iki ödeme sonsuza kadar birbirini bekler | Cüzdanlar hep aynı sırayla kilitleniyor | [`ConcurrencyTests`](tests/Mizan.IntegrationTests/Api/ConcurrencyTests.cs) |
| Bağlantı kopar, müşteri ödemeyi yeniden gönderir | Idempotency anahtarı ödemeyle birlikte kaydediliyor; ikinci deneme yalnızca ilkinin yanıtını alıyor | [`ConcurrencyTests`](tests/Mizan.IntegrationTests/Api/ConcurrencyTests.cs), [`payments.feature`](e2e/src/test/resources/features/payments.feature) |
| Bir hata yüzünden ödemenin yalnızca yarısı yazılır | PostgreSQL her commit'te kayıtları topluyor, toplam sıfır değilse reddediyor | [`LedgerRulesTests`](tests/Mizan.IntegrationTests/Database/LedgerRulesTests.cs) |
| Biri SQL ile geçmişi değiştirir | Trigger'lar defterde değişikliğe ve silmeye izin vermiyor | [`LedgerRulesTests`](tests/Mizan.IntegrationTests/Database/LedgerRulesTests.cs) |
| Uygulama, alıcıya haber veremeden çöker | Haber ödemeyle birlikte kaydediliyor. Arka plandaki işçi onu iletiyor, başaramazsa yeniden deniyor | [`OutboxTests`](tests/Mizan.IntegrationTests/Outbox/OutboxTests.cs) |

Bir gün yine de bir şey ters giderse gözden kaçmaz. Yönetim ekranı bütün defteri toplayıp her bakiyeyle
karşılaştırıyor:

![Mizanı ve bir cüzdanın işlemlerini gösteren yönetim ekranı](docs/images/back-office-tr.png)

## Mimari

Oklar "şuna bağımlı" anlamına geliyor. Para kuralları bütün okların ucunda duruyor; ne veritabanından ne de
HTTP'den haberi var.

```mermaid
flowchart LR
    Api --> Infrastructure --> Application
    Api --> Persistence --> Application
    Application --> Domain --> SharedKernel
```

| Proje | İçinde ne var? |
|---|---|
| [`Mizan.SharedKernel`](src/Mizan.SharedKernel) | Result yapısı, hatalar ve domain event'ler |
| [`Mizan.Domain`](src/Mizan.Domain) | Kurallar: bir transfer ne zaman yapılabilir, deftere hangi kayıtları yazar |
| [`Mizan.Application`](src/Mizan.Application) | Her kullanım senaryosu için bir klasör: command veya query, validator ve handler |
| [`Mizan.Persistence`](src/Mizan.Persistence) | Data Access Layer: repository'ler, transaction yönetimi, migration'lar ve her sorgu için ayrı bir `.sql` dosyası |
| [`Mizan.Infrastructure`](src/Mizan.Infrastructure) | Token'lar, parola özetleri ve outbox'ı işleyen arka plan işçisi |
| [`Mizan.Api`](src/Mizan.Api) | Endpoint'ler ve sade JavaScript ile yazılmış web arayüzü |

Her istek aynı MediatR pipeline'ından geçiyor:

```mermaid
flowchart LR
    Telemetry --> Logging --> Validation --> Transaction --> Idempotency --> Handler
```

Bu yüzden bir handler'da yalnızca kendi işi var. Koda
[`TransferMoneyHandler`](src/Mizan.Application/Payments/TransferMoney/TransferMoneyHandler.cs) ile başlamak iyi
bir fikir.

Neden böyle yapıldığı, başka hangi yolların olduğu ve seçilen yolun bedeli
[on bir kısa karar kaydında](docs/adr/README.md) yazılı (İngilizce).

## Şu anda ne yapıyor?

```bash
docker compose --profile monitoring up --build
```

Bu komut Grafana'yı da başlatıyor: <http://localhost:3000>. Pano, ödemelerin ne kadar sürdüğünü, kaçının neden
reddedildiğini ve haberlerin ne kadar geciktiğini gösteriyor. *How long a payment takes* grafiğindeki her nokta bir
ödeme ve tıklayınca o ödemenin izini açıyor: alıcısına giden habere kadar, sorgu sorgu.

Altı alarm nöbet tutuyor. Her birinin [müdahale rehberinde](docs/runbook.md) (İngilizce) ne yapılacağını anlatan bir
bölümü var. Ölçümler OpenTelemetry ile yapılıyor, yani Grafana'nın yerine başka herhangi bir ürün de geçebilir.

## Testler

| Testler | Sayısı | Gerekenler |
|---|---|---|
| Birim testleri | 73 | hiçbir şey |
| Katmanları birbirinden ayrı tutan mimari testleri | 15 | hiçbir şey |
| Gerçek PostgreSQL ile entegrasyon testleri | 56 | Docker |
| Uçtan uca senaryolar; Chrome ve Firefox'ta, Türkçe ve İngilizce | 46 | Docker ve Java 21 |

İlk üçünü .NET 10 SDK ile şu komut çalıştırıyor:

```bash
dotnet test
```

[Uçtan uca testler](e2e/README.md) (belgesi İngilizce) ekranları onaylanmış resimlerle karşılaştırıyor,
erişilebilirliği denetliyor ve ödemenin tam ortasında bağlantıyı koparıyor. GitHub Actions her push'ta hepsini
çalıştırıyor.

## Eksikler

- Para bir tıkla yükleniyor. Gerçekte paranın geldiğini bir ödeme kuruluşu bildirirdi.
- Para çekilemiyor.
- Idempotency anahtarları hiç silinmiyor. Eskilerini gece çalışan bir iş temizlemeli.
- Erişim token'ı bir saat boyunca tarayıcı sekmesinde duruyor. `HttpOnly` bir çerez, sayfaya sızan betiklerin
  erişemeyeceği bir yer olurdu. O güne kadar sıkı bir Content Security Policy böyle betiklerin çalışmasını
  engelliyor.

## Lisans

[MIT](LICENSE)
