"""
KelimeOyunu: yaratıkların ek yürüme karelerini üretir (Görsel derinlik Aşama 2, "daha akıcı animasyon").

Her voxel yaratık için (Resources/Sprites/<ad>.png + <ad>_b.png + <ad>_atk.png ve Resources/Stacks/<ad>.png olanlar, karakter hariç)
var olan önden çizimden 4 kare daha türetir ve her birinin voxel modelini de çıkarır:
    <ad>_c : gövdenin üst kısmı 1 piksel öne (sağa) eğik
    <ad>_d : öne eğik + 1 piksel aşağıda (adım)
    <ad>_e : geriye (sola) eğik + 1 piksel aşağıda
    <ad>_f : geriye eğik
Oyun bunları görünce yürüme döngüsünü 6 kare oynatır: a -> c -> d -> b -> e -> f (SpriteLibrary.GetFrames).
Elle çizilmiş kareler de işlenir; çizim değişirse betiği yeniden çalıştırman yeter. Var olan ana kareleri değiştirmez.

Çalıştırma (proje klasöründen):
    python Tools/GenerateWalkFrames.py
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import GeneratePixelArt as art  # noqa: E402  (yalnızca yardımcılar; main çalışmaz)

SPRITES = art.OUT
STACKS = art.STACK_OUT
SKIP = {"char"}
LEAN_FRACTION = 0.4   # Gövdenin üstten bu kadarı eğilir


def load(path):
    img = Image.open(path).convert("RGBA")
    cv = art.Canvas(img.width, img.height)
    for yy in range(img.height):
        for xx in range(img.width):
            r, g, b, a = img.getpixel((xx, yy))
            if a > 0:
                cv.px[yy][xx] = (r, g, b)
    return cv


def lean(cv, dx):
    """Çizimin üst kısmını (dolu satırların üstten %40'ı) dx piksel yana kaydırır: yürürken sallanan gövde."""
    rows = [yy for yy in range(cv.h) if any(p is not None for p in cv.px[yy])]
    out = art.Canvas(cv.w, cv.h)
    out.px = [row[:] for row in cv.px]
    if not rows:
        return out
    top, bottom = rows[0], rows[-1]
    limit = top + max(1, int((bottom - top + 1) * LEAN_FRACTION))
    for yy in range(top, limit):
        row = [None] * cv.w
        for xx in range(cv.w):
            nx = xx + dx
            if 0 <= nx < cv.w and cv.px[yy][xx] is not None:
                row[nx] = cv.px[yy][xx]
        out.px[yy] = row
    return out


def creatures():
    names = []
    for file in sorted(os.listdir(SPRITES)):
        if not file.endswith(".png"):
            continue
        name = file[:-4]
        if name in SKIP or "_" in name and name.rsplit("_", 1)[1] in ("b", "c", "d", "e", "f", "atk", "atk0", "n"):
            continue
        has_frames = all(os.path.exists(os.path.join(SPRITES, name + s + ".png")) for s in ("_b", "_atk"))
        if has_frames and os.path.exists(os.path.join(STACKS, name + ".png")):
            names.append(name)
    return names


def main():
    made = 0
    for name in creatures():
        base = load(os.path.join(SPRITES, name + ".png"))
        frames = {
            "_c": lean(base, 1),
            "_d": lean(base, 1).shifted(1),
            "_e": lean(base, -1).shifted(1),
            "_f": lean(base, -1),
        }
        for suffix, cv in frames.items():
            cv.save(name + suffix)
            art.save_stack(art.voxelize(cv), name + suffix)
        made += 1
    print("Ek yürüme kareleri:", made, "yaratık x 4 kare (+ voxel modelleri)")
    print("Normal map:", art.save_normal_maps(), "dosya (_n.png)")


if __name__ == "__main__":
    main()
