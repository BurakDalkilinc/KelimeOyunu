"""
Kelime Battle Royale - retro (chiptune) ses ureticisi.

Yalnizca Python standart kutuphanesiyle (wave, struct, math, random, array) efektleri ve muzik dongulerini sentezler,
44100 Hz 16-bit mono WAV olarak Assets/Resources/Audio/ altina yazar. Internetten hicbir sey indirmez.
Sabit random seed kullanir: tekrar calistirinca birebir ayni dosyalar cikar.

Kullanim (proje klasorunde):  python Tools/GenerateSounds.py   (tek ses: --only sfx_wound_tear)
Bir sesi begenmezsen ayni adli WAV dosyasini kendi sesinle degistirebilirsin; oyun ada gore yukler.
"""

import math
import os
import random
import struct
import wave
from array import array

SAMPLE_RATE = 44100
PEAK = 10 ** (-3.0 / 20.0)      # -3 dBFS tepe
FADE_SECONDS = 0.004            # Efektlerin basinda/sonunda tik olmasin diye
SEED = 20261126

OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Audio")


# --------------------------------------------------------------------------------------------
# Temel yapi taslari
# --------------------------------------------------------------------------------------------

def midi_to_freq(note):
    return 440.0 * (2.0 ** ((note - 69) / 12.0))


def osc(kind, phase, duty=0.5):
    """Tek ornek: phase 0..1 arasi dongu konumu."""
    p = phase - math.floor(phase)
    if kind == "square":
        return 1.0 if p < duty else -1.0
    if kind == "triangle":
        return 4.0 * p - 1.0 if p < 0.5 else 3.0 - 4.0 * p
    if kind == "saw":
        return 2.0 * p - 1.0
    if kind == "sine":
        return math.sin(2.0 * math.pi * p)
    raise ValueError(kind)


def envelope(i, length, attack, release, sustain_level=1.0, decay=0.0):
    """Basit ADSR (ornek sayisi cinsinden). decay: atak sonrasi sustain seviyesine inis."""
    if i < attack:
        return i / max(1, attack)
    if decay > 0 and i < attack + decay:
        k = (i - attack) / decay
        return 1.0 + (sustain_level - 1.0) * k
    level = sustain_level
    if i > length - release:
        level *= max(0.0, (length - i) / max(1, release))
    return level


class Lowpass:
    """Tek kutuplu alcak geciren suzgec (retro boguk ses icin)."""

    def __init__(self, cutoff):
        self.y = 0.0
        self.set(cutoff)

    def set(self, cutoff):
        cutoff = max(10.0, min(cutoff, SAMPLE_RATE * 0.45))
        rc = 1.0 / (2 * math.pi * cutoff)
        dt = 1.0 / SAMPLE_RATE
        self.a = dt / (rc + dt)

    def __call__(self, x):
        self.y += self.a * (x - self.y)
        return self.y


class Highpass:
    def __init__(self, cutoff):
        rc = 1.0 / (2 * math.pi * cutoff)
        dt = 1.0 / SAMPLE_RATE
        self.a = rc / (rc + dt)
        self.prev_x = 0.0
        self.y = 0.0

    def __call__(self, x):
        self.y = self.a * (self.y + x - self.prev_x)
        self.prev_x = x
        return self.y


def seconds(s):
    return int(round(s * SAMPLE_RATE))


def silence(s):
    return [0.0] * seconds(s)


def mix_into(buf, samples, start, gain=1.0, wrap=False):
    n = len(buf)
    for i, v in enumerate(samples):
        j = start + i
        if wrap:
            j %= n
        elif j >= n:
            break
        buf[j] += v * gain


def tone(freq, dur, kind="square", duty=0.5, attack=0.005, release=0.05, sustain=1.0, decay=0.0,
         slide_to=None, vibrato=0.0, vibrato_rate=6.0, gain=1.0):
    """Perde kaydirmali (slide_to), titresimli (vibrato) tek nota."""
    n = seconds(dur)
    out = [0.0] * n
    phase = 0.0
    a, r, d = seconds(attack), seconds(release), seconds(decay)
    for i in range(n):
        t = i / SAMPLE_RATE
        f = freq if slide_to is None else freq * ((slide_to / freq) ** (i / max(1, n - 1)))
        if vibrato > 0:
            f *= 1.0 + vibrato * math.sin(2 * math.pi * vibrato_rate * t)
        phase += f / SAMPLE_RATE
        out[i] = osc(kind, phase, duty) * envelope(i, n, a, r, sustain, d) * gain
    return out


def noise(dur, rng, attack=0.002, release=0.05, cutoff=None, hold=1, gain=1.0, sustain=1.0, decay=0.0):
    """Beyaz gurultu; hold>1 ise ornek-tut (retro 'kirli' gurultu), cutoff ile boguklasir."""
    n = seconds(dur)
    out = [0.0] * n
    lp = Lowpass(cutoff) if cutoff else None
    a, r, d = seconds(attack), seconds(release), seconds(decay)
    value = 0.0
    for i in range(n):
        if i % hold == 0:
            value = rng.uniform(-1.0, 1.0)
        v = lp(value) if lp else value
        out[i] = v * envelope(i, n, a, r, sustain, d) * gain
    return out


def finish(samples, loop=False):
    """Tepeyi -3 dBFS'e getirir; efektte bas/son fade, dongude fade yok (dongu kesintisiz kalsin)."""
    if not loop:
        f = seconds(FADE_SECONDS)
        n = len(samples)
        for i in range(min(f, n)):
            samples[i] *= i / f
            samples[n - 1 - i] *= i / f
    # Dogru akim (DC) kaymasini al: hoparlorde 'tok' sesi olmasin
    mean = sum(samples) / max(1, len(samples))
    samples = [s - mean for s in samples]
    if not loop:
        samples[0] = 0.0
        samples[-1] = 0.0
    peak = max(1e-9, max(abs(s) for s in samples))
    k = PEAK / peak
    return [s * k for s in samples]


