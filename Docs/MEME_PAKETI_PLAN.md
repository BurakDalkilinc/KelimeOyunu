# Meme Paketi — Onaylı Plan (2026-12-04)

Kullanıcı 7 fikrin hepsini onayladı ("hepsi çok iyi"); doğrudan uygula, tekrar sorma. Aşağıdaki sayılar varsayılan, `words.json`/`GameConfig`'te ayarlanır.
Meme'lerden yalnızca **fikir** alınır: çizim, ses, ad ve metinler özgün. Trollface, Shrek, Among Us, Skibidi gibi başkasına ait karakterler YOK.
Örnek: `Docs/ANAHTAR_ISTILASI_PLAN.md` (uygulandı, commit 273497f) — aynı yapı kullanılır.

Genel kurallar (CLAUDE.md): davranış etiketlerden/`counter` tipinden gelir, kelimeye özel `if` yok; `scope: "global"` olanın haritada çözümü çıkar;
sonuçlar host'ta; her yeni etiket/çözüm için EditMode testi; botlar yeni durumları anlamalı (kaç, çözüme koş, vur).

## Parti 1 — mevcut sistemlerle (ilk yeni sohbet) — UYGULANDI (2026-12-06)

### 1. Yer lav (`yer_lav`) — küresel
- Eş anlamlılar: "yer lav", "zemin lav", "the floor is lava", "floor is lava", "lav oyunu".
- 5 sn uyarı; bu sürede haritaya **eşya** düşer (masa, kanepe, sandalye): yeni `counter.type: "furniture"` (tower/house gibi güvenli alan, kişi başı küçük kapasite: 2).
- Süre 10 sn: eşyanın üstünde olmayan saniyede 1 can kaybeder (`map_wide` + periyodik hasar). Zemin turuncu lav efekti (`fx: "lava"`).
- Etiketler: `fire`, `map_wide`. Çizim: masa/kanepe/sandalye (yukarıdan).

### 2. Kapibara (`kapibara`) — yerel, iyilik
- Eş anlamlılar: "kapibara", "capybara", "capy".
- Ortaya sakin bir kapibara oturur (10 sn). Yanındaki (yarıçap 2) oyuncular **hasar almaz**; herkes ona koşar → itişme.
- Yeni etiket `sanctuary` (yaratığın çevresi güvenli alan). Kapibara hareket etmez, itilemez.
- Çizim: oturan kapibara, başında küçük portakal (özgün).

### 3. Kuşlar gerçek değil (`kuslar_gercek_degil`) — yerel, olay
- Eş anlamlılar: "kuşlar gerçek değil", "birds aren't real", "birds are not real", "casus kuş", "kuş dron", "drone kuş".
- 6 kuş-dron uçar (zarar vermez), 10 sn boyunca **herkesin yeri** ekranda işaretlenir (çalılık/görünmezlik işe yaramaz).
- Yeni etiket `reveal`. Uçan, `killable` (mermiyle düşer; hepsi düşerse etki biter).
- Çizim: kırmızı göz LED'li, pervaneli güvercin.

## Parti 2 — yeni davranışlar (ikinci yeni sohbet) — UYGULANDI (2026-12-06)

### 4. Simitçi martı (`simitci_marti`) — yerel sürü
- Eş anlamlılar: "martı", "simitçi martı", "martı sürüsü", "seagull", "seagulls".
- 5 martı en yakındaki **eşyası olan** oyuncuya dalar; değerse elindeki silahı/kalkanı/aracı **kapar** ve kenara uçar (hasar yok).
- Martı vurulursa kaptığı eşya yere düşer, kim alırsa onun (Anahtar İstilası'ndaki yerden kapma kullanılır).
- Yeni etiket `thief`; `flying`, `swarm`, `killable`. Ses: martı çığlığı (özgün sentez).

### 5. Bober (`bober`) — yerel
- Eş anlamlılar: "bober", "bóbr", "bobr", "kunduz", "beaver". ("bober kurwa" eklenmez: küfür.)
- 3 kunduz 12 sn boyunca oyuncuların önüne **kütük duvar** (2 birim) diker; duvarlar 15 sn kalır, iki itişle kırılır. Kunduz zarar vermez.
- Yeni etiket `builder` + yeni engel modeli (çarpışmalı, ağda senkron). Ses: kısa "BOBEEER" çığlığı (özgün sentez).

### 6. Ohio (`ohio`) — alan olayı
- Eş anlamlılar: "ohio", "only in ohio", "sadece ohio'da".
- Haritadaki tüm yaratıklar 10 sn boyunca **rastgele başka yaratıklara** dönüşür (her 3 sn yeniden); süre bitince eski hallerine döner.
  Havuz: `scope: "global"` olmayan, `category: "creature"` kelimeler (etiketlere göre seçilir, kelimeye özel kod yok).
- Yaratık yoksa 4 rastgele yaratık doğar. Yeni etiket `shuffle`. Ekran hafif mor-yeşil titrer (`fx`).

## Parti 3 — en büyük iş (üçüncü yeni sohbet) — UYGULANDI (2026-12-06)

### 7. Backrooms (`backrooms`) — küresel
- Eş anlamlılar: "backrooms", "arka odalar", "sarı odalar", "level 0".
- 5 sn uyarı; harita 15 sn **sarı duvarlı labirente** döner (duvar düzeni sunucuda rastgele, ağda senkron), ışıklar titrer, uğultu sesi.
- Çözüm: 3 **çıkış kapısı** (yeni `counter.type: "exits"`, kapasite 4). Kapıya giren güvende. Süre sonunda dışarıda kalan 1 can kaybeder.
- Duvarlar Bober'in engel modelini kullanır (o yüzden Bober önce yapılmalı).
- Botlar en yakın kapıya yol bulmalı (basit ızgara arama).

## Ortak
- Başarımlar (`achievements.json`, UYGULANDI 2026-12-06): "Lav Ustası" (yer lavdan sağ çık), "Ohio'dan Selamlar" (Ohio yaz), "Çıkışı Buldum" (Backrooms'tan sağ çık).
- `lang_*.json` (gen_lang.py): yeni uyarı metinleri. GDD + YOL_HARITASI güncellenir. Defter (koleksiyon) yeni kelimeleri otomatik gösterir.
- Her partiden sonra: EditMode testleri, commit (Claude imzası YOK), push.
