# Anahtar İstilası — Plan Taslağı (2026-12-03, UYGULANDI)

Esin: "May 2011 Mars Incident" internet memesi (metal anahtarlar canlanıp insanlara saldırır). Meme'den yalnızca fikir alınır;
çizim, ad ve metinler bizim (özgün piksel anahtar yaratığı).

## Oyunda nasıl görünür
1. Biri **"anahtar istilası"** yazar (eş anlamlılar: "anahtarlar", "keys", "key invasion", "mars olayı", "2011 mars"...).
   `scope: "global"`, maçta bir kez (her kelime gibi).
2. Ekranda uyarı: "Anahtarlar canlandı!" + 5 sn geri sayım. Bu sürede **çözüm** çıkar: haritanın her yerine **silahlar düşer**
   (oyuncu sayısının yarısı kadar; kapışma çıksın diye herkese yetmez). Silahın üstüne yürüyen kapar.
3. Geri sayım bitince ~16 anahtar kenarlardan sürü halinde girer, en yakın oyuncuyu kovalar, değdiği 1 can kaybeder.
4. Silahı olan ateş eder (mevcut ateş tuşu / bot nişanı); **mermi anahtara değerse anahtar ölür**. İtme (shove) de anahtara hasar verir.
5. 15 sn sonra kalan anahtarlar yere düşüp "ölür" (tehdit biter). Yerde alınmamış silahlar kaybolur.

## Kural uyumu
- "Büyük tehdit gelince çözümü de çıkar" → çözüm = yere düşen silahlar (sığınak/kule/ev gibi yeni bir `counter.type: "weapons"`).
- Kelimeye özel kod yok: davranış etiketlerden ve `counter` tipinden gelir (`tags: ["metal", "swarm", "map_wide", "killable"]`).
  `killable` etiketli yaratıklar mermiyle ölür; ileride başka sürüler de bu etiketi alabilir.
- Sonuçlar host'ta hesaplanır (silah düşürme yerleri, kapma, mermi-anahtar çarpışması).

## Yapılacaklar
- `words.json`: yeni satır `anahtar_istilasi` (`counter: {"type": "weapons", "countRatio": 0.5, "weapon": "tabanca"}`).
- Yeni: `Threats/WeaponDropField.cs` (yere silah koyma, kapma), `Creatures/KillableTag.cs` (canı olan sürü üyesi),
  mermi → yaratık çarpışması (`WeaponFire`/mermi modeline yaratık hedefi eklemek).
- Ağ: düşen silahlar ve kapma `NetMatchSim`'e; ölen anahtar mevcut yaratık silme yoluyla.
- Görsel: `piksel-sanatci` ile anahtar yaratığı (yürüyen, dişli metal anahtar) + yerdeki silah simgesi (mevcut `mermi`/silah sprite'ı olabilir).
- Ses: mevcut mermi/vuruş sesleri; anahtar ölünce metal "çın".
- Başarım (isteğe bağlı): "Çilingir" — tek maçta 5 anahtar öldür.
- `GameConfig`: anahtar sayısı, hız, süre, silah oranı. GDD + YOL_HARITASI güncellenir. EditMode testleri.

## Açık sorular (varsayılanlar yukarıda)
- Silah herkese mi yetsin, yarısına mı? (varsayılan: yarısı)
- Anahtar ölmezse 15 sn sonra kaybolsun mu? (varsayılan: evet)
- Normal kelime olarak tek "anahtar" yazılırsa ne olsun? (varsayılan: istilayı başlatmaz; yalnızca istila kelimeleri)
