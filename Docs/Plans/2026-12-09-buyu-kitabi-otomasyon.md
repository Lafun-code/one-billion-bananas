# Plan — Görünür otomasyon: Maymun İşçiler + Konveyör (2026-12-09)

> Bağlantılar: [[Design/GDD]] · [[Design/Oynanis]] · [[Design/Ekonomi]] · [[Tech/Mimari]]
> Durum: **onaylandı (2026-12-09)**. Parça 1 bitti: asset importu, yapı modu, bant ağı, çukura satış, grid çukura hizalı ([[Devlog/2026-12-09]]). 2026-12-09 öğleden sonra: Büyü Kitabı fikri **3 tier'lı maymun sistemine** dönüştü (aşağıda). Parça 2 bitti (aynı gün): çukurun 20 girişi (dik giren düz bant duvarın üstünden ≈18° rampa olur), Bant Yağı upgrade'i, eski otomasyonun kaldırılması, 3 tier'lı maymun istasyonu. Sıradaki: oynanış dengesi (soyma makineleri), kayıt.

## Neden
Eski otomasyon (sabit konveyör / maymun ekibi / muz topu / boru hattı) sayı bazlıydı: upgrade alınınca tesis kendiliğinden belirip görünmez bir hızla muz satıyordu. Oyuncu ne bir şey kuruyor ne de muzun nereden nereye gittiğini görüyordu. Yeni sistemde:
- **Özgür:** oyuncu makineleri haritada istediği yere kurar, hattı kendisi tasarlar.
- **Görünür:** akış, gözle görülen muzlardan oluşur. Çukura gerçekten düşmeyen muz satılmaz.

## Kararlar
| Konu | Karar | Kaynak |
|---|---|---|
| Yerleşim | **1 m grid + yapı modu**: B ile aç/kapat, hayalet önizleme (yeşil/kırmızı), R döndür, sol tık kur, sağ tık kaldır (%100 iade). Grid çukurun açısına hizalı | kullanıcı |
| Toplayıcı | **Maymun işçi, 3 tier** (Basic / Advanced / Ultra): yardımcı maymun → büyücü maymun → altın eldivenli ultra maymun | kullanıcı |
| Hareket | T1 yürür (yığına gidip kucağına alır, banda döner); T2–T3 bandın başında durur, muzlar yığından büyüyle uçar | kullanıcı |
| Yükseltme | Kurulu maymunun yanına gidip **E** ile para vererek bir üst tier'a; yeri ve bant bağlantısı aynı kalır | kullanıcı |
| Muz seçimi | T1 önüne geleni alır; T2 ham (yeşil) muzu atlar; T3 ham atlar + menzildeki altın/zümrütü önce kapar | kullanıcı |
| Bant sınırı | Muzlar tek tek akar (demet yok). Bant **başta yavaş**, "Bant Yağı" upgrade'iyle hızlanır | kullanıcı |
| Satış bağlantısı | Bant çukura **çukur girişlerinden** bağlanır (aşağıda). İleride muz soyma gibi işleme makineleri hatta girecek; ekonomi onlarla dengelenecek | kullanıcı |
| Taşıyıcı | Konveyör bandı (Cartoon 3D Factory paketi: düz, sol/sağ viraj, bitiş) | kullanıcı (asset) |
| Satın alma | Tane tane alınır: her yeni bandın/maymunun fiyatı biraz artar | varsayılan (öneri) |
| Eski otomasyon | Tamamen kaldırılır (`Automation`, `AutomationDriver`, `AutomationFacility`, ağaçtaki 8 düğüm) | varsayılan (öneri) |

## Maymun işçi — 3 tier
Maymun 1 hücrelik bir **istasyonda** durur, yüzü önündeki hücreye bakar; muzu o hücredeki bandın başına koyar. Önünde bant yoksa ya da bant doluysa elindeki muzlar istasyonda küçük bir yığında bekler (sınır 10), dolunca durur. Böylece "bant bağlı değil" ya da "bant yetişmiyor" gözle görülür.

