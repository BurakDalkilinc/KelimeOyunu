# Ölüm Tekrarı — Onaylı Plan (2026-12-07)

Kullanıcı ONAYLADI ("githuba salla"); doğrudan uygula, tekrar sorma. Açık soruların hepsinde parantez içindeki varsayılanlar geçerli.
Commit mesajına Claude imzası EKLEME.

Amaç: ölüm sinir bozucu değil komik ve öğretici olsun. Elenince son 3 saniye ağır çekimde tekrar oynar, altında
"Seni **Ahmet**'in yazdığı **Ejderha** yaktı" gibi bir kart çıkar; sonra hayalet olarak devam edersin.

**Şu an:** `PlayerState.TakeDamage(int)` hasarın **kaynağını bilmiyor**; elenince kimin/neyin öldürdüğü kaydedilmiyor.

## 1. Ölüm nedeni (oyun mantığı, host'ta)
- Yeni `DamageCause` (düz C#): tür (yaratık, mermi, yumruk-itiş, yakın dövüş, büyük tehdit, lav/uçurum, ateş/yanma, kırmızı ışık, çember...),
  **kelime id'si** (Ejderha, Tüfek...), **kelimeyi yazan/silahı atan oyuncu id'si** (varsa).
- Hasar veren her yol `TakeDamage(amount, cause)` çağırır (eski imza "bilinmeyen neden" ile kalır, kademeli geçiş).
  Yaratık/mermi zaten sahibini (`shooter`, yazan) biliyor; tehditler kelimeyi biliyor.
- **İtilerek ölüm:** biri seni itti/yumrukladı/geri teptirdi ve 3 sn içinde lava, uçuruma, tehdide düştüysen ölüm o oyuncuya yazılır
  ("Mehmet seni lava itti"). `GameConfig.pushCreditSeconds`.
- Son ölüm nedeni `PlayerState.LastDeathCause` olarak tutulur; maç sonu özetinde ve başarımlarda da kullanılabilir.
- Ağ: eleme bildirimi neden bilgisini taşır (tür 1 bayt, kelime id'si, yazan id'si). İstemci yalnızca gösterir.

## 2. Tekrar (yalnızca görüntü, her istemcide yerel)
- **Yöntem: ekran kaydı halkası.** Oyun kamerasının görüntüsü düşük çözünürlükte (ekranın 1/3'ü, ~20 kare/sn) son **4 saniye**
  boyunca bir halka belleğe (RenderTexture dizisi) kopyalanır. Hiçbir oyun sistemini değiştirmeden **her şeyi** yakalar
  (yaratıklar, mermiler, efektler, labirent...). Bellek ~40 MB, performans etkisi çok küçük (Ayarlar'da kapatılabilir).
- Yerel oyuncu elenince: ekran 0,3 sn kararır → son 3 sn tekrar oynar; **son 1 sn ağır çekim** (×0,35), kenarlarda film şeridi/eski TV
  efekti, köşede kırmızı "TEKRAR" yazısı. Öldüğü kare donar, katil/yaratık üzerinde ok ve küçük yakınlaştırma.
- Alt kart: **ölüm cümlesi** + kelimenin simgesi + yazanın adı. Komik cümleler veri olarak (`death_lines` dil dosyasında, neden türüne göre
  birkaç seçenek): "Seni **Ahmet**'in yazdığı **Ejderha** kızarttı", "**Mehmet** seni nazikçe lava itti", "Kırmızıda kıpırdadın. Robot affetmedi.",
  "Kendi **Bomba**'n seni buldu" (kendini öldürünce).
- Tekrar sırasında oyun **arkada devam eder** (çok oyunculu, durmaz). Boşluk/Esc/tık ile geçilir; bitince hayalet moduna geçilir.
- Botlar elenince tekrar yok; yalnızca yerel oyuncu.

## 3. Herkes için: ölüm bildirimi (kill feed)
- Sağ üstte kısa satırlar: "Ahmet 🐉 Ejderha → Ayşe" (simgeli, 4 sn kalır, en çok 5 satır). Kendi öldürdüklerin sarı.
- Ayarlar'dan kapatılabilir.

## 4. Eğlence ekleri
- **Maç sonu ünvanına bağlanır** (ileride): "En çok öldüren kelime", "Lav Elçisi" (en çok lava iten).
- **Başarımlar:** "Kendi Kuyunu Kazdın" (kendi kelimenle öl), "Nezaket" (birini lava it), "Çok Ani" (maçın ilk turunda elen).
- Tekrarı **kaydet**: tekrar ekranında `F` → son tekrar GIF/PNG kare dizisi olarak `Screenshots/` klasörüne (paylaşmak için). (İsteğe bağlı, sona.)

## 5. Yapılacaklar
- Yeni: `Core/DamageCause.cs`, `Core/DeathCauseRules.cs` (itiş kredisi, kendini öldürme, test edilebilir), `UI/ReplayRecorder.cs` (halka kayıt),
  `UI/DeathReplayScreen.cs` (oynatma + kart), `UI/DeathLineText.cs` (cümle seçimi, düz C#), `UI/KillFeed.cs`.
- Değişen: hasar veren her yer (`CreatureSpawner`, `WeaponFire`/mermi, `MeleeRules`, `ShoveRules` kredisi, tehdit efektleri, arazi/lav/uçurum,
  kırmızı ışık, yanma), `PlayerState`/`Health`, `NetMatchSim`/`NetworkPlayer` (eleme mesajına neden), `GameConfig` ("Ölüm tekrarı"),
  `lang_*.json` (gen_lang.py), ayarlar (tekrar, kill feed aç/kapa), `achievements.json`, GDD + YOL_HARITASI.
- EditMode testleri: neden kaydı her hasar yolunda, itiş kredisi süresi, kendini öldürme, cümle seçimi, halka kayıt indeksleri.

## Kararlar (onaylandı; parantez içindeki geçerli)
1. Tekrar ne kadar sürsün? (**3 sn**, son 1 sn ağır çekim; geçilebilir)
2. Kill feed olsun mu? (**evet**, sağ üstte, kapatılabilir)
3. İtilerek ölüm iteni mi göstersin? (**evet**, 3 sn içinde itildiysen)
4. Tekrarı GIF olarak kaydetme? (**şimdilik hayır**, sonra eklenir)
