# Başarımlar — Onaylı Plan (2026-12-01)

Kullanıcı onayladı. Steam'e şimdilik konmayacak; başarımlar **oyun içinden** verilir.

## Mimari
- Tanımlar `Assets/Resources/Data/achievements.json` içinde (kodda değil). Yeni başarım = JSON'a satır.
- Koşullar sayaç ve etiketlerden gelir (`words_written`, `wins`, `tag:fire+flying`...). Kelimeye özel `if` YASAK.
- Kayıt `persistentDataPath/achievements.json` (defterdeki `FileCollectionStore` / `CollectionService` deseni).
- Olaylara `CollectionRecorder` gibi bağlanır (`TurnViewSource` yanına kendiliğinden eklenen bileşen; `ITurnView` olayları).
- Online maçta yalnızca yerel oyuncunun yaptıkları sayılır.
- İleride Steam için `IAchievementSink` arayüzü: açılınca haber verir; Steam bağlayıcısı sonradan takılır.
- Mantık düz C# sınıflarında, EditMode testli. Sayılar `GameConfig` "Başarımlar" bölümünde.

## Liste (taslak, ~20)
| Başarım | Koşul |
|---|---|
| İlk Kelime | İlk kelimeni yaz |
| Söz Ustası | Toplam 100 kelime yaz |
| İlk Zafer | Bir maç kazan |
| Şampiyon | 10 maç kazan |
| Ejderha Terbiyecisi | `fire` + `flying` etiketli yaratık çağır |
| Zombi Kıyameti | `swarm` etiketli kelime yaz |
| Sığınak Ustası | Küresel tehditten sağ çık |
| Kıyametten Sonra | Bir maçta 3 küresel tehditten sağ çık |
| Pamuk İpliği | 1 canla kazan |
| Dokunulmaz | Hiç can kaybetmeden kazan |
| Hayaletten Dönüş | Elendikten sonra yeniden canlan |
| Koleksiyoncu I/II/III | Defterde 50 / 150 / 300 kelime |
| Silahşör | Silahla 10 isabet |
| Şoför | Araçla birini ez |
| Hız Canavarı | Kelimeyi 2 sn altında yaz |
| Kalabalık | 20 kişilik maç oyna |

Bazıları gizli: açılana kadar "???".

## Arayüz
1. Açılma bildirimi: sağ üstte kayan piksel kart + simge + ses.
2. Ana menüde "Başarımlar" ekranı: açılanlar renkli, kilitliler gri, ilerleme çubuğu ("47 / 100"), toplam yüzde.
3. TR/EN metinler (`lang_tr.json` / `lang_en.json`).

## Bitince
- EditMode testleri geçsin, `Docs/YOL_HARITASI.md`'ye madde ekle ve işaretle.
- Commit mesajına Claude imzası EKLEME (CLAUDE.md "Git").
