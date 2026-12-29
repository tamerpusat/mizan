# Mizan

[![CI](https://github.com/tamerpusat/mizan/actions/workflows/ci.yml/badge.svg)](https://github.com/tamerpusat/mizan/actions/workflows/ci.yml) [English](README.md)

Mizan, defterini bir banka gibi tutan dijital bir cüzdan. Kullanıcılar farklı para birimlerinde cüzdan açıyor,
bankasından para yüklüyor, birbirine para gönderiyor ve parasını banka hesabına çekiyor. Her ödeme deftere iki kez
yazılıyor: bir kez gönderen, bir kez alıcı için. Yazılanı sonradan kimse değiştiremiyor.

Adını muhasebedeki mizandan alıyor: hiçbir paranın kaybolmadığını gösteren hesaptan.

![Bakiyesi, hesap hareketleri ve gönderilmek üzere olan bir ödemesiyle cüzdan ekranı](docs/images/wallet-tr.png)

Uygulama .NET 10, PostgreSQL, RabbitMQ, Dapper, MediatR ve FluentValidation ile; uçtan uca testleri Java,
Selenium, Cucumber, TestNG ve Allure ile yazıldı.

## Çalıştırma

Docker yeterli.

```bash
docker compose up --build
```

<http://localhost:8080> adresini iki sekmede açıp her birinde bir hesap oluşturun. Her sekmenin kendi kullanıcısı
var, yani birinden diğerine para gönderebilirsiniz. Arayüz Türkçe açılıyor, üstteki düğmeyle İngilizceye
geçiyor.

- Para, bir deneme bankasından geliyor; kimsenin hesabından para çekilmiyor. Ödeme sayfasında neyin ters gideceğini
  seçebilirsiniz: banka ödemeyi reddedebiliyor, bildirmeyi unutabiliyor ya da hiç gelmeyecek bir paradan söz edebiliyor.
- Para çekerken *Örnek hesabı kullan* bağlantısı, aynı bankadaki bir hesabı yazıyor. Numara `01` yerine `02` ile
  biterse hesap kapalı oluyor: `TR18 0099 9000 0000 0000 0000 02`. [Diğer numaralarda](src/TestBank/Mizan.TestBank/Habit.cs)
  bankanın yanıtı kayboluyor ya da banka aynı şeyi iki kez söylüyor.
- Yönetim ekranı için `operator@mizan.local` adresi ve `operator-password` parolasıyla giriş yapın. *Bankaya sor* düğmesi
  defteri bankanın kayıtlarıyla hemen karşılaştırıyor. Normalde bu her gece kendiliğinden oluyor.
- API belgeleri: <http://localhost:8080/docs>

## Neler ters gidebilirdi?

| Ne ters gidebilirdi? | Neden gitmiyor? | Kanıtı |
|---|---|---|
| İki ödeme aynı anda aynı parayı harcar | İki cüzdan da bakiyenin okunduğu andan para yer değiştirene kadar kilitli | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs) |
| İki kişi birbirine para gönderir ve iki ödeme sonsuza kadar birbirini bekler | Cüzdanlar hep aynı sırayla kilitleniyor | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs) |
| Bağlantı kopar, müşteri ödemeyi yeniden gönderir | Idempotency anahtarı ödemeyle birlikte kaydediliyor; ikinci deneme yalnızca ilkinin yanıtını alıyor | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs), [`payments.feature`](e2e/src/test/resources/features/payments.feature) |
| Bir hata yüzünden ödemenin yalnızca yarısı yazılır | PostgreSQL her commit'te kayıtları topluyor, toplam sıfır değilse reddediyor | [`LedgerRulesTests`](tests/Mizan.Ledger.IntegrationTests/Database/LedgerRulesTests.cs) |
| Biri SQL ile geçmişi değiştirir | Trigger'lar defterde değişikliğe ve silmeye izin vermiyor | [`LedgerRulesTests`](tests/Mizan.Ledger.IntegrationTests/Database/LedgerRulesTests.cs) |
| Uygulama, alıcıya haber veremeden çöker | Haber ödemeyle birlikte kaydediliyor ve yerine ulaşana kadar iletiliyor. İki kez gelirse alan servis bunu fark ediyor | [`OutboxTests`](tests/Mizan.BuildingBlocks.Tests/Messaging/OutboxTests.cs), [`InboxTests`](tests/Mizan.BuildingBlocks.Tests/Messaging/InboxTests.cs) |
| Bir servis, veritabanı ya da mesaj kuyruğu devre dışı kalır | Ödemeler devam ediyor, diğerlerinin kaçırdığı her şey onları bekliyor | [`DeliveryTests`](tests/Mizan.BuildingBlocks.Tests/Messaging/DeliveryTests.cs), [`payments.feature`](e2e/src/test/resources/features/payments.feature) |
| Bir servis bir mesajı değiştirir, diğeri artık okuyamaz | Her servis neye ihtiyacı olduğunu yazıyor, diğerleri de gerçekten gönderdikleriyle karşılaştırıyor | [`ContractTests`](tests/Mizan.Ledger.IntegrationTests/Api/ContractTests.cs), [`contracts`](contracts) |
| Banka parayı öder ama yanıtı kaybolur | Kimse bunu "ödenmedi" saymıyor. Paraya ne olduğu kesinleşene kadar bankaya aynı referansla yeniden soruluyor | [`PayoutTests`](tests/Mizan.Banking.Tests/Payouts/PayoutTests.cs), [`withdrawals.feature`](e2e/src/test/resources/features/withdrawals.feature) |
| Biri ödemediği hâlde ödediğini söyler | Tarayıcının dediği sayılmıyor. Bunu yalnız banka söyleyebiliyor ve gönderdiği her bildirimi saatiyle birlikte imzalıyor | [`WebhookSignatureTests`](tests/Mizan.Banking.Tests/Infrastructure/WebhookSignatureTests.cs), [`ReportTests`](tests/Mizan.Banking.Tests/Payouts/ReportTests.cs) |
| Biri öder ama kimsenin haberi olmaz | Bildirilmeyen her ödeme bankaya soruluyor. Banka kaç kez söylerse söylesin para bir kez yazılıyor | [`TopUpTests`](tests/Mizan.Banking.Tests/TopUps/TopUpTests.cs), [`adding_money.feature`](e2e/src/test/resources/features/adding_money.feature) |
| Defterdeki para bankada yoktur: hiç gelmemiştir, iki kez ödenmiştir ya da biri onu veritabanına elle yazmıştır | Her gece bankanın kayıtları defterle ödeme ödeme karşılaştırılıyor. Her farka bir operatör karar veriyor | [`BankComparisonTests`](tests/Mizan.Ledger.IntegrationTests/Api/BankComparisonTests.cs), [`reconciliation.feature`](e2e/src/test/resources/features/reconciliation.feature) |
| Biri, çalıntı paranın izini kaybettirmek için bir cüzdan kullanır | Bir servis her ödemede şüpheli kalıplar arıyor. Acil durumda cüzdan hemen donduruluyor, kararı bir operatör veriyor | [`FindingCasesTests`](tests/Mizan.Risk.Tests/Cases/FindingCasesTests.cs), [`risk.feature`](e2e/src/test/resources/features/risk.feature) |
| Herkes aynı anda ödeme yapar ve kimse yanıt alamaz | Uygulama yalnızca kısa sürede bitirebileceği kadar işi alıyor, diğerlerine hemen "bir saniye sonra yeniden dene" diyor | [`OverloadTests`](tests/Mizan.Ledger.IntegrationTests/Api/OverloadTests.cs), [yük testi](load/README.md) |