| Tier | Ad | Nasıl | Hız (taslak) | Menzil | Seçme | Görünüm |
|---|---|---|---|---|---|---|
| 1 Basic | **Yardımcı Maymun** | Yığının en yakın eteğine yürür, kucağına 3 muz alır, istasyona dönüp banda tek tek koyar | yürüme 2,5 m/sn → mesafeye göre ~0,5–1 muz/sn | 12 m | Rastgele | Mevcut `PF_MonkeyWorker` |
| 2 Advanced | **Büyücü Maymun** | Bandın başında durur, büyü kitabını açar; her büyüde 4 muz yığından yay çizerek uçar | 4 muz/sn | 8 m | Ham muzu atlar | Elinde büyü kitabı, sivri şapka, yeşil ışık |
| 3 Ultra | **Ultra Maymun** | Altın eldivenle yığına uzanır; muzlar eldivene çekilip banda dizilir | büyücünün 3 katı, 12 muz/sn | 12 m | Ham atlar + altın/zümrüt önce | Altın eldiven, parıltı |

- Muzlar yığından **gerçekten** alınır (`BananaPileVisual.TryRemoveNearest`, türüyle). Yığında kazdıkları yer görünür. Dağ küçüldükçe menzil boşalır ve oyuncu maymunu ileri taşır.
- Bant yetişmezse maymun bekler: büyücü (4/sn) için bandın ≥1 m/sn, ultra (12/sn) için ≥3 m/sn olması gerekir. Bant hızı upgrade'inin anlamı budur.

## Bant hızı — "başta yavaş, sonra hızlı"
- Taban **0,5 m/sn** (hat başına 2 muz/sn; muzlar 0,25 m arayla). Bant animasyonu hızla birlikte hızlanır.
- **Bant Yağı** (Otomasyon dalı, 10 kademe, ×1,3/kademe) → 0,5 → ~6,9 m/sn (~27 muz/sn hat başına).

## Çukur girişleri (satış bağlantısı)
- Çukurun her kenarında 5 giriş var (köşeler hariç), toplam 20. Bant yalnızca bir girişe dik dayandığında muz çukura düşer; kenarın başka yerine dayanan bant açık uç gibi bekler.
- Yapı modunda girişler kenarın üstünde ok olarak görünür (boş: yeşil, bağlı: altın, virajla bakılmış: kırmızı). Girişe dik giren **düz bant**, giriş hücresiyle birlikte duvarın üstünden aşan ≈18°'lik bir **rampa** olur; muzlar ucundan çukura düşer (2026-12-09, sarı oluğun yerine, kullanıcı isteği).
- Aynı kavram ileride işleme makinelerine taşınacak: muz soyma makinesinin bir girişi ve bir çıkışı olacak, hatta araya girecek.

