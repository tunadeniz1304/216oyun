"""Adım dosyasını Unity'de oynatır. Aynı projede tek Unity çalışabildiği için sırasını bekler.

python -X utf8 oyna.py Builds/inceleme/<ad>/adim1.json      (proje klasöründen)
Başka bir editör işi: python -X utf8 oyna.py --is Casino.EditorTools.BalanceReport.Batch -botRuns 20
"""
import json, os, subprocess, sys, time
from pathlib import Path

UNITY = os.environ.get("UNITY_EXE", r"C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe")
KILIT = Path("Builds/inceleme/.unity-kilit")
SIRA = Path("Builds/inceleme/.sira")
SURE = 520


def al():
    """Gelen sırasıyla girer. Bekleyen kendi biletini tazeler, 30 saniye tazelenmeyen bilet düşer."""
    SIRA.mkdir(parents=True, exist_ok=True)
    bilet = SIRA / f"{time.time_ns()}-{os.getpid()}"
    bilet.touch()
    bas = time.time()
    try:
        while time.time() - bas < 1800:
            bilet.touch()
            onde = []
            for b in SIRA.iterdir():
                try:
                    if time.time() - b.stat().st_mtime > 30:
                        b.unlink(missing_ok=True)
                    elif b.name < bilet.name:
                        onde.append(b)
                except FileNotFoundError:
                    pass
            if not onde:
                try:
                    with open(KILIT, "x") as f:
                        f.write(str(os.getpid()))
                    return
                except FileExistsError:
                    try:
                        if time.time() - KILIT.stat().st_mtime > SURE + 60:  # sahibi ölmüş
                            KILIT.unlink(missing_ok=True)
                    except FileNotFoundError:
                        pass
            time.sleep(1)
    finally:
        bilet.unlink(missing_ok=True)
    sys.exit("Unity 30 dakikadır meşgul, sonra yeniden dene.")


is_ = sys.argv[1] == "--is"
if is_:
    metot, ek, kayit = sys.argv[2], sys.argv[3:], Path("Builds/inceleme") / (sys.argv[2].split(".")[-2] + ".log")
else:
    adim = Path(sys.argv[1])
    metot, ek, kayit = "Casino.EditorTools.ReviewWalk.Run", ["-reviewSteps", str(adim)], adim.with_suffix(".log")
al()
try:
    try:
        kod = subprocess.run([UNITY, "-batchmode", "-projectPath", ".", "-executeMethod", metot, *ek, "-logFile", str(kayit)],
                             timeout=SURE, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode
    except subprocess.TimeoutExpired:
        kod = "süre doldu"
finally:
    KILIT.unlink(missing_ok=True)
print("çıkış", kod, "günlük", kayit)
for l in sorted({l.strip() for l in kayit.read_text(encoding="utf-8", errors="replace").splitlines() if "error CS" in l or l.startswith("INCELEME")}):
    print(l[:300])
if not is_:
    v = json.loads(adim.read_text(encoding="utf-8"))
    c = Path("Builds/inceleme") / v["output"] / f"cekim-{adim.stem}.json"
    r = json.loads(c.read_text(encoding="utf-8"))["steps"]
    print(f"{len(r)}/{len(v['steps'])} adım")
    for x in r:
        if x["problem"]:
            print("SORUN", x["step"], x["op"], x["problem"])
