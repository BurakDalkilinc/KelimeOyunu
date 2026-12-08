# Görsel Derinlik ("Dead Cells hissi") — Onaylı Plan (2026-12-08)

Kullanıcı ONAYLADI ("githuba salla"); doğrudan uygula, tekrar sorma. Açık soruların hepsinde parantez içindeki varsayılanlar geçerli:
önce yalnızca **Aşama 1**; Aşama 2 için kullanıcıdan ayrıca onay al. Commit mesajına Claude imzası EKLEME.

> **Durum (2026-12-08):** Aşama 1 uygulandı, kullanıcı Unity'de denedi ("hepsi oluyor"). Kullanıcı **Aşama 2a'yı (normal map) ONAYLADI** ("evet");
> doğrudan uygula, tekrar sorma. **2b (kamera eğimi) ve 2c (ek animasyon kareleri) yapılmaz**, ayrı onay ister.
> **Not (2026-12-08, sonra):** 2a plana göre uygulandı (`_n.png` dosyaları üreticiden, Unity'de otomatik bağlanır, Orta/Yüksek'te açık,
> gölgedeki yüz için alt sınır). 2b ve 2c bu dosya güncellenmeden önce, kullanıcının "tamam aşama 2 yap" demesiyle commit 2a7d811'de yapılmıştı
> (3/4 görünüm `GameConfig.stackTiltLayerScale` = 1 ile kapanır; 6 karelik yürüme `_c`.. `_f` kareleri silinirse 2 kareye döner).

Karar: oyun **3D'ye geçmez**. Oyun mantığı, ağ ve kurallar değişmez; yalnızca görüntü güzelleşir. Dead Cells da aslında 2D'dir
(3D modelden piksel sprite + normal map ışığı + atmosfer); aynı teknikleri kendi stilimizle uyguluyoruz.

