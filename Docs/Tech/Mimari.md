# Mimari

## Klasör yapısı
```
Assets/_Project/
  Scripts/Core/        BillionBananas.Core (Unity'ye bağımsız oyun durumu)
    EconomyState, UpgradeDefinition (SO), UpgradeState, NumberFormat
  Scripts/Gameplay/    BillionBananas.Gameplay (Core, Unity.InputSystem)
    GameSession, Banana, BananaPool, BananaPile, SellBox, Bucket,
    FirstPersonController, PlayerHands, IInteractable, UpgradeTerminal, UnlockOnUpgrade
  Scripts/UI/          BillionBananas.UI (Core, Gameplay, TMP, UGUI)
    Hud, UpgradePanel
  Input/BananaControls.inputactions   (map "Player": Move, Look, Jump, Sprint, Grab, Drop, Interact, ToggleUpgrades, Cancel)
  Data/Upgrades/       6 UpgradeDefinition (carry, price, run_speed, throw_power, bucket, bucket_capacity)
  Prefabs/             Banana, Bucket, Player
  Materials/           Sand, Sea, BananaYellow, Wood, Terminal, PalmTrunk, PalmLeaf, Bucket
  Scenes/Beach_Prototype.unity        (build index 0)
  Tests/EditMode/      Core testleri
  Tests/PlayMode/      havuz, satış kutusu, kova testleri
Assets/TextMesh Pro/   TMP Essential Resources (paket standardı)
```

## Bağımlılık ve durum kuralları
- Oyun durumu sadece `GameSession.Request*` ile değişir (ileride ServerRpc). Static gameplay singleton yok; referanslar sahnede bağlanır.
- Gameplay UI'ı bilmez: `UpgradeTerminal.OpenChanged`, `SellBox.Sold`, `Bucket.Changed` gibi event'lere UI abone olur.
- Etkileşim: `PlayerHands` kameradan ışın atar; E → `IInteractable.Interact` (terminal, kova).
- Elde tutulan muzlar kinematik + trigger: oyuncuyu itmez, satış trigger'ını tetiklemez.
- Muz sayısı korunumu: `Yığın + Satılan + Yolda (fizik muz + kova) = 1.000.000.000`. Havuz geri dönüşümü ve haritadan düşme `RequestReturn` ile yığına iade eder.

## Fizik notları
- Muz: `Rigidbody` + basit `CapsuleCollider` (veya 2-3 capsule compound) — mesh collider değil
- Çok sayıda muz için: belirli sayıdan sonra eski muzları birleştir / dondur, sadece sayaç artsın
- `Physics.defaultSolverIterations` ve sleep threshold yığın stabilitesi için ayarlanacak

## Ekonomi
- Muz sayıları: `long` (tam sayı, kesin). Para: `double` (prestige çarpanlarıyla büyür). Karar: 2026-12-06