def write_wav(name, samples, loop=False):
    samples = finish(samples, loop)
    data = array("h", (max(-32767, min(32767, int(round(s * 32767)))) for s in samples))
    if struct.pack("<h", 1) != array("h", [1]).tobytes():
        data.byteswap()  # WAV little-endian
    path = os.path.join(OUT_DIR, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SAMPLE_RATE)
        w.writeframes(data.tobytes())
    print(f"{name}.wav  {len(samples) / SAMPLE_RATE:.2f} sn")
    return len(samples) / SAMPLE_RATE


# --------------------------------------------------------------------------------------------
# Efektler
# --------------------------------------------------------------------------------------------

def sfx_dice_roll(rng):
    # Zar takirtisi: sik baslayip yavaslayan kucuk tikirtilar
    buf = silence(1.3)
    t = 0.0
    gap = 0.035
    while t < 1.15:
        click = noise(0.025, rng, attack=0.001, release=0.02, cutoff=rng.uniform(3000, 6000), gain=0.6)
        blip = tone(rng.choice([900, 1100, 1300, 1500]), 0.03, "square", duty=0.25, release=0.025, gain=0.25)
        mix_into(buf, click, seconds(t))
        mix_into(buf, blip, seconds(t))
        t += gap * rng.uniform(0.8, 1.2)
        gap *= 1.07
    return buf


def sfx_dice_land(rng):
    buf = silence(0.3)
    mix_into(buf, tone(200, 0.22, "triangle", release=0.18, slide_to=55), 0)
    mix_into(buf, noise(0.06, rng, release=0.05, cutoff=2500, gain=0.5), 0)
    mix_into(buf, tone(1320, 0.12, "square", duty=0.25, attack=0.002, release=0.1, gain=0.2), seconds(0.02))
    return buf


def sfx_key(rng):
    buf = tone(1250, 0.05, "square", duty=0.25, attack=0.001, release=0.04, gain=0.5)
    mix_into(buf, noise(0.02, rng, release=0.018, cutoff=5000, gain=0.25), 0)
    return buf


def sfx_word_ok(rng):
    buf = silence(0.5)
    for k, note in enumerate([72, 76, 79, 84]):  # Do-Mi-Sol-Do
        mix_into(buf, tone(midi_to_freq(note), 0.16 if k < 3 else 0.26, "square", duty=0.25, release=0.1, gain=0.5),
                 seconds(0.06 * k))
    return buf


def sfx_word_bad(rng):
    buf = silence(0.42)
    # Ince kare + ucgen karisimi, boguk: "olmadi" der ama kulak tirmalamaz
    mix_into(buf, tone(311, 0.16, "square", duty=0.125, release=0.06, gain=0.25), 0)
    mix_into(buf, tone(311, 0.16, "triangle", release=0.06, gain=0.4), 0)
    mix_into(buf, tone(233, 0.24, "square", duty=0.125, release=0.16, slide_to=200, gain=0.25), seconds(0.17))
    mix_into(buf, tone(233, 0.24, "triangle", release=0.16, slide_to=200, gain=0.4), seconds(0.17))
    lp = Lowpass(1300)
    return [lp(s) for s in buf]


def sfx_spawn(rng):
    buf = silence(0.6)
    mix_into(buf, tone(180, 0.5, "triangle", attack=0.01, release=0.3, slide_to=760), 0)
    mix_into(buf, noise(0.45, rng, attack=0.05, release=0.35, cutoff=1200, gain=0.35), 0)
    mix_into(buf, tone(midi_to_freq(84), 0.15, "square", duty=0.125, release=0.1, gain=0.15), seconds(0.35))
    return buf


def sfx_explosion(rng):
    buf = silence(1.25)
    # Ornek-tut gurultu (retro catirti), zamanla boguklasir
    n = seconds(1.2)
    lp = Lowpass(4000)
    value = 0.0
    for i in range(n):
        if i % 3 == 0:
            value = rng.uniform(-1, 1)
        lp.set(4000 * (1 - i / n) ** 2 + 150)
        buf[i] += lp(value) * envelope(i, n, seconds(0.003), seconds(0.9), 0.6, seconds(0.25))
    mix_into(buf, tone(110, 0.6, "sine", attack=0.002, release=0.5, slide_to=35, gain=0.9), 0)
    return buf


def sfx_hit(rng):
    buf = silence(0.2)
    mix_into(buf, noise(0.08, rng, attack=0.001, release=0.07, cutoff=3500, gain=0.6), 0)
    mix_into(buf, tone(420, 0.16, "square", duty=0.5, attack=0.001, release=0.12, slide_to=90, gain=0.45), 0)
    return buf


def sfx_punch(rng):
    """Yumruk (itiş birine değdi): kısa 'fıs' (savuruş) + tok, boğuk darbe + düşük perdeli göğüs 'gümü'."""
    buf = silence(0.2)
    mix_into(buf, noise(0.035, rng, attack=0.012, release=0.02, cutoff=1800, gain=0.25), 0)          # savuruş
    hit = seconds(0.03)
    mix_into(buf, noise(0.05, rng, attack=0.001, release=0.045, cutoff=1400, hold=2, gain=0.9), hit)  # tok darbe
    mix_into(buf, tone(150, 0.14, "sine", attack=0.001, release=0.12, slide_to=48, gain=1.0), hit)   # göğüs gümü
    mix_into(buf, tone(320, 0.03, "square", duty=0.25, attack=0.001, release=0.025, slide_to=140, gain=0.18), hit)  # tık
    return buf


def sfx_shield(rng):
    buf = silence(0.75)
    for k, note in enumerate([67, 71, 74, 79]):
        mix_into(buf, tone(midi_to_freq(note), 0.6 - 0.05 * k, "triangle", attack=0.02, release=0.35,
                           vibrato=0.012, vibrato_rate=9, gain=0.35), seconds(0.04 * k))
    mix_into(buf, tone(midi_to_freq(91), 0.4, "square", duty=0.125, attack=0.05, release=0.3, gain=0.08), seconds(0.2))
    return buf


