# İlk Prototip (Dikey Dilim) — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Sahilde FPS karakterle 1 milyarlık yığından muz alıp satış kutusuna taşıyıp/fırlatıp para kazanılan, terminalden 6 upgrade (kova dahil) alınabilen oynanabilir prototip — "ilk 10 dakika eğlenceli mi?" sorusunu cevaplamak için.

**Architecture:** Oyun durumu (yığın, satılan, para, upgrade seviyeleri) Unity'den bağımsız saf C# sınıflarında (`EconomyState`, `UpgradeState`) tutulur ve tek giriş noktası `GameSession` üzerinden komutlarla (`RequestTake`, `RequestSell`, `RequestBuyUpgrade`) değişir — ileride ServerRpc olmaya hazır ([[Tech/Online]]). Yığın bir sayıdır; fizikli muzlar 400'lük havuzdan gelir ([[Tech/Optimizasyon]]). Görseller primitive placeholder.

**Tech Stack:** Unity 6000.6.8f1, URP 17.6, Input System 1.20.1 (`activeInputHandler: 1` = sadece yeni sistem), uGUI + TextMeshPro, Unity Test Framework (NUnit, EditMode + PlayMode), MCP for Unity.

**Spec:** `Docs/Design/Oynanis.md` (bölüm "İlk prototip (dikey dilim) kapsamı"), `Docs/Tech/Optimizasyon.md`, `Docs/Tech/Online.md`, `Docs/Tech/Mimari.md`.

## Global Constraints
- Çalışma yeri: Unity'nin açık tuttuğu klasör (`D:/unityProjects/1-billion-bananas`), dal `prototype`. `.mcp.json`'a dokunma, commit etme.
- Tüm proje kodu/asset'i `Assets/_Project/` altında.
- Muz sayıları `long`, para `double`.
- Başlangıç yığını `1_000_000_000`, başlangıç parası `0`, muz taban değeri `$1`.
- Aynı anda en fazla `400` fizikli muz (havuz sınırı).
- Fizik muz collider'ı `CapsuleCollider` (mesh collider değil).
- Oyun durumu sadece `GameSession`'ın `Request*` metotlarıyla değişir; MonoBehaviour'lar `EconomyState`'e doğrudan yazmaz. Gameplay durumu tutan static singleton yok (`GameSession` sahnede referansla bulunur).
- Her script sonrası: derlemenin bitmesini bekle (`mcpforunity://editor/state` → `data.compilation.is_compiling == false`), `read_console` ile hata yok.
- Namespace'ler: `BillionBananas.Core`, `BillionBananas.Gameplay`, `BillionBananas.UI`, `BillionBananas.Tests`.
- Sayı formatı Türkçe: binlik ayırıcı `.`, ondalık `,`.

## Review Focus
1. **Muz sayısı korunumu:** havuz sınırı yüzünden geri dönüştürülen ya da haritadan düşen (y < -10) muz kaybolmamalı → yığına geri döner. Değişmez: `PileRemaining + BananasSold + InFlight == 1_000_000_000`. Test: Task 2 `ReturnToPile_RestoresCount`, Task 5 `RecycledBanana_ReturnsToPile`.
2. **Yığın bitmek üzereyken almak:** kalan 3 iken 5 istemek 3 vermeli, 0 iken hiçbir şey spawn etmemeli. Test: Task 2 `TakeFromPile_ClampsToRemaining`, `TakeFromPile_WhenEmpty_ReturnsZero`.
3. **Aynı muzun iki kez satılması:** muz kutuya girdikten sonra (birden fazla trigger collider / aynı frame) tekrar satılmamalı. Test: Task 6 `SellBox_SellsBananaOnlyOnce`.
4. **Yetersiz para / maksimum seviye / önkoşul eksik:** satın alma başarısız olmalı ve para değişmemeli. Test: Task 3 `TryBuy_*`.
5. **Elde muz varken satış:** elde tutulan (kinematik) muz kutu trigger'ına girince satılmamalı, sadece bırakılan/fırlatılan satılır. Test: Task 6 `SellBox_IgnoresHeldBanana`.

---