Bir gün yine de bir şey ters giderse gözden kaçmaz. Yönetim ekranı bütün defteri toplayıp hem her bakiyeyle hem de bankanın
kayıtlarıyla karşılaştırıyor:

![Mizanı, bankanın kayıtlarını, hiç gelmeyen bir ödemeyi ve şüpheli bir cüzdanı gösteren yönetim ekranı](docs/images/back-office-tr.png)

## Mimari

Dışarıdan gelen herkes yalnızca gateway'e ulaşabiliyor. Web arayüzünü o sunuyor, gerisini ilgili servise iletiyor. Her
servisin kendi veritabanı var. Ledger olan biteni diğerlerine bildiriyor ve onları beklemiyor.

```mermaid
flowchart LR
    Tarayıcı --> Gateway
    Gateway --> Ledger --> ledgerdb[(PostgreSQL)]
    Gateway --> Notifications --> notificationsdb[(PostgreSQL)]
    Gateway --> Risk --> riskdb[(PostgreSQL)]
    Gateway --> Banking --> bankingdb[(PostgreSQL)]
    Ledger -. "neler oldu" .-> RabbitMQ
    RabbitMQ -.-> Notifications & Risk & Banking
    Risk -. "bu cüzdanı dondur" .-> RabbitMQ
    Banking -. "bu para geldi" .-> RabbitMQ
    RabbitMQ -.-> Ledger
    Banking <--> Bank[Banka]
```