def sfx_heal(rng):
    buf = silence(0.85)
    for k, note in enumerate([72, 76, 79, 83, 84, 88]):
        mix_into(buf, tone(midi_to_freq(note), 0.3, "sine", attack=0.005, release=0.25, gain=0.45), seconds(0.08 * k))
        mix_into(buf, tone(midi_to_freq(note + 12), 0.15, "triangle", release=0.12, gain=0.12), seconds(0.08 * k))
    return buf


def sfx_fire(rng):
    buf = silence(1.0)
    # Ugultu: boguk gurultu
    mix_into(buf, noise(1.0, rng, attack=0.1, release=0.4, cutoff=600, gain=0.7), 0)
    # Citirtilar
    for _ in range(26):
        at = rng.uniform(0.02, 0.85)
        mix_into(buf, noise(0.012, rng, attack=0.0005, release=0.01, cutoff=7000, gain=rng.uniform(0.3, 0.7)), seconds(at))
    return buf


def sfx_water(rng):
    buf = silence(1.0)
    mix_into(buf, noise(1.0, rng, attack=0.15, release=0.5, cutoff=450, gain=0.45), 0)
    # Kabarciklar: kisa, yukari kayan sinusler
    for _ in range(14):
        at = rng.uniform(0.0, 0.8)
        f = rng.uniform(350, 900)
        mix_into(buf, tone(f, 0.06, "sine", attack=0.002, release=0.04, slide_to=f * 2.2, gain=0.5), seconds(at))
    return buf


def sfx_fly(rng):
    # Kanat cirpma: 12 Hz genlik vuruslu boguk gurultu
    n = seconds(0.6)
    lp = Lowpass(900)
    out = [0.0] * n
    for i in range(n):
        t = i / SAMPLE_RATE
        flap = max(0.0, math.sin(2 * math.pi * 11 * t)) ** 2
        out[i] = lp(rng.uniform(-1, 1)) * flap * envelope(i, n, seconds(0.03), seconds(0.25))
    mix_into(out, tone(160, 0.6, "triangle", attack=0.05, release=0.3, vibrato=0.08, vibrato_rate=11, gain=0.12), 0)
    return out


def sfx_siren(rng):
    # Iki tam 'vuu-vii' dongusu; kare dalga ince (duty 0.25) + ucgen, boguk: kulak tirmalamaz
    n = seconds(1.5)
    out = [0.0] * n
    phase = 0.0
    lp = Lowpass(2200)
    for i in range(n):
        t = i / SAMPLE_RATE
        f = 620 + 260 * (0.5 - 0.5 * math.cos(2 * math.pi * t / 0.75))
        phase += f / SAMPLE_RATE
        v = 0.45 * osc("square", phase, 0.25) + 0.55 * osc("triangle", phase)
        out[i] = lp(v) * envelope(i, n, seconds(0.03), seconds(0.15))
    return out


def sfx_eliminated(rng):
    buf = silence(0.95)
    n = seconds(0.9)
    phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        f = 660 * ((110 / 660) ** (i / n))
        phase += f / SAMPLE_RATE
        trem = 0.7 + 0.3 * math.sin(2 * math.pi * 14 * t)
        v = 0.35 * osc("square", phase, 0.25) + 0.65 * osc("triangle", phase)
        buf[i] += v * trem * envelope(i, n, seconds(0.005), seconds(0.45), 0.6, seconds(0.3)) * 0.5
    lp = Lowpass(1600)
    return [lp(s) for s in buf]


def sfx_victory(rng):
    buf = silence(1.55)
    melody = [(0.0, 0.12, 67), (0.13, 0.12, 72), (0.26, 0.12, 76), (0.39, 0.3, 79), (0.72, 0.12, 76), (0.85, 0.65, 79)]
    for at, dur, note in melody:
        mix_into(buf, tone(midi_to_freq(note), dur, "square", duty=0.25, release=0.06, gain=0.4), seconds(at))
    for at, dur, note in [(0.0, 0.7, 48), (0.72, 0.8, 55)]:
        mix_into(buf, tone(midi_to_freq(note), dur, "triangle", release=0.2, gain=0.55), seconds(at))
    mix_into(buf, tone(midi_to_freq(84), 0.6, "triangle", attack=0.02, release=0.4, vibrato=0.01, gain=0.2), seconds(0.88))
    return buf


def sfx_defeat(rng):
    buf = silence(1.55)
    for k, note in enumerate([67, 66, 65]):
        mix_into(buf, tone(midi_to_freq(note), 0.32, "triangle", release=0.08, gain=0.55), seconds(0.34 * k))
    mix_into(buf, tone(midi_to_freq(64), 0.5, "triangle", release=0.3, vibrato=0.015, vibrato_rate=5, gain=0.55), seconds(1.02))
    for k, note in enumerate([43, 42, 41, 40]):
        mix_into(buf, tone(midi_to_freq(note), 0.32 if k < 3 else 0.5, "square", duty=0.5, release=0.1, gain=0.15),
                 seconds(0.34 * k))
    lp = Lowpass(1800)
    return [lp(s) for s in buf]


def sfx_ui_click(rng):
    buf = tone(1800, 0.06, "triangle", attack=0.001, release=0.05, gain=0.6)
    mix_into(buf, noise(0.012, rng, release=0.01, cutoff=6000, gain=0.25), 0)
    return buf


def sfx_book_page(rng):
    # Sayfa hisirtisi: bant gecirgen gurultu, once kabarir sonra soner
    n = seconds(0.35)
    lp = Lowpass(3500)
    hp = Highpass(700)
    out = [0.0] * n
    for i in range(n):
        k = i / n
        amp = math.sin(math.pi * k) ** 1.5
        out[i] = hp(lp(rng.uniform(-1, 1))) * amp
    mix_into(out, noise(0.03, rng, release=0.025, cutoff=2000, gain=0.4), seconds(0.27))
    return out


