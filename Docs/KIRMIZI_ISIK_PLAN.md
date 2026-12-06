# Kırmızı Işık, Yeşil Işık — Plan (2026-12-06, YAPILDI)

> **Güncelleme (2026-12-06):** Kullanıcı isteğiyle **yarışa** çevrildi: herkes yatay bir koşu pistine ışınlanır (harita yarışta işlemez),
> ışık kuralı sürer (kırmızıda kımıldayan 1 can kaybeder ve en baştan başlar), **ilk geçen rastgele menzilli silah alır, sonuncu elenir**, sonra
> herkes eski yerine döner. Aşağıdaki ilk taslaktaki "çizgi en uzak kenara konur" ve "geçemeyen 1 can kaybeder" kuralları kalktı.

Kullanıcı "Squid Game" istedi. Dizi Netflix'e ait (dev kız bebek, pembe tulumlu muhafızlar, şekiller, dizinin müziği telifli/markalı):
bunları **kullanmıyoruz**. Dizideki oyunlar ise herkesin bildiği eski çocuk oyunları; bizim kendi görünüşümüzle onu yapıyoruz.
Steam sayfasında ve oyunda "Squid Game" adı geçmez.

## Oyunda nasıl görünür
1. Biri **"kırmızı ışık"** yazar (eş anlamlılar: "kırmızı ışık yeşil ışık", "heykel", "red light", "red light green light", "statue").
   `scope: "global"`, maçta bir kez.
2. Haritanın bir kenarında dev bir **trafik lambası-robot** (özgün çizim: tek büyük göz, gövdesi lamba direği) belirir, karşı kenarda
   **bitiş çizgisi** çıkar (çözüm: yeni `counter.type: "finish_line"`; çizgiyi geçen güvende).
3. Oyuncular haritanın uzak tarafına ışınlanmaz; olduğu yerden başlar (adalet için çizgi, oyuncuların ortalamasından en uzak kenara konur).
4. 15 sn boyunca robot döner:
   - **Yeşil ışık** (2-4 sn, rastgele): koşabilirsin. Robot arkasını döner, yeşil yanar, tik-tak sesi.
   - **Kırmızı ışık** (2-3 sn): robot döner, göz kırmızı tarar. Bu sırada **hareket eden** (hız eşiğin üstünde) oyuncu 1 can kaybeder
     ve olduğu yerde 1 sn donar. Bir kırmızıda en fazla 1 kez.
   - Kırmızıdan önce kısa bir uyarı (lamba sarı yanıp söner, 0.4 sn), refleks payı.
5. Süre bitince bitiş çizgisini geçemeyen herkes 1 can daha kaybeder. Robot ve çizgi kaybolur.
6. Kaos: kırmızıda biri seni iterse (yumruk) hareket etmiş sayılırsın. Kendi isteğinle hareket etmedin ama robot affetmez.

## Kural uyumu
- Büyük tehdidin çözümü haritada: bitiş çizgisi.
- Kelimeye özel kod yok: yeni etiket `freeze_watch` (izlenirken hareket edene hasar) + `counter.type: "finish_line"`.
  İleride başka kelimeler de bu etiketi kullanabilir (ör. "Medusa": bakarken hareket eden taşlaşır).
- Hasar ve "kim hareket etti" kararı host'ta (oyuncu hızları zaten host'ta).
- Botlar: yeşilde çizgiye koşar, sarıda durur; zorluk için %15 ihtimalle geç durur.

## Yapılacaklar
- `words.json`: `kirmizi_isik` satırı (`stats: {duration: 15, warningSeconds: 5, damage: 1}`), `sound`.
- Yeni: `Creatures/FreezeWatchTag.cs`, `Threats/RedLightCycle.cs` (düz C#: yeşil/sarı/kırmızı zamanlaması, test edilebilir),
  `Threats/FinishLineField.cs`, görünüm (robot dönmesi, göz taraması, ekranın kenarı kırmızı/yeşil parlar).
- Ağ: ışık durumu ve çizgi yeri `NetMatchSim` → istemci (tehdit fotoğrafına eklenir).
- Çizim (`piksel-sanatci`): lamba-robot, bitiş çizgisi şeridi. Ses: tik-tak, robot dönüş "vıınn", tarama bip (özgün ya da CC0).
- `GameConfig`: süre aralıkları, hareket eşiği, uyarı süresi. GDD + YOL_HARITASI + SES_LISTESI. EditMode testleri.
- Başarım (isteğe bağlı): "Heykel" — kırmızı ışıktan hiç can kaybetmeden çizgiyi geç.

## Sonra eklenebilecek diğer çocuk oyunları (ayrı plan)
- **Halat çekme:** iki takım, ortada çukur; tuşa hızlı basan takım kazanır.
- **Cam köprü:** haritada karolar; bazıları kırılır, önden gideni izle.

## Açık sorular (parantez içindeki varsayılan)
1. Kırmızıda hareket eden ne kaybetsin? (**1 can**; alternatif: doğrudan elenir; dizideki gibi ama çok sert)
2. Çizgiyi geçemeyen ne olsun? (**1 can kaybeder**)
3. Robotun görünüşü? (**trafik lambası-robot**; alternatif: dev korkuluk, dev baykuş)
