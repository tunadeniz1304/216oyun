"""Oyunun arayüzünü ui-export/ içine web sayfası olarak çıkarır ve orada yapılan stil değişikliğini oyuna geri taşır (#1176).

    python Tools/export_ui.py              stilleri, sayfaları ve eşleme haritasını yazar
    python Tools/export_ui.py geri         ui-export/styles ile oyunun .uss dosyaları arasındaki farkı gösterir
    python Tools/export_ui.py geri --yaz   farkı .uss dosyalarına yazar

Sayfalar için önce Unity'de Casino > Arayüzü Web'e Aktar çalışır (Builds/ui-export). O klasör yoksa yalnız stiller ve harita yenilenir.
"""
import base64, html, json, re, shutil, sys
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
UI = ROOT / "Assets/Resources/UI"
OUT = ROOT / "ui-export"
RAW = ROOT / "Builds/ui-export"
FIRST = ["Kit", "Large", "Tokens", "Hud", "Core", "Report", "Staff"]  # oyunda önce eklenenler; kalanı ada göre
GLOBAL = {"Kit", "Tokens"}  # bütün ekranlarda geçerli, bir katmana bağlı değil

# ---------- stil: Unity <-> web ----------
SLICE = {"Button": 36, "Card": 28, "Tray": 40, "Capsule": 44}  # resmin kenar payı; .meta'daki spriteBorder, resim iki kat büyük
VERTICAL = {"upper": "start", "middle": "center", "lower": "end"}
SCALE = {"stretch-to-fill": "100% 100%", "scale-and-crop": "cover", "scale-to-fit": "contain"}
STYLE = {"normal": ("400", "normal"), "bold": ("700", "normal"), "italic": ("400", "italic"), "bold-and-italic": ("700", "italic")}
RENAME = {"-unity-background-image-tint-color": "--tint", "-unity-text-outline-width": "-webkit-text-stroke-width",
          "-unity-text-outline-color": "-webkit-text-stroke-color", "-unity-text-generator": "--unity-text-generator"}
BACK = {v: k for k, v in RENAME.items()}

SIDES = ["top", "right", "bottom", "left"]
UNITY = set("""color background-color background-image background-size background-repeat background-position opacity display visibility overflow position
top right bottom left width height min-width min-height max-width max-height margin padding flex flex-grow flex-shrink flex-basis flex-direction flex-wrap
align-items align-self align-content justify-content border-width border-color border-radius font-size white-space letter-spacing word-spacing text-shadow text-overflow
translate rotate scale transform-origin transition transition-property transition-duration transition-delay transition-timing-function cursor
-unity-font -unity-font-definition -unity-font-style -unity-text-align""".split()) | set(RENAME) | {"-unity-background-scale-mode"} \
    | {f"{p}-{s}" for p in ("margin", "padding") for s in SIDES} | {f"border-{s}-{k}" for s in SIDES for k in ("width", "color")} \
    | {f"border-{a}-{b}-radius" for a in ("top", "bottom") for b in ("left", "right")}
BAD_VALUE = re.compile(r"!important|\b(?:calc|clamp|min|max|env|color-mix)\(|gradient\(|(?<![\w#-])[\d.]+(?:rem|em|vw|vh|vmin|vmax|ch|pt)\b|\b(?:grid|inline|block|fixed|sticky|inline-block|inline-flex|flow-root|contents)\b")


def to_web(prop, value):
    """Bir USS satırının web karşılığı."""
    if prop == "-unity-font-definition":
        return [("font-family", '"' + re.search(r"UI/([\w-]+)", value)[1] + '"')]
    if prop == "-unity-text-align":
        v, h = value.split("-")
        return [("text-align", h), ("--valign", VERTICAL[v])]
    if prop == "-unity-font-style":
        w, s = STYLE[value]
        return [("font-weight", w), ("font-style", s), ("--bold-gap", "0.07em" if w == "700" else "normal")]  # Unity kalın yazıyı biraz açar
    if prop == "letter-spacing" and value.endswith("px"):  # Unity'de yazı boyunun yüzdesidir
        return [(prop, f"{float(value[:-2]) / 100:g}em")]
    if prop == "-unity-background-scale-mode":
        return [("background-size", SCALE[value])]
    if prop == "background-image" and (m := re.search(r"UI/Sprites/(\w+)", value)):
        return [("--sprite", f"var(--sprite-{m[1]})")]
    if prop == "background-image" and (m := re.search(r"UI/([\w/]+)", value)):
        return [("background-image", f"url(../assets/{m[1].split('/')[-1]}.png)")]
    return [(RENAME.get(prop, prop), value)]


