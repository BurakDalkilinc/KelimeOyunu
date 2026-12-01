# WordRoyale — 30 sn fragman

Çıktı: `Steam/Trailer/WordRoyale_Trailer_30s.mp4` (1920x1080, 30 fps, H.264 + AAC). Dosya büyük olduğu için git'te değil (`.gitignore`); aşağıdaki adımlarla yeniden üretilir.

Steamworks: **Store Admin → Trailers** bölümüne yükle. İlk sırada olan fragman mağaza sayfasında otomatik oynar.

## Nasıl üretildi

Görüntülerin hepsi oyunun kendisinden geliyor, arada düzenlenmiş sahne yok.

1. **Kayıt (Unity Editor):** `Assets/Scripts/Trailer/` klasöründeki kod yalnızca Editor'da derlenir ve oyuncuya giden sürümde yer almaz.
   - Her sahne ayrı bir Play'de oynatılır: 20 oyuncu, sabit harita ve tohum, oyun dili İngilizce.
   - Kareler `Recordings/Trailer/<sahne>/` klasörüne yazılır (30 fps).
   - Sahnelerin akışı `TrailerShots.cs` içindedir: opening, typing, chaos, dragon, nuke, finale.
2. **Kurgu (Remotion):** `Steam/Trailer/remotion/src/Trailer.tsx` içinde kesmeler, ekran yazıları (Pixelify Sans), müzik ve efektler var. Hepsi oyunun kendi sesleri.

## Yeniden üretmek

Unity açıkken, proje klasöründe çalıştır:

```bash
unity command editor set_auto_tick --enabled true
./Tools/Trailer/record_all.sh opening typing chaos nuke finale
for s in opening typing chaos nuke finale; do ffmpeg -y -framerate 30 -i Recordings/Trailer/$s/f%05d.jpg -c:v libx264 -crf 14 -pix_fmt yuv420p -g 15 Steam/Trailer/remotion/public/clips/$s.mp4; done
cd Steam/Trailer/remotion && npm i && npx remotion render WordRoyaleTrailer ../WordRoyale_Trailer_30s.mp4 --codec=h264 --crf=16
```

Kurguyu canlı önizlemek için `cd Steam/Trailer/remotion && npm run dev` komutunu çalıştır (Remotion Studio açılır).
Kesme karelerini ve yazıları `Trailer.tsx` dosyasının başındaki `SHOTS` ve `LINES` listelerinden değiştirebilirsin.

`dragon` sahnesi kaydedildi ama kurguda kullanılmadı: ejderha genel bakışta çok küçük görünüyor.
