# Emote (Dans/Alay) ve Bekleme Animasyonları — Onaylı Plan (2026-12-07)

> **Durum: UYGULANDI (2026-12-07).** Ayrıntılar `GDD.md` "Bekleme animasyonları ve emote'lar". Farklar: emote sırası çark/hızlı tuş
> için dans, alay, el salla, gül, robot, güç, ağla, ölü taklidi; ölü taklidi yürürken de sürer (yalnızca tekrar basınca, saldırınca ya
> da yumruk yiyince biter); menüdeki karakter IMGUI'de düz resimle çizilir (kolsuz); çark tuşu Ayarlar'da 8 seçenek arasında değişir.

Kullanıcı ONAYLADI ("githuba salla"); doğrudan uygula, tekrar sorma. Açık soruların hepsinde parantez içindeki varsayılanlar geçerli.
Commit mesajına Claude imzası EKLEME.

Amaç: karakterler durduğunda bile canlı ve komik görünsün; oyuncular dans edip birbiriyle dalga geçebilsin.
Karakter katmanlı yuvarlak gövde + iki kol/yumruk (`CharacterStackVisual`, `CharacterArmsVisual`). Animasyonlar bu parçalarla
**kodla** yapılır (gövdeyi zıplat/döndür/ez, kolları oynat), yeni sprite sheet çizmeye gerek yok; birkaç küçük ek resim (not, ter damlası...) çizilir.

## 1. Bekleme (idle) animasyonları — otomatik
- **Nefes:** durunca gövde çok hafif büyüyüp küçülür, kollar hafif sallanır (her zaman).
- **Sıkılma (3 sn hareketsiz kalınca),** rastgele birini oynatır, her karakter farklı zamanda (senkron olmasın):
  - Etrafına bakınır (gövde sağa sola döner, gözler kayar).
  - Esner (gövde uzar, kollar yukarı gerinir).
  - Ayağıyla tempo tutar (küçük zıplamalar).
  - Kafasını kaşır (bir kol başa gider).
  - Islık çalar (başının üstünde küçük nota çıkar).
- **Çok sıkılma (10 sn):** oturup uyuklar, başının üstünde "Zzz" çıkar. Hareket edince ya da vurulunca irkilip kalkar (küçük "!" çıkar).
- **Duruma göre:** canı 1 ise ter damlası ve titreme; büyük tehdit uyarısında panikle sağa sola bakar; kazanınca zafer dansı.
- Yazı sırası sendeyken: karakter kâğıda yazıyormuş gibi kalemle karalar (yazarken zaten sabit duruyor).
- Yalnızca görüntü; ağda ek mesaj yok (her istemci hareketsizliği kendi görür; rastgelelik oyuncu kimliğinden tohumlanır).

## 2. Emote'lar (dans ve alay) — oyuncu seçer
- **Tuşlar:** `T` basılı tut → fare etrafında **emote çarkı** (8 dilim), fareyle seç, bırak. Hızlı tuşlar: **4, 5, 6, 7** (ilk dört emote;
  1-2-3 envanterde). Yazı kutusu açıkken (sıra sendeyken) emote tuşları çalışmaz.
- **8 emote (özgün hareketler, bilinen oyunların dansları kopyalanmaz):**
  1. **Dans:** gövde ritimle zıplar ve döner, kollar havada sallanır; 3 sn, küçük müzik döngüsü.
  2. **Robot dansı:** kesik kesik dönüş, kollar düz açılar.
  3. **Alay:** rakibe dönüp gövdeyi sallar, "na na na" sesi, başında dil çıkaran yüz simgesi.
  4. **El salla:** bir kol sallanır, "selam!" balonu.
  5. **Güç gösterisi:** iki kol bükülür, gövde şişer, parıltı.
  6. **Ağla:** gözlerden piksel gözyaşı fıskiyesi, hıçkırık sesi.
  7. **Gül:** gövde sarsılır, "HAHA" yazısı zıplar.
  8. **Yere yat / ölü taklidi:** yana devrilir, dil dışarıda; tekrar basınca kalkar (hayatta kalmak için blöf da olur).
- **Kurallar:** emote yaparken yürüyebilirsin ama yürüyünce emote biter (ölü taklidi ve dans hariç: dans yürürken de sürer, kollar sallanır).
  Silah/yumruk kullanınca emote biter. Bekleme 1 sn (spam olmasın). Hayaletler de emote yapabilir (yalnızca diğer hayaletler görür; yarı saydam).
  Botlar ara sıra emote yapar: biri elenince alay, kazanınca dans, uzun süre güvendeyse el sallama.
- **Ağ:** istemci 1 bayt "emote no" yollar, host saniyede en çok 1 isteği kabul edip herkese yayar; oynatma her istemcide görüntü.
- **Ses:** her emote için kısa, özgün ses (`sfx_emote_*`; `SES_LISTESI.md`'ye eklenir). Ayarlar'da "Emote sesleri" aç/kapa.

## 3. Eğlence için ek dokunuşlar
- **Ortak dans:** yakındaki (3 birim) 2+ kişi aynı anda Dans yaparsa ritim eşlenir ve yerde renkli disko ışıkları çıkar.
- **Yumrukla kes:** dans eden birini yumruklarsan komik "plak cızırtısı" sesi çıkar.
- **Başarımlar:** "Dans Pisti" (ortak dansa katıl), "Ölü Taklidi" (ölü taklidi yaparken yanından bir yaratık geçip vurmadan gitsin),
  "Kibar" (maçta 10 kez el salla).
- **Defter/menü:** menüde karakterin bekleme animasyonu görünür; Ayarlar'da emote tuşları değiştirilebilir (en az çark tuşu).

## 4. Yapılacaklar
- Yeni: `Player/IdleAnimator.cs` (düz C#: hareketsizlik süresi → hangi bekleme hareketi; tohumlu rastgele, test edilebilir),
  `Player/EmoteDefinition` + `Resources/Data/emotes.json` (emote listesi veri olarak: id, ad, süre, ses, yürürken sürer mi, simge),
  `Player/EmotePlayer.cs` (gövde/kol pozlarını zamanla oynatır), `Player/EmoteRules.cs` (bekleme, iptal kuralları),
  `UI/EmoteWheel.cs` (çark), `Net` tarafında emote isteği + yayını, `BotEmotes` (bot kuralları).
- Değişen: `CharacterStackVisual` / `CharacterArmsVisual` (poz kancaları: gövde ölçeği/dönüşü, kol hedefleri), `PlayerController`
  (tuşlar, yazı kutusu açıkken kapalı), `NetworkPlayer`, `GameConfig` ("Bekleme animasyonu", "Emote"), `lang_*.json`, ayarlar,
  `achievements.json`, GDD + YOL_HARITASI + SES_LISTESI. Çizim: emote simgeleri (çark için), nota, Zzz, ter, gözyaşı, disko ışığı.
- EditMode testleri: idle seçim zamanlaması, emote iptal kuralları, bekleme süresi, ağ isteği sınırı, ortak dans eşleşmesi.

## Kararlar (onaylandı; parantez içindeki geçerli)
1. Emote tuşu? (**T basılı = çark**, 4-5-6-7 hızlı tuş)
2. Ölü taklidi yaratıkları/botları kandırsın mı? (**hayır**, sadece görüntü ve gerçek oyuncuları kandırma; aksi denge bozar)
3. Hayaletler emote yapabilsin mi? (**evet**, yalnızca diğer hayaletler görür)
4. Emote müzik/sesleri herkes duysun mu? (**evet**, yakındakiler daha yüksek; Ayarlar'dan kapatılabilir)
