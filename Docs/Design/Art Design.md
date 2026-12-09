# Art Design — 1 Billion Bananas

> Bağlantılar: [[Home]] · [[Design/GDD]] · [[Design/Oynanis]] · [[Tech/Optimizasyon]] · [[Tech/Mimari]]
> Durum: taslak v0.1. Kararlar netleştikçe burası güncellenir, ilerleme [[Devlog/2026-12-06|Devlog]]'a yazılır.

## 1. Özet
Tropik ada krallığı Bananapetria'da, Muz Kralı Petra'nın tutsağı bir maymun olarak muzları Kraliyet Çukuru'na taşıyoruz ([[Hikaye/Oyun Hikayesi]]; eski "maymun şirketi" fikrinin yerine). Oyuncunun önünde 1 milyar muzluk dev bir yığın var. Görsel dil: **low-poly, canlı renkli, düz (flat) renkler, hafif toon gölgeleme**. Ana kısıt: **binlerce fizikli muz** ekranda ucuza çizilebilmeli ([[Tech/Optimizasyon]]).

## 2. Stil sütunları
1. **Okunabilirlik > detay.** Muz, para, tezgah, upgrade noktaları 20 m'den bile tanınmalı. Silüet önce, doku sonra.
2. **Sıcak ve neşeli.** Doygun ama kirli olmayan renkler; keyifli, komik, baskısız bir ton.
3. **Ucuz ve tutarlı.** Tek renk paleti, tek ortak materyal ailesi, minimum doku. Tüm assetler aynı "chunky" oranlarda (yuvarlak köşeler, kalın formlar).
4. **Muz her zaman yıldız.** Sarı, sahnedeki en doygun/parlak renk olmalı; çevre muzu öne çıkaracak şekilde biraz daha sakin tonlarda.
5. **Abartılı oran.** Maymunlar ve yapılar hafif karikatürize; kafa/el büyük, gövde küçük.

### Referans ruhu (kopyalamadan)
- **Düşük poligonlu "idle/simulator" oyunlar:** düz renkli, büyük tıklanabilir/etkileşilebilir nesneler, belirgin satış noktaları. Alınacak: net geri bildirim, temiz sahne.
- **Fizik-sandbox oyunları (yığın/döküm tarzı):** nesne sayısının kendisi eğlence. Alınacak: büyük miktarın tatmini, yığının sesi ve hissi.
- **Hafif toon aksiyon-macera oyunları:** 2-3 kademeli gölge, belirgin ışık yönü. Alınacak: yumuşak ama net gölge bantları.
- **Tropik çizgi film estetiği:** doygun gökyüzü, turkuaz deniz, kalın hatlı palmiyeler. Alınacak: renk ilişkileri.

## 3. Renk paleti
Tüm renkler sRGB hex; Unity'de linear color space'te doğru girilmeli. Palet ayrıca bir `ColorPalette` ScriptableObject / Texture2D (palet dokusu) olarak tutulur.

