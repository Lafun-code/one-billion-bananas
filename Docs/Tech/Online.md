---
tags: [tech, online, coop, netcode]
durum: taslak
---

# Online / Co-op Planı

> Hedef: **Önce single-player çıksın**, co-op (1-4 oyuncu) sonradan eklensin ve oyun baştan yazılmasın. Bu doküman "bugün nasıl kod yazarsak yarın online kolay olur" sorusunun cevabıdır.
> İlgili: [[Tech/Mimari]], [[Tech/Optimizasyon]], [[Design/Oynanis]], [[Home]]

## 1. Özet kararlar

- **Host tabanlı (listen server)**: bir oyuncu host, diğerleri client. Dedicated server yok, sunucu maliyeti yok.
- **Önerilen stack**: Netcode for GameObjects (NGO) + Steam transport (Facepunch.Steamworks) + Steam Lobby. **Yedek**: Unity Relay + Lobby.
- **Tek ekonomi, paylaşılan cüzdan**: tüm oyuncuların satışı "şirkete" gider.
- **Muz yığını sayıdır**, mesh değildir: ağda tek bir sayı senkronlanır, görsel yığın her istemcide yerelden türetilir.
- **Host migration yok**: host çıkarsa kayıt alınır ve oturum biter.
- Faz 0'da (şimdi) ağ paketi **projeye eklenmez**; sadece mimari kurallara uyulur.

## 2. Stack karşılaştırması

| Seçenek | Artı | Eksi |
|---|---|---|
| **NGO + Steam transport** (Facepunch) | Unity'nin resmi çözümü, Unity 6 ile uyumlu, Steam NAT traversal ve davet sistemi bedava, relay sunucusu gerekmez | Facepunch transport topluluk paketi; Unity 6.x ile uyumu sürüm sürüm doğrulanmalı. Steam dışı (itch vb.) satışta çalışmaz |
| **NGO + Unity Relay/Lobby (UTP)** | Resmi, platform bağımsız, kurulumu kolay, join code ile bağlanma | Relay/Lobby için UGS hesabı, ücretsiz kota sonrası ücret; Steam arkadaş daveti için ayrı iş gerekir |
| **FishNet** | Güçlü özellikler (prediction, pooling), aktif geliştirme | Ekosistem daha küçük, Steam transport topluluk eklentisi, Unity 6.6 uyumu doğrulanmalı |
| **Mirror** | Olgun, çok örnek | Unity 6 ile hız/güncelleme durumu belirsiz, yeni projede avantajı az |

**Öneri: NGO + Facepunch Steam transport + Steam Lobby.** Gerekçe: oyun zaten PC/Steam hedefli, arkadaş daveti ve NAT sorunsuzluğu "bedava" geliyor, NGO'nun dokümantasyonu ve topluluğu geniş. Sunucu hesabı yok.
**Yedek**: Steam transport sorun çıkarırsa Unity Relay + Lobby (join code). İkisi de NGO'nun `NetworkTransport` soyutlaması sayesinde sonradan değiştirilebilir.

> Belirsizlik: Facepunch transport'un Unity 6000.6 ile güncel durumunu Faz 1 başında test etmeden kesin söyleyemeyiz. Karar Faz 1'de bir spike ile doğrulanacak. Mirror/FishNet'e geçiş gerekirse bu dokümandaki mimari kurallar aynen geçerlidir (motor bağımsız).

## 3. "Online-ready" mimari kuralları (bugünden geçerli)

1. **Tek doğruluk kaynağı: `EconomyState`.** Para, muz sayısı, açılmış upgrade'ler, toplam satış tek sınıfta durur. UI, oyuncu, makineler bu sınıfı **okur**; değiştirmek için sadece komut metotları vardır:
   - `RequestSell(int amount, PlayerId who)`
   - `RequestBuyUpgrade(UpgradeId id, PlayerId who)`
   - `RequestAddBananas(int amount)` (üretim/spawn)
   Single-player'da bu metotlar doğrudan state'i değiştirir. Co-op'ta aynı imza `ServerRpc` olur, state `NetworkVariable`'a taşınır. **Çağıranlar değişmez.**
