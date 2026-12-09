# Yığın render: yakından "sahte" görünmeyen muz yığını

Durum (2026-12-06):
- Yığının yüzeyinde 30.000 instanced muz var, tek katman ve 0,3 m kalınlıkta.
- Altında dokulu çekirdek kubbe var.
- Uzaktan iyi görünüyor.
- Yakından, yığının üstünde durunca muzların arasındaki boşluklardan düz doku seçiliyor; oyuncu bunu "sahte" buldu.

Bağlantılar: [[Optimizasyon]], [[Mimari]].

## Kök neden

Sorun yalnızca kameranın birkaç metre yakınında. Uzakta boşluklar piksel altı kalıyor ve doku yeterli. Bu yüzden asıl soru şu: kameranın yanındaki küçük bölgeyi nasıl ucuza "dolu" yaparız?

## Seçenekler

| # | Teknik | Yakından | Maliyet | Not |
|---|---|---|---|---|
| A | **Kamera çevresinde yoğun yama**: oyuncunun ~6–8 m çevresinde 3–4 katman ekstra muz | Gerçek muz | Sabit ve küçük (≈4–8k instance, sadece yakında) | Hücre başına deterministik seed: kamera hareket edince hücreler eklenip çıkarılır. Çim/detay sistemlerinin standart yöntemi. **Önerilen.** |
| B | Tüm yığına 2. ve 3. katman | Gerçek muz | Pahalı: ölçüldü, 0,55× ek katman = +4 ms | Uzaktaki görünmez muzlara para ödüyor. |
| C | **Muz kümesi (clump) mesh'leri**: 40–80 muzu tek mesh'te birleştirip kümeleri instancing ile çizmek | Gerçek muz, çok katmanlı | Instance sayısı ~50× düşer, üçgen aynı | A ile birlikte kullanılabilir; LOD ile uzakta düşük poligonlu küme. |
| D | GPU-driven çizim (`RenderMeshIndirect` / BatchRendererGroup) + compute ile frustum/mesafe/occlusion culling | Gerçek muz | 100k+ instance mümkün | BRG kendi culling'ini yapmaz, culling'i bizim yazmamız gerekir. GPU Resident Drawer Forward+ ister. Büyük iş; A yetmezse sıradaki adım. |
| E | Parallax/relief occlusion shader ile çekirdekte derinlik | Hâlâ düz yüzey, sığ açıda bozulur | Ucuz | Sadece uzak/orta mesafe için. |
| F | Impostor (muz kümesi kartları) | Yakında kötü | Ucuz | Sadece uzak LOD için. |

## Öneri

1. **A (yakın yama)** + mevcut doku çekirdeği:
   - Yüzey kutupsal ızgaraya bölünür (ör. 2 m hücre).
   - Kameraya en yakın N hücrede kabuğun altına 3 katman muz üretilir.
   - Hücre değişince sadece değişen hücreler yeniden üretilir; tam yeniden üretim yapılmaz.
   - Dış kabuk muzları aynı kalır, toplama (TryRemoveNearest) etkilenmez.
2. Yetmezse **C**: yakın yamada tek muz yerine kümeler, böylece aynı maliyetle daha dolu.
3. Instance sayısı çok artarsa **D**.

## Yapılanlar

- Çekirdek dokusu ve kubbe: `PileCoreBuilder`.
- Collider kabuğun üstüne taşındı (`Dome/SurfaceCollider`, kabuk yüzeyinin 0,08 m altı).
  - Önceden collider çekirdekle birlikte 0,55 m içerideydi.
  - Bu yüzden oyuncu muzların *içinde* duruyor ve çekirdeği içeriden görüyordu.

- **A uygulandı (2026-12-06):** derin katmanlar hücrelere bölündü, yalnızca kamera yakınındaki hücreler çiziliyor (seed ile anlık üretim yerine bir kerede üretilip saklanıyor). Kazılan noktada derin muz alınıp yerine yenisi konuyor. Şekil `PileShape` ile düzensiz. Ayrıntı: [[Devlog/2026-12-06]].

## Kaynaklar

- Unity, Rendering at scale: https://unity.com/blog/rendering-at-scale-efficient-strategies-for-massive-object-counts
- URP GPU occlusion culling: https://docs.unity3d.com/Manual/urp/gpu-culling.html
- BatchRendererGroup: https://docs.unity3d.com/Manual/batch-renderer-group-how.html
- Yoğun yığınlar için çok ölçekli render (Michel & Boubekeur): https://typeset.io/pdf/real-time-multiscale-rendering-of-dense-dynamic-stackings-3iodruh0q8.pdf
- Impostor'lar: https://80.lv/articles/inside-game-development-using-impostors

## Dağ ölçeği (2026-12-06, [[Plans/2026-12-06-dag-yigin]])

Yığın R 60 / H 40 m'lik bir dağ oldu; her yere instanced muz (~500k+) çizmek yerine iki katman:

- **Yükseklik alanı** `PileHeightField`: 0,5 m ızgara, taban yüksekliği `PileShape.MountainHeight` (koni benzeri profil `(1 - t^1,3)^1,3`, tohumlu zirve/çukur lobları, düzensiz etek, 2–14 m'lik topaklar), eksi kazı alanı. Dağ mesh'i, collider ve yakın muzlar hep bu alandan okunur.
- **Uzak: dağ derisi.** 16 m'lik parçalar (33² vertex), `Graphics.RenderMesh` ile, gölge düşürür. Shader `BillionBananas/PileSkin`: dünya uzayında triplanar muz dokusu (`T_BananaSkin`, 2,6 m + 11 m makro ölçek), dokunun parlaklığından yüzey-gradyanı bump, vertex rengi (olgun/yeşil lekeler, çukurlar koyu – eğrilikten "cavity" gölgesi), ana ışık + gölge + SH + sis.
- **Yakın: gerçek muzlar.** 2,5 m'lik xz hücreleri, tohumlu hash'ten üretilen dikey muz sütunları (12 sütun/m², 0,13 m aralık ≈ 92 muz/m³). Bir muz, *kazılmamış* yüzeyin altındaki sabit derinliğinde durur ve *güncel* yüzeyin altındaki bantta ise çizilir: kabuk bandı (0,35 m) 21 m'ye kadar (15 m'den sonra seyrelerek, 11 m ötesi ucuz 2 segmentlik mesh), tüm yığın (1,15 m) 8 m içinde. Odak kamerasının çevresinde deri bu yığının altına itilir ve koyulaşır → aralıklar gölge gibi okunur, düz doku görünmez.
- **Kazı:** `TryRemoveNearest` en yakın muzu kalıcı olarak alır (hücre başına alınan id kümesi) ve hacmini (0,011 m³, σ 0,45 m Gauss) alandan düşer. Çukur deride (uzaktan görünür), collider'da (0,25 sn'de bir yeniden pişirme) ve muz bandında oluşur; bant aşağı kaydığı için çukur hep daha derin muzlarla kaplı. Hücreler ~5 alımda bir yeniden üretilir.
- **Collider:** play mode'da `BananaPile` altında `PileCollider` (parça başına MeshCollider, yüzeyin 0,1 m altı). Eski `Dome`/`SurfaceCollider`/`PileCore` kaldırıldı.
- Ölçüm (Editor 1920×1080): dağın üstünde ~57k yakın muzla ort. 7,96–8,53 ms; doğuşta 3,3 ms; yığınsız ~2,7 ms.
- Sınırlar: aşama değişiminde alan yeniden üretilir (çukurlar sıfırlanır); kova/araba doldurma görseli kazmıyor (sadece elle alım); odak tek kamera (Camera.main), diğer kameralarda deri itilmez.


## Bütün dağ gerçek muz (2026-12-07)

Kullanıcı isteği: yığındaki her muz fiziksel olarak görünsün, dağ "dokulu/karartılmış kütle" gibi durmasın.

- **Uzak muz katmanı** (`BananaPileVisual.Far.cs`, shader `BillionBananas/BananaFar`, `Materials/M_BananaFar.mat`): kabuk bandındaki (yüzeyin 0,35 m altı) *bütün* muzlar dağın her yerinde gerçek instance. Yakın hücrelerle aynı tohumlu muzlar (`Generate`), 4×4 hücrelik (10 m) karolarda `GraphicsBuffer`'a yazılır (konum + paketli hücre/renk grubu, quaternion; 32 B/muz) ve `Graphics.RenderMeshPrimitives` ile çizilir. Bütün dağ ≈ 448k muz.
- **Yakın/uzak sınırı:** hücre merkezinin kameraya yatay uzaklığı `NearCutRadius` (14 m) altındaysa yakın sistem (tam mesh, 8 m içinde tüm yığın), değilse uzak katman çizer. Shader aynı hücre-merkezi testini yapar → çift çizim ya da boşluk yok.
- **LOD:** karo kameraya 24 m'den (`FarTopOnlyDistance`) yakınsa bütün kabuk bandı, 3×5'lik pürüzsüz muz (22 vertex); uzaktaysa sadece her sütunun en üst muzu (alttakiler zaten görünmez), 2×3'lük muz (11 vertex). Uçlar vertex renginde koyu. Karo başına frustum testi.
- **Üretim:** karolar odak kameraya en yakından başlayarak, play'de kare başına 3 ms bütçeyle üretilir (açılışta ~1 sn). Kazı/alım ilgili karoyu kirli işaretler, yeniden üretilir.
- **Deri** artık her yerde kabuk bandının altında; sadece muz aralarını doldurur (renk `NearSkinTint` 0,9/0,78/0,5 × lekeler) ve dağın gölgesini düşürür.
- **Tuzak:** `GetMainLight().distanceAttenuation` per-object ışık verisidir (`unity_LightData`), `RenderMeshPrimitives`'te 0 gelir → muzlar sadece ortam ışığı alıp zeytin rengi görünüyordu. Uzak shader'da bu çarpan yok. Gölge örneği ışık yönünde 1 m kaydırılır (deri gölgesi altındaki muzlara sızmasın).
- Ölçüm (Editor 1920×1080): doğuşta 3,88 ms; dağın üstünde 40k yakın + 448k uzak muzla 8,64 ms; yığınsız 2,77 ms.
