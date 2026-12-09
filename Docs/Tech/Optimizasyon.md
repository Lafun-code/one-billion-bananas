# Optimizasyon

Bağlantılı notlar: [[Tech/Mimari]], [[Tech/Online]], [[Design/Oynanis]], [[Design/GDD]]

> Temel ilke: **1.000.000.000 muz nesne olamaz.** Muz sayısı bir sayıdır; sahnede yalnızca oyuncunun gördüğü / dokunduğu kadar muz "gerçek" olur. Her katman bir öncekinin yalan söylediği yeri gizler.

## 1. Katmanlı yaklaşım (özet)

| Katman | Ne | Maliyet | Sahnede kaç tane |
|---|---|---|---|
| L0 Mantıksal sayaç | `long` (muz) / `double` (para) | ~0 | 1 sayı |
| L1 Görsel yığın | Tepe mesh'i / impostor, aşamalı küçülür | 1-3 draw call | 1 (+ aşama mesh'leri) |
| L2 Dekoratif instanced muzlar | Yığın yüzeyinde statik, GPU instanced | 1-2 draw call (binlerce instance) | 5k-20k (sadece görsel) |
| L3 Aktif fizik muzları | Rigidbody, havuzdan | CPU fizik | **Sert limit 300-500** |
| L4 Toplu taşıyıcılar | Kova / el arabası / bant: SAYI taşır + birkaç görsel muz | ~0 fizik | taşıyıcı başına 5-20 görsel |

### L0 - Mantıksal sayaç
- `BananaPile.Count` tek gerçek kaynak (`long`; muz sayısı tam olmalı. Para ayrı tutulur ve `double`).
- Tüm sistemler (satış, otomatik satıcı, maymun) sayıyı **çeker/ekler**, nesne yaratmaz. Nesne yaratmak sadece görsel geri bildirim içindir.
- Muz "alındığında": `Count -= n`, sonra görsel katman (L3) en fazla bir eli dolduracak kadar nesne çıkarır.
- Co-op: sadece sayaç ve olaylar (grab/throw/sell) ağdan geçer. Bkz. [[Tech/Online]].

### L1 - Görsel yığın
- Tek bir heap mesh'i; yığın yüzdesine göre **4-6 aşama** (100% / 75% / 50% / 25% / 10% / boş).
- Yöntem A (önerilen): aşama başına ayrı mesh, aşama değişiminde swap + kısa scale/dissolve geçişi. Basit, ucuz, deterministik.
- Yöntem B: blend shape / vertex shader ile yükseklik küçültme (`_Fill` property). Pürüzsüz ama shader işi ister.
- 1e9 gerçek sayıdır ama oyuncu ilk dakikalarda yığını fark edilir şekilde azaltamaz: aşamalar **log ölçekli** olmalı (ör. 1e9 -> 1e8 -> 1e7 ...), lineer değil. Karar [[Design/Oynanis]] ile uyumlu olmalı.
- Uzaktan görünüm için impostor/billboard (LOD son seviye).
- Yığın collider'ı: **tek basit mesh/convex veya birkaç Box/Capsule**, yığın aşamasıyla değişir. Oyuncu üzerine çıkabilsin diye dengeli tutulur.