**Şu an:** URP + 2D Renderer (`Assets/Settings/Renderer2D.asset`) kurulu, `CameraFollow` içinde `PixelPerfectCamera` var.
Karakter/yaratıklar katmanlı (sprite stacking, `Resources/Stacks`), voxel modelleri `Tools/GeneratePixelArt.py` ile otomatik çıkıyor.
Işık yok (sprite'lar düz renk), post-processing yok.

**Ana kural:** oynanış okunabilirliği her şeyden önce gelir. Tehlike alanları, gölgeler (meteor), uyarılar, oyuncu adları ve renkleri
hiçbir efektin altında kalmaz. Her efekt Ayarlar'daki **Grafik kalitesi** (Düşük / Orta / Yüksek) ile kısılır ya da kapanır.

## Aşama 1 — Işık, piksel netliği, atmosfer (önce bu; en az risk, en çok fark)

### 1a. Dinamik 2D ışık
- Sahneye **global ışık** (gündüz biraz sıcak, haritaya göre renk) + ışık kaynakları (`Light2D`, URP 2D):
  - Lav havuzu (turuncu, nabız gibi atar), yanan tahta, ateş/ejderha/anka/ateş devi, patlama (anlık parlak flaş),
    namlu alevi (çok kısa), lazer/büyü, yer lav olayı (zemin altından kızıl), kırmızı ışık lambası (yeşil/sarı/kırmızı yansır).
  - Olay ışıkları: atom bombası (beyaz kör eden flaş → turuncu), buzul çağı (soğuk mavi), kimyasal (zehir yeşili),
    Backrooms (titreyen floresan sarısı), gece olayları (zombi/iskelet/vampir: global ışık kararır, oyuncuların çevresinde küçük ışık).
- Işıklar **veri**: etiket → ışık eşlemesi `Resources/Data/lights.json` (`fire` → turuncu yarıçap 3, `explosive` → flaş, ...),
  tehdidin `fx` alanı → global ışık rengi. Kelimeye özel kod yok.
- Sprite malzemeleri "Sprite-Lit-Default"a geçer (karakter, yaratık, zemin); UI ve yazılar ışıktan etkilenmez.
- Performans: aynı anda en çok N ışık (`GameConfig.maxDynamicLights`, Düşük'te 0 = eski düz görünüm).

### 1b. Piksel netliği
- `PixelPerfectCamera` ayarları gözden geçirilir: referans çözünürlük, piksel/birim, "upscale render texture" — kenar titremesi ve
  alt-piksel kayması kalmasın; kamera sarsıntısı ve yakınlaştırma piksel ızgarasına oturur.
- Hareket eden sprite'lar piksel ızgarasına yaslanır (görüntüde; mantıktaki konum değişmez).

### 1c. Atmosfer (post-processing ve parçacıklar)
- URP Volume: hafif **bloom** (yalnızca parlak ışıklar: lav, ateş, lazer), **renk düzeltme** (haritaya/olaya göre ton),
  hafif **vinyet**. Olaylarda ton geçişi (atom bombası: beyaz → sıcak sepya; buzul: soğuk mavi; Ohio: mor-yeşil).
- Ortam parçacıkları: havada toz zerreleri, lav üstünde kıvılcım ve ısı titremesi, yağmurda damlalar, gece ateş böcekleri.
- Yerde **yumuşak gölge**: her karakter/yaratığın altında, ışık yönüne göre hafif uzayan gölge (şu anki düz gölgeyi değiştirir).

## Aşama 2 — Hacim (2a onaylı; 2b ve 2c ayrı onay)

### 2a. Normal map (ışığa göre gölgelenme) — UYGULANDI
- Voxel modellerinden **normal map otomatik üretilir** (`GeneratePixelArt.py`'ye ekleme): her sprite ve katmanın `_n.png` eşi.
  Böylece karakterler/yaratıklar ışık kaynağına bakan tarafta aydınlanır, arka tarafta gölgelenir (Dead Cells'in "hacim" hissi).
- Zemin karolarına da basit normal map (tahta oyukları, taş çatlakları).
- Üretim tek komutla; 300 kelime için elle çizim yok.
- Unity tarafı: `_n.png` dosyaları sprite'ların **Secondary Texture**'ı (`_NormalMap`) olarak otomatik bağlanır (import ayarı/editör betiği);
  `Light2D` ışıklarında "Use Normal Map" açılır. Mevcut `Fx/Light2DNormals.cs` varsa ona bağlan, yeniden yazma.
- Grafik kalitesi: Düşük'te normal map etkisiz (bugünkü görünüm), Orta/Yüksek'te açık.
- Okunabilirlik: karanlık tarafta karakter rengi ve adı seçilmez hale gelmesin (en düşük aydınlık sınırı `GameConfig`'te).
- Testler: üretilen normal map boyutu sprite ile aynı, düz alan (0.5, 0.5, 1) rengi, kenarlarda doğru yön; kalite → normal map açık/kapalı.

### 2b. Hafif kamera eğimi (3/4 görünüm)
- Kamera yukarıdan bakmaya devam eder ama görüntü hafif eğik çizilir: katmanlı karakterler bu açıda daha "3D" görünür,
  ağaç/duvar/ev gibi yüksek nesneler arkadakini kısmen örter (sıralama y'ye göre).
- **Mantık 2D kalır:** çarpışma, menzil, mermi hesapları aynı; yalnızca çizim dönüşümü. Okunabilirlik testinden geçmezse yapılmaz.

### 2c. Daha akıcı animasyon
- Voxel modellerden yürüme/saldırı/ölüm için daha fazla kare (şu an 2-4 kare → 6-8 kare), yaratık başına otomatik.

## Ayarlar
- **Grafik kalitesi:** Düşük (ışık ve post-processing kapalı, parçacık az = bugünkü görünüm), Orta (ışık sınırlı, bloom yok), Yüksek (hepsi).
  İlk açılışta ekran kartına göre otomatik seçilir. Ayrıca ayrı anahtarlar: "Ekran sarsıntısı", "Parlama (bloom)".

## Yapılacaklar
- Yeni: `Fx/LightRules.cs` (düz C#: etiket/fx → ışık tanımı, test edilebilir), `Fx/DynamicLightPool.cs` (ışık havuzu, sınır),
  `Fx/AtmosphereDirector.cs` (olaya göre global ışık/ton/parçacık), `Resources/Data/lights.json`, `Settings/` altında Volume profilleri,
  `Core/GraphicsQuality.cs` (kalite seviyeleri), yumuşak gölge görünümü.
- Değişen: sprite malzemeleri (lit), `CameraFollow` (piksel ayarları), yaratık/tehdit/arazi görünümleri (ışık bağlantısı), Ayarlar menüsü,
  `GameConfig` ("Işık ve atmosfer"), `Tools/GeneratePixelArt.py` (Aşama 2: normal map, ek kareler), GDD + YOL_HARITASI.
- Testler: ışık eşlemesi, kalite seviyesine göre sınırlar, olay → ton seçimi. **Performans ölçümü**: 20 oyuncu + sürü tehdidi + labirentte
  Yüksek ayarda en az 60 FPS hedefi (ölç, rapor et).
- Fragman: Aşama 1 bitince yeni görüntülerle fragman ve Steam görselleri yenilenir.

## Kararlar (onaylandı; parantez içindeki geçerli)
1. İlk adım hangisi? (**Aşama 1 tamamı**; Aşama 2 ayrı onayla)
2. Düşük ayar bugünkü görünüm mü olsun? (**evet**, zayıf bilgisayarlar için)
3. Gece olaylarında harita kararsın mı? (**evet ama okunur kalsın**: oyuncuların çevresinde ışık, adlar her zaman görünür)
