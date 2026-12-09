# Genel rework (2026-12-06) — parçalı plan

> İstek (özet): hikâyeyi oyuna geçir (çukur, Petra tahtında + 2 muhafız + altın taç, final idam), bütün süreçleri test et (kova), muzlar gerçekten görünsün ama performans düşmesin, otomasyon sistemleri, upgrade ağacı + ekonomi dengesi, multiplayer'a uygun ama single'da çalışan kod, verilen asset'lerin düzgün yerleşimi.
> Kullanıcı uyurken "her şeyi otomatik kabul et" dedi: aşağıdaki kararları oturum kendisi verdi; her biri değiştirilebilir.

## Kararlar (oturumun verdiği)
| Konu | Karar | Neden |
|---|---|---|
| Sıra | Tek Unity Editor olduğu için parçalar **sırayla**, aynı dalda (`prototype`), her parça ayrı commit | Paralel oturumlar aynı sahneyi/Editor'ü bozar |
| Multiplayer | Ağ paketi (Netcode for GameObjects) **şimdi eklenmez**. Kod "host-authoritative'e hazır": tüm durum değişikliği `GameSession.Request*` komutlarından geçer, Gameplay/UI event dinler, static singleton yok, otomasyon deterministik tick (sabit adım) | Paket + RPC katmanı ayrı bir özellik; single-player'ı bozmadan sonra eklenebilir ([[Tech/Online]]) |
| Görünür muzlar | Taşıyıcıdaki/çukura akan muzlar **GPU instanced** çizilir (GameObject/fizik yok); sayıya göre bir tavan (kova ≤ 30, araba ≤ 80, bant: akış) | [[Tech/Optimizasyon]] L4: sayı taşı, birkaç görsel muz |
| Kova modeli | BeachLowPoly `bucket.fbx` | Elimizdeki asset |
| Kral ve muhafızlar | Elimizde karakter asset'i yok → şimdilik koddan üretilen **low-poly yer tutucu maymunlar** (taç altın, tahtı ahşap + kırmızı kumaş). Gerçek modeller sonra (Meshy veya mağaza) | İstek: tahtta oturan kral + 2 muhafız görünsün |
| Satış yeri | Satış tezgâhı → **Kraliyet Çukuru** (yuvarlak taş çerçeveli çukur, içi koyu). Mekanik aynı (`SellBox` tetikleyicisi) | Hikâye |
| Para | UI'da **Muz Coin** | Hikâye kararı |

## Parçalar (sırayla)
1. **Test + kova** — bütün döngü canlı test; kova mantığı çalışıyor ama içi görünmüyordu (50 muzda 2 küçük muz). → görünür instanced muz yığını, gerçek kova modeli, elde daha iyi konum.
2. **Kraliyet Çukuru + Petra'nın tahtı** — tezgâh yerine çukur; el arabası rampası çukura döker; tahtta Petra (altın taç), iki muhafız; Petra oyuncuya bakar.
3. **Upgrade ağacı + ekonomi** — dallı ağaç (Taşıma / Köle / Değer / Otomasyon), önkoşullar, Muz Coin, maliyet eğrileri; yeni kademeler için veri.
4. **Otomasyon** — konveyör (kademe 5), maymun ekipleri (6), muz topu (7), boru hattı (8): deterministik tick + instanced görseller, sayı ekonomisi.
5. **Hikâye yönetmeni** — aşama/kademe olaylarında Petra'nın lafları (altyazı), final: muhafızlar oyuncuyu çukura atar, "Yeni Köle" prestige.
6. **Son test turu** — EditMode/PlayMode, performans ölçümü, devlog.

## Durum
Her parça bitince buraya ve [[Devlog/2026-12-06]]'ya yazılır.
- [x] 1. Kova — instanced muz yığını (kova ≤30, araba ≤80), BeachLowPoly kova modeli.
- [x] 2. Kraliyet Çukuru + taht — çukur tezgâhın yerinde, Petra (altın taç) + 2 muhafız, başlar oyuncuya döner.
- [x] 3. Upgrade ağacı + ekonomi — 18 düğüm / 4 dal, Muz Coin (`MC`), ağaç ekranı, denge simülasyon testi → [[Design/Ekonomi]].
- [x] 4. Otomasyon — `AutomationDriver` (sabit adımlı deterministik tick, sadece authority) → `GameSession.RequestAutoMove`; konveyör (KD), maymun ekibi (KB, yürüyen işçiler), muz topu (B, yay), gizli boru hattı (D, gömülü; çukur yanında ağız). Görseller instanced akış (`BananaFlowVisual`). Sahneye kurulum: *Billion Bananas → Build Automation In Scene*.
- [x] 5. Hikâye yönetmeni — `StoryDirector` (aşama/kademe/ilk muz satırları + çukur/boşta lafları, Petra konuşurken başını sallar, "maymunca" mırıltı), altyazı; `FinaleDirector`: kontrol alınır, Petra sözünü tutmaz, muhafızlar oyuncuyu çukurun boş tarafına (GD) yürütüp içine atar, kararma, "1.000.000.000 muz. 1 köle.", istatistik, gemi düdüğü, **Yeni Köle** (Efsane +%25 muz başı). Satırlar `Core/StoryScript.cs`'de. Test: F8 = son muza kadar boşalt.
- [x] 6. Son test turu — canlı döngü (el, kova, araba, otomasyon, final, Yeni Köle), EditMode 77/77, PlayMode 39/39, ~138 FPS (Editor, her şey açık). Ayrıntı: [[Devlog/2026-12-06]].
