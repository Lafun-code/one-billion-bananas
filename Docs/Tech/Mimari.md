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
- Büyük sayılar: `double` veya kendi BigNumber tipi (1e9 int'e sığar ama ilerisi için)
