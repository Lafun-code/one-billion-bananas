# Ekonomi ve upgrade ağacı

> Bağlantılar: [[Design/Oynanis]] · [[Hikaye/Oyun Hikayesi]] · [[Plans/2026-12-06-genel-rework]]

**Tek kaynak:** sayılar `Assets/_Project/Editor/UpgradeTreeData.cs` içinde. Menü: *Billion Bananas → Rebuild Upgrade Tree Data* (asset'leri yazar ve sahnedeki GameSession kataloğunu atar). Denge `UpgradeTreeBalanceTests` ile korunur: açgözlü bir bot simülasyonu kademelerin sırasını ve toplam süreyi kontrol eder.

## Kurallar
- Para birimi **Muz Coin** (`MC`), çukura atılan her muz için ödenir.
- Muz başı ödeme = 1 × **Değer** dalındaki bütün çarpanlar (en fazla ≈ ×27,8).
- Otomasyon düğümleri muz/sn ekler (`Add`) ya da bir tesisin hızını çarpar (`Multiply`). Davranışı Parça 4'te.
- Ağaç ekranı (Kraliyet Ambarı, E veya Tab): 4 sütun, kart rengi durumu gösterir (alınabilir / para yetmiyor / kilitli / tamam). Aynı daldaki önkoşullar çizgiyle, dallar arası önkoşullar "Kilitli: X" yazısıyla gösterilir.

## Ağaç (taslak denge, 2026-12-06)
| Dal | Düğüm | Seviye | İlk maliyet | ×/seviye | Etki | Önkoşul |
|---|---|---|---|---|---|---|
| Taşıma | Kucak | 4 | 10 | 1,8 | +1 muz | — |
| Taşıma | Kova | 1 | 250 | — | 50 muz | Kucak 2 |
| Taşıma | Büyük Kova | 3 | 300 | 2 | +25 | Kova |
| Taşıma | El Arabası | 1 | 8.000 | — | 500 muz | Büyük Kova 1 |
| Taşıma | Büyük Araba | 3 | 20.000 | 2 | +250 | El Arabası |
| Köle | Spor Ayakkabı | 3 | 40 | 2 | koşu +1 | — |
| Köle | Kol Kası | 3 | 30 | 2 | fırlatma ×1,25 | — |
| Değer | Olgunlaştırma | 3 | 80 | 5 | ×1,5 | — |
| Değer | Fiyonklu Ambalaj | 4 | 25.000 | 4 | ×1,25 | Olgunlaştırma 2 |
| Değer | Kraliyet Mührü | 3 | 20M | 8 | ×1,5 | Ambalaj 2 |
| Otomasyon | Konveyör Bandı | 1 | 2M | — | 2.000/sn | El Arabası |
| Otomasyon | Bant Yağı | 5 | 1,5M | 2,2 | konveyör ×1,35 | Konveyör |
| Otomasyon | Maymun Ekibi | 5 | 60M | 1,8 | +4.000/sn | Bant Yağı 2 |
| Otomasyon | Ustabaşı Düdüğü | 4 | 150M | 2,5 | ekipler ×1,3 | Ekip 2 |
| Otomasyon | Muz Topu | 1 | 500M | — | 100.000/sn | Ekip 3 |
| Otomasyon | Barut | 4 | 600M | 2,5 | top ×1,4 | Muz Topu |
| Otomasyon | Gizli Boru Hattı | 1 | 6B | — | 1.000.000/sn | Barut 2 |
| Otomasyon | Petra'nın Vanası | 3 | 8B | 3 | boru ×1,5 | Boru Hattı |

## Simülasyon (optimal bot, el kademeleri: el 0,3/sn/muz, kova 8 sn tur, araba 12 sn tur)
| An | Bot zamanı | Çukura atılan |
|---|---|---|
| Kova | ~7 dk | ~700 |
| El arabası | ~11 dk | ~5K |
| Konveyör | ~70 dk | ~630K |
| İlk maymun ekibi | ~1 sa 45 dk | ~14M |
| Muz topu | ~3 sa 05 dk | ~125M |
| Boru hattı | ~3 sa 50 dk | ~800M |
| **1 milyar (final)** | **~3,9 sa** | |

Gerçek oyuncu yürür, nişan alır ve optimal almaz; tahmini oynanış **5–8 saat** (Oynanış'taki hedef 6–8 sa). Test aralığı: bot 3–6 sa, kova < 12 dk, konveyör 40–110 dk.

## Açık
- Erken oyunun bot süresi kısa (kova 7 dk) — canlı oyunda ölçülüp el kademesi oranları güncellenmeli.
- "Çalışkan köle" çarpanı (oyuncu aktifken otomasyon +%X) henüz yok.
- Efsane (prestige) çarpanı bu tabloya Parça 5'te eklenecek.