def to_unity(decls):
    """Web kuralının bütün satırları (ad -> değer) Unity'ye çevrilir. Döner: satırlar, çevrilemeyenler."""
    out, bad, d = {}, [], dict(decls)
    d.pop("--bold-gap", None)
    if "text-align" in d or "--valign" in d:
        h, v = d.pop("text-align", "left"), d.pop("--valign", "start")
        up = {w: u for u, w in VERTICAL.items()}.get(v)
        if h in ("left", "center", "right") and up: out["-unity-text-align"] = f"{up}-{h}"
        else: bad.append(f"text-align: {h} / {v}")
    if "font-weight" in d or "font-style" in d:
        key = ({"normal": "400", "bold": "700"}.get(w := d.pop("font-weight", "400"), w), d.pop("font-style", "normal"))
        name = {v: k for k, v in STYLE.items()}.get(key)
        if name: out["-unity-font-style"] = name
        else: bad.append(f"font-weight: {key[0]}, font-style: {key[1]}")
    for prop, value in d.items():
        if prop == "font-family":
            name = value.strip("\"'")
            if (UI / f"{name}.ttf").exists(): out["-unity-font-definition"] = f'resource("UI/{name}")'
            else: bad.append(f"font-family: {value} (oyunda bu yazı tipi yok)")
        elif prop == "background-size" and value in SCALE.values():
            out["-unity-background-scale-mode"] = {v: k for k, v in SCALE.items()}[value]
        elif prop == "letter-spacing" and re.fullmatch(r"-?[\d.]+em", value):
            out[prop] = f"{float(value[:-2]) * 100:g}px"
        elif prop in ("--sprite", "background-image") and (m := re.search(r"(?:--sprite-|assets/)(\w+)", value)):
            found = list(UI.rglob(m[1] + ".png"))
            if found: out["background-image"] = f'resource("UI/{found[0].relative_to(UI).with_suffix("").as_posix()}")'
            else: bad.append(f"{prop}: {value} (resim oyunda yok)")
        else:
            name = BACK.get(prop, prop)
            if name.startswith("--") or name in UNITY and not BAD_VALUE.search(value): out[name] = value
            else: bad.append(f"{prop}: {value}")
    return out, bad


RULE = re.compile(r"\s+|/\*.*?\*/|@import[^;]*;|([^{}]+?)(\s*)\{((?:/\*.*?\*/|[^{}])*)\}", re.S)
DECL = re.compile(r"/\*.*?\*/|([\w-]+)\s*:\s*([^;]*?)\s*(;|$)", re.S)


def selector(s, web):
    if web: return re.sub(r"(?<![\w.#-])Label\b", "u-label", s).replace(":disabled", "[disabled]")
    return re.sub(r"(?<![\w.#-])u-label\b", "Label", s).replace("[disabled]", ":disabled")


def convert(name, text):
    """USS dosyasını satır satır, yorumlarıyla web'e çevirir."""
    def rule(m):
        if m[0].startswith("@import"): return f"/* {m[0]} */"
        if m[1] is None: return m[0]
        def decl(d):
            if d[1] is None: return d[0]
            return " ".join(f"{p}: {v};" for p, v in to_web(d[1], d[2]))
        return selector(m[1], True) + m[2] + "{" + DECL.sub(decl, m[3]) + "}"
    body = RULE.sub(rule, text.replace("\r\n", "\n")).strip()
    head = f"/* Assets/{uss(name).relative_to(ROOT / 'Assets').as_posix()} dosyasının karşılığı. Kural ve sıra aynı. */\n"
    return head + (body + "\n" if name in GLOBAL else f'@scope ([data-sheet~="{name}"]) {{\n{body}\n}}\n')


def uss(name):
    return UI / f"{name}.uss" if (UI / f"{name}.uss").exists() else UI / f"Tycoon/{name}.uss"


def sheets():
    names = [p.stem for p in UI.rglob("*.uss")]
    return [n for n in FIRST if n in names] + sorted(n for n in names if n not in FIRST)


def rules(text):
    """[(seçici, {ad: değer}, eşleşme)]"""
    out = []
    for m in RULE.finditer(text):
        if m[1] is not None:
            out.append((" ".join(m[1].split()), {d[1]: d[2] for d in DECL.finditer(m[3]) if d[1]}, m))
    return out


