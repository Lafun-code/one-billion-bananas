# Oynanış (Gameplay)

> Bağlantılar: [[Design/GDD]] · [[Design/Art Design]] · [[Tech/Optimizasyon]] · [[Tech/Online]]

## Konsept
Ada krallığı **Bananapetria**'ya köle olarak getirilmiş bir **maymunsun**. Kibirli **Muz Kralı Petra**, sahildeki **1.000.000.000 muzluk dev yığının** tamamı **Kraliyet Çukuru**'na atılınca özgür kalacağını vaat ediyor; nedenini kimse bilmiyor ([[Hikaye/Oyun Hikayesi]]). Muzları çukura taşıyıp atıyorsun; çukur her muz için ödeme yapıyor ve bununla upgrade ağacından yeni aletler, otomasyon ve tesisler alıyorsun. Hedef: **1 milyar muzun hepsini çukura atmak**.

> **Terim notu (2026-12-06):** Aşağıdaki bölümler henüz eski "şirket" diliyle yazılı; mekanikler aynı. Karşılıklar: satış tezgâhı → Kraliyet Çukuru, para → **Muz Coin**, Şirket Terminali → Kraliyet Ambarı, "satılan muz" → "çukura atılan". Tablo: [[Hikaye/Oyun Hikayesi#Ekonomi ve hikâye uyumu]].

- **Kamera:** 1. şahıs (FPS)
- **Oyuncu:** 1–4 kişi coop (online sonra — bkz. [[Tech/Online]]); önce tek oyunculu
- **Platform:** PC (Steam), klavye-fare; gamepad sonra
- **Harita:** Tek sahil haritası; upgrade'lerle alan büyür, tesisler eklenir
- **Maymunlar:** Oyuncu da bir maymun; diğer köle maymunlar ve muhafızlar atmosfer — dolaşır, tepki verir, mekanik yükü yok
- **Uzun vade:** 1 milyar = final sahnesi → prestige ile yeniden başla

## Oyunun hissi (sütunlar)
1. **Elle yapılan iş tatmini** — başta tek tek muz taşımak bilerek yavaş ve fiziksel; her upgrade bu zahmeti hissedilir şekilde azaltır.
2. **Sayının büyümesi** — "1 → 1.000 → 1.000.000 → 1.000.000.000" tırmanışı oyunun omurgası. Yığının gözle görülür şekilde küçülmesi ödül.
3. **Absürt krallık mizahı** — kendini çok önemli sanan Muz Kralı Petra, saçma fermanlar, her yerde Petra portresi, propaganda posterleri ("Çukur mutluluktur!"), uyuklayan muhafızlar.
4. **Coop kaosu** — muz fırlatmak, birbirine çarpmak, aynı el arabasını itmek eğlenceli olmalı.

## Çekirdek döngü
```
Yığından muz al → satış yerine taşı/fırlat → para kazan
      ↑                                        ↓
  daha hızlı/çok taşı  ←  upgrade satın al  ←  para
```
Saniye-saniye: muz kap, koş, at, sayaç tıkır tıkır artsın.
Dakika-dakika: bir sonraki upgrade için para biriktir.
Saat-saat: yeni taşıma kademesi / otomasyon / alan aç; yığının bir "aşama" küçüldüğünü gör.

## İki ana eksen
Oyunda iki ayrı şeyi büyütüyorsun — upgrade ağacı bu ikisini dengeler:

| Eksen | Ne demek | Neyi etkiler |
|---|---|---|
| **Akış (muz/sn)** | Saniyede kaç muz satılıyor | 1 milyar hedefine ne kadar hızlı yaklaştığın |
| **Değer ($/muz)** | Bir muzun satış fiyatı | Ne kadar hızlı upgrade alabildiğin |

Hedef **satılan muz sayısıdır**, para değil. Para sadece akışı büyütmek için araç. Bu yüzden "değer" upgrade'leri tek başına oyunu bitirmez; ikisi birlikte alınmalı.

## Kontroller (öneri)
| Tuş | Eylem |
|---|---|
| WASD / Shift / Space | Hareket / koş / zıpla |
| Sol tık | Muz kap; basılı tut → fırlatma gücü dolar, bırak → fırlat |
| Sağ tık | Elindekini nazikçe bırak |
| E | Etkileşim (el arabası tut, makineyi çalıştır, upgrade terminali) |
| 1–4 / tekerlek | Alet değiştir (el, kova, ...) |
| Tab | Upgrade ağacı (kısayol; asıl erişim terminalden) |

## Muz yığını
- Sahilin ortasında dev, dağ gibi bir yığın. Mantıksal olarak bir **sayıdır** (1.000.000.000'dan geri sayar); görsel olarak aşamalı küçülen bir yığın modeli + yüzeyinde fizikli olmayan muzlar. Detay: [[Tech/Optimizasyon]].
- Yığından muz almak = sayaçtan düşmek + elde fizikli bir muz belirmesi.
- **Görsel aşamalar** (öneri): %100, %90, %75, %50, %25, %10, %1, son muz. Her aşama geçişinde küçük bir kutlama (maymunlar alkışlar, konfeti).
- **Son muz:** yığının tepesinde tek bir muz kalır — final sahnesinin tetikleyicisi.

## Satış yeri
- **Satış Tezgâhı** (başlangıç): kumun üstünde ahşap tezgâh + büyük bir sepet/kutu. Kutuya giren her muz anında satılır, üstünde "+$" efekti çıkar. Maymun kasiyer arkada oturur, sadece atmosfer.
- **Fırlatma:** muzu kutuya uzaktan atmak mümkün; isabetli atış küçük bonus (öneri: +%10, combo ile artar — "Muz Basketbolu").
- Kutuya girmeyen muzlar yerde kalır, tekrar alınabilir. Denize düşen muz kaybolur (hafif ceza, komik ses).
- İleride yeni satış noktaları: konveyör ucu, iskele/tekne, muz topu hedefi.

## İlerleme: taşıma kademeleri
Akışı büyüten asıl merdiven. Her kademe yaklaşık **10 kat** sıçrama; 1 milyara giden yol bu.

| # | Kademe | Nasıl çalışır | Yaklaşık akış |
|---|---|---|---|
| 1 | **Çıplak el** | Tek muz taşı/fırlat | ~0,5 muz/sn |
| 2 | **Avuç / kucak** | Aynı anda 5 muz | ~3/sn |
| 3 | **Kova** | 50 muz; kovayı kutuya boşalt | ~25/sn |
| 4 | **El arabası** | 500 muz; it, satış rampasına devir (coop'ta 2 kişi daha hızlı) | ~200/sn |
| 5 | **Konveyör bandı** | Yığından tezgâha sürekli akış; oyuncu besler/hızlandırır | ~2.000/sn |
| 6 | **Maymun işçi ekibi** | Satın alınan otomasyon ekipleri; görselde maymunlar taşır | ~20.000/sn |
| 7 | **Muz topu** | Yığından sahildeki gemiye muz fırlatan dev top | ~200.000/sn |
| 8 | **Muz boru hattı / kargo gemisi** | Final tesis; yığını eritir | ~2.000.000/sn |

Notlar:
- Rakamlar **taslak**; denge ilk prototipte ayarlanacak. Hedef toplam süre aşağıda.
- 5. kademeden sonra oyuncu "taşıyıcı" olmaktan çıkıp "yönetici" olur: makineleri tamir eder, besler, darboğazları açar (ör. konveyör tıkanır, el ile düzeltilir).
- Eski kademeler değersizleşmez: elle taşıma her zaman küçük bir **"çalışkan çalışan" çarpanı** verir (oyuncu aktifken otomasyon +%X), böylece AFK durmak yerine oynamak ödüllenir.

## Upgrade ağacı
Fiziksel erişim: sahildeki **Şirket Terminali** (maymun logolu eski bir bilgisayar kulübesi). Tab ile kısayol. Coop'ta herkes ortak cüzdandan alabilir.

Dallar:
- **Taşıma** — yukarıdaki kademeler + kapasite artışları (kova 50→75→100...)
- **Çalışan** — koşma hızı, zıplama, fırlatma gücü/menzili, stamina
- **Değer** — muz fiyatı: "Olgunlaştırma", "Pazarlama kampanyası", "Fiyonklu ambalaj", "Premium muz" vb. çarpanlar
- **Otomasyon** — konveyör hızı, maymun ekip sayısı/hızı, muz topu atış hızı
- **Tesis / Alan** — haritayı büyütür: iskele, paketleme barakası, top platformu, gemi limanı. Yeni tesis = yeni kademe için yer.
- **Şans** — altın muz şansı, isabet combo'su, "Kahve molası" geçici hız buffı

Kurallar:
- Her düğüm 1–5 seviye; maliyet her seviyede ~×1,5–×2 (öneri).
- Bir sonraki kademe, önceki kademenin belli seviyesini + ilgili tesisi ister.
- Veri `ScriptableObject` olarak tutulur (id, ad, maliyet eğrisi, etki, önkoşullar) — bkz. [[Tech/Mimari]].

## Muz çeşitleri
- **Normal muz** — taban değer.
- **Altın muz** — nadir (öneri: 1/1000), ×100 değer, parlar ve ses çıkarır; coop'ta "kim kapacak" anı.
- **Ezik muz** — çok sert fırlatılan/ezilen muz ×0,5 değer (hafif ceza, komik).
- (Sonra) **Yeşil / aşırı olgun** — değer çarpanları, olgunlaştırma upgrade'i ile anlamlanır.

## Harita: sahil
Tek harita, başlangıçta küçük; **Tesis** upgrade'leri ile kademeli açılır.

```
            [ deniz ]
   ~~~~~~~~~~~~~~~~~~~~~~~~~~~~
   (iskele/gemi — geç oyun)
        [muz topu platformu]
 palmiyeler   ┌────────┐   muz ağaçları
   [terminal] │  YIĞIN │   [paketleme barakası]
              └────────┘
     [satış tezgâhı]  [konveyör hattı]
   ------ kum ------------------------
   [şirket kapısı / maymun ofis kulübesi]
```
- Başlangıç: yığın, satış tezgâhı, terminal, birkaç palmiye ve muz ağacı. Görünmez sınırlar yerine bambu çit / "İnşaat alanı – Maymun İzni Gerekli" tabelaları.
- Muz ağaçları dekor; (sonra) küçük bonus muz verebilir.
- Atmosfer maymunları: tezgâhta kasiyer, şemsiye altında müdür, ağaçlarda dolaşanlar; satışa ve kutlamalara tepki verirler.

## Süre ve tempo hedefi (taslak)
| Dönem | Süre (tek oyuncu) | Ne olur |
|---|---|---|
| İlk 10 dk | 0–10 dk | El → kucak → kova; ilk 1.000 muz |
| Erken | ~1 saat | El arabası, ilk tesis, 100.000 muz |
| Orta | ~3–4 saat | Konveyör + maymun ekipleri, ~10 milyon |
| Geç | ~6–8 saat | Muz topu, gemi, ~1 milyar → **final** |

Coop'ta süre kısalır (ortak cüzdan, paralel taşıma), ama maliyetler oyuncu sayısıyla hafif ölçeklenebilir (öneri, açık soru).

## Final ve prestige
- **Hikâye notu:** final sahnesi çukurun sırrını açar: çukur Petra'nın gizli boru hattına açılıyor, muzlar onun kargo gemileriyle dünyaya satılıyor (karar 2026-12-06). Geç kademelerin tesisleri (boru hattı / kargo gemisi) bu ipucunu oyun boyunca taşır.
- **Final (karar 2026-12-06):** son muz çukura düşünce yığının yeri boş kum kalır; sır açığa çıkar, **Petra sözünü tutmaz ve oyuncuyu idam ettirir** (öneri: oyuncu da çukura atılır). Ardından istatistik ekranı (toplam süre, en çok fırlatılan muz, altın muz sayısı...). Eski "maymun CEO + Ayın Muzcusu plaketi" sonu iptal.
- **Prestige notu:** aşağıdaki "Terfi" ölen oyuncuyla çelişiyor; öneri "Yeni Köle" + "Efsane" çarpanı: [[Hikaye/Oyun Hikayesi#Final ve prestige]].
- **Prestige — "Terfi":** yeni bir sahil vardiyası başlar, yığın yeniden 1 milyar. Kazanılan **Şirket Hissesi** kalıcı çarpan verir (ör. +%25 akış veya değer, seçmeli). Bir sonraki tur daha hızlı biter (hedef: 2. tur ~%50 süre).
- Prestige'de kozmetik ödüller: üniforma renkleri, şapkalar, el modeli skin'leri.

## Kayıt
- Otomatik kayıt (ör. her 60 sn + upgrade alımında + çıkışta).
- Kaydedilen: kalan muz, para, upgrade seviyeleri, açık tesisler, prestige verisi, istatistikler. Fizikli muzlar kaydedilmez.
- Coop'ta kayıt host'ta — bkz. [[Tech/Online]].

## İlk prototip (dikey dilim) kapsamı
1. FPS karakter (hareket, kap/bırak/fırlat)
2. Yığın sayacı + basit görsel yığın + yığından fizikli muz alma
3. Satış kutusu → para + HUD (para, kalan muz)
4. Terminal + 5–6 upgrade (kucak, kova, fiyat ×2, koşma hızı)
5. Kova kademesi
→ "İlk 10 dakika eğlenceli mi?" sorusunu cevaplamak yeterli.

## Açık sorular
- [x] ~~Şirketin adı~~ → hikâye değişti: Bananapetria krallığı ([[Hikaye/Oyun Hikayesi]])
- [ ] Coop'ta maliyetler oyuncu sayısıyla ölçeklensin mi?
- [ ] Gece/gündüz döngüsü (sadece görsel) olsun mu?
- [ ] Oyuncunun düşüp kalkması / stamina gibi ceza mekanikleri olsun mu, yoksa tamamen rahat mı?
- [ ] Altın muz dışında özel olaylar (fırtına, muz yağmuru, maymun denetimi) olsun mu?