def _voice(segments, gain=1.0, buzz=0.55):
    """Basit 'ses telinden' sentez: testere dalga + iki bant (formant) suzgeci gibi davranan alcak geciren katmanlar.
    segments: (sure, baslangic_frekansi, bitis_frekansi, parlaklik_baslangic, parlaklik_bitis) listesi."""
    total = sum(seg[0] for seg in segments)
    out = [0.0] * seconds(total)
    phase = 0.0
    lp1, lp2 = Lowpass(800), Lowpass(2400)
    i = 0
    for dur, f0, f1, b0, b1 in segments:
        n = seconds(dur)
        for k in range(n):
            u = k / max(1, n - 1)
            f = f0 * ((f1 / f0) ** u) * (1.0 + 0.025 * math.sin(2 * math.pi * 6.5 * (i / SAMPLE_RATE)))
            phase += f / SAMPLE_RATE
            raw = buzz * osc("saw", phase) + (1.0 - buzz) * osc("square", phase, 0.3)
            bright = b0 + (b1 - b0) * u
            lp1.set(500 + 900 * bright)
            lp2.set(1400 + 2600 * bright)
            v = 0.7 * lp1(raw) + 0.3 * bright * lp2(raw)
            if i < len(out):
                out[i] = v * gain
            i += 1
    n = len(out)
    for j in range(n):
        out[j] *= envelope(j, n, seconds(0.02), seconds(0.18))
    return out


def sfx_seagull(rng):
    # Martı cigligi: iki kez tiz 'kii-yaa' (yukaridan kayarak inen, hirildayan), sonunda kisa 'ak ak'
    buf = silence(1.25)
    for start, top in ((0.0, 1650), (0.42, 1500)):
        cry = tone(top, 0.34, "square", duty=0.2, attack=0.01, release=0.12, slide_to=top * 0.55, vibrato=0.04, vibrato_rate=28)
        mix_into(buf, cry, seconds(start), 0.5)
        mix_into(buf, noise(0.34, rng, attack=0.01, release=0.12, cutoff=3000, hold=3), seconds(start), 0.12)
    for start in (0.9, 1.05):
        mix_into(buf, tone(1100, 0.09, "square", duty=0.25, attack=0.003, release=0.04, slide_to=800), seconds(start), 0.4)
    return buf


def sfx_bober(rng):
    # "BO-BEEEER!": kisa boguk 'bo', sonra uzayan, yukari kivrilip titreyen tiz 'beeer' cigligi
    voice = _voice([
        (0.12, 300, 260, 0.15, 0.10),     # bo
        (0.05, 260, 420, 0.10, 0.70),     # b- (dudak acilir)
        (0.75, 420, 640, 0.80, 1.00),     # eeee (yukselir)
        (0.30, 640, 520, 1.00, 0.45),     # er (kivrilip duser)
    ], gain=1.0)
    buf = silence(1.3)
    mix_into(buf, voice, 0)
    mix_into(buf, noise(0.05, rng, release=0.03, cutoff=2500), seconds(0.17), 0.25)   # 'b' patlamasi
    return buf


def sfx_ohio(rng):
    # Ohio: kulak tirmalamayan tuhaf ugultu; iki hafif ayrik ton (dalgalanan), ters kayan tiz cizgi
    n = seconds(1.6)
    buf = [0.0] * n
    mix_into(buf, tone(110, 1.6, "triangle", attack=0.08, release=0.4, vibrato=0.03, vibrato_rate=3), 0, 0.5)
    mix_into(buf, tone(116.5, 1.6, "triangle", attack=0.08, release=0.4, vibrato=0.03, vibrato_rate=4.2), 0, 0.5)
    mix_into(buf, tone(900, 1.2, "sine", attack=0.2, release=0.3, slide_to=1500, vibrato=0.06, vibrato_rate=9), seconds(0.2), 0.18)
    mix_into(buf, noise(1.6, rng, attack=0.3, release=0.5, cutoff=600, hold=6), 0, 0.1)
    return buf


def sfx_backrooms(rng):
    # Backrooms: floresan lamba ugultusu (120 Hz vizilti + harmonikleri), arada lambanin citirdayip sonup yanmasi
    n = seconds(2.2)
    buf = [0.0] * n
    phase = 0.0
    lp = Lowpass(1800)
    for i in range(n):
        phase += 120.0 / SAMPLE_RATE
        v = 0.55 * osc("saw", phase) + 0.3 * osc("square", phase * 2, 0.5) + 0.15 * osc("sine", phase * 3)
        buf[i] = lp(v) * envelope(i, n, seconds(0.25), seconds(0.5)) * 0.5
    for start, length in ((0.7, 0.12), (0.86, 0.05), (1.5, 0.18)):   # lamba kesilir: ugultu duser, citirti
        a, b = seconds(start), seconds(start + length)
        for i in range(a, min(b, n)):
            buf[i] *= 0.15
        mix_into(buf, noise(0.03, rng, release=0.02, cutoff=4000), a, 0.35)
        mix_into(buf, noise(0.03, rng, release=0.02, cutoff=4000), b, 0.3)
    return buf


def sfx_redlight_tick(rng):
    # Kirmizi isik, yesil yandi: saat gibi "tik-tak tik-tak" (tahta tiklama, tik tiz tak pes) ve kisa yesil ding
    buf = silence(1.1)
    for k, start in enumerate((0.0, 0.25, 0.5, 0.75)):
        freq = 2400 if k % 2 == 0 else 1600
        mix_into(buf, tone(freq, 0.04, "sine", attack=0.001, release=0.035, gain=0.6), seconds(start))
        mix_into(buf, noise(0.02, rng, release=0.015, cutoff=5000, gain=0.35), seconds(start))
    mix_into(buf, tone(1318.5, 0.18, "triangle", release=0.14, gain=0.4), seconds(0.92))
    return buf