def web_text(name):
    """Stil dosyası, yalnız tarayıcı için yazılmış kısımları olmadan."""
    return re.sub(r"/\*\s*web-only\s*\*/.*?/\*\s*/web-only\s*\*/", "", (OUT / f"styles/{name}.css").read_text(encoding="utf-8"), flags=re.S)


def web_rules(name, text=None):
    text = text or web_text(name)
    if name not in GLOBAL:
        text = re.sub(r"@scope\s*\([^{]*\{", "", text, count=1)
        text = text[: text.rindex("}")]
    return rules(text)


def numbered(items):
    seen, out = Counter(), {}
    for sel, decls, m in items:
        out[(sel, seen[sel])] = (decls, m)
        seen[sel] += 1
    return out


def diff(name):
    """(satır satır farklar, yeni USS metni, çevrilemeyenler)"""
    raw = uss(name).read_bytes().decode("utf-8")
    ours, theirs = numbered(rules(raw)), numbered([(selector(s, False), d, m) for s, d, m in web_rules(name)])
    bad = [f"{name}.css  {at}" for at in re.findall(r"@(?!scope\b)[\w-]+", re.sub(r"/\*.*?\*/", "", web_text(name), flags=re.S))]
    lines, edits, at = [], [], 0
    for key, (web, _) in theirs.items():
        new, wrong = to_unity(web)
        bad += [f"{name}.css  {key[0]}  {w}" for w in wrong]
        if key not in ours:
            lines.append(f"+ {key[0]}")
            if not wrong: edits.append((at, at, "\n" + key[0] + " { " + " ".join(f"{p}: {v};" for p, v in new.items()) + " }"))
            continue
        old, m = ours[key]
        at = m.end()
        if wrong or new == old: continue
        body = m[3]
        for p, v in old.items():
            if p in new and new[p] == v: continue
            hit = [d for d in DECL.finditer(body) if d[1] == p][-1]
            lines.append(f"  {key[0]}  {p}: {v} -> {new.get(p, 'silindi')}")
            body = body[: hit.start()] + (f"{p}: {new[p]};" if p in new else "") + body[hit.end():]
        for p, v in new.items():
            if p in old: continue
            lines.append(f"  {key[0]}  {p}: {v} eklendi")
            body = body.rstrip() + f" {p}: {v}; "
        edits.append((m.start(3), m.end(3), body))
    for key, (_, m) in ours.items():
        if key not in theirs:
            lines.append(f"- {key[0]}")
            edits.append((m.start(), m.end(), ""))
    for a, b, new in sorted(edits, reverse=True):
        raw = raw[:a] + (new.replace("\n", "\r\n") if "\r\n" in raw else new) + raw[b:]
    return lines, raw, bad


def back(write):
    count, wrong, files = 0, [], {}
    for name in sheets():
        lines, text, bad = diff(name)
        wrong += bad
        if not lines: continue
        count += len(lines)
        print(uss(name).relative_to(ROOT).as_posix())
        print("\n".join("  " + l for l in lines))
        files[uss(name)] = text
    for w in wrong: print("UNITY'DE YOK:", w)
    if write and not wrong:  # tek yanlış satırda hiçbir dosya yazılmaz
        for file, text in files.items(): file.write_bytes(text.encode("utf-8"))
    print("Fark yok." if not count and not wrong else f"{count} fark" + (" yazıldı." if write and not wrong else "."))
    return 1 if wrong else 0


# ---------- sayfalar ----------
SKIP = {"display", "-unity-background-scale-mode", "background-image"}


def inline(style):
    out = []
    for p, v in style.items():
        if p in SKIP: continue
        if p == "-unity-font-definition":
            out.append("font-family: 'Inter-SemiBold'; font-variant-numeric: tabular-nums" if v == "EvenDigits" else f"font-family: '{v}'")
        else: out += [f"{a}: {b}" for a, b in to_web(p, v)]
    return out


