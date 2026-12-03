# Bilinmeyen Kelime ve Kelime Zarı — Onaylı Plan (2026-12-03)

Kullanıcı ONAYLADI; doğrudan uygula, tekrar sorma. Kararlar: benzer kelime **önerilir, oyuncu seçer**; ayrı bir **öneri zarı** tıklanınca yazı kutusuna rastgele kelime yazar, o kadar (bkz. bölüm 2);
yanlış denemede **süre akmaya devam eder**.

## 1. Bilinmeyen kelime: "???" kalkar, öneri ya da "tekrar yaz"

**Şu an:** sözlükte birebir olmayan kelime (normalleştirmeden sonra) "???" yaratığı olur, zararsızdır, tur yanar.

**Yeni akış (sunucuda/host'ta hesaplanır):**
1. Kelime bulunursa: bugünkü gibi kabul.
2. Bulunmazsa `WordSuggester` en yakın kelimeyi arar (ad, eş anlamlılar, İngilizce ad; Damerau-Levenshtein mesafesi).
   - İzin verilen hata: 3-4 harfte 1, 5-8 harfte 2, daha uzunda 3 (`GameConfig`). Bu maçta kullanılmış ya da yasaklı kelime önerilmez.
   - Eşitlikte daha kısa mesafe, sonra dosya sırası.
3. **Benzeri varsa:** kutuda "**Ejderha** mı demek istedin? (Enter: evet)" çıkar. Oyuncu yazıyı değiştirmeden Enter'a basarsa
   önerilen kelime gönderilir (istemci önerinin adını yeniden gönderir; host her zamanki gibi doğrular). Bir harf yazarsa öneri kaybolur.
4. **Benzeri yoksa:** kutu kırmızı sallanır: "Böyle bir kelime yok, tekrar yaz!" Süre akmaya devam eder (diğer redler gibi).
5. Süre biterse tur yanar (bugünkü gibi).

- `SubmitStatus`: `AcceptedUnknown` yerine `Unknown` (red) ve `Suggested` (öneri metniyle) gelir. Ağ mesajı öneri metnini taşır.
- "???" yaratığı ve `unknown` sprite'ı kullanılmaz olur (silinmez, GDD'den çıkar).
- Bot: kelimesi kalmazsa yazdığı "bilinmeyen" artık reddedilir; süre dolar ve tur yanar (bugünkü sonuçla aynı: kimseye bir şey olmaz).

## 2. Kelime zarı (öneri zarı)

Yazı kutusunun yanında **ayrı, yeni bir zar** (sıra zarlarından farklı). Tıklayınca yazı kutusuna **rastgele bir kelime yazılır**; o kadar.
- Oyuncu kelimeyi Enter ile gönderebilir, değiştirebilir ya da silebilir. Kelimeyi yine oyuncu gönderir; zar kelimeyi oynamaz,
  bu yüzden "zar kelimenin gücünü belirlemez" kuralı değişmez.
- Yalnızca sıra sendeyken, yazma aşamasında tıklanır. İstediğin kadar atabilirsin; her atış kutudakini yenisiyle değiştirir. Süre harcamaz, ceza yok.
- Havuz: bu maçta kullanılmamış kelimeler (seçili dildeki adıyla yazılır). Varsayılan olarak `scope: "global"` olanlar hariç
  (`GameConfig.wordDiceIncludeGlobal = false`; istenirse açılır).
- Gönderilen kelime normal yazılmış kelime gibi sayılır (defter, başarımlar).
- Ağ mesajı gerekmez: öneri istemcide seçilir (kullanılmış kelimeler listesi istemcide var); host gönderilen kelimeyi her zamanki gibi doğrular.
- Görünüm: tıklayınca zar kısa döner (`ui_die_roll` kareleri), kelime harf harf kutuya düşer (mevcut harf "pop" efekti).

## Dosyalar (tahmini)
- Yeni: `Words/WordSuggester.cs`, `Words/StringDistance.cs`, `Words/WordDicePicker.cs` (havuz + seçim), `UI/WordDiceButton.cs`, testleri.
- Değişen: `TurnManager` (öneri), `SubmitStatus`, `TypingBoxDisplay`/`TypingBoxView`/`TypingBuffer` (öneri satırı, zar kutuya yazar), ağ (`NetTurnHost`/`NetTurnClient`: yeni durumlar ve öneri metni),
  `GameConfig`, `lang_*.json` (gen_lang.py), `GDD.md`, `YOL_HARITASI.md`. CLAUDE.md değişmez.

## Bitince
- EditMode testleri geçsin; Unity'de elle: yanlış yaz → öneri → Enter; anlamsız yaz → "tekrar yaz"; zara tıkla → kutuya kelime gelir.
- Commit mesajına Claude imzası EKLEME.