def sfx_redlight_turn(rng):
    # Robot donuyor: motorlu "viiinn" (testere dalga perdesi yukselir) ve disli tikirtisi
    buf = tone(140, 0.45, "saw", attack=0.02, release=0.08, slide_to=420, gain=0.5)
    lp = Lowpass(2200)
    buf = [lp(v) for v in buf]
    for start in (0.05, 0.15, 0.25, 0.35):
        mix_into(buf, noise(0.015, rng, release=0.01, cutoff=3500, gain=0.25), seconds(start))
    return buf


def sfx_redlight_scan(rng):
    # Kirmizi: goz tarar, iki keskin elektronik bip ve alcalan tarama vizlamasi
    buf = silence(0.7)
    mix_into(buf, tone(1760, 0.09, "square", duty=0.25, release=0.02, gain=0.45), 0)
    mix_into(buf, tone(1760, 0.09, "square", duty=0.25, release=0.02, gain=0.45), seconds(0.14))
    mix_into(buf, tone(900, 0.4, "sine", attack=0.01, release=0.15, slide_to=500, vibrato=0.03, vibrato_rate=18, gain=0.35), seconds(0.28))
    return buf


def sfx_shot(rng):
    """Atesli silah (tabanca, tufek, makineli): sert patlama + kisa dusen 'pew' + kuyruk."""
    buf = silence(0.22)
    mix_into(buf, noise(0.07, rng, attack=0.0005, release=0.06, cutoff=5000, gain=0.85), 0)
    mix_into(buf, tone(900, 0.07, "square", duty=0.25, attack=0.0005, release=0.05, slide_to=160, gain=0.35), 0)
    mix_into(buf, noise(0.15, rng, attack=0.005, release=0.13, cutoff=900, hold=2, gain=0.35), seconds(0.02))
    return buf


def sfx_shot_bow(rng):
    """Yay/arbalet: ip 'tung'u + havada 'vuuu'."""
    buf = silence(0.3)
    mix_into(buf, tone(220, 0.12, "triangle", attack=0.001, release=0.1, slide_to=150, gain=0.6), 0)
    mix_into(buf, noise(0.22, rng, attack=0.03, release=0.15, cutoff=2400, gain=0.25), seconds(0.02))
    return buf


def sfx_shot_throw(rng):
    """Firlatma (kartopu, tas, terlik): kisa savurus 'fist'i."""
    buf = silence(0.16)
    mix_into(buf, noise(0.12, rng, attack=0.03, release=0.08, cutoff=1600, gain=0.5), 0)
    mix_into(buf, tone(500, 0.06, "sine", attack=0.01, release=0.04, slide_to=300, gain=0.15), seconds(0.03))
    return buf


def sfx_shot_zap(rng):
    """Lazer/degnek/su tabancasi: yukselip dusen 'piyuv'."""
    buf = silence(0.2)
    mix_into(buf, tone(1800, 0.16, "square", duty=0.125, attack=0.001, release=0.12, slide_to=400, gain=0.35), 0)
    mix_into(buf, tone(2400, 0.08, "sine", attack=0.001, release=0.06, slide_to=900, gain=0.2), 0)
    return buf


def sfx_hitmarker(rng):
    """Isabet: kisa, tiz 'tik' (yalnizca atan duyar)."""
    buf = silence(0.07)
    mix_into(buf, tone(2600, 0.035, "square", duty=0.5, attack=0.0005, release=0.03, gain=0.35), 0)
    mix_into(buf, noise(0.012, rng, attack=0.0005, release=0.01, cutoff=8000, gain=0.3), 0)
    return buf


def sfx_wound_tear(rng):
    """Yara esigi gecildi: kumas yirtilir gibi kesik kesik 'cirrt' + cizgi film 'vicik' (asagi kayan boguk ton)."""
    buf = silence(0.32)
    t = 0
    for k in range(9):                                   # Yirtilma: kisa, giderek seyrelen gurultu patlamalari
        dur = 0.012 + rng.uniform(0.0, 0.012)
        mix_into(buf, noise(dur, rng, attack=0.001, release=dur * 0.6, cutoff=2600 + k * 250, hold=2, gain=0.9 - k * 0.06), t)
        t += seconds(dur + 0.006 + k * 0.002)
    squelch = seconds(0.06)
    mix_into(buf, tone(260, 0.2, "sine", attack=0.003, release=0.16, slide_to=70, gain=0.7), squelch)        # vicik
    mix_into(buf, tone(520, 0.06, "triangle", attack=0.002, release=0.05, slide_to=180, gain=0.25), squelch)
    return buf



def sfx_wound_sever(rng):
    """Kol koptu: kemik 'krak' (sert kisa gurultu + catirti), islak 'slorp' kopma, sonra fiskiran kanin 'fsss' sesi."""
    buf = silence(0.55)
    mix_into(buf, noise(0.03, rng, attack=0.001, release=0.025, cutoff=5200, hold=1, gain=1.0), 0)              # krak
    for k in range(4):                                                                                       # catirti
        mix_into(buf, noise(0.008, rng, attack=0.0005, release=0.006, cutoff=4200, hold=1, gain=0.7), seconds(0.03 + k * 0.014))
    pop = seconds(0.08)
    mix_into(buf, tone(180, 0.16, "sine", attack=0.002, release=0.12, slide_to=55, gain=0.85), pop)          # slorp
    mix_into(buf, tone(420, 0.07, "triangle", attack=0.002, release=0.06, slide_to=120, gain=0.3), pop)
    for k in range(3):                                                                                       # fsss (nabiz gibi)
        mix_into(buf, noise(0.07, rng, attack=0.01, release=0.05, cutoff=1800, hold=3, gain=0.35 - k * 0.08), seconds(0.22 + k * 0.1))
    return buf