def page(raw, name, words, pictures):
    """Bir ekranın HTML'i. Yazılar words'e, kullanılan stil dosyaları used'a girer."""
    used, count, lines = Counter(), Counter(), []

    def walk(n, depth):
        label = n["type"] in ("Label", "TextElement")
        tag, style, classes = "u-label" if label else "u-box", inline(n.get("style", {})), n["classes"]
        at = [f'class="{classes}"'] if classes else []
        if n["type"] not in ("VisualElement", "Label"): at.append(f'data-type="{n["type"]}"')
        if "name" in n and not n["name"].startswith("unity-"): at.append(f'data-name="{html.escape(n["name"])}"')
        if "sheets" in n:
            names = [s for s in n["sheets"].split() if s not in GLOBAL]
            used.update(names)
            if names: # stil dosyası öğenin kendisine de uygulanır, tarayıcıda @scope uygulamaz: dışına bir kap
                lines.append("  " * depth + f'<u-sheet data-sheet="{" ".join(names)}">' + ('<u-sheet class="he-large">' if name.endswith("_large") else ""))
                walk({k: v for k, v in n.items() if k != "sheets"}, depth + 1)
                lines.append("  " * depth + "</u-sheet>" * (2 if name.endswith("_large") else 1))
                return
        if n.get("disabled"): at.append("disabled")
        if "art" in n: style.append(f"background-image: url(../assets/img/{pictures[n['art']]})")
        if style: at.append(f'style="{html.escape("; ".join(style))}"')
        if "text" in n:
            key = next((c for c in reversed(classes.split()) if not c.startswith("unity-")), "text")
            count[key] += 1
            key = f"{key} {count[key]}"
            words[key] = n["text"]
            at.append(f'data-text="{key}"')
        inside = [f'{"  " * (depth + 1)}<img src="../assets/img/{pictures[n["image"]]}" alt="">'] if "image" in n else []
        start = "  " * depth + f"<{tag}{''.join(' ' + a for a in at)}>"
        kids = n.get("kids", [])
        if not inside and not kids: lines.append(f"{start}</{tag}>"); return
        lines.append(start)
        lines.extend(inside)
        for k in kids: walk(k, depth + 1)
        lines.append("  " * depth + f"</{tag}>")

    walk(raw["root"], 2)
    hall = f' style="background-image: url(../assets/salon/{raw["hall"]}.webp)"' if raw["hall"] else ""
    mock = name if not name.endswith("_large") else None
    return "\n".join([
        "<!doctype html>", '<html lang="en">', "<head>", '  <meta charset="utf-8">', f"  <title>House Edge: {html.escape(raw['title'])}</title>",
        '  <link rel="stylesheet" href="../styles/hepsi.css">', "</head>", f"<body{hall}>",
        f'  <main style="width: {raw["width"]}px; height: {raw["height"]}px">', *lines, "  </main>",
        f'  <script src="../mock/{mock or "@"}.js"></script>', '  <script src="../sahne.js"></script>', "</body>", "</html>", ""]), used


def pictures():
    """Oyundan gelen resimleri webp yapar; birbirine çok benzeyen kesitlerden biri kalır."""
    from PIL import Image
    import numpy as np
    folder = OUT / "assets/img"
    folder.mkdir(parents=True, exist_ok=True)
    names, groups = {}, defaultdict(list)
    for p in sorted((RAW / "img").glob("*.png"), key=lambda p: -p.stat().st_size):
        im = Image.open(p).convert("RGBA")
        small = np.asarray(im.resize((16, 16), Image.BILINEAR)).astype(float)
        small[..., :3] *= small[..., 3:] / 255
        same = None
        if "-" not in p.name:
            shape = round(im.width / im.height * 8)
            same = next((n for n, s, w in groups[shape] if w >= im.width * .9 and abs(s - small).mean() < 2.5 and abs(s - small).max() < 40), None)
        if not same:
            same = p.stem + ".webp"
            if not (folder / same).exists(): im.save(folder / same, quality=88)  # ad içeriğin özetidir
            if "-" not in p.name: groups[shape].append((same, small, im.width))
        names[p.name] = same
    for p in folder.iterdir():
        if p.name not in names.values(): p.unlink()
    return names


def screens():
    from PIL import Image
    for d in ("screens", "mock", "oyun", "assets/salon"):
        shutil.rmtree(OUT / d, ignore_errors=True)
        (OUT / d).mkdir(parents=True)
    names, info = pictures(), {}
    for p in RAW.glob("*.jpg"): Image.open(p).save(OUT / f"assets/salon/{p.stem}.webp", quality=80)
    found = sorted(((json.loads(p.read_text(encoding="utf-8")), p) for p in RAW.glob("*.json")), key=lambda f: f[0]["order"])
    for raw, p in found:
        words = {}
        text, used = page(raw, p.stem, words, names)
        base = p.stem.removesuffix("_large")
        mock = p.stem if p.stem == base or words != info[base]["words"] else base  # büyük yazıda yazılar aynıysa dosya da aynıdır
        if mock == p.stem:
            body = json.dumps(words, ensure_ascii=False, indent=2)
            (OUT / f"mock/{mock}.js").write_text(f"// {raw['title']}: ekrandaki örnek yazılar. Anahtar: yazının sınıfı ve sırası.\nwindow.MOCK = {body};\n", encoding="utf-8", newline="\n")
        (OUT / f"screens/{p.stem}.html").write_text(text.replace('"../mock/@.js"', f'"../mock/{mock}.js"'), encoding="utf-8", newline="\n")
        shot = ROOT / f"Builds/uiweb_{p.stem}.png"
        if shot.exists(): Image.open(shot).convert("RGB").resize((1280, 720), Image.LANCZOS).save(OUT / f"oyun/{p.stem}.webp", quality=78)
        if p.stem == base:
            classes = set(re.findall(r"[\w-]+", " ".join(re.findall(r'class="([^"]*)"', text))))
            info[base] = {"title": raw["title"], "words": words, "sheets": [s for s in sheets() if s in used], "classes": sorted(c for c in classes if not c.startswith("unity-"))}
    return info


