# Fabrika Assetleri — Cartoon 3D Factory (Free v1.1)

> Bağlantılar: [[Plans/2026-12-09-buyu-kitabi-otomasyon]] · [[Assets/Tropikal Assetler]] · [[Design/Art Design]]

- Yapımcı: **Harning**. Ücretsiz sürüm, 13 low-poly prop, dahili kalın kenar çizgisi (outline), `.glb`.
- Lisans: ticari kullanım serbest, değiştirmek serbest; **dosyaları yeniden dağıtmak yasak** (tek başına ya da paket olarak). Kredi zorunlu değil: "Cartoon 3D Factory by Harning".
- Repo herkese açık olduğu için `.glb` dosyaları ve lisans metni **git'e girmez** (`.gitignore`). `.meta` dosyaları git'te, prefab bağlantıları bozulmaz.

## Kurulum (yeni klon)
1. Paketi indir (`Cartoon3DFactory_Free_v1.1.zip`).
2. `Models/` altından şunları `Assets/_Project/Art/ThirdParty/Cartoon3DFactory/` içine kopyala:
   `belts/conveyor_straight, conveyor_curve_left, conveyor_curve_right, conveyor_end_stop`, `goods/crate_wood, cardboard_box`, `storage/pallet`, `decor/safety_cone, sign_warning` (`.glb`).
3. Unity'de import (glTFast). Prefab'lar yeniden gerekirse: `Billion Bananas/Build Mode Setup`.

## Ölçüler
- Bant: 1 × 1 m hücre, yüzey 0,45 m, akış −Z → +Z. Sol viraj −X'e (Unity), sağ viraj +X'e çıkar.
- `run_loop` klibi (2 sn) = 1 m/sn. `BeltVisual` klibi elle örnekliyor (Animator controller yok).

## Nerede kullanılıyor
| Model | Kullanım |
|---|---|
| 4 bant parçası | `Prefabs/Build/PF_Belt_*` (yapı modu) |
| crate_wood, cardboard_box | (plan) toplu muz demeti görünümü |
| pallet | (plan) Büyü Kitabı kürsüsünün tabanı |
| safety_cone, sign_warning | (plan) dekor, "Maymun İzni Gerekli" |

## Açık
- [ ] Stil: paketin kalın outline'ı bizim low-poly paletimizde yok. Şimdilik olduğu gibi (oyunda iyi duruyor); karar [[Design/Art Design]] açık sorusuyla birlikte.
- [ ] Daha önce eklenen itch.io paketleri (`TropicalNature`, `BeachLowPoly`, `BeachProps`) repo'da duruyor; lisansları yeniden dağıtıma izin veriyor mu kontrol edilmeli.