## Dosya yapısı
```
Assets/_Project/
  Scripts/Core/          BillionBananas.Core.asmdef
    EconomyState.cs        yığın/satılan/para + komutlar + Changed eventi
    UpgradeDefinition.cs   ScriptableObject: id, maliyet eğrisi, değer eğrisi, önkoşul
    UpgradeState.cs        seviyeler + TryBuy + Value
    NumberFormat.cs        Grouped(long), Short(double), Money(double)
  Scripts/Gameplay/      BillionBananas.Gameplay.asmdef (Core, Unity.InputSystem)
    GameSession.cs         tek giriş noktası; EconomyState + UpgradeState + katalog
    Banana.cs              Rigidbody muz; IsHeld, IsSold bayrakları
    BananaPool.cs          400'lük havuz, en eskiyi geri dönüştür → yığına iade
    BananaPile.cs          görsel yığın + "buradan al" hedefi
    SellBox.cs             trigger; muz → RequestSell; kovayı boşaltma
    Bucket.cs              taşınabilir alet; long Count tutar, birkaç görsel muz
    FirstPersonController.cs  CharacterController hareket/bakış/zıplama/koşma
    PlayerHands.cs         raycast etkileşimi: al, tut, fırlat, bırak, kova
    UpgradeTerminal.cs     E ile upgrade panelini açar
  Scripts/UI/            BillionBananas.UI.asmdef (Core, Gameplay, TMP, UGUI)
    Hud.cs                 para, kalan, satılan, nişangâh, etkileşim ipucu
    UpgradePanel.cs        upgrade listesi + satın al butonları
  Input/BananaControls.inputactions
  Data/Upgrades/*.asset  6 UpgradeDefinition
  Prefabs/Banana.prefab, Bucket.prefab, Player.prefab
  Materials/ (Sand, Sea, BananaYellow, Wood, Terminal)
  Scenes/Beach_Prototype.unity
  Tests/EditMode/        BillionBananas.Tests.EditMode.asmdef
  Tests/PlayMode/        BillionBananas.Tests.PlayMode.asmdef
```

---

### Task 1: Test altyapısı + Core asmdef