2. **Olay (event) ile bildirim.** `EconomyState` `OnMoneyChanged`, `OnUpgradeUnlocked` gibi event'ler yayar. UI/VFX/ses bunlara abone olur. Client'ta aynı event'ler `NetworkVariable.OnValueChanged`'dan tetiklenir.
3. **Input ile simülasyonu ayır.** Input Actions → `PlayerIntent` (hareket, bak, tut, fırlat) → simülasyon. Simülasyon `Input.Get...` çağırmaz. Böylece uzak oyuncunun niyeti ağdan gelebilir.
4. **Gameplay state tutan static singleton yok.** `static Instance` sadece servis/yardımcı için (ses, ayarlar). Para, upgrade, sayaç gibi veriler sahnedeki bir bileşende veya `EconomyState` örneğinde yaşar; N oyuncu kullanabilmeli.
5. **Upgrade'ler deterministik ID ile.** Her upgrade bir `ScriptableObject` (`UpgradeDefinition`) ve **sabit string/int ID** (GUID veya elle verilen `"bucket_01"`). Ağda ve kayıtta sadece ID gider, asset referansı gitmez. ID'ler hiç değiştirilmez, silinmez.
6. **Oyuncu prefab'ı N kopyaya uygun.** Kamera, input, UI, ses dinleyicisi "sahip oyuncuya (local)" bağlanır; prefab sahnede `FindObjectOfType<Player>()` ile aranmaz. Spawn noktaları listesi 4 slotlu olsun.
7. **Yerel zamana güvenme.** `Time.time` ile oyun durumunu hesaplama (ör. "30 sn sonra upgrade biter"). Süreli şeyler için sunucu zamanı/tick sayısı veya "kalan süre" state'i kullanılacak şekilde yaz. Tüm hız/üretim hesapları `Time.deltaTime` ile ama **sadece otorite tarafta**.
8. **Rastgelelik seed'li.** Yerel kozmetik rastgelelik serbest; oyunu etkileyen rastgelelik (varsa) tek bir `Random` örneğinden, seed'i state'te tutulan şekilde.
9. **Büyük sayılar için `long`/`double`.** 1 milyar hedefi `int` sınırına yakın (2,147 milyar). Muz sayıları `long` (tam ve kesin), para `double` (prestige çarpanlarıyla çok büyüyebilir) — bkz. [[Tech/Mimari]].
10. **Kaydedilebilir state.** `EconomyState` `ToSaveData()/FromSaveData()` sunar (düz, serileştirilebilir sınıf). Host'un kaydı = bu veri. Bkz. [[Tech/Mimari]].
11. **Komut sonucu asenkron olabilir.** `RequestBuyUpgrade` bugün hemen bool dönse bile çağıran UI "isteği gönder, sonuç event'inde güncelle" mantığıyla yazılsın (iyimser gösterim yok).

## 4. Ne ağda, ne yerelde?

| Veri / Sistem | Ağ stratejisi | Not |
|---|---|---|
| Para, toplam satış, muz sayısı (yığın) | **Server-authoritative `NetworkVariable<double>` (para) / `NetworkVariable<long>` (muz sayıları)** | Sadece değişimde gönderilir |
| Açılmış upgrade'ler | `NetworkList<int>` veya bit maskesi (ID bazlı) | Sunucu doğrular |
| Oyuncu transform + bakış | `NetworkTransform` (owner-authoritative) + interpolation | Hareket hile riski düşük, sahibine güven |
| Elde taşınan muz | Sahiplik/attach: `NetworkVariable<bool/int> carrying` + kozmetik görsel | Yerel oyuncuda anında, diğerlerinde ağdan türetilir |
| Fırlatılan muz (fizik) | **Sunucu simüle eder**, kısa ömürlü, küçük üst sınır (ör. toplam 30-60 aktif) | Alternatif: client-predicted kozmetik muz + sunucuda sadece "satış sayısı" olarak sayılır (daha ucuz, önerilen başlangıç) |
| Görsel muz yığını (heap mesh) | **Ağda yok.** Sayıdan yerelde türetilir (LOD/seviye eşikleri) | Bkz. [[Tech/Optimizasyon]] |
| Satış tezgahı etkileşimi | Client "sat" niyetini yollar → `RequestSell` → sunucu para ekler | Tezgah trigger'ı sunucuda da doğrulanır |
| Maymun işçiler | Kozmetik: yerel animasyon, state'ten (sayı, hız) türetilir; gerekirse ortak seed | Ekonomik etkisi `EconomyState` üretim oranında, maymunun kendisinde değil |
| Konveyör, el arabası, kova | Etkisi ekonomiye yansır (üretim/taşıma oranı); görsel yerel | Fiziksel konveyör muzu ağda yok, sadece oran |
| VFX, ses, UI animasyonu | **Tamamen yerel** | Event'lerden tetiklenir |

