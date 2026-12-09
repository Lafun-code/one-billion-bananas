# Muz Modeli (Blender)

> Bağlantılar: [[Design/Art Design]] §5 · [[Tech/Yigin Render]] · [[Tech/Unity MCP Kurulumu]] · [[Devlog/2026-12-09]]

## Karar (2026-12-09)
Yakın muz mesh'leri artık **Blender'da** üretiliyor; prosedürel `ProceduralBananaMesh` yalnız yedek (mesh atanmamışsa) ve uzak katman (`Build(2)`) için kalıyor.

| Asset | Üçgen | Kullanım |
|---|---|---|
| `Assets/_Project/Meshes/SM_Banana_LOD0.asset` | 138 | `Banana.prefab` (eldeki / fizikli muz) |
| `Assets/_Project/Meshes/SM_Banana_LOD1.asset` | 58 | Yığın yakın katmanı, vakum akışı, taşıyıcılar, taht, maymun işçi |

- Şekil: 5 sırtlı (beşgen) kabuk, ince sap boynu, koyu kahve sap ucu ve çiçek ucu; flat shading, doku/UV yok (Art Design §5).
- Düzen prosedürel mesh'le aynı: gövde ~0.21 m X boyunca, kavis +Y, sap −X, pivot ortada. Submesh 0 = kabuk (`BodyMaterials` tint varyantları), submesh 1 = sap/uç (`TipMaterial`).
- Asset GUID'leri korunuyor: mesh verisi var olan `.asset` dosyalarının içine kopyalanıyor, referanslar değişmiyor.

## Yeniden üretme
1. Blender'da **MCP for Blender** eklentisi açık, sunucu başlatılmış olmalı (Blender Lab'ın "MCP" eklentisi kapalı — aynı 9876 portunu kapıyor). Bkz. [[Tech/Unity MCP Kurulumu]].
2. `Tools/Blender/banana_mesh.py`'yi Blender'da çalıştır (veya `blender_bridge run_python`).
3. `blender_bridge import_model` → `Assets/_Project/Art/Models/Banana/SM_Banana_Blender.glb` (glb, `place_in_scene=false`, `target_size=0`).
4. glb içindeki mesh'leri `SM_Banana_LOD0/LOD1.asset`'e kopyala, **Y ekseninde 180° döndürerek** (glb importu sapı +X'e koyuyor; 180° dönüş sarmalamayı bozmaz).
5. `BananaVisualTests.BananaMeshAssets_FromBlender_FitBudgetAndLayout` bütçe ve yönü kontrol eder.

## Zümrüt muz (2026-12-09)
- `Tools/Blender/emerald_mesh.py`: aynı düzen (X boyunca ~0,21 m, +Y kavis, sap −X), altıgen kesit, her halka yarım adım döner → üçgen yüzeyler (kesilmiş mücevher), çiçek ucu sivri kristal. Submesh 0 = gövde, 1 = sap koçanı (altın materyal).
- `SM_BananaEmerald_LOD0` 94 üçgen, `SM_BananaEmerald_LOD1` 70 üçgen (`Assets/_Project/Meshes/`). Kaynak glb: `Art/Models/Banana/SM_BananaEmerald_Blender_1.glb` (yanındaki `SM_BananaEmerald_Blender.glb` sap alt-mesh'i olmayan ilk deneme; silinebilir).
- Tuzak: Blender 5.3'te `bm.to_mesh` yüz malzeme indekslerini mesh'te var olan slot sayısına kırpıyor → malzemeleri `to_mesh`'ten **önce** ekle (yoksa submesh 1 kaybolur).
- Test: `BananaVisualTests.KindArtAsset_IsWired_AndEmeraldIsABlenderCrystal`.

## Açık
- Şekil varyantları (düz / çok kıvrık muz) şimdilik yok. Grup başına mesh seçimi artık var (`KindGroups.MeshFor`, zümrüt için); varyant eklemek bunun üzerine kurulabilir.