# ---------- harita ----------
METHOD = re.compile(r"^\s*(?:(?:public|private|internal|protected|static|override|sealed|virtual|new|async|readonly)\s+)*[\w<>\[\],.?() ]+?\s+(\w+)\s*(?:<\w+>)?\([^;]*?(?:\{|=>|$)")
KEYWORDS = {"if", "for", "foreach", "while", "switch", "return", "new", "using", "lock", "catch", "else", "var", "when"}


def code():
    """Sınıf adı -> [(dosya, metot, satır)]: C#'ta bir yazı içinde geçtiği yerler."""
    found = defaultdict(list)
    for p in sorted((ROOT / "Assets/Scripts").rglob("*.cs")):
        file, method = p.relative_to(ROOT).as_posix(), ""
        for i, line in enumerate(p.read_text(encoding="utf-8-sig").splitlines(), 1):
            m = METHOD.match(line)
            if m and m[1] not in KEYWORDS and not line.strip().startswith(("return", "else", "//")): method = m[1]
            for word in {w for s in re.findall(r'"([a-z][a-z0-9 -]*)', line) for w in s.split()}: found[word].append((file, method, i))
    return found


def mapping(info):
    where, styles, classes = code(), {}, {}
    for name in sheets():
        text = uss(name).read_text(encoding="utf-8")
        styles[f"styles/{name}.css"] = {"uss": uss(name).relative_to(ROOT).as_posix(), "rules": len(rules(text))}
        for sel, _, m in rules(text):
            for c in re.findall(r"\.([\w-]+)", sel):
                e = classes.setdefault(c, {"css": {}, "code": []})
                e["css"].setdefault(name, text.count("\n", 0, m.start(1) + len(m[1]) - len(m[1].lstrip())) + 1)
    for c, e in classes.items():
        spots = {(f, m): l for f, m, l in reversed(where.get(c, []))}
        e["code"] = [f"{f}:{l} {m}".strip() for (f, m), l in sorted(spots.items())][:8]
    def usual(key):  # ekranların yarısından çoğunda olan: üst şerit, köşe düğmeleri
        return {x for x, n in Counter(x for s in info.values() for x in s[key]).items() if n * 2 > len(info)}
    common, out = usual("classes"), {}
    for name, s in info.items():
        score = Counter()
        for c in set(s["classes"]) - common or s["classes"]:
            files = {f for f, _, _ in where.get(c, [])}
            if 0 < len(files) <= 3: score.update(files)
        out[name] = {"title": s["title"], "html": f"screens/{name}.html", "uss": [uss(x).relative_to(ROOT).as_posix() for x in s["sheets"]], "code": [f for f, _ in score.most_common(6)]}
    return {"common": [uss(x).relative_to(ROOT).as_posix() for x in sheets() if x in usual("sheets")], "styles": styles, "screens": out, "classes": dict(sorted(classes.items()))}


