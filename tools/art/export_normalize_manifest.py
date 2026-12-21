#!/usr/bin/env python3
"""Export the normalize_sprite.py manifest (objects.json) from the item catalog (M12, HE-14).

The footprint of every object is read from ONE source, ``ItemCatalogDefaults.cs``:
each ``Add(list, id, ..., width, height, ..., spriteStem)`` call gives the footprint
``[width, height]`` of the sprite family ``spriteStem`` (e.g. ``seat_set`` -> ``sofa_set``).
Every ``itm_*.png`` on disk is then mapped to its family with the same rules as
``ItemSpriteFiles.cs`` (``itm_<stem>_<variant>_a.png``; plain families ``itm_<stem>_a.png``;
variant = quality | theme | ``v<N>``) and gets a manifest entry named after the file stem.

Pure Python stdlib, regex/tokenizer based: no Unity, no Pillow.

Run: python -I tools/art/export_normalize_manifest.py --out references/out/m12/objects.json
Exit code: 0 ok, 1 at least one file maps to no catalog family (they are listed), 2 bad input.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_CATALOG = REPO_ROOT / "Assets" / "_Project" / "Scripts" / "Data" / "ItemCatalogDefaults.cs"
DEFAULT_ITEMS_DIR = REPO_ROOT / "Assets" / "_Project" / "Art" / "Generated" / "Items"

PENDING_STATUS = "PENDING_ART_DIRECTOR_APPROVAL"
# Same values as tools/art/NORMALIZE_README.md "Manifest semasi".
MANIFEST_DEFAULTS = {
    "category": "floor_object",
    "pivot_depth": 0.75,
    "name_pattern": r"^itm_[a-z0-9_]+_a\.png$",
}
# Families whose sprites carry baked glass/light (semi-transparent interior).
TRANSLUCENT_STEMS = frozenset({"chandelier"})

# Variant tokens of ItemSpriteFiles.cs (quality, theme, version).
QUALITY_TOKENS = frozenset({"cheap", "standard", "luxury"})
THEME_TOKENS = frozenset({"coffeehouse", "neonclub", "vegas", "palace"})
_VERSION_RE = re.compile(r"v\d+")

_PREFIX = "itm_"
_SUFFIX = "_a"
_ADD_CALL_RE = re.compile(r"\bAdd\(\s*list\s*,")
_ADD_DEF_RE = re.compile(r"\bstatic\s+void\s+Add\s*\(")
_INT_RE = re.compile(r"-?\d+")


class CatalogError(ValueError):
    """The catalog source could not be understood (format changed?)."""


# ------------------------------------------------------------------ C# scanning

def _blank_comments(src: str) -> str:
    """Replace // and /* */ comments by spaces (newlines kept, so offsets and line numbers
    stay identical). String and char literals are copied through untouched."""
    out = []
    i, n = 0, len(src)
    while i < n:
        c = src[i]
        if c in "\"'":
            j = i + 1
            while j < n and src[j] != c:
                j += 2 if src[j] == "\\" else 1
            out.append(src[i:j + 1])
            i = j + 1
        elif c == "/" and src.startswith("//", i):
            j = src.find("\n", i)
            j = n if j < 0 else j
            out.append(" " * (j - i))
            i = j
        elif c == "/" and src.startswith("/*", i):
            j = src.find("*/", i + 2)
            j = n if j < 0 else j + 2
            out.append("".join("\n" if ch == "\n" else " " for ch in src[i:j]))
            i = j
        else:
            out.append(c)
            i += 1
    return "".join(out)


def _split_args(src: str, start: int) -> tuple[list[str], int]:
    """Split the argument list of the call/definition whose '(' is just before ``start``.

    Returns (top-level comma separated arguments, index after the closing ')').
    Commas inside string/char literals and nested brackets do not split."""
    args: list[str] = []
    depth = 1
    i, n = start, len(src)
    token_start = start
    while i < n:
        c = src[i]
        if c in "\"'":
            j = i + 1
            while j < n and src[j] != c:
                j += 2 if src[j] == "\\" else 1
            i = j + 1
            continue
        if c in "([{":
            depth += 1
        elif c in ")]}":
            depth -= 1
            if depth == 0:
                args.append(src[token_start:i].strip())
                return args, i + 1
        elif c == "," and depth == 1:
            args.append(src[token_start:i].strip())
            token_start = i + 1
        i += 1
    raise CatalogError("kapanmayan parantez")


def _line_of(src: str, pos: int) -> int:
    return src.count("\n", 0, pos) + 1


def _int_arg(token: str, what: str, line: int) -> int:
    if not _INT_RE.fullmatch(token):
        raise CatalogError(f"satir {line}: {what} tamsayi degil: {token!r}")
    return int(token)


def _string_arg(token: str, what: str, line: int) -> str:
    if len(token) < 2 or token[0] != '"' or token[-1] != '"' or "\\" in token or '"' in token[1:-1]:
        raise CatalogError(f"satir {line}: {what} duz bir string degil: {token!r}")
    return token[1:-1]


def parse_catalog(text: str) -> dict[str, tuple[int, int]]:
    """Return {spriteStem: (width, height)} from the ``Add(list, ...)`` calls of the catalog.

    Parameter positions come from the ``static void Add(...)`` signature in the same file,
    so reordering the parameters does not silently shift the columns."""
    src = _blank_comments(text)

    m = _ADD_DEF_RE.search(src)
    if not m:
        raise CatalogError("'static void Add(' imzasi bulunamadi")
    params, _ = _split_args(src, m.end())
    names = [p.split()[-1] for p in params if p.strip()]
    for needed in ("width", "height", "spriteStem"):
        if needed not in names:
            raise CatalogError(f"Add imzasinda '{needed}' parametresi yok")
    idx = {name: i for i, name in enumerate(names)}

    stems: dict[str, tuple[int, int]] = {}
    where: dict[str, int] = {}
    calls = 0
    for call in _ADD_CALL_RE.finditer(src):
        line = _line_of(src, call.start())
        args, _ = _split_args(src, call.start() + len("Add("))
        if len(args) != len(names):
            raise CatalogError(f"satir {line}: Add {len(args)} arguman aldi, imza {len(names)} bekliyor")
        calls += 1
        stem = _string_arg(args[idx["spriteStem"]], "spriteStem", line)
        footprint = (_int_arg(args[idx["width"]], "width", line),
                     _int_arg(args[idx["height"]], "height", line))
        if stem in stems and stems[stem] != footprint:
            raise CatalogError(
                f"satir {line}: '{stem}' icin celisen ayak izi {footprint}, satir {where[stem]}: {stems[stem]}")
        stems.setdefault(stem, footprint)
        where.setdefault(stem, line)
    if not calls:
        raise CatalogError("hic 'Add(list, ...)' cagrisi bulunamadi")
    return stems


# ----------------------------------------------------------------- file mapping

def stem_of_file(file_name: str) -> str | None:
    """Sprite family of ``itm_<stem>[_<variant>]_a.png`` (mirrors ItemSpriteFiles.TryParse).

    Returns None when the name is not an item sprite name."""
    name = file_name.replace("\\", "/").rsplit("/", 1)[-1].strip()
    base = name[:-4] if name.lower().endswith(".png") else name
    if not base.lower().startswith(_PREFIX) or not base.lower().endswith(_SUFFIX):
        return None
    core = base[len(_PREFIX):len(base) - len(_SUFFIX)]
    if not core:
        return None
    head, sep, token = core.rpartition("_")
    if sep and head:
        t = token.lower()
        if t in QUALITY_TOKENS or t in THEME_TOKENS or _VERSION_RE.fullmatch(t):
            return head
    return core


def list_item_files(items_dir: Path) -> list[str]:
    """Sorted ``itm_*.png`` file names directly inside ``items_dir`` (.meta etc. are ignored)."""
    return sorted(p.name for p in items_dir.iterdir()
                  if p.is_file() and p.name.startswith(_PREFIX) and p.suffix.lower() == ".png")


def build_manifest(catalog: dict[str, tuple[int, int]],
                   files: list[str]) -> tuple[dict, list[str]]:
    """Return (manifest, unmapped file names). Entries are ordered by file name."""
    objects: dict[str, dict] = {}
    unmapped: list[str] = []
    for f in sorted(files):
        stem = stem_of_file(f)
        if stem is None or stem not in catalog:
            unmapped.append(f)
            continue
        entry: dict = {"footprint": list(catalog[stem])}
        if stem in TRANSLUCENT_STEMS:
            entry["allow_translucent"] = True
        # Today every item is a floor object (defaults.category); no wall objects yet.
        objects[f[:-4] if f.lower().endswith(".png") else f] = entry
    manifest = {
        "schema": 1,
        "approval_status": PENDING_STATUS,
        "defaults": dict(MANIFEST_DEFAULTS),
        "objects": objects,
    }
    return manifest, unmapped


def manifest_to_text(manifest: dict) -> str:
    """Deterministic JSON text (stable key order, LF, trailing newline)."""
    return json.dumps(manifest, indent=2, ensure_ascii=False) + "\n"


# ------------------------------------------------------------------------- CLI

def main(argv=None) -> int:
    ap = argparse.ArgumentParser(
        description="Export the normalize_sprite.py manifest from ItemCatalogDefaults.cs "
                    "and the itm_*.png files on disk.")
    ap.add_argument("--catalog", type=Path, default=DEFAULT_CATALOG,
                    help="ItemCatalogDefaults.cs (default: repo copy)")
    ap.add_argument("--items-dir", type=Path, default=DEFAULT_ITEMS_DIR,
                    help="folder with the itm_*.png files (default: Art/Generated/Items)")
    ap.add_argument("--out", type=Path, default=None,
                    help="objects.json to write (default: print JSON to stdout)")
    args = ap.parse_args(argv)

    try:
        text = args.catalog.read_text(encoding="utf-8-sig")
    except OSError as e:
        print(f"HATA: katalog okunamadi: {e}", file=sys.stderr)
        return 2
    try:
        catalog = parse_catalog(text)
    except CatalogError as e:
        print(f"HATA: katalog ayrisirilamadi ({args.catalog.name}): {e}", file=sys.stderr)
        return 2
    if not args.items_dir.is_dir():
        print(f"HATA: sprite klasoru yok: {args.items_dir}", file=sys.stderr)
        return 2
    files = list_item_files(args.items_dir)
    if not files:
        print(f"HATA: {args.items_dir} icinde itm_*.png yok", file=sys.stderr)
        return 2

    manifest, unmapped = build_manifest(catalog, files)
    if unmapped:
        print(f"HATA: koku kataloga eslenmeyen {len(unmapped)} dosya:", file=sys.stderr)
        for name in unmapped:
            print(f"  {name}", file=sys.stderr)
        return 1

    out_text = manifest_to_text(manifest)
    used = {stem_of_file(f) for f in files}
    summary = (f"{len(manifest['objects'])} dosya, {len(used)} aile"
               f" (katalogda dosyasi olmayan aile: {len(set(catalog) - used)})")
    if args.out is None:
        sys.stdout.write(out_text)
        print(summary, file=sys.stderr)
    else:
        args.out.parent.mkdir(parents=True, exist_ok=True)
        args.out.write_bytes(out_text.encode("utf-8"))
        print(f"manifest yazildi: {args.out} ({summary})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