### L2 - Dekoratif instanced muzlar
- Yığın yüzeyinde statik muz meshleri: **GPU Resident Drawer** (Unity 6, URP) veya `Graphics.RenderMeshInstanced` / `BatchRendererGroup`.
- Matrisler başlangıçta bir kez üretilir (yığın aşaması başına bir `Matrix4x4[]`), aşama değişince alt küme kullanılır.
- Fizik yok, collider yok, GameObject yok. Gölge: sadece yakın cascade'e düşer.
- Gerekli: muz materyali **SRP Batcher uyumlu** + `GPU Instancing` açık; renk varyasyonu için `MaterialPropertyBlock`/per-instance data (draw call'u bozmadan).

### L3 - Aktif fizik muzları
- **Sert limit** `MaxActiveBananas = 400` (ayarlanabilir, ScriptableObject). Hedef: 300-500.
- Havuz (`ObjectPool<Banana>` veya kendi ring buffer'ı); `Instantiate/Destroy` yok.
- Doğuş: oyuncu yığına bakıp "tut" dediğinde, yığın yüzeyinden (raycast hit noktası çevresinden) 1-N muz aktifleştirilir.
- Yaşam döngüsü:
  1. `Active` (hareket ediyor / elde)
  2. `Settled` (X sn uyudu, hız ~0) -> **dondur**: `Rigidbody` kapat (kinematic -> disable), ardından L2 instanced statik'e çevir veya yığına "eritir" (sayıya geri ekle, görseli sil).
  3. `Sold` -> havuza dön, `Count`/para güncellenir.
- Limit aşılırsa: **en eski settled** muz önce, yoksa en eski active olan despawn edilir (görünmeden: kamera dışı veya scale->0 fade).
- Co-op: sadece oyuncunun **elindeki / fırlattığı** muzlar ağ senkronlu (en fazla 1-4 oyuncu x birkaç muz); geri kalan fizik **yerel kozmetik** (host dışı her client kendi başına simüle eder).

### L4 - Toplu taşıyıcılar
- Kova, el arabası, bant: `long Carried` tutar. Kapasite upgrade'iyle artar.
- Görsel: kovada 5-20 muz sembolü (kinematic, collider yok veya trigger), bantta ise instanced yürüyen sprite/mesh dizisi (nesne başına rigidbody **yok**).
- Satış tezgâhına varış = tek olay: `Sell(count)`. Muz-muz çarpışması yok.
- Maymun işçi / otomatik satıcı: zamanlayıcı + sayaç (bir "tick" = n muz), animasyon sadece kozmetik.

## 2. Fizik ayarları

- **Collider**: muz için tek `CapsuleCollider` (mesh collider yok, convex dahi değil). Çok kıvrımlı görünsün diye 2 capsule compound **yalnızca** elde tutulan muzda; yığındakilerde tek capsule.
- **Katmanlar** (öneri): `Default`, `Player`, `BananaActive`, `BananaHeld`, `BananaSettled`, `PileStatic`, `Counter`, `Carrier`, `Trigger`.
  - `BananaActive` x `BananaActive` **açık** (gerçek yığılma hissi), ama `BananaSettled` hiç çarpışmaz (zaten kapatılır).
  - `BananaHeld` x `Player` kapalı (oyuncuyu itmesin); `BananaHeld` x `BananaActive` kapalı veya kısıtlı.
  - Taşıyıcı içindeki görsel muzlar için çarpışma yok.
  - Collision matrix'i `Project Settings > Physics`'ten gereksiz her çifti kapat.
- **Fixed Timestep**: 0.02 (50 Hz) başlangıç; kalabalık sahnede 0.0333 (30 Hz) + interpolation denenebilir. `Maximum Allowed Timestep` 0.05 (spiral of death önle).
- **Solver Iterations**: `defaultSolverIterations` 4-6 (varsayılan 6), `defaultSolverVelocityIterations` 1. Yığın titremesi olursa sadece yığın zonunda artır, global artırma.
- **Sleep Threshold**: 0.05-0.1 (varsayılandan yüksek: muzlar çabuk uyusun). `Rigidbody.sleepThreshold` per-object ayarı da mümkün.
- **Interpolation**: yalnızca **elde tutulan / kamera takipli** muzda; diğerlerinde `None`.
- **Collision Detection**: varsayılan `Discrete`. Hızlı fırlatılan muzda `Continuous Dynamic` yerine max hızı kısıtla (ucuz).
- **Auto Sync Transforms** kapalı. **Reuse Collision Callbacks** açık.
- Physics query: `RaycastNonAlloc` / `Physics.RaycastNonAlloc` benzeri, allocation'sız overload'lar.
- Not: Unity 6'da PhysX varsayılandır; Unity Physics/Jolt gibi alternatif değerlendirilirse [[Tech/Mimari]]'ye karar notu olarak yazılsın.

## 3. Render

- **SRP Batcher**: tüm muz/çevre materyalleri aynı shader'ı (URP/Lit veya özel SRP-uyumlu) kullansın; materyal sayısını az tut (renk varyasyonu için texture atlas / vertex color).
- **GPU Resident Drawer**: URP asset'te aç (`GPU Resident Drawer: Instanced Drawing`), Static / dekoratif mesh'ler. GameObject Rendering için "BatchRendererGroup Variants" ayarını da gözden geçir.
- **LOD Group**: muz 3 seviye (LOD0 ~250 tris, LOD1 ~80, LOD2 billboard/cull). Ağaç, kaya, bina için de LOD. Low-poly olduğu için LOD tasarrufu orta; asıl kazanç cull.
- **Occlusion Culling**: tek büyüyen haritada bölge baked occlusion (plaj kayalıkları, binalar); açık plajda faydası sınırlı, bu yüzden **mesafe culling** + chunk (bölge) bazlı etkinleştirme.
- **Işık / Gölge bütçesi (URP)**:
  - Ana ışık gölgesi: `Max Distance` 40-60 m, **2 cascade** (4 değil), çözünürlük 2048.
  - Ek (additional) ışık gölgesi: kapalı veya en fazla 1-2.
  - Dekoratif instanced muzlar gölge **düşürmesin** (veya sadece LOD0 yakın).
  - Yığın büyük gölge atar: tek mesh, yakın cascade'de.
  - Soft shadows düşük kalite; Post-process: bloom + color grading; SSAO kapalı / düşük.
- **Deniz shader'ı**: tam ekran refraction/reflection yerine ucuz yaklaşım: vertex dalga + depth fade + foam texture. `Opaque Texture` / `Depth Texture` sadece gerçekten gerekiyorsa aç. Planar reflection yok (skybox yansıması yeter). Mesh düşük poly, mesafeyle fade.
- **Anti-aliasing**: MSAA 2x veya TAA/FXAA; render scale ayarlanabilir (GTX 1060 için 0.85-1.0 ayar seçeneği).
- **Draw call hedefi**: <300 batch / <500k vertex (sahne tipik).

## 4. UI ve sayaçlar

- Büyük sayaç ("1,000,000,000" / "1.00B"): **sadece değer değiştiğinde** güncelle; `Update` içinde her frame `ToString` **yok**.
- Hızlı değişen sayaç için sınırlı güncelleme (ör. 10 Hz) + görsel animasyon (count-up) yerine tween.
- String alloc önleme: `TextMeshPro.SetText(string, float)` / `SetText("{0}", value)` (alloc'suz overload) veya önceden ayrılmış `StringBuilder`/`char[]` buffer; kısa format (K/M/B/T) için cache'li lookup.
- Önceki değeri sakla (`if (newValue == lastShown) return;`).
- UI: tek Canvas'ı sabit/dinamik olarak ayır (static HUD vs. sık değişen sayaçlar), `Raycast Target` gereksizlerde kapalı, layout group'ları dinamik içerikte kullanma.
- Hasar/para "+1" pop-up'ları için havuz.

## 5. GC / Allocation

- Update/FixedUpdate içinde `new`, LINQ, closure, `foreach` (List dışı), `GetComponent` yok. Başlangıçta cache.
- Olaylar: C# `event`/`Action` kullan, string tabanlı mesaj yok. Debug.Log sürümlerde `[Conditional]` ile kapat.
- Havuz: muz, partikül (satış efekti), UI pop-up, ses (AudioSource havuzu).
- Incremental GC açık (Unity default). Level geçişi / yükleme sonrası manuel `GC.Collect` değil, ölçüp karar ver.
- `Physics` callback'leri (`OnCollisionEnter`) yerine, mümkünse belirli trigger'lar (satış tezgâhı) ile iş yap; yığındaki muzlarda collision callback'i kapat.

## 6. Burst / Jobs (nerede mantıklı)

- Başlangıç: **kullanma** (erken optimizasyon). Profiler gösterirse:
  - Instanced matris güncellemesi (aşama değişimi, ~10-20k instance) -> `IJobParallelFor` + Burst.
  - Bant üzerindeki görsel muz hareketi (çok sayıda kinematic) -> Jobs + TransformAccess **veya** shader'da UV/vertex animasyonu (en ucuz).
  - Maymun/otomatik satıcı simülasyonu: saf veri (`NativeArray`) + tek job; GameObject'ler sadece görsel.
- Yığın yüzeyi raycast'i: tek ray, `Physics.Raycast`; batch gerekirse `RaycastCommand`.

## 7. Profiling iş akışı

1. **Baseline**: boş sahne + oyuncu; sonra yığın + 100/300/500 aktif muz. Release-benzeri build (Development Build + Autoconnect Profiler).
2. **Unity Profiler**: CPU (Physics.Simulate, Update, Render), GPU, Memory, Rendering modüllerini aç. Deep Profile sadece şüpheli yerde.
3. **Frame Debugger**: SRP Batcher/instancing çalışıyor mu, draw call listesi, shadow pass sayısı.
4. **Rendering Debugger / Stats**: batch, SetPass, tris, shadow caster sayısı.
5. **Memory Profiler**: GC alloc/frame, texture/mesh bellek.
6. Senaryolu stres testi: "300 muz fırlat + conveyor + 10 maymun" otomatik test sahnesi. Sayılar tabloya yazılır, her kritik değişiklikten sonra tekrar ölçülür.
7. En kötü durum test donanımı: **GTX 1060 / 16 GB RAM / 1080p** (Steam donanım anketi orta sınıfı).

### Kare bütçesi (60 fps = 16.6 ms)

| Bölüm | Hedef (ms) | Not |
|---|---|---|
| Fizik (FixedUpdate + simulate) | <= 2.5 | 400 aktif muz, çoğu uyur |
| Oyun scriptleri | <= 2.0 | havuz + sayaç + UI + AI |
| Render CPU (culling, batch gönderme) | <= 3.5 | SRP Batcher, GPU Resident Drawer |
| Render GPU | <= 10 | 1060 @ 1080p; gölge + deniz dahil |
| UI | <= 0.5 | event-driven |
| Boş pay / GC / OS | >= 2 | Spike tamponu |
| **Toplam** | **<= 16.6** | CPU ve GPU paralel olduğundan GPU ana sınır |

## 8. Ölçülebilir hedefler

| Metrik | Hedef | Ölçüm |
|---|---|---|
| FPS (GTX 1060, 1080p, Orta) | >= 60 ortalama, 1% low >= 45 | Profiler / stat |
| Aktif Rigidbody (muz) | <= 500 (tipik < 300) | `BananaPool.ActiveCount` |
| Uyanık Rigidbody | <= 150 aynı anda | Physics Profiler |
| Physics CPU | <= 2.5 ms | Profiler |
| GC Alloc / frame (oyun içi) | 0 B (kararlı durumda) | Profiler GC Alloc |
| Draw call (SetPass) | <= 150 SetPass, <= 500 batch | Frame Debugger |
| Shadow caster | <= 300 | Rendering Debugger |
| Üçgen sayısı | <= 1.5M | Stats |
| VRAM | <= 2 GB | Memory Profiler |
| RAM | <= 4 GB | Memory Profiler |
| Yükleme (açılış -> oynanabilir) | <= 10 s | Manuel |
| Muz spawn gecikmesi (tut -> görünür) | <= 1 frame | Test |
| Build boyutu | <= 1 GB | Build Report |

## 9. Uygulama sırası (öneri)

1. L0 sayaç + satış döngüsü (nesnesiz) -> [[Design/Oynanis]] ile doğrula.
2. L3 havuz + limit + despawn politikası (400 muz).
3. L1 yığın aşamaları + collider.
4. L2 dekoratif instanced muzlar (GPU Resident Drawer).
5. L4 kova/el arabası/bant (sayı taşıyıcı).
6. Stres test sahnesi + Profiler baseline kaydı (Devlog'a tablo).
7. Co-op uyumu: hangi nesneler ağ senkron? -> [[Tech/Online]].

## Açık sorular

- [ ] Yığın aşamaları lineer mi log ölçekli mi? (oyuncuya "azalıyor" hissi nasıl verilecek)
- [ ] Settled muz yığına mı eritiliyor, yoksa yerde kalıcı mı (kalıcıysa instanced statik + temizleme kuralı)?
- [ ] `MaxActiveBananas` sabit mi, upgrade ile (örn. "daha çok fizik muzu") açılabilir mi?
- [ ] Co-op'ta fizik muzları tamamen yerel kozmetik mi, yoksa host-authoritative küçük küme mi? ([[Tech/Online]])
- [ ] GPU Resident Drawer yeterli mi, yoksa elle `RenderMeshInstanced` gerekir mi (muz sayısı/aşama)?
- [ ] Fizik motoru: varsayılan PhysX yeter mi? Jolt/başka alternatif değerlendirilsin mi?
- [ ] Hedef kalite presetleri (Düşük/Orta/Yüksek) ve min. donanım şartı?
- [ ] Occlusion Culling baked mi, yoksa chunk bazlı manuel mi? (tek büyüyen harita)
- [ ] Deniz için hangi shader yaklaşımı (Shader Graph vs. HLSL)?
- [ ] Sayı biçimlendirme (K/M/B/T/aa) kuralı ve lokalizasyon?
- [ ] Bant ve maymun sayısı üst limiti (görsel nesne bütçesi)?
- [ ] Otomatik performans testi (CI'da headless Profiler ölçümü) kurulacak mı?
