"""Kayıtlı kart, fiş ve zar sesleri (#695): Assets/Resources/Audio içindeki .wav dosyalarını yazar.

Kaynak: Kenney, "Casino Audio" 1.1, CC0, https://kenney.nl/assets/casino-audio
Paketin zip'ini açıp içindeki Audio klasörünü verin (ogg çözmek için macOS'ta afconvert, başka yerde ffmpeg gerekir):

    python3 Tools/make_sounds.py <paketin Audio klasörü>

Kayıtların başındaki sessizlik kesilir (oyunda ses hareketle aynı anda gelsin), yükseklikleri SoundKit'tekilere eşitlenir.
Çark sesi pakette yoktur: rulet topu kodla üretilir, çarkıfeleğin dili burada tek fiş vuruşlarından dizilir.

CC0 kayıtlı bir motor veya ortam kaynağından dikişsiz döngü kesmek için:

    python3 Tools/make_sounds.py --loop <kaynak dosya> <ad> [saniye]

Çıktı Assets/Resources/Audio/<ad>_1.wav olur. Kaynağı CREDITS.md dosyasına eklemeyi unutmayın.

Freesound'daki CC0 kayıtlardan insan seslerini (#1200) kesmek için, içinde <numara>.wav ya da <numara>.ogg duran klasörü verin:

    python3 Tools/make_sounds.py --people <klasör>

Kavga, jackpot, tombala ve karlı gecenin rüzgârı (#1201) da böyle bir klasörden karıştırılır:

    python3 Tools/make_sounds.py --mix <klasör>
"""
import array
import math
import os
import shutil
import subprocess
import sys
import tempfile
import wave

HZ = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Audio")

# ad: (yükseklik, çekimler). Çekim: (başlangıç, ses payı, kaynak, en çok saniye) parçalarının toplamı.
def one(name, longest=9.0):
    return [(0, 1, name, longest)]


# zarın masadaki üç sekişi TableThrow ile aynı arada: .36 saniye
def throw(first, second, third):
    return [(0, 1, first, .34), (.36, .55, second, .3), (.72, .3, third, .3)]


# pokerin ortasına gelen üç kart
def three(a, b, c):
    return [(0, .85, a, .2), (.075, .9, b, .2), (.15, 1, c, .25)]


# çarkıfeleğin dili: 52 çivi, çark yavaşladıkça seyrelir (FortuneWheel: Land - Push = 2.1 saniye)
def clack(a, b):
    ticks = 52
    return [(2.1 * (1 - (1 - i / ticks) ** (1 / 3)), .7 + .3 * (i % 2), a if i % 3 else b, .07) for i in range(ticks)] + [(2.1, 1.3, "chips-stack-1", .12)]


SOUNDS = {
    "deal": (.055, [one(f"card-slide-{i}", .2) for i in (1, 2, 4, 5, 6, 7, 8)]),
    "flip": (.075, [one(f"card-place-{i}", .26) for i in (1, 2, 3, 4)]),
    "card": (.085, [three("card-place-1", "card-place-3", "card-place-4"), three("card-place-4", "card-place-1", "card-place-3")]),
    "show": (.07, [one("card-fan-1", .5), one("card-fan-2", .6)]),
    "gather": (.05, [one(f"card-shove-{i}", .36) for i in (1, 2, 3)]),
    "chips": (.07, [one(f"chips-handle-{i}", .34) for i in (1, 3, 4, 6)]),
    "rattle": (.07, [one(f"dice-shake-{i}", .5) for i in (1, 2, 3)]),
    "dice": (.11, [throw("dice-throw-1", "die-throw-1", "die-throw-4"), throw("dice-throw-3", "die-throw-4", "die-throw-1"), throw("dice-throw-2", "die-throw-3", "die-throw-4")]),
    "clack": (.06, [clack("chip-lay-1", "chip-lay-2")]),
}