Kural: **Bir şey oyun sonucunu (para/ilerleme) etkilemiyorsa ağa koyma.**

## 5. Paylaşılan vs. oyuncu başına ekonomi

- **Öneri: paylaşılan cüzdan.** Bütün oyuncuların sattığı muz şirketin parasına eklenir. Gerekçe: "birlikte 1 milyar" teması, denge tek eğri, ağ state'i küçük, kayıt basit.
- **Upgrade satın alma:** herhangi bir oyuncu alabilir (para ortak). Basit sürüm: ilk istek kazanır, sunucu parayı yeterse onaylar. Gelişmiş sürüm (opsiyonel): pahalı upgrade'ler için kısa "oylama/onay" baloncuğu. Başlangıçta **oylama yok**, çünkü karmaşıklık/UX maliyeti yüksek.
- İstatistik için oyuncu başına **sadece skor** tutulur (kim ne kadar sattı), ekonomiyi etkilemez. Eğlence/başarım amaçlı.
- Çoklu oyuncuda denge: satış hızı oyuncu sayısıyla artar; upgrade maliyet eğrisi 1 oyuncu esas alınıp co-op'ta hafif ölçeklenebilir (açık soru).

## 6. Oturum yönetimi

### Join-in-progress (JIP)
- Yeni oyuncu bağlanınca sunucu `EconomyState` anlık görüntüsünü (para, sayı, upgrade ID listesi) `NetworkVariable` senkronu ile verir; client yığın mesh'ini sayıdan kurar ve açılmış upgrade'lerin görsellerini ID'den spawn eder.
- Sahnedeki upgrade nesneleri (kova, konveyör) **sahne içinde önceden var, aktif/pasif** olarak tasarlanmalı (runtime spawn yerine) → JIP kolaylaşır.
- Faz 1-2'de JIP sadece "lobby'de iken" olabilir; tam JIP Faz 3.

