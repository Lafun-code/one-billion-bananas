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
