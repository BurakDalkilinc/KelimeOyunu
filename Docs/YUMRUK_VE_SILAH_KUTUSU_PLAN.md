# Yumruk ve Silah Kutusu — Onaylı Plan (2026-12-06)

Kullanıcı ONAYLADI; doğrudan uygula, tekrar sorma. Kararlar: açık soruların hepsinde parantez içindeki varsayılanlar geçerli;
kutu silahı oyuncuya **can götürmez, sadece iter** (5 mermi, tehditle biter). Commit mesajına Claude imzası EKLEME.

Oynanışı değiştiren iki iş. Her biri ayrı yeni sohbette uygulanabilir (önce Bölüm 1).

## 1. Kollar, eller ve yumrukla itiş

**Şu an:** karakter katmanlı (sprite stacking) yuvarlak bir gövde (`Player/CharacterStackVisual.cs`); itiş (`ShoveRules`/`ShoveEffect`)
yalnızca çevresinde beyaz bir halka çıkarır, "boş" bir itme gibi görünür.

**Yeni:**
- Her karaktere oyunun tarzına uygun **iki kısa kol + yumruk** eklenir: gövdeyle aynı piksel/voxel stilinde, gövde renginde kol,
  biraz daha açık renk yumruk. Kollar gövdenin yönüyle döner, yürürken hafifçe sallanır (gövdenin zıplama ritmiyle).
- **Yumruk animasyonu** (itişte, ~0.22 sn, `ShoveEffect` süresiyle aynı): ön kol geri çekilir (kurma) → hızla ileri uzanır (vuruş) →
  geri döner. Vuruş anında yumruğun ucunda küçük bir "pat" yıldızı; mevcut halka küçültülüp yumruğun önüne alınır (yön belli olsun).
  Arka arkaya itişlerde sol-sağ yumruk sırayla atılır.
- Kural değişmez: menzil, açı, itme mesafesi, bekleme süresi aynı (`GameConfig.shove*`). Bu iş **yalnızca görüntü + his**:
  itilen karakter vurulduğu yönden hafif ezilir (mevcut), "güm" sesi yerine yumruk sesi (özgün sentez).
- Kollar gizlenir/uyum sağlar: araçtayken çizilmez, silah tutarken bir el silahı tutar (silah sprite'ı ele bağlanır),
  hayalet/görünmez/kılık değiştirmişken gövdeyle aynı renk ve saydamlık. Botlar ve ağdaki diğer oyuncular da aynı animasyonu oynatır
  (itiş zaten ağda bildiriliyor; istemci bu olayla animasyonu başlatır).
- Dosyalar: yeni `Player/CharacterArmsVisual.cs` (çizim), `Player/PunchAnimation.cs` (düz C#, test edilebilir zamanlama: kurma/vuruş/dönüş
  oranları `GameConfig`'te), `Tools/GeneratePixelArt.py` ile kol/yumruk katmanları (`piksel-sanatci`), `ShoveEffect`'e bağlantı, testler.

## 2. Sığınaksız büyük tehditlerde silah kutusu

**Şu an:** her `scope: "global"` tehdidin bir çözümü var (shelter, cave, tower, houses...). Sığınak çıkarmayanlar `counter.type: "shadows"`
olanlar (meteor/asit/bomba/ok/yıldırım yağmuru, uydu düşmesi): yalnızca yere gölge düşer. Anahtar İstilası'nda `weapons` çözümü
(yere tabanca düşer, üstüne basan kapar) zaten var.

**Yeni:**
- Sığınak tipi çözümü olmayan büyük tehdit gelince, uyarı süresinde haritaya **silah kutuları** düşer (paraşütle iner, gölgesi önceden görünür).
- Kutunun üstüne yürüyen kutuyu açar, içinden **rastgele bir silah** çıkar ve eline geçer: havuz `tags` içinde `weapon` olan kelimeler
  (tabanca, tüfek, yay, arbalet...; `scope: "global"` olmayanlar). Kelimeye özel kod yok, havuz etiketten gelir.
- Silahla **büyük tehdidi vurmaya** çalışabilirsin (ölebiliyorsa) **ya da başka bir oyuncuyu**. Bu kaosun bir parçası: kutuyu kapan güçlenir.
- **Oyuncu öldürmek kolay olmasın (denge):** kutu silahı "tehdit silahıdır".
  - Tehdide tam hasar verir (words.json'daki hasarı).
  - Oyuncuya **can götürmez, yalnızca iter** (itişin yarısı kadar geri tepme). Rakibi öldürmenin tek yolu onu gölgenin/tehdidin
    içine itmek: beceri ister, doğrudan öldürmez.
  - **Sınırlı mermi:** 5 atış (`GameConfig.crateWeaponAmmo`); bitince silah elden düşer.
  - **Tehditle biter:** tehdit bitince silah kaybolur; maçın geri kalanına taşınmaz.
  - Nişan görünür: silahı tutanın önünde ince bir nişan çizgisi çıkar, hedef olan oyuncu kaçabilir.
  - Yazılan normal silahlar değişmez (onlar oyuncuya 2 hasar vermeye devam eder).
- Kutu sayısı: oyuncu sayısının üçte biri (`GameConfig.weaponCrateRatio`), kapışma çıksın diye herkese yetmez. Alınmayan kutular tehdit bitince kaybolur.
- Kutudan çıkan silah normal yazılmış silah gibi çalışır (süre, mermi, hasar words.json'dan), ama **kutudan çıktığı için** defterde keşif sayılmaz.
- Bu yeni bir çözüm tipi değil, **ek**: `shadows` çözümü (gölgeler) yerinde kalır, yanına kutular gelir. Yeni alan:
  `counter.crates: true` ya da varsayılan kural "counter.type == shadows ise kutu düşer" (aşağıdaki soru).
- Sunucu hesaplar: kutu yerleri, kim açtı, hangi silah çıktı (ağda Anahtar İstilası'ndaki silah alanı yolu kullanılır).
- Botlar en yakın kutuya koşar; silah alınca önce tehdide (vurulabiliyorsa), yoksa en yakın oyuncuya nişan alır.
- Dosyalar: `Threats/WeaponCrateField.cs` (yerleşim + açma, düz C#), kutu görünümü + paraşüt, `WeaponDropField` ile ortak kod, `ThreatDirector`,
  `BotBrain`, `GameConfig`, çizim (kutu, paraşüt), GDD + YOL_HARITASI, EditMode testleri.

## Kararlar (onaylandı; parantez içindeki geçerli)
1. "Sığınaksız" hangileri? (**yalnızca gölge çözümlü yağmurlar**: meteor, asit, bomba, ok, yıldırım, uydu düşmesi).
   Alternatif: **bütün** büyük tehditlerde, sığınağın yanına ek olarak kutu da düşsün.
2. "Büyük tehdidi öldürmek": yağmurlar vurulamaz. Ejderha, Anka kuşu, Ateş devi gibi **tek yaratıklı** tehditlerin canı olsun ve
   kutu bunlarda da düşsün mü? (**evet**: ejderha 12, anka 8, ateş devi 15 can; öldüren 1 can kazanır, boss ödülü gibi)
3. Kutu sayısı oyuncuların üçte biri mi? (**evet**)
4. Kutudan çıkan silah defterde keşif sayılsın mı? (**hayır**)
5. Kutu silahı oyuncuya ne yapsın? (**can götürmez, sadece iter**; 5 mermi; tehditle biter). Alternatif: oyuncuya 1 hasar ama 3 mermi.