**Files:**
- Modify: `Packages/manifest.json` (+ Unity'nin güncellediği `Packages/packages-lock.json`)
- Create: `Assets/_Project/Scripts/Core/BillionBananas.Core.asmdef`
- Create: `Assets/_Project/Tests/EditMode/BillionBananas.Tests.EditMode.asmdef`
- Create: `Assets/_Project/Tests/EditMode/SmokeTests.cs`

- [ ] **Step 1:** `manage_packages` ile `com.unity.test-framework` ekle (Unity 6000.6'nın önerdiği sürüm). Çözümlenmesini bekle.
- [ ] **Step 2:** Core asmdef (`rootNamespace: BillionBananas.Core`, referans yok). EditMode test asmdef: `includePlatforms: ["Editor"]`, references `BillionBananas.Core`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `overrideReferences: true`, `precompiledReferences: ["nunit.framework.dll"]`, `defineConstraints: ["UNITY_INCLUDE_TESTS"]`.
- [ ] **Step 3:** `SmokeTests.Passes()` → `Assert.Pass()`.
- [ ] **Step 4:** `run_tests` (EditMode). Beklenen: 1 passed.
- [ ] **Step 5:** Commit — `chore: add test framework and core assembly` (`manifest.json`, `packages-lock.json`, yeni dosyalar + `.meta`'lar). Not: `packages-lock.json` kullanıcının önceki lock değişikliğini de içerir; lock üretilmiş dosya olduğu için kabul.

### Task 2: EconomyState

**Files:**
- Create: `Assets/_Project/Scripts/Core/EconomyState.cs`
- Test: `Assets/_Project/Tests/EditMode/EconomyStateTests.cs`

**Interfaces — Produces:**
```csharp
public sealed class EconomyState {
  public const long TotalBananas = 1_000_000_000;
  public EconomyState(long pileRemaining = TotalBananas, long sold = 0, double money = 0);
  public long PileRemaining { get; }   public long BananasSold { get; }
  public long InFlight { get; }        // yığından alınmış, henüz satılmamış
  public double Money { get; }
  public event System.Action Changed;
  public long TakeFromPile(long requested);            // gerçekten alınanı döner, InFlight += alınan
  public void ReturnToPile(long count);                // InFlight -= count, PileRemaining += count
  public void Sell(long count, double valuePerBanana); // InFlight -= count, Sold += count, Money += count*value
  public bool TrySpend(double cost);
  public bool IsComplete { get; }                      // PileRemaining == 0 && InFlight == 0
}
```

- [ ] **Step 1: Testleri yaz** (`[TestFixture] EconomyStateTests`):
  - `NewState_HasBillionInPile` → `PileRemaining == 1_000_000_000`, `Money == 0`.
  - `TakeFromPile_ClampsToRemaining` → `new EconomyState(3)`, `TakeFromPile(5) == 3`, `PileRemaining == 0`, `InFlight == 3`.
  - `TakeFromPile_WhenEmpty_ReturnsZero` → `new EconomyState(0).TakeFromPile(1) == 0`.
  - `Sell_AddsMoneyAndSold` → `Take(10)`, `Sell(10, 2.0)` → `Money == 20`, `BananasSold == 10`, `InFlight == 0`.
  - `ReturnToPile_RestoresCount` → `Take(5)`, `ReturnToPile(5)` → `PileRemaining == 1e9`, `InFlight == 0`.
  - `Conservation_HoldsAfterMixedOps` → Take 100, Sell 40, Return 30 → `PileRemaining + BananasSold + InFlight == TotalBananas`.
  - `TrySpend_Insufficient_ReturnsFalseAndKeepsMoney` / `TrySpend_Sufficient_Deducts`.
  - `Changed_FiresOnEachMutation` → Take, Sell, Return, başarılı TrySpend'de event sayacı 4; başarısız TrySpend'de artmaz.
  - `IsComplete_OnlyWhenPileAndInFlightZero`.
- [ ] **Step 2:** Testleri çalıştır → derleme hatası/FAIL.
- [ ] **Step 3:** Uygula. `Sell`/`ReturnToPile` `count > InFlight` ise `InFlight`'a kırpar (negatif olamaz); `count <= 0` no-op.
- [ ] **Step 4:** EditMode testleri → hepsi PASS.
- [ ] **Step 5:** Commit — `feat(core): economy state with pile conservation`.

### Task 3: UpgradeDefinition + UpgradeState

**Files:**
- Create: `Assets/_Project/Scripts/Core/UpgradeDefinition.cs`, `UpgradeState.cs`
- Test: `Assets/_Project/Tests/EditMode/UpgradeTests.cs`

**Interfaces — Produces:**
```csharp
public enum ValueMode { Add, Multiply }
[CreateAssetMenu(menuName = "Billion Bananas/Upgrade")]
public sealed class UpgradeDefinition : ScriptableObject {
  public string Id; public string DisplayName; [TextArea] public string Description;
  public int MaxLevel = 1;
  public double BaseCost = 10; public double CostMultiplier = 2;
  public ValueMode Mode; public float BaseValue; public float PerLevel;
  public UpgradeDefinition Requires; public int RequiresLevel = 1;
  public double CostForLevel(int currentLevel);   // BaseCost * CostMultiplier^currentLevel
  public float ValueAt(int level);                // Add: Base + Per*level ; Multiply: Base * Per^level
}
public sealed class UpgradeState {
  public event System.Action Changed;
  public int GetLevel(UpgradeDefinition def);           // bilinmeyen → 0
  public float Value(UpgradeDefinition def);            // def.ValueAt(GetLevel(def))
  public bool CanBuy(UpgradeDefinition def, EconomyState eco);
  public bool TryBuy(UpgradeDefinition def, EconomyState eco);
  public IReadOnlyDictionary<string,int> Levels { get; } // kayıt/ağ için Id → seviye
}
```

- [ ] **Step 1: Testleri yaz** (test içinde `ScriptableObject.CreateInstance<UpgradeDefinition>()`, `TearDown`'da `Object.DestroyImmediate`):
  - `CostForLevel_GrowsGeometrically` → Base 10, Mult 2: level0=10, level2=40.
  - `ValueAt_Add` → Base 1, Per 1: level 4 = 5. `ValueAt_Multiply` → Base 1, Per 2: level 3 = 8.
  - `TryBuy_Insufficient_FailsAndKeepsMoney`.
  - `TryBuy_Success_DeductsAndLevelsUp` → money 100, cost 10 → money 90, level 1, Changed fired.
  - `TryBuy_AtMaxLevel_Fails`.
  - `TryBuy_PrereqUnmet_Fails` / `TryBuy_PrereqMet_Succeeds`.
- [ ] **Step 2:** Çalıştır → FAIL.
- [ ] **Step 3:** Uygula. Seviyeler `Dictionary<string,int>` (anahtar `def.Id`).
- [ ] **Step 4:** PASS.
- [ ] **Step 5:** Commit — `feat(core): upgrade definitions and state`.

### Task 4: NumberFormat

**Files:** Create `Assets/_Project/Scripts/Core/NumberFormat.cs`; Test `Assets/_Project/Tests/EditMode/NumberFormatTests.cs`

**Interfaces — Produces:** `public static class NumberFormat { string Grouped(long v); string Short(double v); string Money(double v); }`

- [ ] **Step 1: Testler:** `Grouped(1_000_000_000) == "1.000.000.000"`, `Grouped(0) == "0"`; `Short(999) == "999"`, `Short(1_500) == "1,5K"`, `Short(2_000_000) == "2M"`, `Short(1_250_000_000) == "1,25B"`; `Money(12.5) == "$12,50"`, `Money(1_500) == "$1,5K"`.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula (`CultureInfo("tr-TR")` yerine sabit kurallar — build'de kültür eksikliğine karşı; Short en fazla 2 ondalık, sondaki sıfırlar atılır; Money < 1000 iken 2 ondalık). **Step 4:** PASS.
- [ ] **Step 5:** Commit — `feat(core): turkish number formatting`.

### Task 5: Sahne, input, GameSession, muz, havuz, yığın

**Files:**
- Create: `Assets/_Project/Scripts/Gameplay/BillionBananas.Gameplay.asmdef` (refs: Core, `Unity.InputSystem`)
- Create: `GameSession.cs`, `Banana.cs`, `BananaPool.cs`, `BananaPile.cs`
- Create: `Assets/_Project/Input/BananaControls.inputactions`
- Create: `Assets/_Project/Prefabs/Banana.prefab`, materials, `Assets/_Project/Scenes/Beach_Prototype.unity`
- Create: `Assets/_Project/Tests/PlayMode/BillionBananas.Tests.PlayMode.asmdef`, `BananaPoolTests.cs`

**Interfaces — Produces:**
```csharp
public sealed class GameSession : MonoBehaviour {
  public UpgradeDefinition[] Catalog;          // inspector
  public double BaseBananaValue = 1;
  public UpgradeDefinition PriceUpgrade;       // Multiply → değer çarpanı (null ise ×1)
  public EconomyState Economy { get; }  public UpgradeState Upgrades { get; }
  public double CurrentBananaValue { get; }    // BaseBananaValue * Upgrades.Value(PriceUpgrade)
  public long RequestTake(long count);         // Economy.TakeFromPile
  public void RequestReturn(long count);
  public void RequestSell(long count);         // CurrentBananaValue ile
  public bool RequestBuyUpgrade(UpgradeDefinition def);
}
public sealed class Banana : MonoBehaviour { public Rigidbody Body; public bool IsHeld; public bool IsSold; public float SpawnTime; }
public sealed class BananaPool : MonoBehaviour {
  public Banana Prefab; public int Capacity = 400; public GameSession Session; public float KillY = -10f;
  public Banana Spawn(Vector3 pos, Quaternion rot);   // dolu ise en eski serbest (IsHeld=false) muzu geri dönüştürür → Session.RequestReturn(1)
  public void Despawn(Banana b);                      // havuza iade, sayıya dokunmaz
  public int ActiveCount { get; }
}
public sealed class BananaPile : MonoBehaviour {
  public GameSession Session; public BananaPool Pool; public Transform Visual; public Transform SpawnPoint;
  public int Take(int count, List<Banana> spawned); // RequestTake + Pool.Spawn; gerçekten alınan sayı
}
```

- [ ] **Step 1: Input asset** — map `Player`: `Move` (Vector2, WASD 2DVector), `Look` (Vector2, `<Mouse>/delta`), `Jump` (`<Keyboard>/space`), `Sprint` (`<Keyboard>/leftShift`), `Grab` (`<Mouse>/leftButton`), `Drop` (`<Mouse>/rightButton`), `Interact` (`<Keyboard>/e`), `ToggleUpgrades` (`<Keyboard>/tab`). C# sınıfı üretme; script'ler `InputActionAsset.FindAction("Player/…")` ile kullanır.
- [ ] **Step 2: PlayMode testleri yaz** (`BananaPoolTests`, sahnesiz; test kendi GameObject'lerini kurar, `Capacity = 3`):
  - `Spawn_UpToCapacity_AllActive` → 3 spawn, `ActiveCount == 3`.
  - `RecycledBanana_ReturnsToPile` → session'dan 4 al, 4 spawn → `ActiveCount == 3`, `Economy.InFlight == 3`, `PileRemaining == TotalBananas - 3`.
  - `HeldBanana_IsNotRecycled` → ilk muz `IsHeld = true`, 4. spawn ilkini değil 2.'yi geri dönüştürür.
  - `FallenBanana_ReturnsToPile` → muzu `y = -20`'ye koy, bir FixedUpdate bekle → `InFlight` 1 azalır, `ActiveCount` 1 azalır.
- [ ] **Step 3:** FAIL. **Step 4:** Script'leri uygula. Muz prefab: Capsule primitive (scale ~(0.12,0.1,0.12), yatık), `Rigidbody` (mass 0.15, `Interpolate` sadece tutulurken), `CapsuleCollider`; layer `Banana` (yeni layer). Banana↔Banana çarpışması açık.
- [ ] **Step 5:** PlayMode PASS.
- [ ] **Step 6: Sahne `Beach_Prototype`** (MCP ile):
  - Directional Light sıcak (renk ~#FFE2B0, rotasyon (50,-30,0)), skybox varsayılan.
  - Kum zemin: Plane 60×60 (`Sand` #E9D3A1). Deniz: Plane, z=+30 tarafında, y=-0.3 (`Sea` #2BB3C0).
  - Yığın: dome = Sphere scale (12,6,12) y=0, `BananaYellow` #F6D13B; `BananaPile` + SpawnPoint yığının oyuncuya bakan yüzünde (yaklaşık (0,3,-5)).
  - Satış tezgâhı: z=-12 civarı, ahşap kutu (Cube, `Wood` #A0673A) — Task 6'da `SellBox` eklenecek.
  - Terminal: x=-8, z=-8 küçük kulübe (Cube) — Task 8.
  - 4–6 palmiye placeholder (silindir gövde + yeşil küre).
  - `GameSession` objesi, `BananaPool` objesi.
  - Sahneyi `EditorBuildSettings`'e ilk sahne olarak ekle.
- [ ] **Step 7:** Console'da hata yok. Commit — `feat: beach scene, game session, banana pool and pile`.

### Task 6: SellBox

**Files:** Create `Assets/_Project/Scripts/Gameplay/SellBox.cs`; Test `Assets/_Project/Tests/PlayMode/SellBoxTests.cs`; Modify scene.

**Interfaces — Consumes:** `GameSession.RequestSell`, `BananaPool.Despawn`, `Banana.IsHeld/IsSold`.
**Produces:** `public sealed class SellBox : MonoBehaviour { public GameSession Session; public BananaPool Pool; public event Action<long, Vector3> Sold; public void SellBulk(long count); }` — trigger `OnTriggerEnter`: `Banana` (IsHeld=false, IsSold=false) → `IsSold=true`, `Session.RequestSell(1)`, `Pool.Despawn`, `Sold` eventi.

- [ ] **Step 1: Testler:**
  - `SellBox_SellsThrownBanana` → muzu kutu trigger'ının üstüne bırak, yerçekimiyle düşsün (maks 2 sn bekle) → `BananasSold == 1`, `Money == 1`.
  - `SellBox_SellsBananaOnlyOnce` → kutuya iki trigger collider ekle, muz ikisine de girsin → `BananasSold == 1`.
  - `SellBox_IgnoresHeldBanana` → `IsHeld=true`, kinematik muzu trigger içine taşı → `BananasSold == 0`.
  - `SellBulk_SellsCount` → 50 al, `SellBulk(50)` → `BananasSold == 50`.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula; sahnedeki tezgâha ekle (trigger kutusu tezgâh üstünde, ~(2,1,2), içi görünür sepet). **Step 4:** PASS.
- [ ] **Step 5:** Commit — `feat: sell box`.

### Task 7: FPS kontrol + eller (al / tut / fırlat / bırak)

**Files:** Create `FirstPersonController.cs`, `PlayerHands.cs`, `Assets/_Project/Prefabs/Player.prefab`; Modify scene (Main Camera → Player'ın çocuğu).

**Interfaces — Produces:**
```csharp
public sealed class FirstPersonController : MonoBehaviour {
  public InputActionAsset Actions; public GameSession Session; public UpgradeDefinition SpeedUpgrade;
  public float LookSensitivity = 0.1f; public float SprintMultiplier = 1.6f; public float JumpHeight = 1.1f; public float Gravity = -20f;
  public void SetInputEnabled(bool enabled);
  // yürüme hızı = Session.Upgrades.Value(SpeedUpgrade) (taban 5)
}
public sealed class PlayerHands : MonoBehaviour {
  public InputActionAsset Actions; public Camera Cam; public Transform HoldAnchor; public GameSession Session;
  public BananaPile Pile; public float Reach = 3.5f;
  public UpgradeDefinition CarryUpgrade, ThrowUpgrade;  // Carry: Add base 1 per 1 (maks 5); Throw: Multiply base 1 per 1.25
  public float MinThrowForce = 2f, MaxThrowForce = 12f, ChargeTime = 1f;
  public string CurrentPrompt { get; }     // HUD için: "Sol tık: muz al", "E: kovayı al" …
  public float Charge01 { get; }
  public int HeldCount { get; }
  public void SetInputEnabled(bool enabled);
}
```
Davranış:
- Elde bir şey yokken, Grab'e basınca ışın yığına değiyorsa → `Pile.Take(carryCapacity)`; muzlar kinematik + `IsHeld=true`, HoldAnchor'a küçük ofsetlerle dizilir.
- Elde muz varken Grab basılı → `Charge01` dolar; bırakınca muzları serbest bırak, kamera ileri yönünde `Lerp(Min,Max,Charge01) * Value(ThrowUpgrade)` impulse (birden çoksa ±%10 rastgele saçılma).
- Drop (sağ tık) → hızsız serbest bırak.
- Yerdeki serbest muza bakıp Grab → onu al (kapasite dolana kadar).
- `Cursor.lockState = Locked`; upgrade paneli açıkken hareket/bakış/eller `SetInputEnabled(false)`.

- [ ] **Step 1:** Uygula (girdi/kamera davranışı otomatik test edilmez; mantık Core'da test edildi).
- [ ] **Step 2:** Play mode'a gir; console'da hata yok; `manage_camera` ekran görüntüsü ile yığın ve tezgâh görünüyor.
- [ ] **Step 3:** Kullanıcıya elle deneme listesi: yürü/koş/zıpla, yığından muz al, kutuya at → para artar, uzağa fırlat, sağ tık bırak, yerden geri al.
- [ ] **Step 4:** Commit — `feat: first-person controller and hands`.

### Task 8: HUD, upgrade terminali, upgrade varlıkları

**Files:** Create `Assets/_Project/Scripts/UI/BillionBananas.UI.asmdef`, `Hud.cs`, `UpgradePanel.cs`, `Assets/_Project/Scripts/Gameplay/UpgradeTerminal.cs`, `Assets/_Project/Data/Upgrades/*.asset`; Modify scene (Canvas).

**Upgrade varlıkları:**
| Id | Ad | Max | Cost | ×Mult | Mode | Base | Per | Requires |
|---|---|---|---|---|---|---|---|---|
| `carry` | Kucak | 4 | 10 | 1.8 | Add | 1 | 1 | — |
| `price` | Olgunlaştırma | 3 | 50 | 4 | Multiply | 1 | 2 | — |
| `run_speed` | Spor Ayakkabı | 3 | 40 | 2 | Add | 5 | 1 | — |
| `throw_power` | Kol Kası | 3 | 30 | 2 | Multiply | 1 | 1.25 | — |
| `bucket` | Kova | 1 | 150 | 1 | Add | 0 | 1 | `carry` L2 |
| `bucket_capacity` | Büyük Kova | 3 | 300 | 2 | Add | 50 | 25 | `bucket` L1 |

**Interfaces:** `Hud` — `Session`'a ve `PlayerHands`'e referans; `Economy.Changed`'de metinleri günceller (her frame string üretme): Para (`NumberFormat.Money`), Kalan (`Grouped`), Satılan (`Grouped`), nişangâh, `CurrentPrompt`, fırlatma şarj çubuğu. `UpgradePanel` — `Catalog`'dan satırlar (ad, seviye x/Max, sonraki maliyet, Satın Al butonu; `CanBuy` false ise pasif, önkoşul eksikse "Gerekli: Kucak 2"); `Upgrades.Changed`/`Economy.Changed`'de yenilenir. `UpgradeTerminal` — oyuncu `Reach` içinde bakıp E'ye basınca paneli açar; Tab her yerden açar/kapar; açıkken imleç serbest, oyuncu girdisi kapalı; Esc/Tab kapatır.

- [ ] **Step 1:** 6 varlığı oluştur (`manage_scriptable_object`), `GameSession.Catalog`'a ve ilgili alanlara bağla.
- [ ] **Step 2:** UI script'lerini uygula; Canvas (Screen Space Overlay, Scale With Screen Size 1920×1080) + TMP metinleri; panel varsayılan kapalı.
- [ ] **Step 3:** Play mode: console temiz; ekran görüntüsünde HUD görünür. Geçici debug: `GameSession`'a `[ContextMenu] Debug_AddMoney1000` ekle, paneli aç, `carry` satın al → seviye 1, para 990 (ekran görüntüsüyle doğrula).
- [ ] **Step 4:** Commit — `feat: hud, upgrade terminal and prototype upgrades`.

### Task 9: Kova

**Files:** Create `Assets/_Project/Scripts/Gameplay/Bucket.cs`, `Assets/_Project/Prefabs/Bucket.prefab`; Modify `PlayerHands.cs`; Test `Assets/_Project/Tests/PlayMode/BucketTests.cs`.

**Interfaces — Produces:** `public sealed class Bucket : MonoBehaviour { public long Count { get; } public int Capacity { get; set; } public long Fill(GameSession s, long requested); public long EmptyInto(SellBox box); public Transform VisualBananas; }` — `Fill` `RequestTake` çağırır, sadece sayı tutar; görselde `Count/Capacity` oranına göre 0–8 sahte muz (fizik yok). `EmptyInto` → `box.SellBulk(Count)`, Count=0. Yere bırakılan kova içindekini korur.

PlayerHands eklemeleri: `bucket` upgrade'i alınınca terminal yanında kova belirir. Kovaya bakıp E → kovayı al (elde muz varsa önce bırakır). Kova eldeyken: yığına bakıp Grab → `Fill(capacity - Count)`; satış kutusuna `Reach` içinde bakıp Grab → `EmptyInto`; E → kovayı yere bırak. Kapasite = `Value(bucket_capacity)`.

- [ ] **Step 1: Testler:** `Fill_ClampsToCapacity` (cap 50, Fill(80) → 50, InFlight 50); `Fill_WhenPileShort_TakesRemaining`; `EmptyInto_SellsAll` (Count 50 → Sold 50, Count 0).
- [ ] **Step 2:** FAIL. **Step 3:** Uygula + prefab (silindir kova). **Step 4:** PASS.
- [ ] **Step 5:** Play mode: console temiz. Commit — `feat: bucket tool`.

### Task 10: Doğrulama + devlog

- [ ] **Step 1:** Tüm EditMode + PlayMode testleri → PASS (çıktıyı not et).
- [ ] **Step 2:** Play mode, console temiz, ekran görüntüsü.
- [ ] **Step 3:** Kullanıcıya oynanış kontrol listesi: ilk 10 dk akışı (el → kucak → kova), fiyatlar çok mu yavaş/hızlı, fırlatma hissi.
- [ ] **Step 4:** `Docs/Devlog/2026-12-06.md`'ye ekle (ne yapıldı, denge rakamları, bilinen eksikler); `Docs/Tech/Mimari.md` klasör yapısını gerçekle eşitle.
- [ ] **Step 5:** Commit — `docs: prototype devlog`.

## Kapsam dışı (bilerek)
Altın/ezik muz, el arabası ve sonrası kademeler, kayıt sistemi, ses, gerçek modeller, maymunlar, coop, isabet bonusu, yığının aşamalı görsel küçülmesi (1e9'da prototipte fark edilmez).
