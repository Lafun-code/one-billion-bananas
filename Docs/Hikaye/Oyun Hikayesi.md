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

## Karakterler
- **Oyuncu.** Adı yok, numarası var (öneri: yakasında "No. 1.000.000.001" gibi şaka bir numara). Co-op'ta her maymunun rengi farklı ([[Design/Art Design]] §3 oyuncu renkleri aynen kullanılabilir).
- **Muz Kralı Petra.** Kibirli, sesi yüksek, kendini çok önemli sanan bir hükümdar. Her yerde portresi ve heykeli var. Oyuncu onu çoğunlukla uzaktan görür (saray balkonu, devasa portreler, megafon duyuruları). **Öneri:** Petra da bir maymun olsun (ör. renkli yüzlü bir babun; dev taç, abartılı pelerin). Böylece "maymunların maymuna hizmeti" mizahı oluşur ve mevcut maymun rig'i yeniden kullanılabilir.
- **Ustabaşı (öneri adı: "Kabuk").** Eski "Patron/şef maymun" rolü. Görev verir, aletleri satar, Petra'nın emirlerini abartılı bir ciddiyetle iletir. Oyuncuya en yakın NPC.
- **Diğer tutsak maymunlar.** Atmosfer: çalışır, söylenir, aşama geçişlerinde sevinir, söylentileri fısıldar ("Çukurun dibinde bir şey varmış…").
- **Kraliyet muhafızları (öneri).** Tembel, uyuklayan, muzlarla rüşvet alan bekçiler. Tehdit değil, mizah unsuru.

## Ton: "köle" kelimesi (öneri)
Oyun neşeli, slapstick ve çocukların da oynayabileceği bir dilde ([[Design/Art Design]] §2 "Sıcak ve neşeli"). "Köle" kelimesi mağaza sayfasında ve oyun içinde ağır durabilir. Önerim:
- Oyun içinde **"tutsak işçi"** ya da bürokratik bir şaka olarak **"Kraliyet Mecburi Muz Hizmeti"** demek. Pati izli bir "sözleşme" ile başlamak.
- Kırbaç, ceza ya da acı yok. Baskıyı Petra'nın kibri, saçma fermanlar ve propaganda posterleri ("Çukur mutluluktur!") taşısın.

## Ekonomi ve hikâye uyumu
Mevcut döngü *muz sat → para → upgrade*. Yeni hikâyede muzlar satılmıyor, çukura atılıyor. **Öneri (A):** çukur ödeme yapar. Çukura düşen her muz için Kraliyet Hazinesi bir **"Muz Fişi"** basar. Fişlerle Ustabaşı'nın ambarından alet alınır. Yani maymunlar, kendi zincirlerini kendileri satın alıyor (ironik mizah).
- Kodda ve mekanikte değişiklik yok, sadece isimler değişir:

| Şu an | Hikâyede |
|---|---|
| Satış tezgâhı / kutusu | **Kraliyet Çukuru** (önünde tahta rampa ve muhafız kulübesi) |
| Para ($) | **Muz Fişi** (ikon: taçlı fiş) |
| "Satılan muz" | **"Çukura atılan"** |
| Şirket Terminali | **Kraliyet Ambarı** (Ustabaşı'nın tezgâhı) |
| Prestige "Terfi" / Şirket Hissesi | Bkz. Final ve prestige |

Alternatif **(B):** para hiç yok; aletler aşama ödülü olarak verilir. Bu, upgrade ağacını ve tüm ekonomiyi değiştirir, önermiyorum.

## Çukurun sırrı
**Karar (2026-12-06): seçenek 1.** Diğerleri kayıt için duruyor.

1. **Petra'nın gizli muz imparatorluğu (SEÇİLDİ).** Çukur aslında bir yeraltı boru hattına açılıyor. Petra muzları gizlice dünyaya satıp servet yapıyor; maymunların bedava emeği onun hazinesi. Oynanış'taki geç kademelerle (konveyör, muz topu, **kargo gemisi / boru hattı**) çok iyi örtüşür: oyuncu ilerledikçe tesisler ipucu verir. Final: maymunlar gerçeği öğrenir, Petra'yı tahtından indirir ya da şirketi devralır.
2. **Uyuyan dev.** Çukurun dibinde uyuyan dev bir yaratık var; Petra onu muzla doyuruyor ki uyanmasın. Son muzla yaratık tok ve mutlu uyanır, Petra'yı kovalar. Daha masalsı ve komik, ama mekaniklere bağı zayıf.
3. **Batan ada.** 1 milyar muz adayı batırıyor, çukur bir tahliye deliği. Petra bunu kibrinden saklıyor. İyi bir "aşama = ada yükseliyor" görseli verir, ama harita teknik olarak değişmeli.

## Aşamalarla anlatım (yeni yığın aşamaları sistemiyle)
Yığın aşamaları ([[Tech/Optimizasyon]] L1, `PileStages`) zaten bir kutlama anı üretiyor. **Öneri:** her aşama bir hikâye anı olsun. Kısa, altyazılı bir Petra duyurusu ve çevrede küçük bir değişiklik. İpuçları seçilen sırra (boru hattı + gizli ihracat) doğru birikir:

| Aşama | Hikâye anı |
|---|---|
| %100 | Gemi iner, Petra balkondan fermanı okur, Ustabaşı ilk muzu eline verir. |
| %90 | Petra: "Fena değil, tembeller!" Çukurdan uzak bir makine uğultusu duyulur. |
| %75 | Ufukta Petra'nın bayraklı kargo gemileri belirir. |
| %50 | Bir tutsak maymun çukura düşer ve kaybolur; söylentiler başlar. |
| %25 | Çukur kenarında taçlı muz kasası bulunur ("İhracat malıdır"). |
| %10 | Petra telaşlanır, fermanın süresini uzatmaya çalışır. |
| %1 | Muhafızlar taraf değiştirir, maymunlar fısıldaşır. |
| Son muz | Herkes susar; son muz yığının tepesinde parlıyor. |
| Bitti | Sır açığa çıkar → final sahnesi. |

## Final ve prestige (öneri)
- **Final:** son muz çukura düşer; çukurun altındaki boru hattı ve Petra'nın kargo gemileri açığa çıkar, maymunlar gerçeği öğrenir ve özgür kalır. Açık: Petra'nın sonu (tahttan inme / kaçış / maymunların işi devralması). Kısa komik sahne + istatistik ekranı ([[Design/Oynanis]] "Final ve prestige").
- **Prestige "Terfi" yerine "Kurtarıcı":** özgür kalan oyuncu, Petra'nın başka bir adasındaki maymunları kurtarmak için geri döner. Yeni adada yığın yine 1 milyar. Kazanılan kalıcı çarpanın adı **"Özgür Maymun Dayanışması"** gibi bir şey olabilir. Her tur, haritada yeni bir ada ve yeni bir Petra fermanı demek.

## Nasıl anlatılır (FPS, az metin)
- **Ara sahne yok ya da çok kısa.** Hikâye oyuncunun elinden kontrolü almaz; duyurular oynarken altyazıyla gelir.
- **Çevresel anlatım:** Petra posterleri, heykeller, fermanlar, çukur başındaki tabelalar, tutsak maymunların konuşma baloncukları ([[Design/Art Design]] §8 tepki sistemi).
- **Ses:** Petra için anlamsız ama kibirli bir "maymunca" mırıltı + altyazı (seslendirme maliyeti yok).

## Etkilediği dokümanlar
- [[Design/GDD]]: fikir cümlesi ve kararlar tablosu güncellendi.
- [[Design/Oynanis]]: konsept, mizah sütunu ve terim notu güncellendi; mekanikler aynı.
- [[Design/Art Design]]: özet, marka ve karakter bölümlerine hikâye notu eklendi.
- Kod: değişiklik yok. UI metinlerinin ("Satılan", "$") yeni terimlere geçmesi ayrı bir iş.

## Açık sorular
- [ ] "Köle" mi, "tutsak işçi" mi, "Kraliyet Mecburi Muz Hizmeti" mi?
- [ ] Para birimi: "Muz Fişi" mi, başka bir ad mı? (Öneri A kabul mü?)
- [x] Çukurun sırrı → 1: Petra'nın gizli muz imparatorluğu
- [ ] Finalde Petra'ya ne olur? (tahttan iner / gemiyle kaçar / maymunlar ticareti devralır)
- [ ] Petra ne? (maymun / babun / başka bir hayvan / insan)
- [ ] Prestige "Kurtarıcı" yaklaşımı uygun mu?