# ---------- insan sesleri (#1200) ----------
# ad: (yükseklik, çekimler). Çekim: (freesound numarası, başlangıç, kaç saniye, sonunda kaç saniyede söner)
PEOPLE = {
    "cheer": (.10, [("752709", .40, 2.45, .6), ("863035", .55, 2.6, .9), ("859009", .42, 2.6, 1.0)]),
    "ooh": (.10, [("870652", .16, 1.75, .5), ("264499", .05, 1.45, .45), ("264499", 11.25, 1.55, .5)]),
    "queue": (.11, [("653920", 15.6, 2.6, .7), ("653920", 11.0, 2.6, .7)]),
}


def people(folder):
    """Uzun kayıttan bir parça keser. Uğultulu dibi alır, tek tük el çırpması sesin tamamını kısmasın diye tepeleri yumuşatır."""
    os.makedirs(OUT, exist_ok=True)
    for name, (level, takes) in PEOPLE.items():
        for no, (source, start, seconds, fade) in enumerate(takes, 1):
            path = next(p for p in (os.path.join(folder, source + e) for e in (".wav", ".ogg")) if os.path.exists(p))
            whole = load(path)
            d = whole[int(start * HZ):int((start + seconds) * HZ)]
            a, low, out = math.exp(-2 * math.pi * 110 / HZ), 0.0, []
            for x in d:
                low = (1 - a) * x + a * low
                out.append(x - low)
            loud = (sum(x * x for x in out) / len(out)) ** .5
            out = [math.tanh(x / (loud * 3)) for x in out]
            n, tail = len(out), int(fade * HZ)
            out = [x * min(1, (i + 1) / (.006 * HZ)) * (min(1, (n - 1 - i) / tail) ** 1.5) for i, x in enumerate(out)]
            peak = max(abs(x) for x in out)
            out = out[max(0, next(i for i, x in enumerate(out) if abs(x) > peak * .1) - int(.01 * HZ)):]
            write(f"{name}_{no}", out, level)


# ---------- kavga, jackpot, tombala ve kar rüzgârı (#1201) ----------
# ad: (yükseklik, çekimler). Çekim parçaların toplamıdır:
# (ne zaman, ses payı, freesound numarası, başlangıç, kaç saniye, hız, alt kesim Hz, üst kesim Hz, sönme saniyesi)
FIGHT, PUNCH, BELL, COINS, BALLS, KNOCK, WIND = "438342", "208791", "438203", "320006", "655042", "245397", "473816"


def punch(at, share, which, speed):
    return (at, share, PUNCH, (.42, 1.69, 2.74, 4.02)[which], .34, speed, 45, 5200, .2)


# tahta top: bilardo vuruşunun yavaşlatılmışı. Kayıtta 1,51 saniyede bir aynı vuruş vardır
def knock(at, share, speed, which=0):
    return (at, share, KNOCK, 10.132 + 1.516 * which, .16, speed, 160, 3600, .1)


# Top yerine .22 saniyede varır (TombalaRound fall): asıl vuruş oradadır, öncesi kafeste çarpışan toplar, sonrası iki küçük sekme.
# Ses bir elde beş kez, .28 saniye arayla çalar; o yüzden kısadır.
def tombola(start, before, speed):
    return [(0, .2, BALLS, start, .5, 1, 420, 4600, .3)] + [knock(at, share, k, i) for i, (at, share, k) in enumerate(before)] + \
        [knock(.22, .62, speed, 3), knock(.318, .2, speed * 1.08, 4), knock(.378, .09, speed * 1.12, 5)]