EFFECTS = [
    ("sfx_dice_roll", sfx_dice_roll), ("sfx_dice_land", sfx_dice_land), ("sfx_key", sfx_key),
    ("sfx_word_ok", sfx_word_ok), ("sfx_word_bad", sfx_word_bad), ("sfx_spawn", sfx_spawn),
    ("sfx_explosion", sfx_explosion), ("sfx_hit", sfx_hit), ("sfx_punch", sfx_punch), ("sfx_shield", sfx_shield), ("sfx_heal", sfx_heal),
    ("sfx_seagull", sfx_seagull), ("sfx_bober", sfx_bober), ("sfx_ohio", sfx_ohio), ("sfx_backrooms", sfx_backrooms),
    ("sfx_redlight_tick", sfx_redlight_tick), ("sfx_redlight_turn", sfx_redlight_turn), ("sfx_redlight_scan", sfx_redlight_scan),
    ("sfx_fire", sfx_fire), ("sfx_water", sfx_water), ("sfx_fly", sfx_fly), ("sfx_siren", sfx_siren),
    ("sfx_eliminated", sfx_eliminated), ("sfx_victory", sfx_victory), ("sfx_defeat", sfx_defeat),
    ("sfx_ui_click", sfx_ui_click), ("sfx_book_page", sfx_book_page),
    ("sfx_shot", sfx_shot), ("sfx_shot_bow", sfx_shot_bow), ("sfx_shot_throw", sfx_shot_throw), ("sfx_shot_zap", sfx_shot_zap),
    ("sfx_hitmarker", sfx_hitmarker), ("sfx_wound_tear", sfx_wound_tear), ("sfx_wound_sever", sfx_wound_sever),
]


# --------------------------------------------------------------------------------------------
# Emote sesleri (ozgun, kisa)
# --------------------------------------------------------------------------------------------

def sfx_emote_dance(rng):
    """Dans: 3 sn'lik neseli chiptune dongusu (bas + melodi + hi-hat), 0.45 sn vuruslu."""
    beat = 0.225
    buf = silence(3.0)
    bass = [45, 45, 52, 52, 50, 50, 52, 47]
    lead = [69, 72, 76, 72, 74, 77, 76, 72, 69, 72, 76, 79, 77, 76, 74, 72]
    for i in range(13):
        mix_into(buf, tone(midi_to_freq(bass[i % len(bass)]), beat * 1.6, "triangle", attack=0.004, release=0.08), seconds(i * beat * 2), 0.5)
    for i, note in enumerate(lead * 2):
        if i * beat >= 2.9:
            break
        mix_into(buf, tone(midi_to_freq(note), beat * 0.8, "square", duty=0.25, attack=0.003, release=0.05), seconds(i * beat), 0.22)
        mix_into(buf, noise(0.03, rng, attack=0.001, release=0.025, cutoff=9000), seconds(i * beat + beat * 0.5), 0.12)
    return buf


def sfx_emote_taunt(rng):
    """Alay: 'na-na-na-na-naa' (iniş çıkışlı, burnundan konuşur gibi)."""
    segs = []
    for f in (520, 440, 520, 440):
        segs += [(0.03, f * 0.8, f, 0.2, 0.7), (0.13, f, f, 0.7, 0.6), (0.04, f, f * 0.9, 0.5, 0.1)]
    segs += [(0.03, 470, 520, 0.2, 0.7), (0.35, 520, 470, 0.7, 0.4)]
    buf = silence(1.3)
    mix_into(buf, _voice(segs, gain=1.0, buzz=0.35), 0)
    return buf


def sfx_emote_wave(rng):
    """El salla: neseli iki notali 'selam' (yukari kayan) ve minik parilti."""
    buf = silence(0.6)
    mix_into(buf, tone(midi_to_freq(76), 0.12, "square", duty=0.25, attack=0.003, release=0.06), 0, 0.4)
    mix_into(buf, tone(midi_to_freq(83), 0.22, "square", duty=0.25, attack=0.003, release=0.15, vibrato=0.01), seconds(0.12), 0.4)
    mix_into(buf, tone(2400, 0.2, "sine", attack=0.01, release=0.15, slide_to=3200), seconds(0.25), 0.12)
    return buf


def sfx_emote_laugh(rng):
    """Gul: 'ha-ha-ha-ha' (giderek alcalan, kesik kesik)."""
    segs = []
    f = 330
    for i in range(5):
        segs += [(0.02, f * 1.1, f, 0.1, 0.9), (0.09, f, f * 0.92, 0.9, 0.5), (0.07, f * 0.9, f * 0.9, 0.0, 0.0)]
        f *= 0.94
    buf = silence(1.0)
    mix_into(buf, _voice(segs, gain=1.0, buzz=0.6), 0)
    for i in range(5):
        mix_into(buf, noise(0.05, rng, attack=0.002, release=0.04, cutoff=3000), seconds(i * 0.18), 0.12)
    return buf


def sfx_emote_robot(rng):
    """Robot dansi: kesik kesik bip-bop ritmi, servo vizlamasi."""
    buf = silence(3.0)
    notes = [60, 67, 60, 72, 65, 60, 67, 55]
    for i in range(13):
        t = i * 0.225
        mix_into(buf, tone(midi_to_freq(notes[i % len(notes)]), 0.09, "square", duty=0.5, attack=0.001, release=0.02), seconds(t), 0.3)
        if i % 2 == 1:
            mix_into(buf, tone(180, 0.12, "saw", attack=0.005, release=0.04, slide_to=260), seconds(t + 0.08), 0.18)
    return buf


def sfx_emote_flex(rng):
    """Guc gosterisi: yukselen 'guc doluyor' sesi ve parilti."""
    buf = silence(1.0)
    mix_into(buf, tone(120, 0.6, "square", duty=0.3, attack=0.05, release=0.1, slide_to=480, vibrato=0.02), 0, 0.35)
    mix_into(buf, tone(60, 0.6, "triangle", attack=0.05, release=0.1, slide_to=240), 0, 0.3)
    for i, n in enumerate((84, 88, 91, 96)):
        mix_into(buf, tone(midi_to_freq(n), 0.12, "sine", attack=0.002, release=0.1), seconds(0.6 + i * 0.07), 0.18)
    return buf


