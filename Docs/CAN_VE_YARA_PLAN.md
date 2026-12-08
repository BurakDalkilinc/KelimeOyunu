# 100 Can ve Karakter Üstünde Yara — Onaylı Plan (2026-12-08)

**Durum: uygulandı (2026-12-08).** Ayrıntı: `Docs/YOL_HARITASI.md` "100 can ve yaralar". Steam içerik anketinde "çizgi film tarzı kan ve şiddet" işaretlenmeli.

Kullanıcı ONAYLADI ("githuba salla"); doğrudan uygula, tekrar sorma. Açık soruların hepsinde parantez içindeki varsayılanlar geçerli.
Commit mesajına Claude imzası EKLEME.

İstek: 3 kalp kalksın, her oyuncunun **100 canı** olsun ama **ekranda can göstergesi olmasın**. Ne kadar yaralı olduğun
karakterin üstünden anlaşılsın: 75'te az yaralı, 50'de daha kötü, 25'te vahşice parçalanmış (organlar görünür).

**Şu an:** `GameConfig.startingHealth = 3`, `Health` tam sayı. `words.json`'da hasarlar 1 / 2 / 99, iyileştirme `heal: 1` (15 kelime).
HUD kalp sırası çiziyor (`HudRules.Hearts`, `HeartRowAnimator`). Can 1 iken kalp atışı sesi ve kırmızı nabız var (`HitFeelDirector`,
`lowHealthThreshold = 1`), bekleme animasyonunda ter/titreme.

## 1. Can 100 olur (oyun mantığı, host'ta)
- `startingHealth = 100`. **Denge aynı kalır:** eski 1 hasar = **34**, 2 = **67**, 99 = anında ölüm; `heal: 1` = **+34**.
  Yani bugün 3 vuruşta ölen yine 3 vuruşta ölür. Dönüşüm tek seferlik betikle `words.json`'a yazılır (kelimeye özel kod yok).
- Artık ince ayar mümkün: yumruk/itiş, düşme, yanma gibi küçük hasarlar 5-15 arası verilebilir (`GameConfig` "Can ve hasar").
  İlk sürümde yalnızca dönüşüm yapılır, yeni küçük hasarlar ayrı denge işi (`oyun-tasarimcisi`).
- Can 0-100 arası tutulur, 100'ü geçmez. Ağda can zaten tam sayı; 1 bayt yeter.
- Can'a bağlı her şey yüzdeye çevrilir: başarımlar (`maxHealth`), kırmızı nabız eşiği (≤25), bot kararları, maç sonu özeti, ölüm tekrarı.

## 2. Ekranda can yok
- HUD'daki kalp sırası **kaldırılır**; can sayısı hiçbir yerde yazmaz (izleyici/hayalet ekranı dahil).
- Kendi durumunu anlaman için yalnızca vücut dili: karakterinin üstündeki yaralar + can ≤25'te kalp atışı sesi ve ekran
  kenarında hafif kırmızı nabız (zaten var, eşik 25'e çekilir).

## 3. Yaralar karakterin üstünde (yalnızca görüntü)
Her oyuncu kendi ve başkalarının yarasını görür (can zaten istemciye geliyor, ek ağ mesajı yok).

| Can | Görünüm |
| --- | --- |
| 100-76 | Temiz. |
| **75-51** | Hafif yaralı: birkaç çizik, morluk, yanakta yara bandı, vuruşta küçük kan damlası. |
| **50-26** | Kötü: yırtık, gözün altı mor, kolda kanlı sargı, yürürken arada yere kan damlar, hafif topallama. |
| **25-1** | Vahşice parçalanmış: gövdede açık yara, **kaburga ve bağırsak görünür** (çizgi film tarzı, abartılı ve komik), bir kol sarkar, arkada kan izi, |
|  | topallayarak yürür, başında sinek döner, nefes ağır. |

- Çizim: `piksel-sanatci`, **3 yara katmanı** (`wound_1/2/3`) karakterin katmanlı gövdesine (`CharacterStackVisual`) bindirilir;
  karakterin rengi ve adı her zaman okunur kalır. Voxel/katman üretimi `Tools/GeneratePixelArt.py` ile otomatik.
- Yara yerleri oyuncu kimliğinden tohumlanır (her karakterin yarası farklı yerde ama hep aynı yerde).
- Eşik geçince kısa "yırtılma" efekti ve ses (`sfx_wound_tear`), parça/kan sıçraması.
- İyileşince yaralar geri kapanır (sargı görünür, sonra kaybolur).
- Hayaletler temiz görünür (yarı saydam, yarasız).
- Yaratıklara yara eklenmez (yalnızca oyuncular).

## 4. Kan ayarı (Steam ve yayıncılar için)
- Ayarlar'da **"Kan ve yaralar": Tam / Çizgi film / Kapalı**.
  - Tam: tablodaki gibi.
  - Çizgi film: kan yerine yıldız ve yama, organ yok, yırtık kumaş.
  - Kapalı: yalnızca topallama ve kararmış renk (yine canın anlaşılsın diye).
- Steam sayfasında içerik anketine "çizgi film tarzı kan ve şiddet" işaretlenmeli (yaş sınırı etkisi küçük).

## 5. Yapılacaklar
- Değişen: `GameConfig` (startingHealth, yara eşikleri 75/50/25, "Can ve hasar"), `words.json` (hasar/iyileşme ×34 dönüşümü),
  `HudRules`/`HeartRowAnimator`/HUD (kalpler kalkar), `HitFeelDirector` (eşik), `IdleAnimator` (ter/titreme ≤25), `BotBrain`
  (can kararları), `AchievementBook` + `achievements.json`, `NetTurnViewSource`, ayarlar, `lang_*.json`, GDD + YOL_HARITASI + SES_LISTESI.
- Yeni: `Player/WoundRules.cs` (düz C#: can → yara seviyesi, kan ayarına göre görünüm; test edilebilir), `Player/WoundVisual.cs`
  (katmanları ve kan izini çizer), yara sprite'ları.
- EditMode testleri: dönüşüm (3 vuruş hâlâ öldürür), eşik seviyeleri, kan ayarı, iyileşince seviye düşer, can 100'ü geçmez.

## Kararlar (onaylandı; parantez içindeki geçerli)
1. Denge aynı mı kalsın? (**evet**, 1 hasar = 34; küçük hasarlar sonra ayrı ayar)
2. Kendi canını hiç bilmeyecek miyiz? (**sadece görüntü + ≤25'te kalp atışı ve kırmızı nabız**)
3. Kan ayarı olsun mu? (**evet**, varsayılan **Tam**)
4. Organlar ne kadar gerçekçi? (**çizgi film tarzı, abartılı ve komik**, gerçekçi değil; oyunun sevimli stiline uysun)