MIX = {
    "fight": (.17, [
        [(0, 1, FIGHT, 10.95, 1.6, 1, 80, 6500, .35), punch(.17, 1.5, 0, .8), punch(.86, 1.35, 2, .74)],
        [(0, 1.15, FIGHT, 13.75, 1.6, 1, 80, 6500, .35), punch(.12, 1.35, 1, .78), punch(.44, 1.55, 3, .7), (1.12, 1.3, FIGHT, 18.6, .4, .9, 60, 5000, .2)],
        [(0, 1.15, FIGHT, 27.05, 1.6, 1, 80, 6500, .35), punch(.1, 1.5, 2, .74), punch(.78, 1.4, 1, .7), (1.2, 1.3, FIGHT, 36.85, .35, .9, 60, 5000, .2)],
    ]),
    "jackpot": (.17, [
        # zil iki saniye çalar, paralar üstüne dökülür ve zilden sonra biraz daha sürer. Kayıtlar en çok 3 saniyedir
        [(0, 1, BELL, 10.9, 2.15, 1, 260, 4200, .35), (.28, .42, COINS, 48.78, 2.65, 1, 700, 9000, .35), (.7, .34, COINS, 45.68, 2.2, 1.1, 700, 9000, .3), (1.3, .4, COINS, 60.45, 1.65, .96, 700, 9000, .6)],
    ]),
    "tombala": (.05, [
        tombola(.6, [(.02, .14, .84), (.085, .1, .72), (.15, .17, .78)], .56),
        tombola(8.6, [(.035, .16, .74), (.11, .12, .86), (.165, .1, .7)], .52),
        tombola(9.4, [(.01, .1, .8), (.07, .17, .7), (.135, .13, .88)], .6),
    ]),
}
# kar rüzgârı: başlangıç, döngünün boyu ve ucunun ucuna karıştığı süre
GUST = (WIND, 22.0, 20.0, 2.5)


def band(d, low, high):
    """low altını ve high üstünü yumuşakça keser (ikişer kez tek kutuplu süzgeç)."""
    for _ in range(2):
        a, y = 1 - math.exp(-2 * math.pi * low / HZ), 0.0
        out = []
        for x in d:
            y += a * (x - y)
            out.append(x - y)
        a, y, d = 1 - math.exp(-2 * math.pi * high / HZ), 0.0, []
        for x in out:
            y += a * (x - y)
            d.append(y)
    return d


def mix(folder):
    os.makedirs(os.path.join(OUT, "Loops"), exist_ok=True)  # döngüler tek tek çalan efektlerden ayrı durur (Sfx.Recorded)
    whole = {}

    def source(name):
        if name not in whole:
            whole[name] = load(next(p for p in (os.path.join(folder, name + e) for e in (".ogg", ".wav")) if os.path.exists(p)))
        return whole[name]

    def piece(name, start, seconds, speed, low, high, fade):
        d = band(source(name)[int(start * HZ):int((start + seconds * speed) * HZ) + 2], low, high)
        n, tail = int(seconds * HZ), max(1, int(fade * HZ))
        out = []
        for i in range(n):
            x = i * speed
            k = int(x)
            if k + 1 >= len(d):
                break
            out.append((d[k] + (d[k + 1] - d[k]) * (x - k)) * min(1, (i + 1) / 90) * (min(1, (n - 1 - i) / tail) ** 1.5))
        return out

    for name, (level, takes) in MIX.items():
        for no, parts in enumerate(takes, 1):
            pieces = [(int(p[0] * HZ), p[1], piece(*p[2:])) for p in parts]
            d = [0.0] * max(at + len(q) for at, _, q in pieces)
            for at, share, q in pieces:
                peak = max(abs(x) for x in q)
                for i, x in enumerate(q):
                    d[at + i] += x / peak * share
            write(f"{name}_{no}", d, level)

    # Rüzgâr: mikrofonun sarsıntısı alttan, hışırtı üstten kesilir. Ucu başına eşit güçle karışır, dikişi duyulmaz.
    name, start, seconds, fade = GUST
    n, f = int(seconds * HZ), int(fade * HZ)
    d = band(source(name)[int(start * HZ):int(start * HZ) + n + f], 95, 1300)
    for i in range(f):
        w = i / f * math.pi / 2
        d[i] = d[i] * math.sin(w) + d[n + i] * math.cos(w)
    # esinti: kaydın kendi dalgası azdır, döngüde iki kez yavaşça kabarıp iner
    for i in range(n):
        t = i / n * 2 * math.pi
        d[i] *= .72 + .2 * math.sin(2 * t - 1.2) + .08 * math.sin(5 * t)
    write(os.path.join("Loops", "snowwind"), d[:n:2], .14, HZ // 2)


def write(name, d, level, rate=HZ):
    gain = min(level / loudness(d), .6 / max(abs(x) for x in d))
    with wave.open(os.path.join(OUT, name + ".wav"), "w") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(array.array("h", [int(x * gain * 32767) for x in d]).tobytes())
    print(f"{name}: {len(d) / rate:.2f} sn, tepe {max(abs(x) for x in d) * gain:.2f}, yükseklik {loudness(d) * gain:.3f}")


def read(folder, name, cache={}):
    """Kaydı tek kanal, 44100 Hz okur; başındaki sessizliği keser, tepesini 1 yapar."""
    if name in cache:
        return cache[name]
    source = os.path.join(folder, name + ".ogg")
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "a.wav")
        if shutil.which("afconvert"):
            subprocess.run(["afconvert", "-f", "WAVE", "-d", f"LEI16@{HZ}", "-c", "1", source, wav], check=True)
        else:
            subprocess.run(["ffmpeg", "-v", "error", "-i", source, "-ac", "1", "-ar", str(HZ), "-c:a", "pcm_s16le", wav], check=True)
        with wave.open(wav) as w:
            d = [x / 32768 for x in array.array("h", w.readframes(w.getnframes()))]
    peak = max(abs(x) for x in d)
    start = next(i for i, x in enumerate(d) if abs(x) > peak * .1)
    d = [x / peak for x in d[max(0, start - int(.004 * HZ)):]]
    cache[name] = d
    return d