def sfx_emote_cry(rng):
    """Agla: 'huu-hu-hu-huuu' hickirik (titreyen, inen)."""
    segs = [(0.05, 420, 460, 0.1, 0.5), (0.35, 460, 380, 0.5, 0.3)]
    for f in (440, 430, 420):
        segs += [(0.06, f * 0.7, f, 0.0, 0.6), (0.09, f, f * 0.85, 0.6, 0.2)]
    segs += [(0.5, 400, 300, 0.4, 0.1)]
    buf = silence(1.4)
    mix_into(buf, _voice(segs, gain=1.0, buzz=0.25), 0)
    return buf


def sfx_emote_play_dead(rng):
    """Olu taklidi: dusen kaydirmali duduk 'fiiuuu' ve yere 'pof'."""
    buf = silence(0.9)
    mix_into(buf, tone(1500, 0.5, "sine", attack=0.01, release=0.05, slide_to=300, vibrato=0.015, vibrato_rate=9), 0, 0.4)
    mix_into(buf, noise(0.15, rng, attack=0.001, release=0.13, cutoff=500, gain=0.9), seconds(0.52))
    mix_into(buf, tone(90, 0.15, "triangle", attack=0.001, release=0.12, slide_to=50), seconds(0.52), 0.5)
    return buf


def sfx_record_scratch(rng):
    """Plak cizirtisi: dans yumrukla kesilince ileri-geri surtunen 'vırrt-vırt'."""
    buf = silence(0.5)
    lp = Lowpass(1200)
    n = seconds(0.45)
    for i in range(n):
        t = i / n
        speed = math.sin(t * math.pi * 3.0)
        lp.set(300 + 3500 * abs(speed))
        v = lp(rng.uniform(-1.0, 1.0)) * envelope(i, n, seconds(0.005), seconds(0.05))
        buf[i] += v * 0.9
    mix_into(buf, tone(700, 0.18, "saw", attack=0.002, release=0.03, slide_to=180), 0, 0.2)
    mix_into(buf, tone(260, 0.2, "saw", attack=0.002, release=0.05, slide_to=900), seconds(0.2), 0.2)
    return buf


EMOTE_EFFECTS = [
    ("sfx_emote_dance", sfx_emote_dance), ("sfx_emote_taunt", sfx_emote_taunt), ("sfx_emote_wave", sfx_emote_wave),
    ("sfx_emote_laugh", sfx_emote_laugh), ("sfx_emote_robot", sfx_emote_robot), ("sfx_emote_flex", sfx_emote_flex),
    ("sfx_emote_cry", sfx_emote_cry), ("sfx_emote_play_dead", sfx_emote_play_dead), ("sfx_record_scratch", sfx_record_scratch),
]


# --------------------------------------------------------------------------------------------
# Muzik: dongu tamponuna notalar 'sarilarak' yazilir; son notanin kuyrugu basa tasar, dongu kesintisiz olur
# --------------------------------------------------------------------------------------------

CHORDS = {
    "C": [48, 52, 55], "Am": [45, 48, 52], "F": [41, 45, 48], "G": [43, 47, 50], "Em": [40, 43, 47],
    "Dm": [38, 41, 45], "Bb": [46, 50, 53], "A": [45, 49, 52], "Gm": [43, 46, 50], "Eb": [39, 43, 46],
}


class Song:
    def __init__(self, bpm, bars):
        self.beat = 60.0 / bpm
        self.length = int(round(bars * 4 * self.beat * SAMPLE_RATE))
        self.buf = [0.0] * self.length

    def at(self, beat):
        return int(round(beat * self.beat * SAMPLE_RATE)) % self.length

    def note(self, beat, beats, midi, kind, gain, duty=0.5, attack=0.005, release=0.06, vibrato=0.0):
        dur = beats * self.beat
        mix_into(self.buf, tone(midi_to_freq(midi), dur, kind, duty=duty, attack=attack, release=min(release, dur * 0.8),
                                vibrato=vibrato), self.at(beat), gain, wrap=True)

    def kick(self, beat, gain):
        mix_into(self.buf, tone(130, 0.16, "sine", attack=0.001, release=0.12, slide_to=40), self.at(beat), gain, wrap=True)

    def snare(self, beat, rng, gain):
        s = noise(0.14, rng, attack=0.001, release=0.12, cutoff=5000, hold=2)
        mix_into(s, tone(190, 0.08, "triangle", release=0.06, gain=0.5), 0)
        mix_into(self.buf, s, self.at(beat), gain, wrap=True)

    def hat(self, beat, rng, gain, dur=0.03):
        hp = Highpass(6000)
        s = [hp(v) for v in noise(dur, rng, attack=0.0005, release=dur * 0.8)]
        mix_into(self.buf, s, self.at(beat), gain, wrap=True)

    def tom(self, beat, gain, pitch=90):
        mix_into(self.buf, tone(pitch, 0.3, "triangle", attack=0.002, release=0.25, slide_to=pitch * 0.55),
                 self.at(beat), gain, wrap=True)