### Host ayrılırsa
- **Host migration desteklenmez** (NGO'da yok, maliyetli). Host çıkınca: host kaydı alır, client'lara "oturum bitti" gösterilir, ana menüye dönülür.
- Client çıkarsa sadece oyuncu nesnesi kaldırılır, elindeki muzlar yığına geri sayılır.
- Beklenmedik host kopması: son otomatik kayıt (ör. 60 sn'de bir) host'ta durur; kayıp en fazla bu kadardır.

### Kayıt sistemi
- **Kaydın sahibi host'tur.** Kayıt = `EconomyState` verisi + dünya bayrakları. Client'lar kayıt tutmaz (isteğe bağlı: "co-op ilerleme" ayrı slot).
- Single-player kaydı co-op'ta host olarak yüklenebilmeli (aynı format). Kayıt formatına `version` alanı konur.
- Client'ın kendi profili (kozmetik, ayarlar) yerelde, ekonomiden bağımsız.

## 7. Bant genişliği ve tick bütçesi

- **Tick rate: 30 Hz** (NGO `NetworkTickSystem`), fizik tick'i yerelde. 4 oyuncu için yeterli, 60 Hz gereksiz.
- Oyuncu transform: ~16-24 byte/tick (pozisyon + yaw/pitch, quantized). 4 oyuncu × 30 Hz × ~24 B ≈ **~3 KB/s** per client alım (kaba tahmin).
- Ekonomi `NetworkVariable`'ları: sadece değişimde. Para sık değişir; yine de **senkron en çok 5-10 Hz'e** sınırlanabilir (UI için yeter). ≈ < 0.5 KB/s.
- Fırlatılan muz (sunucu simüle ise): 40 aktif × 30 Hz × ~20 B ≈ **~24 KB/s** → bu yüzden küçük üst sınır, ya da kozmetik/predicted yaklaşım ve ağda yalnızca olay ("satıldı").
- Hedef toplam: **client başına < 20-30 KB/s** (host çıkış bandı ~100 KB/s altında). Ev internetinde sorunsuz. Rakamlar tahmindir; Faz 1'de profil ile ölçülecek.
- **Interpolation**: uzak oyuncular 2-3 tick (≈ 70-100 ms) geriden interpolate edilir; sahip oyuncu yerelde anında. Lag hissini azaltmak için fırlatma/tutma görsel olarak yerelde hemen başlar.
- Büyük sayılar için delta/`long` yerine "kovalanmış" göstergeye gerek yok; tek `long`/`double` yeterli.

## 8. Fazlı yol haritası

### Faz 0, Single-player ama online-ready (ŞİMDİ)
- [ ] `EconomyState` + komut metotları (`RequestSell`, `RequestBuyUpgrade`)
- [ ] `UpgradeDefinition` ScriptableObject + sabit ID kuralı
- [ ] Input → `PlayerIntent` ayrımı
- [ ] Oyuncu prefab'ı sahne aramasız, `LocalPlayer` referansı tek yerden
- [ ] Gameplay state'te static singleton yok (code review maddesi)
- [ ] Kayıt: `ToSaveData/FromSaveData`, `version` alanı
- [ ] Yığın görseli sayıdan türetiliyor (ağsız da zaten gerekli)
- Çıkış kriteri: Tüm ekonomi değişiklikleri tek kapıdan geçiyor, UI sadece event dinliyor.

### Faz 1, Yerel test: 2 oyuncu (NGO + IP)
- [ ] NGO paketi ekle, `NetworkManager`, host/client butonları (IP:port)
- [ ] `EconomyState` → `NetworkBehaviour`, `NetworkVariable`'lar, komutlar `ServerRpc`
- [ ] Oyuncu prefab'ı `NetworkObject` + `NetworkTransform`
- [ ] Tutma/fırlatma/satış ağda çalışıyor
- [ ] Facepunch transport spike (Unity 6.6 uyum kontrolü)
- Çıkış kriteri: İki editör/build aynı oturumda aynı parayı görüyor, satış ve upgrade senkron.

### Faz 2, Steam Lobby / davet
- [ ] Steamworks entegrasyonu, Steam Lobby oluştur/katıl
- [ ] Arkadaşa davet, "Oyuna katıl"
- [ ] Bağlantı hataları, zaman aşımı, ayrılma akışı (host çıkarsa kaydet ve bitir)
- [ ] Yedek: Unity Relay/join code (gerekirse)

### Faz 3, Cila, 4 oyuncu, JIP
- [ ] 4 oyuncu testi, bant genişliği ölçümü
- [ ] Join-in-progress, kopma/yeniden bağlanma
- [ ] Hile/desync korumaları (sunucu doğrulaması), fırlatılan muz üst sınırı ayarı
- [ ] Co-op denge (maliyet ölçekleme), oyuncu istatistikleri, UI

## 9. Riskler

- Fizikli muzların ağda senkronu en pahalı kısım. Kozmetik/predicted yaklaşım bu riski azaltır.
- Faz 0 kurallarına uyulmazsa Faz 1'de ekonomi kodu baştan yazılır (en büyük risk).
- Steam transport paketinin bakımı topluluğa bağlı.
- Steam dışı dağıtım (itch) planlanırsa Relay gerekir.

## 10. Açık sorular

- [ ] Facepunch transport Unity 6000.6 ile sorunsuz çalışıyor mu? (Faz 1 spike)
- [ ] Fırlatılan muz: sunucu simülasyonu mu, client-predicted kozmetik mi? Hangisi "his" olarak yeterli?
- [ ] Aynı anda aktif fizik muz üst sınırı kaç olmalı? (30/60/100 profil ile)
- [ ] Co-op'ta upgrade maliyetleri oyuncu sayısıyla ölçeklensin mi?
- [ ] Pahalı upgrade'ler için oylama/onay olacak mı, yoksa ilk basan alır mı?
- [ ] Prestige (final sonrası) sıfırlama co-op'ta kimin kararı? Sadece host mu?
- [ ] Client kendi ilerlemesini (kozmetik, başarım) kaydedebilecek mi?
- [ ] Maksimum oyuncu 4 mü kalacak, yoksa 2 ile mi başlayıp artırılacak?
- [ ] Steam dışı platform (itch/Epic) planı var mı? (Relay ihtiyacı)
- [ ] Yığın görsel eşik seviyeleri tüm istemcilerde birebir aynı mı olmalı, yoksa serbest mi?
- [ ] Oyuncu çarpışması (oyuncular birbirini iter mi) açık mı?
- [ ] Voice chat Steam'e mi bırakılacak? (Büyük ihtimalle evet, kapsam dışı)
- [ ] Çevrimdışı/single-player kaydı co-op'a aktarım kuralı (kayıt sahipliği, sürüm uyumu)
