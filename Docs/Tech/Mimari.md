# Mimari

## Klasör yapısı (öneri)
```
Assets/_Project/
  Scripts/   (Bananas, Economy, UI, Core)
  Prefabs/
  Materials/
  Models/
  Scenes/
  ScriptableObjects/  (upgrade & muz verileri)
```

## Fizik notları
- Muz: `Rigidbody` + basit `CapsuleCollider` (veya 2-3 capsule compound) — mesh collider değil
- Çok sayıda muz için: belirli sayıdan sonra eski muzları birleştir / dondur, sadece sayaç artsın
- `Physics.defaultSolverIterations` ve sleep threshold yığın stabilitesi için ayarlanacak

## Ekonomi
- Muz sayıları: `long` (tam sayı, kesin). Para: `double` (prestige çarpanlarıyla büyür). Karar: 2026-12-06