| Klasör | İçinde ne var? |
|---|---|
| [`Gateway`](src/Gateway) | Sade JavaScript ile yazılmış web arayüzü ve servislere giden yol |
| [`Ledger`](src/Ledger) | Defteri tutan servis: müşteriler, cüzdanlar, ödemeler |
| [`Notifications`](src/Notifications) | Müşterilere paralarına ne olduğunu haber veren servis |
| [`Risk`](src/Risk) | Şüpheli cüzdanları arayan servis |
| [`Banking`](src/Banking) | Bankayla konuşan servis: gelen para, giden para ve her gece bankanın neyi deftere geçirdiği için |
| [`TestBank`](src/TestBank) | Geliştirme ve testler için bir banka. Yanıtını kaybedebiliyor, aynı şeyi iki kez söyleyebiliyor, ödemeyi reddedebiliyor. Ürünün parçası değil |
| [`BuildingBlocks`](src/BuildingBlocks) | Her servisin ihtiyaç duyduğu ve iki kez yazılmaması gereken her şey: kullanım senaryolarını saran pipeline, transaction yönetimi, migration'lar, mesajlaşma, token'lar, ölçümler |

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
| [`Infrastructure`](src/Ledger/Mizan.Ledger.Infrastructure) | Token'ların anahtarı, parola özetleri ve RabbitMQ'ya giden yol |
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
[on dokuz kısa karar kaydında](docs/adr/README.md) yazılı (İngilizce).

## Şu anda ne yapıyor?

```bash
docker compose --profile monitoring up --build
```

Bu komut Grafana'yı da başlatıyor: <http://localhost:3000>. Pano, ödemelerin ne kadar sürdüğünü, kaçının neden
reddedildiğini ve haberlerin ne kadar geciktiğini gösteriyor. *How long a payment takes* grafiğindeki her nokta bir
ödeme ve tıklayınca o ödemenin izini açıyor: sorgu sorgu, servis servis, alıcısına giden habere kadar.

![4 ms içinde yanıtlanan bir ödemenin izi. Alıcısına giden haber ve şüphe taraması 10 ms sonunda bitiyor](docs/images/trace.png)

On üç alarm nöbet tutuyor. Her birinin [müdahale rehberinde](docs/runbook.md) (İngilizce) ne yapılacağını anlatan bir
bölümü var. Ölçümler OpenTelemetry ile yapılıyor, yani Grafana'nın yerine başka herhangi bir ürün de geçebilir.

## Ne kadar yük kaldırıyor?

