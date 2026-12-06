# Oyun Hikâyesi — Bananapetria

> Bağlantılar: [[Home]] · [[Design/GDD]] · [[Design/Oynanis]] · [[Design/Art Design]]
> Durum: taslak v0.1 (2026-12-06). **Öneri** yazan maddeler henüz karar değil; seçilince "Kararlar" tablosuna taşınır.

## Ham fikir
> Bir ada krallığı olan Bananapetria'da buranın Muz Kralı olan kibirli Petra'ya hizmet etmesi için maymun köle olarak adaya getiriliyoruz. Bize sebebini bilmediğimiz bir nedenden ötürü muzları çukura atmamız karşılığında özgürlüğümüzü vaat ediyorlar.

## Özet (tek paragraf)
**Bananapetria**, kibirli **Muz Kralı Petra**'nın yönettiği bir ada krallığı. Oyuncu, başka adalardan toplanıp gemiyle getirilen maymunlardan biri. Kraliyet fermanı açık: sahildeki **1.000.000.000 muzluk yığının tamamı Kraliyet Çukuru'na atılınca** maymunlar özgür. Neden çukur? Kimse bilmiyor, Petra da sorulmasından hiç hoşlanmıyor. Oyun boyunca muzları çukura taşırken bu sırrın ipuçları birikir; son muz çukura düştüğünde sır açığa çıkar.

## Kararlar
| Konu | Karar |
|---|---|
| Dünya | Bananapetria ada krallığı (tek sahil haritası aynı kalır) |
| Kötü karakter | Muz Kralı Petra (kibirli) |
| Oyuncu | Adaya getirilmiş bir maymun; co-op'ta 1-4 maymun |
| Hedef | 1 milyar muzu çukura atmak → özgürlük |
| Gizem | Muzların neden çukura atıldığı bilinmiyor |
| Çukurun sırrı | **Petra'nın gizli muz imparatorluğu** (karar 2026-12-06): çukur yeraltı boru hattına açılır, Petra muzları gizlice dünyaya satar |
| Oyuncunun statüsü | **Köle** (karar 2026-12-06); oyun içinde de bu kelime kullanılır |
| Para birimi | **Muz Coin** (karar 2026-12-06): çukura atılan her muz için ödenir |
| Final | **Petra sözünü tutmaz; muhafızlar oyuncuyu çukura atar** (karar 2026-12-06) |
| Petra'nın yeri | İş alanında, çukurun yanında tahtında; altın taç, iki muhafız |
| Prestige | **"Yeni Köle"** (karar 2026-12-06): yeni gemi yeni bir maymun getirir, önceki kölenin efsanesi kalıcı "Efsane" çarpanı verir |

## Karakterler
- **Oyuncu.** Adı yok, numarası var (öneri: yakasında "No. 1.000.000.001" gibi şaka bir numara). Co-op'ta her maymunun rengi farklı ([[Design/Art Design]] §3 oyuncu renkleri aynen kullanılabilir).
- **Muz Kralı Petra.** Kibirli, sesi yüksek, kendini çok önemli sanan bir hükümdar. **İş alanında, çukurun yanındaki yüksek platformda tahtında oturur; başında altın taç, iki yanında iki muhafız** (karar 2026-12-06). Oyuncu onu her an görebilir; Petra başını çevirip oyuncuyu izler ve yorum yapar. **Öneri:** Petra da bir maymun olsun (ör. renkli yüzlü bir babun; dev taç, abartılı pelerin). Böylece "maymunların maymuna hizmeti" mizahı oluşur ve mevcut maymun rig'i yeniden kullanılabilir.
- **Ustabaşı (öneri adı: "Kabuk").** Eski "Patron/şef maymun" rolü. Görev verir, aletleri satar, Petra'nın emirlerini abartılı bir ciddiyetle iletir. Oyuncuya en yakın NPC.
- **Diğer köle maymunlar.** Atmosfer: çalışır, söylenir, aşama geçişlerinde sevinir, söylentileri fısıldar ("Çukurun dibinde bir şey varmış…").
- **Kraliyet muhafızları (öneri).** Tembel, uyuklayan, muzlarla rüşvet alan bekçiler. Tehdit değil, mizah unsuru.

## Ton
**Karar (2026-12-06):** oyuncu bir **köle**; kelime oyun içinde de kullanılır. Final karanlık: Petra sözünü tutmaz.
- Görsel dil yine "sıcak ve neşeli" ([[Design/Art Design]] §2). Karanlık olan hikâyenin kendisi; bu zıtlık (neşeli ada, kibirli ve zalim kral) mizahın kaynağı.
- Öneri: oyun boyunca kırbaç/işkence gösterilmez; baskıyı Petra'nın kibri, saçma fermanlar ve propaganda posterleri ("Çukur mutluluktur!") taşır. Karanlık an yalnızca finalde gelir, böylece daha sert vurur.
- Mağaza sayfası için not: "köle" ve idam teması yaş derecelendirmesini ve açıklama metnini etkileyebilir; çıkıştan önce kontrol edilmeli.

