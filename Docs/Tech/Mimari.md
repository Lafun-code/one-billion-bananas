# Mimari

## Klasör yapısı
```
Assets/_Project/
  Scripts/Core/        BillionBananas.Core (Unity'ye bağımsız oyun durumu)
    EconomyState, UpgradeDefinition (SO), UpgradeState, NumberFormat, CarrierLoad
  Scripts/Gameplay/    BillionBananas.Gameplay (Core, Unity.InputSystem)
    GameSession, Banana, BananaPool, BananaPile, SellBox, Bucket, Wheelbarrow, SellRamp,
    FirstPersonController, PlayerHands, IInteractable, ICarrier, UpgradeTerminal, UnlockOnUpgrade
  Scripts/Core/BeltNetwork, BuildCatalog   bant ağı (hücre, parça, sabit adımlı akış) + yapı fiyatları
  Scripts/Gameplay/Build/  BuildGrid, BuildMode, BeltVisual, BeltItemRenderer (yapı modu + görünür otomasyon)
  Scripts/UI/          BillionBananas.UI (Core, Gameplay, TMP, UGUI)
    Hud, UpgradePanel
  Input/BananaControls.inputactions   (map "Player": Move, Look, Jump, Sprint, Grab, Drop, Interact, ToggleUpgrades, Cancel)
  Data/Upgrades/       8 UpgradeDefinition (carry, price, run_speed, throw_power, bucket, bucket_capacity,
                       wheelbarrow, wheelbarrow_capacity)
  Prefabs/             Banana, Bucket, Wheelbarrow, Player
  Art/ThirdParty/      TropicalNature, BeachLowPoly, BeachProps (itch.io, kendi Materials/ klasörleriyle)
  Art/Models/          SM_Island_Ground (ada zemini mesh'i)
  Prefabs/Env/         PF_Env_* çevre prefab'ları (model + collider)
  Materials/           Sand, Sea, BananaYellow, Wood, Terminal, PalmTrunk, PalmLeaf, Bucket, Wheelbarrow
  Scenes/Beach_Prototype.unity        (build index 0)
  Tests/EditMode/      Core testleri
  Tests/PlayMode/      havuz, satış kutusu, kova, el arabası testleri
Assets/TextMesh Pro/   TMP Essential Resources (paket standardı)
```

## Bağımlılık ve durum kuralları
- Oyun durumu sadece `GameSession.Request*` ile değişir (ileride ServerRpc). Static gameplay singleton yok; referanslar sahnede bağlanır.
- Gameplay UI'ı bilmez: `UpgradeTerminal.OpenChanged`, `SellBox.Sold`, `ICarrier.Changed` gibi event'lere UI abone olur.
- Etkileşim: `PlayerHands` kameradan ışın atar; E → `IInteractable.Interact` (terminal, kova, el arabası).
- Toplu taşıyıcılar (L4): `ICarrier` (Label, Count, Capacity, Changed) — HUD elde olanı (`PlayerHands.HeldCarrier`) gösterir. Sayı mantığı saf C# `CarrierLoad`'da (kapasite sınırı, saniye başı doluşta kesir birikimi). Yeni taşıyıcı = `ICarrier` + `CarrierLoad` + `GameSession.RequestTake` / `SellBox.SellBulk`.
- El arabası: E ile tutulunca oyuncu köküne kinematik çocuk olur; katı collider'lar kapanır (CharacterController takılmaz), sadece trigger `Sensor` açık kalır → `SellRamp` trigger'ı onu görüp `EmptyInto(SellBox)` çağırır. Oyuncu hızı `FirstPersonController.SpeedMultiplier` (0,8). Bırakınca önüne konur (duvar SphereCast'i), dinamik olur.
- Elde tutulan muzlar kinematik + trigger: oyuncuyu itmez, satış trigger'ını tetiklemez.
- Muz sayısı korunumu: `Yığın + Satılan + Yolda (fizik muz + kova + el arabası) = 1.000.000.000`. Havuz geri dönüşümü ve haritadan düşen muz `RequestReturn` ile yığına iade eder; haritadan düşen kova/el arabası içeriğiyle başlangıç noktasına döner.

## Fizik notları
- Muz: `Rigidbody` + basit `CapsuleCollider` (veya 2-3 capsule compound) — mesh collider değil
- Çok sayıda muz için: belirli sayıdan sonra eski muzları birleştir / dondur, sadece sayaç artsın
- `Physics.defaultSolverIterations` ve sleep threshold yığın stabilitesi için ayarlanacak

## Ekonomi
- Muz sayıları: `long` (tam sayı, kesin). Para: `double` (prestige çarpanlarıyla büyür). Karar: 2026-12-06
