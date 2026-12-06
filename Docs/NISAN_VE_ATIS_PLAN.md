# Fareyle Nişan ve Atış Fiziği — Onaylı Plan (2026-12-06)

Kullanıcı ONAYLADI; doğrudan uygula, tekrar sorma. Açık soruların hepsinde parantez içindeki varsayılanlar geçerli.
Önce `YUMRUK_VE_SILAH_KUTUSU_PLAN.md` Bölüm 1 (kollar) bitmiş olmalı; silah kolun ucunda fareye döner. Commit mesajına Claude imzası EKLEME.

**Şu an:** silahı olan oyuncu Boşluk'a basınca **yürüdüğü yöne** ateş eder (`MatchBootstrap.TryFireWeapon`, ağda `NetMatchSim.TryFireWeapon`);
mermi düz gider, sapma/geri tepme yok. Boşluk aynı zamanda itiş tuşu, silah varken itemezsin. Botlar en yakın hedefe kusursuz nişan alır.

## 1. Kontroller
- **Fare imleci nişangâh olur** (yalnızca elinde menzilli silah varken; yoksa normal imleç). Özgün piksel artı işareti.
- **Sol tık: ateş.** Basılı tutunca silahın atış hızında seri atar (tabanca yarı otomatik: her tık bir atış).
- **Boşluk: her zaman itiş/yumruk** (silah elindeyken de). Böylece silahlı biri de yakın dövüşe girebilir.
- Karakter (ve kolu/silahı, bkz. `YUMRUK_VE_SILAH_KUTUSU_PLAN.md`) **fareye döner**; yürüme yönünden bağımsız. Geri geri yürüyüp ateş edebilirsin.
- Yakın dövüş silahları (kılıç, sopa) da fareye doğru savrulur.
- Klavye-only yedek: fare kullanılmazsa (Ayarlar'da "Fareyle nişan: kapalı") eskisi gibi baktığın yöne ateş, Boşluk ateş eder.

## 2. Atış fiziği (hepsi veri: `words.json` stats + `GameConfig` varsayılanları; kelimeye özel kod yok)
- **Sapma (`spread`, derece):** her mermi nişan yönünden rastgele ± sapar. Tabanca az, pompalı çok (çoklu saçma `count` zaten var).
- **Nişan açılması (bloom):** art arda atış ve **koşarken ateş** sapmayı büyütür; durunca ~0.4 sn'de toparlanır. Nişangâh bu açıyla açılıp kapanır
  (oyuncu ne kadar isabetli olduğunu görür).
- **Geri tepme (`recoil`):** atan karakter atış yönünün tersine hafif itilir (tüfek/bazukada belirgin), kamera kısa sarsılır, nişangâh hafif yukarı kayar.
- **Mermi:** gerçek hızla uçar (mevcut mermi modeli); **duvarlara çarpar** (Bober kütüğü, Backrooms duvarı, sığınak kenarları), menzil sonunda düşer.
  Yay/arbalet okları menzil sonunda yere saplanır (görüntü).
- **Vuruş hissi:** namlu alevi, kovan fırlaması (görüntü), vurulan oyuncu atış yönünde biraz itilir, beyaz parlar; isabette küçük "tık" sesi ve
  nişangâh kısa kırmızı X (hitmarker).
- **Patlayıcılar (bazuka, el bombası varsa):** imlecin olduğu yere kadar gider / orada patlar (alan hasarı mevcut `explosive` etiketiyle).
- Mevcut hasarlar değişmez (Tüfek/Silah 2; kutu silahı oyuncuyu sadece iter).

## 3. Ağ (sunucu hesaplar, istemciye güvenilmez)
- İstemci ateşte yalnızca **nişan yönünü** (birim vektör) yollar; host atış hızını, mermiyi, sapmayı (host'un rastgelesiyle), çarpışmayı hesaplar.
- Host yönü doğrular (birim vektör, saniyede en fazla atış hızı kadar istek). Geri tepme host'ta uygulanır.
- Nişan yönü diğer oyunculara da gider (karakter/kol fareye dönsün diye), seyrek (10 Hz) ve sıkıştırılmış (açı, 1 bayt).

## 4. Botlar
- Artık kusursuz değil: **tepki süresi** (0.2-0.5 sn), **nişan hatası** (bloom + bot zorluğuna göre ek sapma), hareketli hedefe önden nişan yok/az.
- Bot zorluğu `GameConfig`'te (kolay/normal/zor ayarı hazır olsun, şimdilik normal).

## 5. Yapılacaklar
- Yeni: `Player/AimInput.cs` (fare → dünya yönü), `Creatures/ShotSpread.cs` (düz C#: sapma + bloom, test edilebilir),
  `Creatures/Recoil.cs`, `UI/CrosshairView.cs` (nişangâh + hitmarker), `Creatures/ProjectileCollision` (duvar çarpışması) ya da mevcuda ekleme.
- Değişen: `PlayerController` (yön fareden, sol tık), `MatchBootstrap`/`NetMatchSim`/`NetworkPlayer` (ateşe yön parametresi, Boşluk = itiş),
  `WeaponFire.Build` (sapma), `BotController`/`BotBrain` (tepki + hata), `words.json` silah satırlarına `spread`/`recoil`,
  `GameConfig`, ayarlar menüsü (fareyle nişan aç/kapa), `lang_*.json`, GDD + YOL_HARITASI. EditMode testleri.
- Çizim/ses: nişangâh, hitmarker, namlu alevi, kovan; ateş sesleri silah türüne göre (CC0 ya da özgün sentez; `SES_LISTESI.md`'ye ekle).

## Kararlar (onaylandı; parantez içindeki geçerli)
1. Ateş tuşu? (**sol tık**; Boşluk her zaman itiş)
2. Koşarken ateş etmek isabeti düşürsün mü? (**evet**, bloom büyür)
3. Geri tepme karakteri itsin mi? (**evet, hafif**; ağır silahlarda daha çok)
4. Botların nişanı ne kadar iyi olsun? (**orta**: tepki 0.2-0.5 sn, belirgin sapma)