[Yük testi](load/README.md) (belgesi İngilizce) yüzlerce müşteriye aynı anda ödeme yaptırıyor, sonra her bakiyeyi
tek tek kontrol ediyor. İlk sürüm bu testten sağ çıkamadı. Neyin yanlış olduğunu ve o günden beri neyin değiştiğini
[12 numaralı karar kaydı](docs/adr/0012-load-test.md) anlatıyor:

| | İlk sürüm | Şimdi |
|---|---|---|
| Hiçbir şey aksamadan saniyedeki ödeme sayısı | 180 | 300 |
| Saniyede 100 ödemede, ödemelerin %95'inin bittiği süre | 19 ms | 9 ms |
| Saniyede 600 ödeme gelirse | Herkes on saniyeden uzun bekliyor | Ödemelerin %95'i 0,7 saniyede bitiyor. Fazla gelenlerden hemen, bir saniye sonra yeniden denemeleri isteniyor |
| On saniyede 300 kişi kaydolursa | Diğerlerinin ödemeleri beş saniye sürüyor | Diğerlerinin ödemeleri 12 ms sürüyor |

Bütün iş dört işlemci çekirdeğine düştü: servislerin hepsi, veritabanları, RabbitMQ, Grafana ve yük testinin kendisi.
İlk sürüm tek bir uygulamaydı. Şimdi beş uygulama var ve biri şüpheli cüzdanları arıyor. Bunun neye mal olduğu da aynı
kayıtta yazılı. Yük, bazı istekler geri çevrilene kadar artarken pano böyle görünüyor:

![Yük artarken pano: son bir dakikada saniyede 217 ödeme yapıldı, %95'i 72 ms'den kısa sürdü. Bazı istekler artık geri çevriliyor, bildirimler sıraya girmeye başlıyor](docs/images/dashboard.png)

## Testler

| Testler | Sayısı | Gerekenler |
|---|---|---|
| Birim testleri | 209 | hiçbir şey |
| Servisleri ve katmanları birbirinden ayrı tutan mimari testleri | 39 | hiçbir şey |
| Gateway testleri | 19 | hiçbir şey |
| Gerçek PostgreSQL ve RabbitMQ ile entegrasyon testleri | 245 | Docker |
| Uçtan uca senaryolar; Chrome ve Firefox'ta, Türkçe ve İngilizce | 74 | Docker ve Java 21 |

İlk dördünü .NET 10 SDK ile şu komut çalıştırıyor:

```bash
dotnet test
```

[Uçtan uca testler](e2e/README.md) (belgesi İngilizce) ekranları onaylanmış resimlerle karşılaştırıyor,
erişilebilirliği denetliyor ve ödemenin tam ortasında bağlantıyı koparıyor. Dört senaryo da panonun ve alarmların gerçekten
ölçülen bir şeye baktığını kontrol ediyor. GitHub Actions her push'ta hepsini çalıştırıyor, yük testinin küçük bir
sürümünü de.

## Geliştirme

Veritabanları ve RabbitMQ konteynerlerde kalırken servisleri editörünüzde çalıştırıp istediğiniz satırda
durdurabilirsiniz:

```bash
docker compose up --wait ledger-db notifications-db risk-db banking-db test-bank-db broker
```

Ardından `Mizan.Ledger.Api`, `Mizan.Notifications`, `Mizan.Risk`, `Mizan.Banking`, `Mizan.TestBank` ve `Mizan.Gateway`
projelerini F5 ile ya da `dotnet run` komutuyla başlatın. Uygulama yine <http://localhost:8080> adresinde.

## Eksikler

- Idempotency anahtarları hiç silinmiyor. Eskilerini gece çalışan bir iş temizlemeli.
- Erişim token'ı bir saat boyunca tarayıcı sekmesinde duruyor. `HttpOnly` bir çerez, sayfaya sızan betiklerin
  erişemeyeceği bir yer olurdu. O güne kadar sıkı bir Content Security Policy böyle betiklerin çalışmasını
  engelliyor.

## Lisans

[MIT](LICENSE)