def cut(d, longest):
    """Sonunu tıklatmadan kapatır; sessizliğe indiyse orada biter."""
    last = len(d) - next(i for i, x in enumerate(reversed(d)) if abs(x) > .02)
    n = min(len(d), last + int(.02 * HZ), int(longest * HZ))
    fade = min(n, int(.03 * HZ))
    return [x * min(1, (i + 1) / 44) * min(1, (n - i - 1) / fade) for i, x in enumerate(d[:n])]


def loudness(d):
    """En gür 50 milisaniyenin ortalama yüksekliği."""
    k = int(.05 * HZ)
    return max((sum(x * x for x in d[i:i + k]) / k) ** .5 for i in range(0, max(1, len(d) - k), k // 4))


def samples16(path):
    """16 bit tek kanal wav'ın örnekleri. afconvert tek kanallı kaynakta wave modülünün açmadığı uzun başlığı yazar, o yüzden parçalar elle gezilir."""
    with open(path, "rb") as f:
        b = f.read()
    at = 12
    while at + 8 <= len(b):
        name, size = b[at:at + 4], int.from_bytes(b[at + 4:at + 8], "little")
        if name == b"data":
            size = min(size, len(b) - at - 8) // 2 * 2
            return [x / 32768 for x in array.array("h", b[at + 8:at + 8 + size])]
        at += 8 + size + size % 2
    raise ValueError("wav içinde ses yok: " + path)


def load(path):
    """Kaynağı tek kanal, 44100 Hz okur."""
    if path.lower().endswith(".wav"):
        with wave.open(path) as w:
            channels, width, rate, frames = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
            raw = w.readframes(frames)
        if width == 1:
            samples = [(x - 128) / 128 for x in raw]
        elif width == 2:
            samples = [x / 32768 for x in array.array("h", raw)]
        elif width == 4:
            samples = [x / 2147483648 for x in array.array("i", raw)]
        else:
            raise ValueError("desteklenmeyen wav örnek genişliği: %d" % width)
        if channels > 1:
            samples = [sum(samples[i:i + channels]) / channels for i in range(0, len(samples), channels)]
        if rate != HZ and samples:
            n = max(1, int(len(samples) * HZ / rate))
            samples = [samples[min(len(samples) - 1, int(i * rate / HZ))] for i in range(n)]
        return samples
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "a.wav")
        if shutil.which("afconvert"):
            subprocess.run(["afconvert", "-f", "WAVE", "-d", f"LEI16@{HZ}", "-c", "1", path, wav], check=True)
        else:
            subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(HZ), "-c:a", "pcm_s16le", wav], check=True)
        return samples16(wav)