def melody_line(song, rng, chords, bar_beats, rhythms, low, high, kind, gain, duty=0.25, start_note=None, vibrato=0.0):
    """Akor seslerinden, cogunlukla adim adim ilerleyen basit bir melodi uretir (seed'li, hep ayni)."""
    prev = start_note
    for bar, chord in enumerate(chords):
        tones = sorted({n + 12 * o for n in CHORDS[chord] for o in range(-1, 5) if low <= n + 12 * o <= high})
        rhythm = rhythms[bar % len(rhythms)]
        for offset, length in rhythm:
            if prev is None:
                pick = tones[len(tones) // 2]
            else:
                near = sorted(tones, key=lambda n: abs(n - prev))[:3]
                pick = rng.choice(near) if rng.random() < 0.8 else rng.choice(tones)
            prev = pick
            song.note(bar * bar_beats + offset, length, pick, kind, gain, duty=duty, release=0.08, vibrato=vibrato)


def music_menu(rng):
    song = Song(bpm=84, bars=8)
    chords = ["C", "Am", "F", "G", "C", "Em", "F", "G"]
    for bar, chord in enumerate(chords):
        root = CHORDS[chord][0]
        song.note(bar * 4, 1.9, root - 12, "triangle", 0.5, release=0.3)
        song.note(bar * 4 + 2, 1.9, root - 5, "triangle", 0.4, release=0.3)
        # Yumusak arpej
        notes = CHORDS[chord] + [CHORDS[chord][0] + 12]
        for k in range(8):
            song.note(bar * 4 + k * 0.5, 0.45, notes[k % 4] + 12, "square", 0.07, duty=0.125, release=0.15)
        song.hat(bar * 4 + 1.5, rng, 0.05)
        song.hat(bar * 4 + 3.5, rng, 0.05)
    rhythms = [[(0, 1.5), (1.5, 0.5), (2, 2)], [(0, 1), (1, 1), (2, 1.5), (3.5, 0.5)], [(0, 3), (3, 1)], [(0, 2), (2, 2)]]
    melody_line(song, rng, chords, 4, rhythms, 64, 81, "triangle", 0.35, vibrato=0.004)
    return song.buf


def music_match(rng):
    song = Song(bpm=140, bars=16)
    chords = ["Am", "F", "C", "G"] * 4
    for bar, chord in enumerate(chords):
        root = CHORDS[chord][0] - 12
        pattern = [0, 12, 0, 12, 0, 12, 7, 12]
        for k, off in enumerate(pattern):
            song.note(bar * 4 + k * 0.5, 0.45, root + off, "triangle", 0.5, release=0.05)
        # Davul: kick 1-3, snare 2-4, hat sekizlik
        song.kick(bar * 4 + 0, 0.8)
        song.kick(bar * 4 + 2, 0.8)
        if bar % 4 == 3:
            song.kick(bar * 4 + 3.5, 0.6)
        song.snare(bar * 4 + 1, rng, 0.35)
        song.snare(bar * 4 + 3, rng, 0.35)
        for k in range(8):
            song.hat(bar * 4 + k * 0.5, rng, 0.08 if k % 2 else 0.05)
        # Ikinci yarida hafif onaltilik arpej
        if bar >= 8:
            notes = CHORDS[chord]
            for k in range(16):
                song.note(bar * 4 + k * 0.25, 0.22, notes[k % 3] + 24, "square", 0.05, duty=0.125, release=0.05)
    rhythm_a = [[(0, 0.5), (0.5, 0.5), (1, 1), (2, 0.5), (2.5, 0.5), (3, 1)], [(0, 1.5), (1.5, 0.5), (2, 2)]]
    rhythm_b = [[(0, 0.5), (0.5, 0.5), (1, 0.5), (1.5, 0.5), (2, 1), (3, 0.5), (3.5, 0.5)], [(0, 1), (1, 1), (2, 2)]]
    melody_line(song, rng, chords[:8], 4, rhythm_a, 64, 83, "square", 0.22, duty=0.25)
    # Ikinci yari (B bolumu) melodisi ayri bir tampona yazilip 9. olcuden itibaren eklenir
    second = Song(bpm=140, bars=8)
    melody_line(second, rng, chords[8:], 4, rhythm_b, 67, 86, "square", 0.22, duty=0.25)
    mix_into(song.buf, second.buf, song.at(32), 1.0, wrap=True)
    return song.buf


def music_threat(rng):
    song = Song(bpm=120, bars=12)
    chords = ["Dm", "Dm", "Bb", "A", "Dm", "Dm", "Gm", "A", "Bb", "Gm", "A", "A"]
    for bar, chord in enumerate(chords):
        root = CHORDS[chord][0] - 12 if CHORDS[chord][0] > 40 else CHORDS[chord][0]
        # Israrci sekizlik bas, son vuruşta yarim ton gerilim
        for k in range(8):
            off = 1 if k == 7 else 0
            song.note(bar * 4 + k * 0.5, 0.4, root + off, "square", 0.22, duty=0.5, release=0.05)
        # Alcak uzun ses (drone)
        song.note(bar * 4, 3.9, root + 12, "triangle", 0.25, attack=0.2, release=0.4)
        # Tom ve tikirti
        song.tom(bar * 4, 0.7)
        song.tom(bar * 4 + 2.5, 0.45, 110)
        if bar % 2 == 1:
            song.tom(bar * 4 + 3.5, 0.45, 120)
        for k in range(16):
            song.hat(bar * 4 + k * 0.25, rng, 0.06 if k % 4 == 2 else 0.025, dur=0.02)
    # Seyrek, yuksek gerilim melodisi
    rhythms = [[(0, 2), (2, 2)], [(0, 3), (3, 1)], [(0, 1), (1, 1), (2, 2)]]
    melody_line(song, rng, chords, 4, rhythms, 69, 86, "square", 0.13, duty=0.125, vibrato=0.006)
    return song.buf


MUSIC = [("music_menu", music_menu), ("music_match", music_match), ("music_threat", music_threat)]


def main(only=None):
    os.makedirs(OUT_DIR, exist_ok=True)
    if only:                                             # Yalnizca bir ses: python Tools/GenerateSounds.py --only sfx_wound_tear
        for name, make in EFFECTS + EMOTE_EFFECTS:
            if name == only:
                write_wav(name, make(random.Random(f"{SEED}-{name}")))
        return
    for name, make in EFFECTS + EMOTE_EFFECTS:
        # Elle konmuş sesler (.ogg/.mp3: Kenney CC0, kullanıcının indirdikleri) yeniden üretilmez:
        # aynı adda .wav olursa Resources.Load hangisini alacağını bilemez.
        if any(os.path.exists(os.path.join(OUT_DIR, name + ext)) for ext in (".ogg", ".mp3")):
            continue
        write_wav(name, make(random.Random(f"{SEED}-{name}")))
    for name, make in MUSIC:
        write_wav(name, make(random.Random(f"{SEED}-{name}")), loop=True)


if __name__ == "__main__":
    import sys
    main(sys.argv[sys.argv.index("--only") + 1] if "--only" in sys.argv else None)
