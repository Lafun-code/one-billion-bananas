# GDD — 1 Billion Bananas

## Fikir (tek cümle)
Ada krallığı Bananapetria'ya köle olarak getirilen bir maymunsun; kibirli Muz Kralı Petra, sahildeki 1 milyar muzun tamamını Kraliyet Çukuru'na atarsan özgür kalacağını vaat ediyor. Neden çukur, kimse bilmiyor — ve sonunda Petra sözünü tutmuyor. Detay: [[Hikaye/Oyun Hikayesi]].

## Dokümanlar
- [[Hikaye/Oyun Hikayesi|Hikâye]] — Bananapetria, Muz Kralı Petra, çukurun sırrı
- [[Design/Oynanis|Oynanış]] — döngü, kademeler, upgrade ağacı, harita, final/prestige
- [[Design/Art Design|Art Design]] — low-poly stil, palet, asset kuralları
- [[Tech/Optimizasyon|Optimizasyon]] — 1 milyar muzu nasıl gösteririz, fizik bütçesi
- [[Tech/Online|Online / Coop]] — 1-4 kişi coop planı (sonra), bugünden online'a hazır mimari
- [[Tech/Mimari|Mimari]]

## Çekirdek döngü
1. Yığından muz al (fizikli)
2. Satış yerine taşı / fırlat → para
3. Para → upgrade (taşıma kademesi, değer, otomasyon, alan)
4. Yığın gözle görülür şekilde küçülür → 1 milyar → final

## Verilen kararlar (2026-12-06)
| Konu | Karar |
|---|---|
| Kamera | 1. şahıs (FPS) |
| Satış | Muzu elle taşı / fırlat; sonra muz vakumu, konveyör, maymun ekipleri |
| Platform | PC (Steam) |
| Art | Low-poly renkli |
| Oyuncu | 1-4 coop hedef; önce tek oyunculu, online sonra |
| Harita | Tek sahil haritası, upgrade'lerle büyür |
| Maymunlar | Sadece atmosfer |
| Son | 1 milyar = final sahnesi (Petra oyuncuyu idam ettirir) + prestige ("Yeni Köle") |
| Ölçek | Muz ≈46 cm (gerçek boyun ×2,2); yığın bir **dağ**: R 60 m / zirve ≈40 m (etek 54–73 m, eğimin %94'ü ≤55° tırmanılabilir); ada düz kısım r 185 m, kıyı 215 m. Oyuncu dağın yanında karınca kadar, katman katman kazıp küçültür (2026-12-06, [[Plans/2026-12-06-dag-yigin]]) |
| Çevre asset'leri | Hazır itch.io paketleri ([[Assets/Tropikal Assetler]]); ağaç/bitki koddan üretilmez |
| Büyük yığın | Mantıksal sayı + görsel yığın; fizikli muzlar sınırlı havuz |
| Hikâye | Bananapetria ada krallığı, Muz Kralı Petra; oyuncu köle bir maymun, 1 milyar muz çukura → özgürlük vaadi; finalde Petra sözünü tutmaz ve oyuncuyu idam ettirir (eski "maymun şirketi" fikrinin yerine). Para birimi: **Muz Coin**. Mekanikler aynı, terimler [[Hikaye/Oyun Hikayesi]]'ndeki tabloya göre değişecek |
| Taşıma aleti | Kova ve el arabası kaldırıldı → **Muz Vakumu**: yığına tut muzları gerçekten içine çeker, çukura tut püskürterek boşaltır; hazne/güç/menzil skill tree'den (2026-12-08, [[Plans/2026-12-08-vakum]]) |
| Muz türleri | Normal (sarı, ×1) · **Ham / yeşil** (%12, yığında yamalar hâlinde, ×0,5) · **Altın** (1/5.000, ×500, altın parıltı) · **Zümrüt** (1/100.000, ×10.000, ayrı köşeli kristal mesh, hafif yeşil parıltı). Tür yığında muz başına tohumdan gelir (gördüğün = aldığın); fizikli muz, vakum haznesi ve satış boyunca taşınır; otomasyon sayı bazlı olduğu için ortalama değerle (≈×1,14) satar. Ezik muz yok (2026-12-09, [[Design/Oynanis#Muz çeşitleri]]) |
| Otomasyon | Sayı bazlı sabit tesisler (konveyör / maymun ekibi / top / boru) yerine **oyuncunun kurduğu, görünür** otomasyon: 1 m grid'li yapı modu (B), Cartoon 3D Factory bantları, muzları yığından alıp banda koyan **3 tier'lı maymun işçi** (yardımcı maymun yürüyerek taşır → büyücü maymun büyü kitabıyla çoklu → altın eldivenli ultra maymun, büyücünün 3 katı; E ile yerinde yükseltme). Bant başta yavaş, Bant Yağı ile hızlanır; çukura **çukur girişlerinden** bağlanır. Muz bantta tek tek akar, çukura düşen satılır; ekonomi ileride muz soyma/işleme makineleriyle dengelenecek (2026-12-09, [[Plans/2026-12-09-buyu-kitabi-otomasyon]]) |
| Çukurun sırrı | Petra'nın gizli muz imparatorluğu: çukur bir boru hattına açılır, muzlar gizlice dünyaya satılır; geç kademeler (konveyör, top, gemi) ipuçlarını taşır |

## Açık sorular
- [ ] Hikâye açık soruları (idam sahnesi, gizli isyan sonu): [[Hikaye/Oyun Hikayesi]]
- [x] ~~Muz türleri genişletilsin mi~~ → normal / ham / altın / zümrüt (2026-12-09, yukarıdaki tablo)
- Diğerleri ilgili dokümanların sonunda.