def make_loop(source, out_name, seconds=2.0, level=0.08, fade=0.18):
    """Tek kanal 44100 Hz kaynaktan baş-son çapraz geçişiyle dikişsiz döngü keser ve yazar."""
    d = load(source)
    n, f = int(seconds * HZ), int(fade * HZ)
    if n <= 0 or len(d) < n + 1:
        raise ValueError("kaynak istenen döngü süresinden kısa")
    f = min(f, n, len(d) - n)
    out = d[:n + f]
    if f > 0:
        for i in range(f):
            w = .5 - .5 * math.cos(math.pi * i / f)
            out[i] = out[n + i] * (1 - w) + out[i] * w
    loop = out[:n]
    mean = sum(loop) / len(loop)
    loop = [x - mean for x in loop]
    peak = max(abs(x) for x in loop)
    gain = min(level / max(loudness(loop), 1e-9), .6 / max(peak, 1e-9))
    data = array.array("h", [int(max(-1.0, min(1.0, x * gain)) * 32767) for x in loop])
    os.makedirs(OUT, exist_ok=True)
    with wave.open(os.path.join(OUT, f"{out_name}_1.wav"), "w") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(HZ)
        w.writeframes(data.tobytes())
    print(f"{out_name}_1: {len(loop) / HZ:.2f} sn, tepe {max(abs(x) for x in loop) * gain:.2f}, yükseklik {loudness(loop) * gain:.3f}")
    print("Kaynak CC0 ise CREDITS.md dosyasına kaynağı ve lisansını eklemeyi unutmayın.")


def main(folder):
    os.makedirs(OUT, exist_ok=True)
    for name, (level, takes) in SOUNDS.items():
        for no, parts in enumerate(takes, 1):
            pieces = [(int(at * HZ), share, cut(read(folder, source), longest)) for at, share, source, longest in parts]
            d = [0.0] * max(at + len(p) for at, _, p in pieces)
            for at, share, p in pieces:
                for i, x in enumerate(p):
                    d[at + i] += x * share
            gain = min(level / loudness(d), .6 / max(abs(x) for x in d))
            data = array.array("h", [int(x * gain * 32767) for x in d])
            with wave.open(os.path.join(OUT, f"{name}_{no}.wav"), "w") as w:
                w.setnchannels(1)
                w.setsampwidth(2)
                w.setframerate(HZ)
                w.writeframes(data.tobytes())
            print(f"{name}_{no}: {len(d) / HZ:.2f} sn, tepe {max(abs(x) for x in d) * gain:.2f}, yükseklik {loudness(d) * gain:.3f}")


if __name__ == "__main__":
    if len(sys.argv) >= 2 and sys.argv[1] == "--loop":
        if len(sys.argv) not in (4, 5):
            sys.exit("kullanım: python3 Tools/make_sounds.py --loop <kaynak> <ad> [saniye]")
        make_loop(sys.argv[2], sys.argv[3], float(sys.argv[4]) if len(sys.argv) == 5 else 2.0)
        sys.exit(0)
    if len(sys.argv) == 3 and sys.argv[1] == "--people":
        people(sys.argv[2])
        sys.exit(0)
    if len(sys.argv) == 3 and sys.argv[1] == "--mix":
        mix(sys.argv[2])
        sys.exit(0)
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])