## Ekonomi ve hikâye uyumu
Mevcut döngü *muz sat → para → upgrade*. Yeni hikâyede muzlar satılmıyor, çukura atılıyor. **Karar (A):** çukur ödeme yapar. Çukura düşen her muz için Kraliyet Hazinesi **Muz Coin** öder. Coin'lerle Ustabaşı'nın ambarından alet alınır. Yani maymunlar, kendi zincirlerini kendileri satın alıyor (ironik mizah).
- Kodda ve mekanikte değişiklik yok, sadece isimler değişir:

| Şu an | Hikâyede |
|---|---|
| Satış tezgâhı / kutusu | **Kraliyet Çukuru** (önünde tahta rampa ve muhafız kulübesi) |
| Para ($) | **Muz Coin** (ikon: taçlı muz sikkesi) |
| "Satılan muz" | **"Çukura atılan"** |
| Şirket Terminali | **Kraliyet Ambarı** (Ustabaşı'nın tezgâhı) |
| Prestige "Terfi" / Şirket Hissesi | **"Yeni Köle"** / **Efsane** puanı |

Alternatif **(B):** para hiç yok; aletler aşama ödülü olarak verilir. Bu, upgrade ağacını ve tüm ekonomiyi değiştirir, önermiyorum.

## Çukurun sırrı
**Karar (2026-12-06): seçenek 1.** Diğerleri kayıt için duruyor.

1. **Petra'nın gizli muz imparatorluğu (SEÇİLDİ).** Çukur aslında bir yeraltı boru hattına açılıyor. Petra muzları gizlice dünyaya satıp servet yapıyor; maymunların bedava emeği onun hazinesi. Oynanış'taki geç kademelerle (konveyör, muz topu, **kargo gemisi / boru hattı**) çok iyi örtüşür: oyuncu ilerledikçe tesisler ipucu verir. Final: köle gerçeği öğrenir; Petra bunu bildiği için sözünü tutmaz (bkz. Final).
2. **Uyuyan dev.** Çukurun dibinde uyuyan dev bir yaratık var; Petra onu muzla doyuruyor ki uyanmasın. Son muzla yaratık tok ve mutlu uyanır, Petra'yı kovalar. Daha masalsı ve komik, ama mekaniklere bağı zayıf.
3. **Batan ada.** 1 milyar muz adayı batırıyor, çukur bir tahliye deliği. Petra bunu kibrinden saklıyor. İyi bir "aşama = ada yükseliyor" görseli verir, ama harita teknik olarak değişmeli.

## Hikâye akışı (karar 2026-12-06)
Hikâye, oyuncunun muzları çukura attıkça ilerler. İki tetikleyici var: **yığın aşamaları** (`PileStages`, %90 … son muz) ve **yeni kademe açılışları** (kova, el arabası, konveyör, maymun ekipleri, muz topu, boru hattı). Her anda: Petra'nın tahtından kısa, altyazılı bir lafı + çevrede bir değişiklik. Kontrol oyuncudan hiç alınmaz (final hariç).

**Petra iş alanında:** Muz Kralı Petra, çukurun yanında yüksek bir platformdaki **tahtında oturur**; başında **altın taç**, iki yanında **iki muhafız**. Oyuncu her zaman onu görebilir; Petra da oyuncuyu izler, başını çevirir, yorum yapar. Ton: komik ama hafif gerçekçi (abartılı ama sahici oranlar, ciddi yüz ifadeleri, saçma sözler).

### Perde 1 — "Hoş geldin, köle" (%100 → %75; el, kova)
| Tetik | Petra / olay | Dünyada |
|---|---|---|
| Başlangıç | Gemi iner. Petra tahtından: "Bir milyar muz. Hepsi o çukura. Bitince özgürsün. Kral sözü!" Ustabaşı ilk muzu eline verir. | Muhafızlar sırıtır. |
| İlk muz çukura | Petra alkışlar: "Bir! Kalan… çok." | Çukurdan derinden bir "tak-tak" makine sesi. |
| Kova açılır | "Kova mı? Lüks. Peki." | Ustabaşı kovayı fırlatıp verir. |
| %90 | "Fena değil, tembel." | Makine sesi belirginleşir; çukurun kenarı titrer. |

### Perde 2 — "Çukurun sesi" (%75 → %25; el arabası, konveyör)
| Tetik | Petra / olay | Dünyada |
|---|---|---|
| %75 | Petra gözünü ufka diker, gülümser. | Ufukta Petra bayraklı ilk **kargo gemisi** belirir. |
| El arabası açılır | "Tekerlek! Atalarımız tekerleği icat ettiğinde…" (muhafızlar uyur) | — |
| %50 | Bir köle maymun çukura düşer, çığlığı uzakta yankılanır, sonra sessizlik. Petra: "Kaza. Çalışmaya devam." | Maymunlar fısıldaşmaya başlar (konuşma baloncukları). |
| Konveyör açılır | "Makineler! Daha hızlı, daha… sadık." | Konveyörün ucu çukura değil, **çukurun yanındaki gizli kapağa** iner. |
| %25 | Çukur kenarında taçlı bir muz kasası bulunur: "İHRACAT MALIDIR — PETRA A.Ş." Petra öksürür: "Eski kasa." | Gemi sayısı artar. |

### Perde 3 — "Kralın ticareti" (%25 → son muz; maymun ekipleri, muz topu, boru hattı)
| Tetik | Petra / olay | Dünyada |
|---|---|---|
| Maymun ekipleri | "Daha çok köle, daha çok… mutluluk." | Yeni gemilerle yeni maymunlar gelir. |
| %10 | Petra telaşlanır, fermanı "yeniden yorumlamaya" başlar: "Bir milyar… *net* bir milyar demiştim." | Muhafızlar oyuncuya daha yakın durur. |
| Muz topu | Top, muzları doğrudan ufuktaki gemilere fırlatır — artık gizlenemiyor. Petra: "Bu… pazarlama." | Gemiler muzlarla dolar. |
| Boru hattı | Çukurun altındaki boru hattı görünür hâle gelir; muzlar oradan gemilere akar. | Çukurun dibinde ışıklar. |
| %1 | Muhafızlardan biri oyuncuya kaş göz eder, diğeri kılıcını parlatır. | Maymunlar sessizleşir. |
| Son muz | Herkes susar. Son muz yığının tepesinde parlar. Petra ayağa kalkar. | Müzik kesilir. |

### Final — idam: oyuncu çukura atılır (karar 2026-12-06)
1. Oyuncu son muzu çukura atar. Boru hattının sesi durur.
2. Petra tahtından yavaşça alkışlar: "Bir milyar. Tebrikler." Oyuncu özgürlüğünü ister.
3. Petra: "Özgürlük mü? Sırrımı bilen kimse bu adadan çıkamaz. Muhafızlar!"
4. **Kontrol alınır.** İki muhafız oyuncuyu kollarından tutar, çukurun kenarına taşır.
5. Petra: "Bir milyar birinci muz." Oyuncu çukura atılır.
6. Kamera düşer: boru hattından aşağı kayar, muzların akıp gittiği kargo gemilerini görür, ekran kararır. Kan yok.
7. Siyah ekranda: **"1.000.000.000 muz. 1 köle."** → istatistik ekranı.
8. Uzaktan gemi düdüğü → **Yeni Köle** (prestige).

### Petra'nın lafları (bark listesi, öneri)
Kısa, tekrar etmeyen, olaylara bağlı: muz çukura girince ("Güzel."), ıska ("Kör müsün?"), altın muz ("O benim!"), yere düşen muz ("İsraf!"), uzun süre boş durma ("Muzlar kendini atmıyor."), oyuncu tahta bakınca ("Ne bakıyorsun?"). Ses: anlamsız kibirli "maymunca" mırıltı + altyazı.

## Nasıl anlatılır (FPS, az metin)
- **Ara sahne yok ya da çok kısa.** Hikâye oyuncunun elinden kontrolü almaz; duyurular oynarken altyazıyla gelir.
- **Çevresel anlatım:** Petra posterleri, heykeller, fermanlar, çukur başındaki tabelalar, köle maymunların konuşma baloncukları ([[Design/Art Design]] §8 tepki sistemi).
- **Ses:** Petra için anlamsız ama kibirli bir "maymunca" mırıltı + altyazı (seslendirme maliyeti yok).

## Etkilediği dokümanlar
- [[Design/GDD]]: fikir cümlesi ve kararlar tablosu güncellendi.
- [[Design/Oynanis]]: konsept, mizah sütunu ve terim notu güncellendi; mekanikler aynı.
- [[Design/Art Design]]: özet, marka ve karakter bölümlerine hikâye notu eklendi.
- Kod: değişiklik yok. UI metinlerinin ("Satılan", "$") yeni terimlere geçmesi ayrı bir iş.

## Açık sorular
- [x] Ton → "köle"
- [x] Para birimi → Muz Coin (öneri A: çukur ödeme yapar)
- [x] Çukurun sırrı → 1: Petra'nın gizli muz imparatorluğu
- [x] Final → Petra sözünü tutmaz, köleyi idam ettirir
- [x] İdam → oyuncu muhafızlarca çukura atılır
- [ ] Petra ne? (maymun / babun / başka bir hayvan / insan)
- [x] Prestige → "Yeni Köle" + "Efsane" çarpanı
- [ ] Birkaç turdan sonra gizli bir isyan / iyi son açılsın mı?
