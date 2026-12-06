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
| Final | **Petra sözünü tutmaz ve bizi idam ettirir** (karar 2026-12-06) |
| Prestige | **"Yeni Köle"** (karar 2026-12-06): yeni gemi yeni bir maymun getirir, önceki kölenin efsanesi kalıcı "Efsane" çarpanı verir |

## Karakterler
- **Oyuncu.** Adı yok, numarası var (öneri: yakasında "No. 1.000.000.001" gibi şaka bir numara). Co-op'ta her maymunun rengi farklı ([[Design/Art Design]] §3 oyuncu renkleri aynen kullanılabilir).
- **Muz Kralı Petra.** Kibirli, sesi yüksek, kendini çok önemli sanan bir hükümdar. Her yerde portresi ve heykeli var. Oyuncu onu çoğunlukla uzaktan görür (saray balkonu, devasa portreler, megafon duyuruları). **Öneri:** Petra da bir maymun olsun (ör. renkli yüzlü bir babun; dev taç, abartılı pelerin). Böylece "maymunların maymuna hizmeti" mizahı oluşur ve mevcut maymun rig'i yeniden kullanılabilir.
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

## Aşamalarla anlatım (yeni yığın aşamaları sistemiyle)
Yığın aşamaları ([[Tech/Optimizasyon]] L1, `PileStages`) zaten bir kutlama anı üretiyor. **Öneri:** her aşama bir hikâye anı olsun. Kısa, altyazılı bir Petra duyurusu ve çevrede küçük bir değişiklik. İpuçları seçilen sırra (boru hattı + gizli ihracat) doğru birikir:

| Aşama | Hikâye anı |
|---|---|
| %100 | Gemi iner, Petra balkondan fermanı okur, Ustabaşı ilk muzu eline verir. |
| %90 | Petra: "Fena değil, tembeller!" Çukurdan uzak bir makine uğultusu duyulur. |
| %75 | Ufukta Petra'nın bayraklı kargo gemileri belirir. |
| %50 | Bir köle maymun çukura düşer ve kaybolur; söylentiler başlar. |
| %25 | Çukur kenarında taçlı muz kasası bulunur ("İhracat malıdır"). |
| %10 | Petra telaşlanır, fermanın süresini uzatmaya çalışır. |
| %1 | Muhafızlar taraf değiştirir, maymunlar fısıldaşır. |
| Son muz | Herkes susar; son muz yığının tepesinde parlıyor. |
| Bitti | Sır açığa çıkar → final sahnesi. |

## Final ve prestige
- **Final (karar 2026-12-06):** son muz çukura düşer; çukurun altındaki boru hattı ve Petra'nın kargo gemileri açığa çıkar. Köle özgürlüğünü ister, **Petra sözünü tutmaz ve onu idam ettirir** — sırrını bilen kimse kalmamalı. Ardından istatistik ekranı ([[Design/Oynanis]] "Final ve prestige").
- **Öneri (idam sahnesi):** idam, çukura atılmak olsun: 1 milyar muzu attığın çukura son olarak sen atılırsın. Kamera boru hattından aşağı kayar, ekran kararır. Sert ama oyunun kendi diliyle; kan yok.
- **Prestige "Yeni Köle" (karar 2026-12-06):** yeni bir gemi yeni bir maymun getirir, yığın yine 1 milyar. Önceki kölenin efsanesi (duvar yazıları, köle kulübesinde bir anıt, fısıldanan hikâye) kalıcı bir çarpan verir, ör. **"Efsane"** puanı. Her tur ipuçları daha erken gelir; ileride gizli bir "isyan" sonu açılabilir (açık soru). Çarpan mekaniği eski "Şirket Hissesi" ile aynı (ör. +%25 akış veya değer, seçmeli; 2. tur ~%50 süre).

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
- [ ] İdam nasıl gösterilir? (öneri: oyuncu çukura atılır)
- [ ] Petra ne? (maymun / babun / başka bir hayvan / insan)
- [x] Prestige → "Yeni Köle" + "Efsane" çarpanı
- [ ] Birkaç turdan sonra gizli bir isyan / iyi son açılsın mı?