### Muz
| Rol | Hex | Not |
|---|---|---|
| Yeşil (ham) | `#8DBB3F` | Yeni/ucuz muz |
| Sarı (standart) | `#FFD83A` | Ana muz rengi |
| Olgun (turuncu-sarı) | `#FFB92E` | Değeri yüksek |
| Altın (nadir) | `#FFC700` + emissive `#FFB800` ×0,3, metalik 0,6 | Hafif parıltı (ilk denemede `#FFE066` ×0,9 bloom'la krem rengine kaçtı), sparkle VFX sonra |
| Zümrüt (çok nadir) | `#0E8A50` + emissive `#14C774` ×0,18, smoothness 0,85 | Köşeli kristal mesh, altın sap; 2026-12-09 |
| Sap / uç | `#5B3A1E` | Koyu kahve |
| Gölge tonu (muz) | `#D9A316` | Toon gölge rengi |

### Çevre
| Rol | Hex |
|---|---|
| Kum (açık) | `#F2DDA0` |
| Kum (nemli/koyu) | `#D9BC7A` |
| Deniz sığ | `#41D1C6` |
| Deniz derin | `#1E8FB5` |
| Köpük | `#F4FFFB` |
| Gökyüzü üst | `#4FB0F0` |
| Gökyüzü ufuk | `#BFE8FF` |
| Orman yeşili (açık) | `#5DBB4F` |
| Orman yeşili (koyu) | `#2E7D3A` |
| Palmiye gövdesi | `#A5703F` |
| Kaya | `#8A8478` / gölge `#5E5A52` |
| Ahşap (kulübe/tezgah) | `#C58B52` / koyu `#8B5A32` |

### Kraliyet markası (eski: "Monkey Banana Co.")
> Hikâye değişti: marka artık Petra'nın krallığı (taç, fermanlar, portreler). Renkler şimdilik aynı; kraliyet için altın/mor vurgu eklenebilir (açık soru).
| Rol | Hex |
|---|---|
| Marka ana (maymun kahvesi-turuncu) | `#E8622C` |
| Marka ikincil (krem) | `#FFF1D0` |
| Marka koyu (yazı/çizgi) | `#3B2415` |
| Vurgu (para/onay yeşili) | `#3DDC84` |
| Uyarı/kilitli | `#9AA3AD` |

### Oyuncu ayırt etme (co-op, 1-4)
Üniforma/şapka vurgu renkleri: Kırmızı `#E5484D`, Mavi `#3E8EF7`, Mor `#9B5DE5`, Beyaz `#F5F5F5`. (Marka turuncusu NPC/şirket için ayrılmış, oyuncu rengi değil.)

## 4. Aydınlatma ve atmosfer (URP)
- **Gün hissi sabit:** öğleden hafif sonrası, sıcak güneş. Başta gün/gece döngüsü **yok** (açık soru).
- **Directional Light:** renk `#FFF0D0`, yoğunluk ~1.2–1.5, açı ~(50°, -30°), yumuşak gölge, shadow distance ~40–60 m, 2-4 cascade (bkz. [[Tech/Optimizasyon]]).
- **Ambient:** gradient; üst `#9AD4FF`, ekvator `#D8F0E0`, alt `#E3C98A` (kumdan sıçrayan ışık).
- **Gölge rengi:** saf siyah değil, mavimsi-mor `#5A6FA8` ton (toon hissi için).
- **Toon gölgeleme:** özel Shader Graph (ya da Lit üstüne basit ramp). 2-3 kademeli diffuse ramp, küçük rim light. **Tek ortak "Toon Lit" shader**, SRP Batcher uyumlu.
- **Post-process (Volume):** hafif Bloom (altın muz, güneş), Color Adjustments (+doygunluk), Tonemapping ACES/Neutral. Ağır efekt yok (SSAO kapalı, DoF yok).
- **Gökyüzü:** prosedürel gradient skybox + birkaç düşük poligon bulut; uzakta hafif sis `#BFE8FF` (derinlik hissi, ucuz).
- **Bake:** statik çevre için Baked/Mixed GI + light probe; dinamik muzlar probe ile aydınlanır veya sadece ana ışık + ambient.

## 5. Muz asset spesifikasyonu
Binlerce rigidbody muz için en kritik bölüm. Ayrıntılı fizik/sayı limitleri [[Tech/Optimizasyon]]'da.

### Geometri bütçesi
| LOD | Üçgen | Kullanım |
|---|---|---|
| LOD0 | ~100–160 | Oyuncuya <6 m, elle tutulan muz |
| LOD1 | ~40–60 | 6–25 m |
| LOD2 | ~12–20 (çapraz kıvrık "kapsül" benzeri) | 25 m+ veya sadece GPU instancing sahte |
| Cull / impostor | — | Çok uzakta yığın mesh'ine dahil, ayrı çizilmez (bkz. §6) |

- **Tek muz = tek mesh** (tek tek "parmak" ayrımı yok; ister tek muz ister 3'lü "tarak" varyantı sonra).
- Hafif kavisli, 6-8 kenarlı kesit; uçta koyu kahve sap + dip ucu **vertex color** ile.
- Pivot: kütle merkezi. Ölçek: ~18-20 cm gerçek boy hissi; oyunda biraz büyütülmüş (okunabilirlik).
- UV: yok ya da tek paylaşılan paletli UV (flat renk).

### Materyal ve renk varyantları
- **Tek materyal / tek shader** (`M_Banana_Toon`), GPU Instancing + SRP Batcher açık.
- Renk: **MaterialPropertyBlock** ile `_BaseColor` (yeşil/sarı/olgun/altın) — **veya** hiç dokunmadan instance başına **per-instance data** (DOTS değil; Graphics.DrawMeshInstanced için MPB array). Karar: [[Tech/Optimizasyon]] ile birlikte (açık soru).
- Vertex color: R = sap maskesi, G = gölge/AO ipucu, B = rezerve. Ana renk shader'da `_BaseColor` ile çarpılır.
- Altın muz: ek emissive + shader'da hafif parıltı animasyonu (ucuz sin). Nadir olduğu için ayrı materyal kabul edilebilir.
- **Karar (2026-12-09):** türler ayrı materyal (`BananaUnripe` / `BananaGolden` / `BananaEmerald`), `Data/BananaKindArt.asset`'te toplanır. Her instanced görsel normal tint gruplarından sonra tür başına bir grup daha çizer (`KindGroups`); uzak yığın katmanı (`BananaFar`) tür rengini ve parıltısını `_Tints[g].a` ile alır. Zümrüt kendi mesh'ini (`SM_BananaEmerald_LOD0/1`) kullanır.
- Dokusuz (veya 4x4 palet dokusu); alpha/transparency yok.

### Fizik
- Collider: **Capsule** (veya 2 küre-kapsül yaklaşımı); mesh collider yok.
- Sleep/asleep muzlar yığına "dondurulabilir" (render korunur, rigidbody kaldırılır) — yığın görünümünü bozmadan.

## 6. Dev muz yığını görünümü
Oyuncu 1 milyar muzun *önünde*; gerçekte aynı anda çok az fizikli muz olur. Yığın bir **illüzyon katmanı** olarak tasarlanır.
- **Heap mesh (gövde):** Tek, elle şekillendirilmiş düşük poligon tepecik (~2–4k üçgen). Yüzeyi "muz kümeleri" hissi için shader'da tekrarlanan muz desenli normal/renk (triplanar palet dokusu) kullanır. Uzaktan bir yığın olarak okunur.
- **Yüzey katmanı:** Yığının oyuncuya yakın (≈15 m) yüzeyinde gerçek fizikli/instanced muzlar; uzaklaşınca LOD'a düşer, sonra heap mesh'in dokusuna "erir".
- **Büyüklük hissi:** Heap'in boyu muz sayacıyla ölçeklenir (satıldıkça küçülür). Satış oranına göre 5-6 kademeli heap mesh (blend shape ya da mesh swap).
- **Uzak okunurluk:** Sarı kütle + mavi gökyüzü + açık kum kontrastı; tepede güneş parlaması (rim/fresnel parlaklığı). Siluet koni/dağ benzeri, kolay tanınır.
- **Impostor:** Çok uzak kamera mesafelerinde (örn. harita dışı/yukarıdan görünüm) heap mesh yerine billboard impostor (gerekirse).
- **Satış anı:** Muz grupları tezgaha doğru "kopar" — heap mesh üzerinde küçük çukur/oyuk efekti (decal veya vertex animasyonu).
- Final sahnesi: yığın sıfırlanır → bkz. §14 açık sorular.

## 7. Çevre kiti
Tek harita, büyür. Alan genişlemeleri yeni modüler parçaların açılmasıyla yapılır (bölge geçişi yok). Her parça **modüler, grid'e oturan (örn. 2 m)**, ortak palet dokusu.

| Parça | Not |
|---|---|
| Plaj/kum zemini | Terrain değil, düşük poligon mesh + vertex color; ıslak/kuru kum geçişi |
| Deniz | Düz plane + basit **Shader Graph** (iki ton, kıyıda köpük çizgisi, hafif vertex dalga, depth fade). Yansıma/refraksiyon yok |
| Palmiye (2-3 varyant) | ~150-300 üçgen, rüzgar sallanma vertex shader'ı |
| Muz ağacı (2-3 varyant) | Büyük yapraklı, sarkan salkım; hikâyeye uygun |
| Çalı / eğrelti / çiçek | Instanced, 30-80 üçgen |
| Kayalar (3-4) | Düz gri-kahve, 50-150 üçgen |
| Maymun kulübesi/yapılar | Ahşap + palmiye yaprağı çatı, modüler duvar/çatı/kat |
| **Satış standı/tezgahı** | Ana işlev noktası: büyük, parlak, marka renkli; üstünde tabela |
| Satış kutusu / giriş hunisi | Büyük renkli hedef alanı, muz atınca ışıklanır |
| Upgrade tezgahı / terminal | Tek bakışta ayırt edilir (kendine ait renk + ikon) |
| Tabela: **"Monkey Banana Co."** (geçici ad) | Kalın, oyuncu okuyabilir; logo: muz yiyen/şapkalı maymun silueti |
| Alet kiti | Muz vakumu (mor-altın gövde, cam hazne, yeşil hortum), konveyör (bant), sandık, varil, kasa — upgrade'lerle gelir |
| İskele/rıhtım | Genişleme; deniz kenarı ve teknelere bağlanır |
| Küçük detaylar | Çit, bayrak/flama, lamba, kum torbası, kabuk, kasa |

Genişleme prensibi: her alan upgrade'i ile **yeni zemin parçası + yeni tesis** görünür biçimde "yerine oturur" (kısa pop animasyonu); jungle sınırı geri çekilir.

## 8. Maymun karakterleri
Sadece atmosfer: gezinir, bir şeylere oturur, tepki verir/yorum yapar; mekanik rolü yok. (bkz. [[Design/Oynanis]])
> Hikâye ([[Hikaye/Oyun Hikayesi]]): oyuncu da bir maymun. NPC'ler: köle maymunlar, uyuklayan muhafızlar, Ustabaşı, ve Muz Kralı Petra (öneri: dev taçlı, pelerinli bir babun).
- **Poligon:** ~600–1200 üçgen, tek materyal, düz renk (kahve/tan/koyu gri kürk + krem yüz).
- **Oran:** büyük kafa, geniş gülümseme, büyük gözler (yazılımla "bakış" kontrolü); kuyruk belirgin.
- **Varyantlar:** 3-4 renk/aksesuar kombinasyonu (şapka, kravat, gözlük, yönetici yaka kartı) — aynı mesh/rig.
- **Rig:** Humanoid olmayan basit iskelet (~20-25 kemik: omurga 2, kafa, çene, kol/bacak, kuyruk 3). Unity Humanoid kullanılabilir (retarget için).
- **Animasyon seti (minimum):** Idle (2 varyasyon), Walk, Run, Sit/Idle-sit, Wave/tepki, Zıplama-sevinç, Şaşkınlık, Muz-ye. Toplam ~8 klip, kısa döngüler.
- **Tepki sistemi:** Konuşma baloncuğu (emoji + kısa metin) ya da sesli "ooh/aah". Para/rekor/upgrade anlarında koro tepkisi.
- **LOD/performans:** 10–20 maymun aynı anda; GPU skinning, uzakta animasyon düşürme/cull.
- **Ustabaşı (eski "Patron"):** daha büyük, kraliyet rozeti; görevleri verir, aletleri satar.
- **Muz Kralı Petra:** en büyük ve en süslü maymun; dev taç, pelerin. Oyuncu onu çoğunlukla uzaktan, balkonda ya da portrelerde görür.

## 9. Oyuncu görünümü (FPS view model)
- **Eller:** **Maymun elleri** (oyuncu bir maymun, [[Hikaye/Oyun Hikayesi]]); kolda köle iş kıyafeti: yama yapılmış iş yeleği + numaralı bez rozet. (Eski not: şirket üniforması, marka turuncusu `#E8622C`.)
- **Poligon:** ~1500–2500 üçgen kol+el; sadece FP kamerada çizilir (ayrı layer / render ayrımı).
- **Animasyon:** Idle, kavra, taşı (iki el), fırlat, vakum tutma, kazma/toplama, yürüme sallanması. Hafif sway/bob.
- **Co-op ayrımı:** Üniforma yelek/şapka/eldiven rengi oyuncuya göre değişir (bkz. §3). Dışarıdan görünen karakterin düşük poligon tam gövde modeli (~1500 üçgen) ve şapkası vardır; FP view model ile dışarıdan görünen model farklı mesh.
- **Kişiselleştirme (sonra):** şapka, rozet, maymun kuyruğu (şaka), isim etiketi.
- **Taşınan muz:** Elde yüksek detay (LOD0) + hafif ağırlık animasyonu.

## 10. UI / HUD
- **Üslup:** Yuvarlak köşeli, kalın dış çizgili, "oyuncak" hissi; marka turuncusu + krem + koyu kahve. Düz renk; gradyan yok ya da çok az.
- **Font:** Kalın, yuvarlak, eğlenceli display font (örn. Lilita One / Fredoka benzeri, SIL OFL lisanslı olanlar). Sayılar için okunur rakam seti (tabular).
- **Para sayacı:** Sol üst/üst orta, **çok büyük**, para ikonu + sayı. Artışta kısa "pop" ölçeklenme + yeşil `+$` kayan yazı. Büyük sayılar kısaltmalı (1.2K, 3.4M, 5.6B).
- **Muz sayacı (hedefe doğru):** Alt ya da üst bant: `Satılan muz: 12.345 / 1.000.000.000` + ince ilerleme çubuğu. Sarı çubuk, kilometre taşlarında (%1, %10, %25, %50, %75, %100) işaretçi ve kutlama.
- **Taşıma göstergesi:** Elde/sepette kaç muz (vakum haznesi: sayı + camdan görünen muzlar).
- **Crosshair:** Küçük nokta/halka; etkileşilebilir nesneye bakınca büyür/renk değişir + kısa isim ("Sat", "Al").
- **Upgrade ağacı:** Düğüm tabanlı, yatay/dikey dallanan; düğümler yuvarlak/altıgen kartlar, ikonlu. Durumlar: **Kilitli** (gri `#9AA3AD`), **Satın alınabilir** (parlak, nabız), **Alınmış** (marka/yeşil tik). Düğüm üstünde fiyat, kısa açıklama; hover'da detay. Yollar kabloya/dala benzeyen kalın çizgiler. Dallar: Taşıma, Satış, Otomasyon, Alan, Maymun/Mağaza (taslak).
- **Menüler:** Ana menü sahnede (plaj arka plan, kamera yavaşça dönen), ayar/ses/grafik, kayıt slotları.
- **Erişilebilirlik:** Yazı boyutu ölçeği, renk körlüğü için ikon+renk, yüksek kontrast seçeneği. (bkz. skill: game-ui-ux)
- **Ölçek:** Canvas Scaler (1920×1080 referans, Match = 0.5), 16:9 / 21:9 güvenli alan.

## 11. VFX / juice
Hepsi **ucuz**: pooled particle, tek paylaşılan atlas, düşük parçacık sayısı.
- **Para pop'u:** Satışta tezgah üstünde yükselen altın sikke + `+$` yazısı; sayaçta ölçek-pop.
- **Muz splat/ezilme:** Yere düşen/atılan muz hafif **parçalanma** (kabuk-parça + sarı beneklenme), kısa süreli decal.
- **Kum tozu:** Muz yığını düşer ya da iner, kumda kısa toz bulutu; ayak izleri (yalnız yakın alan, opsiyonel).
- **Satış tezgahı geri bildirimi:** Işık yanıp söner, "çınlama", tezgahın hafif squash/stretch.
- **Yığın çökmesi:** Büyük bir parça aktığında hafif kamera sarsıntısı + toz.
- **Upgrade alımı:** Yeni parça yerine "pop" ile gelir, konfeti/yaprak yağmuru, hafif ekran flaşı.
- **Altın muz:** Parıltı (sparkle) + hafif ışık halkası; toplanınca özel ses.
- **Kamera/FOV:** Hız/atış anlarında hafif FOV punch, **kapatılabilir**.
- Ayrıntılı juice rehberi: skill `game-feel`. Performans: [[Tech/Optimizasyon]].

## 12. Ses ruhu (tek satır)
Neşeli ukulele/steel-drum tropikal döngü, yumuşak dalga sesi ve martılar; muz/para sesleri yumuşak, "squishy-pop", maymun nidaları komik ve kısa.

## 13. İsimlendirme ve klasör kuralları
Her şey `Assets/_Project/` altında (bkz. [[Tech/Mimari]]).

```
Assets/_Project/
  Art/
    Models/        # FBX/prefab kaynağı mesh'ler (Banana, Monkey, Env, Props, Player)
    Materials/     # M_*.mat
    Textures/      # T_*.png (palet, ikon atlas, decal)
    Shaders/       # SG_*.shadergraph, S_*.shader
    Animations/    # AC_*.controller, A_*.anim
    VFX/           # PS_*.prefab, VFX_*.vfx
    UI/            # Sprite'lar, fontlar (UI_*), TMP font asset'leri
    Audio/         # SFX_*, MUS_*, AMB_*
  Prefabs/         # PF_* (Banana, Monkey, Props, Env, UI, VFX, Player)
  Scenes/
  Scripts/
  Settings/        # URP asset, Volume profilleri
```

**Önekler:** `SM_` static mesh · `SK_` skinned mesh · `M_` materyal · `MI_` materyal varyantı · `T_` doku (`_D` renk, `_N` normal) · `SG_` shader graph · `PF_` prefab · `PS_` particle · `A_` anim klibi · `AC_` animator controller · `UI_` UI asset · `SFX_/MUS_/AMB_` ses.
Örnek: `SM_Banana_LOD0`, `M_Banana_Toon`, `PF_Banana`, `SK_Monkey_Base`, `PF_Env_PalmTree_A`.
Kurallar: İngilizce, PascalCase, boşluksuz; varyantlar sonek (`_A`, `_B`, `_LOD0`). Birim: 1 Unity birimi = 1 m; modeller (0,0,0) tabanlı pivot (muz hariç: kütle merkezi). Import: Read/Write kapalı (heap mesh hariç ihtiyaca göre), mesh compression orta, Generate Lightmap UVs yalnız statik çevrede.

## 14. Açık sorular
- [x] ~~Şirket adı~~ → hikâye değişti: Bananapetria krallığı. Açık: krallık arması/logosu ve Petra'nın görünümü.
- [ ] Oyuncu karakteri insan mı, maymun mu, nötr eller mi? (FP eller + co-op dış görünüm)
- [ ] Final sahnesi nasıl görünür? Karar: Petra sözünü tutmaz, oyuncu idam edilir ([[Hikaye/Oyun Hikayesi]]); öneri: çukura atılma, boru hattından aşağı kayan kamera, kararan ekran. Prestige sonrası görsel sıfırlama/ödül (altın şapka? yeni palet?)
- [ ] Gün/gece ya da hava durumu değişimi olacak mı? (başta hayır varsayıldı)
- [ ] Muz renk varyantları: MaterialPropertyBlock mı, per-instance data / vertex color mu? ([[Tech/Optimizasyon]] ile karar)
- [ ] Dev yığın: mesh swap mi, blend shape mi, shader tabanlı mı? Satıldıkça nasıl küçülür?
- [ ] Toon shader: Shader Graph mı, elle HLSL mi? Outline (kenar çizgisi) olacak mı?
- [x] Modelleri nasıl üreteceğiz? → Çevre için şimdilik ücretsiz itch.io paketleri ([[Assets/Tropikal Assetler]]); yakın muz mesh'leri Blender'da (2026-12-09, [[Tech/Muz Modeli]]), uzak katman prosedürel. Maymun ve karakterler hâlâ açık.
- [ ] Font seçimi ve lisansı; Türkçe karakter desteği (ğ, ş, ı, İ)
- [ ] Muz türleri sayısı (yeşil/sarı/olgun/altın dışında)? Muz tarağı (3'lü) gerekli mi?
- [ ] Co-op'ta oyuncu renkleri: sabit mi seçilebilir mi?
- [ ] Maymun konuşması: yazılı baloncuk mu, sesli mi, ikisi de mi?
- [ ] FP kolları: ayrı view-model kamerası mı (FOV bağımsız), tek kamera mı?
- [ ] Hedef kalite/performans (min GPU, 60 FPS, kaç aktif muz?)
- [ ] Referans oyun listesi (tamamlanacak, bkz. [[Design/GDD]] "Referans / ilham")