## Konveyör
- Paketin ölçüleri olduğu gibi: 1 parça = 1×1 m hücre, yüzey 0,45 m, akış −Z → +Z, viraj sol +X'e çıkar, sağ −X'e. `run_loop` (2 sn) animasyonu = 1 m/sn.
- Bandın hücre grafiği: her parça bir sonraki hücreyi bilir; parça koyulunca/kaldırılınca komşular yeniden bağlanır.
- **Banttaki muzlar fizikli değil**: hücre başına sıralı bir kuyrukta tutulur, GPU instancing ile çizilir (yüzlerce bant × onlarca muz). Bant hızı = muzların ilerleme hızı. Bant kapasitesi sınırlıdır (hücre başına ~6 görsel slot) → yüksek hızda tek hat tıkanır, oyuncu paralel hat kurar. Darboğazı görmek ve açmak oynanışın parçası olur.
- **Yüksek akışta toplu muz:** bir görsel muz N muzu temsil eder (kitap tier'ı ve hat hızına göre N 1 → 10 → 100; banttaki muzun üstünde "×10" demeti / sandık görünümü). Akış görünür kalır, ama 1 milyara sayı ölçeğinde ulaşılabilir.
- Bandın ucu çukurun kenarına (kenar duvarı dahil 6,2×6,2 m) dayanınca muzlar çukura düşer → `GameSession` satış yolu (**tür başına çarpanla**; eski otomasyon gibi ortalama değerle değil, çünkü tür artık muzla birlikte taşınıyor). Ucu boşluğa açılan bant muzları **ucunda tutar** (hat dolar ve durur, muz kaybolmaz). Yere dökme sonra düşünülebilir.
- Paketin `end_stop` parçası: muzu tutar, bant dolar ve durur. Ara depo gibi kullanılabilir.

## Asset'ler
- Paket: `Cartoon3DFactory_Free_v1.1` (Harning). glTFast ile `Assets/_Project/Art/ThirdParty/Cartoon3DFactory/` altına import edilecek.
- Kullanılacaklar: 4 bant parçası (doğrudan); `pallet` → maymun istasyonunun zemini; `crate_wood` → istasyondaki bekleme yığını; `safety_cone`, `sign_warning` → yapı modu dekoru / "Maymun İzni Gerekli" tabelası. `gear`, `ingot`, `ore` kullanılmaz.
- **Lisans:** ticari kullanım serbest, ama dosyaların **yeniden dağıtımı yasak**. Repo herkese açık → `.glb`'ler `.gitignore`'da, kurulum: [[Assets/Fabrika Assetleri]].
- **Stil:** paketin modellerinde dahili kalın kenar çizgisi (outline) var; bizim low-poly paletimizde yok. Ya band malzemesi paletimize göre yeniden renklendirilip outline kapatılır, ya da Art Design'daki açık "outline olacak mı?" sorusu "evet" diye kapanır.
- Maymun aksesuarları (büyü kitabı, sivri şapka, altın eldiven) pakette yok → Blender'da (`blender_bridge`) ya da ilk sürümde basit primitiflerle.

## Ekonomi (taslak, simülasyonla ayarlanacak)
- Eski otomasyon düğümleri silinir. Otomasyon dalına **Bant Yağı** (bant hızı) gelir.
- Yer tutucu fiyatlar: bant 5k (×1,02/kopya), yardımcı maymun 20k (×1,15/kopya), büyücüye yükseltme 300k, ultraya 4M, Bant Yağı 50k (×1,8/kademe).
- Tek tek akan muzla otomasyonun taşıdığı miktar küçük kalır; 1 milyara giden yol ve tempo, ileride eklenecek **muz soyma / işleme makineleriyle** (muz değerini artırarak) dengelenecek (kullanıcı kararı). O zamana kadar denge simülasyonunun otomasyonlu tam tur testi askıda.

## İş parçaları
1. **Asset importu:** glb → prefab, collider, `run_loop` animasyonu (Animator), malzeme/stil kararı.
2. **Yapı modu:** grid, hayalet önizleme, döndür, koy/kaldır, geçerlilik (yığının içine, çukura, oyuncunun üstüne konmaz), yapı menüsü (seçili parça + fiyat), HUD ipuçları.
3. **Bant ağı + banttaki muzlar:** hücre grafiği, kuyruk ilerletme (sabit adım, host-otoriter: [[Tech/Online]]), instancing çizim, çukura düşme → satış, boşluğa dökülme.
4. **Çukur girişleri + bant hızı:** 20 giriş, yapı modunda oklar, bağlıysa rampa; Bant Yağı upgrade'i.
4b. **Maymun işçi:** istasyon, 3 tier (yürüyen yardımcı, büyücü, ultra), seçme kuralları, uçan muz görseli, bekleme yığını, E ile yükseltme.
5. **Eski otomasyonun kaldırılması:** kod, upgrade asset'leri, sahnedeki tesisler, `StoryScript` satırları (yeni Petra repliklerine taşınır), testler.
6. **Ekonomi + simülasyon güncellemesi**, doküman (GDD karar satırı, Oynanış kademe tablosu, Ekonomi).
7. **Testler:** EditMode (grid/graf, kuyruk, seçme kuralları, fiyat eğrisi), PlayMode (kitap → bant → çukur uçtan uca, tıkanma), oyunda deneme + ekran görüntüsü.

## Açık sorular
- [ ] Kayıt sistemi yok; kurulan yapılar şimdilik oturum içinde kalır (kayıt gelince yapı listesi kaydedilir).
- [ ] Bandın yığının yamacına çıkması (eğim) gerekir mi, yoksa bant hep düz zeminde mi?
- [ ] Muz topu / boru hattı / portal gibi geç oyun sihirli aletleri sonraki adımda.
