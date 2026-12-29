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


def write(name, d, level):
    gain = min(level / loudness(d), .6 / max(abs(x) for x in d))
    with wave.open(os.path.join(OUT, name + ".wav"), "w") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(HZ)
        w.writeframes(array.array("h", [int(x * gain * 32767) for x in d]).tobytes())
    print(f"{name}: {len(d) / HZ:.2f} sn, tepe {max(abs(x) for x in d) * gain:.2f}, yükseklik {loudness(d) * gain:.3f}")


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
        with wave.open(wav) as w:
            return [x / 32768 for x in array.array("h", w.readframes(w.getnframes()))]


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
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])