def write_map(data):
    (OUT / "migration-map.json").write_text(json.dumps(data, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    o = ["# Eşleme haritası", "", "Bu dosyayı `Tools/export_ui.py` yazar, elle değiştirme. Sınıf sınıf karşılıklar `migration-map.json` içindedir.", "",
         "## Ekranlar", "", "Kod sütunu, ekrana özgü parçaları kuran C# dosyalarıdır; en çok sınıfı geçen önde yazar. Yolların başı `Assets/Scripts/`.",
         f"Hemen her ekranda olan stil dosyaları satırlarda yazmaz: {', '.join(Path(u).name for u in data['common'])}.", "",
         "| Ekran | Sayfa | Stil dosyaları | Kod |", "| --- | --- | --- | --- |"]
    for s in data["screens"].values():
        o.append(f"| {s['title']} | `{s['html']}` | {', '.join(Path(u).name for u in s['uss'] if u not in data['common']) or 'yalnız ortak olanlar'} | {', '.join(c.removeprefix('Assets/Scripts/') for c in s['code'])} |")
    o += ["", "## Stil dosyaları", "", "| Web | Oyun | Kural |", "| --- | --- | --- |"]
    o += [f"| `{css}` | `{s['uss']}` | {s['rules']} |" for css, s in data["styles"].items()]
    o += ["", "## Özellikler", "", "Adı değişmeyen özellik aynen geçer.", "", "| Unity | Web |", "| --- | --- |",
          "| `-unity-font-definition: resource(\"UI/Bitter-Bold\")` | `font-family: \"Bitter-Bold\"` |",
          "| `-unity-text-align: middle-center` | `text-align: center; --valign: center` |",
          "| `-unity-font-style: bold` | `font-weight: 700; font-style: normal` |",
          "| `-unity-background-scale-mode: scale-to-fit` | `background-size: contain` |",
          "| `background-image: resource(\"UI/Sprites/Button\")` | `--sprite: var(--sprite-Button)` |", "| `letter-spacing: 12px` | `letter-spacing: 0.12em` (Unity'de yazı boyunun yüzdesidir) |",
          *[f"| `{k}` | `{v}` |" for k, v in RENAME.items()], "| `Label` seçicisi | `u-label` |", "| `:disabled` | `[disabled]` |", ""]
    (OUT / "MAP.md").write_text("\n".join(o), encoding="utf-8", newline="\n")


def styles():
    (OUT / "styles").mkdir(parents=True, exist_ok=True)
    for name in sheets():
        (OUT / f"styles/{name}.css").write_text(convert(name, uss(name).read_text(encoding="utf-8")), encoding="utf-8", newline="\n")
    order = "\n".join(f'@import "{n}.css";' for n in ["_unity", "_sprites", *sheets()])
    (OUT / "styles/hepsi.css").write_text("/* Sıra oyundakiyle aynı. export_ui.py yazar. */\n" + order + "\n", encoding="utf-8", newline="\n")
    for folder, files in (("fonts", ["Inter-SemiBold.ttf", "Inter-Regular.ttf", "Bitter-Bold.ttf", "Bitter-OFL.txt"]), ("sprites", [f"Sprites/{p.name}" for p in (UI / "Sprites").glob("*.png")]), (".", ["Tycoon/OldPaper.png", "Tycoon/PrintDots.png"])):
        (OUT / "assets" / folder).mkdir(parents=True, exist_ok=True)
        for f in files: shutil.copyfile(UI / f, OUT / "assets" / folder / Path(f).name)

    lines = ["/* Kenar resimleri: dosyadan açılan sayfada tarayıcı maske resmi yüklemez, o yüzden içine gömülü. export_ui.py yazar. */", ":root {"]
    for p in sorted((UI / "Sprites").glob("*.png")):
        n = next(v for k, v in SLICE.items() if p.stem.startswith(k))
        lines.append(f"  --sprite-{p.stem}: url(data:image/png;base64,{base64.b64encode(p.read_bytes()).decode()}) {n} fill / {n // 2}px;")
    (OUT / "styles/_sprites.css").write_text("\n".join([*lines, "}", ""]), encoding="utf-8", newline="\n")


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    if "geri" in sys.argv: return back("--yaz" in sys.argv)
    lost = [f"{n}: {l.strip()}" for n in sheets() if (OUT / f"styles/{n}.css").exists() for l in diff(n)[0]]
    if lost and "--ez" not in sys.argv:
        print("\n".join(lost[:20]))
        print("ui-export/styles içinde oyuna taşınmamış fark var. Önce `geri --yaz`, vazgeçmek için `--ez`.")
        return 1
    styles()
    if RAW.exists():
        info = screens()
        items = [{"name": n, "title": s["title"]} for n, s in info.items()]
        (OUT / "ekranlar.js").write_text("// export_ui.py yazar\nwindow.EKRANLAR = " + json.dumps(items, ensure_ascii=False, indent=1) + ";\n", encoding="utf-8", newline="\n")
        write_map(mapping(info))
    print(f"{len(sheets())} stil dosyası" + (f", {len(info)} ekran" if RAW.exists() else ", sayfalar yenilenmedi (Builds/ui-export yok)"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
