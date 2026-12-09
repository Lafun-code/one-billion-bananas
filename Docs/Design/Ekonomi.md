# Ekonomi ve upgrade ağacı

> Bağlantılar: [[Design/Oynanis]] · [[Hikaye/Oyun Hikayesi]] · [[Plans/2026-12-06-genel-rework]]

**Tek kaynak:** sayılar `Assets/_Project/Editor/UpgradeTreeData.cs` içinde. Menü: *Billion Bananas → Rebuild Upgrade Tree Data* (asset'leri yazar ve sahnedeki GameSession kataloğunu atar). Denge `UpgradeTreeBalanceTests` ile korunur: açgözlü bir bot simülasyonu kademelerin sırasını ve toplam süreyi kontrol eder.

## Kurallar
- Para birimi **Muz Coin** (`MC`), çukura atılan her muz için ödenir.
- Muz başı ödeme = 1 × **Değer** dalındaki bütün çarpanlar (en fazla ≈ ×40,9).
- Otomasyon (2026-12-09 yeniden): eski sayı bazlı düğümler (Konveyör, Maymun Ekibi, Muz Topu, Boru Hattı…) kaldırıldı. Ağaçta sadece **Bant Yağı** (`belt_speed`, 10 kademe, 50K ×1,8, bant hızı ×1,3). Makineler yapı modunda tane tane alınır (`Core/BuildCatalog.cs`): bant 5K ×1,02, maymun 20K ×1,15; maymun yükseltmesi Büyücü 300K, Ultra 4M (`Core/MonkeyTiers.cs`). Kaldırınca hepsi tam iade. Rakamlar yer tutucu; asıl denge ileride **muz soyma makineleriyle** kurulacak (kullanıcı kararı).
- Ağaç ekranı (Kraliyet Ambarı, E veya Tab): 4 sütun, kart rengi durumu gösterir (alınabilir / para yetmiyor / kilitli / tamam). Aynı daldaki önkoşullar çizgiyle, dallar arası önkoşullar "Kilitli: X" yazısıyla gösterilir.

## Ağaç (2026-12-09: otomasyon dışı her düğüm 10 kademe; otomasyon değişmedi)
Kartın altında seviye sayısı kadar segmentli bir şerit var; alınan kademeler dal renginde dolar. Ağaç ekrana sığmazsa otomatik küçülür.

| Dal | Düğüm | Seviye | İlk maliyet | ×/seviye | Etki | Önkoşul |
|---|---|---|---|---|---|---|
| Taşıma | Kucak | 10 | 10 | 1,45 | +1 muz (1 → 11) | — |
| Taşıma | Muz Vakumu | 1 | 250 | — | aleti açar (hazne 60, 25 muz/sn, 5 m) | Kucak 2 |
| Taşıma | Büyük Hazne | 10 | 250 | 1,75 | hazne ×1,36 (60 → ≈1.300) | Vakum |
| Taşıma | Turbo Motor | 10 | 400 | 1,75 | emme ×1,36 (25 → ≈545/sn; boşaltma 2×) | Vakum |
| Taşıma | Uzun Hortum | 10 | 1.200 | 1,6 | menzil +0,6 m (5 → 11) | Turbo Motor |
| Köle | Spor Ayakkabı | 10 | 40 | 1,6 | koşu +0,4 (5 → 9) | — |
| Köle | Kol Kası | 10 | 30 | 1,6 | fırlatma ×1,08 (→ ×2,16) | — |
| Değer | Olgunlaştırma | 10 | 80 | 2,1 | ×1,17 | — |
| Değer | Fiyonklu Ambalaj | 10 | 20.000 | 1,75 | ×1,1 | Olgunlaştırma 4 |
| Değer | Kraliyet Mührü | 10 | 15M | 2,4 | ×1,16 | Ambalaj 4 |
| Otomasyon | Konveyör Bandı | 1 | 2M | — | 2.000/sn | Turbo Motor |
| Otomasyon | Bant Yağı | 5 | 1,5M | 2,2 | konveyör ×1,35 | Konveyör |
| Otomasyon | Maymun Ekibi | 5 | 60M | 1,8 | +4.000/sn | Bant Yağı 2 |
| Otomasyon | Ustabaşı Düdüğü | 4 | 150M | 2,5 | ekipler ×1,3 | Ekip 2 |
| Otomasyon | Muz Topu | 1 | 500M | — | 100.000/sn | Ekip 3 |
| Otomasyon | Barut | 4 | 600M | 2,5 | top ×1,4 | Muz Topu |
| Otomasyon | Gizli Boru Hattı | 1 | 6B | — | 1.000.000/sn | Barut 2 |
| Otomasyon | Petra'nın Vanası | 3 | 8B | 3 | boru ×1,5 | Boru Hattı |

## Simülasyon (optimal bot; el 0,3/sn/muz; vakum turu = hazne/güç + hazne/(2×güç) + yürüme 30/menzil sn)
2026-12-09 10 kademe güncellemesi:

| An | Bot zamanı |
|---|---|
| Muz Vakumu | ~11 dk |
| Taşıma/Köle tamamen dolu | ~49 dk |
| Konveyör | ~93 dk |
| İlk maymun ekibi | ~2 sa 05 dk |
| Muz topu | ~3 sa 20 dk |
| Boru hattı | ~4 sa |
| **1 milyar (final)** | **~4,1 sa** |

Otomasyon öncesi ~80 satın alma (eskiden ~30); bot ilk saatte ortalama ~40 sn'de bir şey alıyor, en uzun boşluk ~12 dk. Gerçek oyuncu yürür, nişan alır ve optimal almaz; tahmini oynanış **5–8 saat**. Test aralığı: bot 3–6 sa, vakum < 12 dk, konveyör 40–110 dk.

## Açık
- Aşağıdaki simülasyon tablosundaki konveyör/maymun ekibi/top/boru satırları eski otomasyona ait; yeni otomasyon (bant + maymun + soyma makineleri) dengelenince yeniden ölçülecek. Şu an bir bant hattı en fazla ~2–27 muz/sn taşıyor, vakumun gerisinde.
- Erken oyunun bot süresi kısa (vakum 7 dk); vakumun yürüme modeli (30/menzil sn) canlı oyunda ölçülmeli — canlı oyunda ölçülüp el kademesi oranları güncellenmeli.
- "Çalışkan köle" çarpanı (oyuncu aktifken otomasyon +%X) henüz yok.
- Efsane (prestige) çarpanı bu tabloya Parça 5'te eklenecek.
