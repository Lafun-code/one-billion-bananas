# El Arabası (taşıma kademesi 4) — Tasarım + Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Adımlar `- [ ]` ile işaretlenir.

**Goal:** Kovadan sonraki taşıma kademesi: 500 muz taşıyan, itilen bir el arabası. Yığında doldurulur, satış tezgâhının yanındaki **satış rampasına** itilince içeriği tek seferde satılır. [[Design/Oynanis]] "İlerleme: taşıma kademeleri" #4, [[Tech/Optimizasyon]] L4.

## Tasarım

**Niyet:** Kova (~25/sn) → el arabası (~200/sn) sıçraması; oyuncu daha büyük bir alete geçtiğini hissetsin. Coop'ta iki kişiyle itme ileriye bırakıldı.

**Hedefler**
- `long` muz sayısı tutan araba (fizik muz yok), dolulukla artan 12 görsel muz (kova deseni, L4).
- Upgrade `wheelbarrow` (El Arabası, önkoşul `bucket_capacity` ≥ 1) → araba terminal yanında belirir (`UnlockOnUpgrade`).
- Upgrade `wheelbarrow_capacity` (Büyük Araba) → +250/seviye (500 → 1.250).
- Durum sadece `GameSession.Request*` ile; korunum `Yığın + Satılan + Yolda == 1e9` her durumda (haritadan düşme dahil: araba başlangıç noktasına döner, içerik korunur).

**Kapsam dışı / anti-hedef:** Coop itme, gerçek araba fiziği (tekerlek torku, devrilme), yığının görsel küçülmesi (L1), ses/juice. Araba hiçbir koşulda muz yaratmamalı veya yok etmemeli.

**Yaklaşımlar**
1. **Tut-ve-it (seçilen):** E ile kollarından tut; araba oyuncunun önüne bağlanır (kinematik, katı collider'lar kapalı, sadece trigger "sensör" açık), oyuncu %80 hızla yürür. E/sağ tık bırakır → önüne yere koyulur (kova gibi duvar kontrolü). Güvenilir, test edilebilir, FPS kontrolünü bozmaz.
2. **Fiziksel itme:** Araba dinamik rigidbody; oyuncu `OnControllerColliderHit` ile iter. Daha "gerçek" ama devrilme, takılma, yokuşta kayma → prototipte sinir bozucu ve test edilmesi zor.
3. **Joint ile bağlama:** Oyuncuya `ConfigurableJoint`. Fizik hissi iyi ama CharacterController (kinematik) ile joint titrer; ayar maliyeti yüksek.

Karar (oturum kararı, kullanıcı değiştirebilir): 1. Durum mantığı (`CarrierLoad`) taşıma biçiminden bağımsız; ileride 2'ye geçmek sadece `Wheelbarrow`/`PlayerHands`'i etkiler.

**Etkileşim**
- Bakış + E: "E: el arabasını tut". Tutarken kova alınamaz; elde muz/kova varsa önce bırakılır.
- Yığına bakıp **sol tık basılı tut** → saniyede `FillRate` (250) muz dolar (`RequestTake`); kesirler biriktirilir (`CarrierLoad.FillQuota`).
- Satış rampası (`SellRamp`, tezgâhın sağında, trigger): araba (itilen ya da serbest) rampanın üstündeki trigger'a girince içerik `SellBox.SellBulk` ile satılır — "+$" popup'ı mevcut `Sold` event'inden gelir.
- Düşme: `y < KillY` → başlangıç pozuna dön, içerik korunur.
- HUD: kova sayacı genelleşir → `ICarrier` (Label, Count, Capacity, Changed). "El arabası: 120 / 500".

**Sahne:** Araba terminal yakınında (başta kapalı). Rampa tezgâhın sağında, yığın tarafından yükselen kalas + üstte platform; platformun üstünde trigger.

**Denge (ilk tahmin):** El Arabası $2.500 (tek seviye). Büyük Araba $4.000 ×2 (3 seviye). $8/muz'da dolu araba = $4.000.

**Builder'a kalanlar:** Model primitive'lerden (kasa, tekerlek, kollar, ayaklar). Malzeme: yeni `Wheelbarrow` (kırmızı metal) + mevcut `Wood`.

## Dosyalar
```
Scripts/Core/CarrierLoad.cs          saf C#: Count, Capacity, Room, FillQuota(rate, dt), Add, TakeAll
Scripts/Gameplay/ICarrier.cs         HUD için ortak arayüz (Bucket + Wheelbarrow)
Scripts/Gameplay/Wheelbarrow.cs      IInteractable + ICarrier; CarrierLoad kullanır
Scripts/Gameplay/SellRamp.cs         trigger → Wheelbarrow.EmptyInto(SellBox)
Scripts/Gameplay/PlayerHands.cs      HeldWheelbarrow, UpdateWithWheelbarrow, PickUp/Release
Scripts/Gameplay/FirstPersonController.cs  SpeedMultiplier
Scripts/Gameplay/Bucket.cs           ICarrier
Scripts/UI/Hud.cs                    CarrierText (FormerlySerializedAs BucketText)
Data/Upgrades/wheelbarrow*.asset
Prefabs/Wheelbarrow.prefab, Materials/Wheelbarrow.mat
Tests/EditMode/CarrierLoadTests.cs
Tests/PlayMode/WheelbarrowTests.cs
```

## Görevler
- [ ] 1. `CarrierLoad` + EditMode testleri (kapasite sınırı, kesirli doluş birikimi, oda yoksa 0, TakeAll, negatif girdiler). Commit.
- [ ] 2. `ICarrier`, `Wheelbarrow`, `SellRamp` + PlayMode testleri: doldurma sınırı/korunum, yığın azken kalanı alır, düşünce eve döner + sayı korunur, rampaya girince satar, kapasite upgrade senkronu. Commit.
- [ ] 3. `PlayerHands` / `FirstPersonController` / `Hud` entegrasyonu + PlayMode testi (tut → ebeveyn/kinematik/hız çarpanı, bırak → serbest). Commit.
- [ ] 4. Upgrade asset'leri, materyal, prefab, sahne (araba + `UnlockOnUpgrade` + rampa + Catalog). Commit.
- [ ] 5. Tüm testler (EditMode + PlayMode), play mode console temiz, ekran görüntüsü, frame time. Devlog + Mimari. Commit.

## Review Focus
1. Korunum: doldurma, satış, düşme, kapasite değişimi sonrası `Yığın + Satılan + Yolda == 1e9`.
2. Yığın biterken doldurma: kalan 3 iken 250 istenirse 3 gelir.
3. Çift satış: rampada `OnTriggerStay` her adımda çağrılır → boş arabada `SellBulk` çağrılmaz.
4. Tutarken CharacterController arabaya takılmamalı (katı collider'lar kapalı).
