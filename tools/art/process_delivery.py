#!/usr/bin/env python3
"""Process a supplier art delivery ZIP into game-ready sprites.

Usage:
    python tools/art/process_delivery.py --zip P2_teslim.zip --package P2

The ZIP is treated as untrusted: only image files (png/jpg/jpeg/webp) are
extracted, path traversal / absolute paths are rejected, and nothing in
the archive is executed. Expected IDs + file names are parsed from the
package prompt list (references/out/packages/<P>/prompts.txt).

Processing contract (existing placeholders win):
  * target canvas size = same-named placeholder size when present
  * itm_* items: background keyed out, cropped to the object bbox and
    contain-fitted into the existing placeholder alpha bbox, bottom
    aligned to it; the placeholder pivot (pivots.json) is unchanged
    (same PPU / pivot contract, object base sits at the pivot row)
  * chr_* layers and wrd_* accessories: background keyed out only,
    canvas untouched (layer registration must be preserved)
  * portraits: background keyed out, cropped to head-and-shoulders,
    contain-fitted onto the placeholder canvas
  * rom_* room pieces: background keyed out, whole canvas resized to
    the placeholder size (centre pivot kept)
  * bgd_/map_/cut_/scr_ full scenes: no keying, resized only
  * P7 map (`map_city_overview.png`): always opaque RGB 1920×1080,
    no alpha/keying; QC warns on missing 1920×1080 or transparency
  * P7 `ui` assets (UI kit 9-slice skins, pins, glow, icons, slot
    reels, card faces atlas): keyed out only when opaque, canvas
    untouched (9-slice / atlas registration preserved), 9-slice
    borders reported in <pkg>_nine_slice.json
  * P7 `chr_guest_*` and P6 rework `chr_customer_whale_sit_01`:
    layer contract + QC check for feet baseline y=933 and horizontal
    center x=384 on the 768×1024 canvas (same for all P7 manifest rows
    flagged `guest_layer`)
  * P6 rework (`chip_stack_10_a`, `map_pin_locked_a`) and P5 missing
    delivery (`ITM-122/123/001/070/021/040`, `ROM-003/004/006/025…028`,
    `WRD-009/010`): exact target canvases from P7_MANIFEST; item/room
    piece/layer contracts as before; prompts are verbatim copies of
    P5_followup/prompts.txt blocks
  * P8 art-suitability rework (`P8_MANIFEST`, 19 IDs / 47 files):
    items (itm_*, wrd_watch_*) 512×512 with `reframe: True` (old tiny
    placeholder bbox ignored, processed sprite contain-fitted into 80%
    of the canvas centred); player layers + seated customers 768×1024
    (`layer`; seated customers get the x=384 / y=933 guest QC);
    portraits 768×1024 (`portrait`, crop + contain); roulette wheel
    1024×1024 (`generic`). P7-conflicting files (P8-06/07/08/10) are
    not in the manifest; P8-24 bulk reframe is not a per-file prompt
  * icon_*: keyed out, cropped, normalised to 88% of a 512 canvas
  * logo_*: keyed out, cropped to the artwork bbox and contain-fitted
    to 80% of the placeholder canvas, centred (the delivered logo is
    already composed at ~80% width, so this preserves its layout)
  * P9 decision-card illustrations (`P9_MANIFEST`, 8 `dec_*_a.png`):
    kind `decision_art`, target 768×1024 RGBA. Full-bleed opaque scene:
    no keying, no crop, only a whole-canvas resize to 768×1024. QC
    checks exact size, RGBA + opaque alpha, the 300×400 panel cover crop
    (3:4, must keep the full canvas) and keeps the bottom 15%
    CategoryPlate band calm/dark.

Only numpy + Pillow are required. Existing .meta files are never touched.
"""
from __future__ import annotations

import argparse
import json
import math
import re
import shutil
import sys
import zipfile
from collections import deque
from pathlib import Path, PurePosixPath

import numpy as np
from PIL import Image, ImageDraw, ImageFont

IMAGE_EXTS = {".png", ".jpg", ".jpeg", ".webp"}
FLAT_BG = np.array([230, 230, 230])  # #E6E6E6
P7_MAP_FILE = "map_city_overview.png"
P7_MAP_SIZE = (1920, 1080)
P9_DECISION_SIZE = (768, 1024)
P9_DECISION_PANEL = (300, 400)  # decision-card safe crop (3:4)
P7_GUEST_SIZE = (768, 1024)
P7_GUEST_CENTER_X = 384
P7_GUEST_BASELINE_Y = 933

# P7 (RP-ART reference alignment) manifest / mapping table.
# file -> {kind, size (exact target canvas), nine_slice [L, B, R, T] or None}
P7_MANIFEST = {
    # UI kit (cream cards/capsules/buttons, ribbon, pins, glow, icons)
    "ui_pill_bg_a.png": {"id": "ART-UI-01", "kind": "ui", "size": (512, 160),
                         "nine_slice": [32, 32, 32, 32]},
    "ui_button_cream_a.png": {"id": "ART-UI-02", "kind": "ui", "size": (1024, 263),
                              "nine_slice": [52, 52, 52, 52]},
    "ui_button_green_a.png": {"id": "ART-UI-03", "kind": "ui", "size": (1024, 263),
                              "nine_slice": [52, 52, 52, 52]},
    "ui_button_red_a.png": {"id": "ART-UI-04", "kind": "ui", "size": (1024, 263),
                            "nine_slice": [52, 52, 52, 52]},
    "ui_card_cream_a.png": {"id": "ART-UI-05", "kind": "ui", "size": (512, 512),
                            "nine_slice": [20, 20, 20, 20]},
    "ui_pin_casino_a.png": {"id": "ART-UI-06", "kind": "ui", "size": (128, 160), "nine_slice": None},
    "ui_pin_club_a.png": {"id": "ART-UI-06", "kind": "ui", "size": (128, 160), "nine_slice": None},
    "ui_pin_dice_a.png": {"id": "ART-UI-06", "kind": "ui", "size": (128, 160), "nine_slice": None},
    "ui_pin_breeze_a.png": {"id": "ART-UI-06", "kind": "ui", "size": (128, 160), "nine_slice": None},
    "ui_pin_you_a.png": {"id": "ART-UI-07", "kind": "ui", "size": (192, 64), "nine_slice": None},
    "ui_glow_radial_a.png": {"id": "ART-UI-08", "kind": "ui", "size": (256, 256), "nine_slice": None},
    "ui_glow_edge_a.png": {"id": "ART-UI-08", "kind": "ui", "size": (300, 1080), "nine_slice": None},
    "ui_newspaper_template_a.png": {"id": "ART-UI-09", "kind": "ui", "size": (1152, 1536),
                                    "nine_slice": None},
    "icon_ai_tool_build_a.png": {"id": "ART-UI-10", "kind": "ui", "size": (256, 256), "nine_slice": None},
    "icon_ai_tool_hire_a.png": {"id": "ART-UI-10", "kind": "ui", "size": (256, 256), "nine_slice": None},
    "icon_ai_tool_finance_a.png": {"id": "ART-UI-10", "kind": "ui", "size": (256, 256), "nine_slice": None},
    "icon_ai_tool_stats_a.png": {"id": "ART-UI-10", "kind": "ui", "size": (256, 256), "nine_slice": None},
    "icon_ai_tool_team_a.png": {"id": "ART-UI-10", "kind": "ui", "size": (256, 256), "nine_slice": None},
    "ui_build_mode_ribbon_a.png": {"id": "ART-UI-11", "kind": "ui", "size": (360, 56),
                                   "nine_slice": [24, 16, 24, 16]},
    "ui_report_room_illustration_a.png": {"id": "ART-UI-12", "kind": "ui", "size": (320, 140),
                                           "nine_slice": None},
    # Mini-game surfaces + card faces atlas (all preserve canvas/atlas layout)
    "ui_roulette_wheel_ai_a.png": {"id": "ART-MG-01", "kind": "ui", "size": (1024, 1024),
                                   "nine_slice": None},
    "ui_roulette_felt_a.png": {"id": "ART-MG-02", "kind": "ui", "size": (1240, 660),
                               "nine_slice": None},
    "ui_slot_cabinet_a.png": {"id": "ART-MG-03", "kind": "ui", "size": (1200, 1300),
                              "nine_slice": None},
    "ui_slot_symbols_a.png": {"id": "ART-MG-04", "kind": "ui", "size": (768, 256),
                              "nine_slice": None},
    "ui_table_felt_hilo_a.png": {"id": "ART-MG-05", "kind": "ui", "size": (1080, 720),
                                 "nine_slice": None},
    "card_faces_ai_sheet_a.png": {"id": "ART-CRD-01", "kind": "ui", "size": (2184, 960),
                                  "nine_slice": None},
    # Room pieces (tile-angle locked, whole canvas resized)
    "rom_wall_glass_t2_a.png": {"id": "ART-ROM-01", "kind": "room_piece", "size": (1024, 1024),
                                "nine_slice": None},
    "rom_wall_glass_t3_a.png": {"id": "ART-ROM-01", "kind": "room_piece", "size": (1024, 1024),
                                "nine_slice": None},
    "rom_stage_curtain_a.png": {"id": "ART-ROM-02", "kind": "room_piece", "size": (1024, 1024),
                                "nine_slice": None},
    # Full scenes (opaque RGB 1920×1080)
    "bgd_street_plaza_a.png": {"id": "ART-BG-01", "kind": "full_scene", "size": (1920, 1080),
                               "nine_slice": None},
    "bg_city_overview_night_a.png": {"id": "ART-BG-02", "kind": "full_scene", "size": (1920, 1080),
                                     "nine_slice": None},
    P7_MAP_FILE: {"id": "ART-BG-03", "kind": "full_scene", "size": P7_MAP_SIZE,
                  "nine_slice": None, "opaque_map": True},
    # NPC guest layers (768×1024, center x=384, feet baseline y=933)
    **{f"chr_guest_{i:02d}.png": {"id": f"ART-CHR-{i:02d}", "kind": "layer",
                                  "size": P7_GUEST_SIZE, "nine_slice": None,
                                  "guest_layer": True}
       for i in range(1, 9)},
    # P6 rework (PR #66 rejected files, priority 1 group end)
    "chip_stack_10_a.png": {"id": "STR-008", "kind": "generic", "size": (512, 512),
                            "nine_slice": None},
    "chr_customer_whale_sit_01.png": {"id": "STR-010", "kind": "layer",
                                      "size": P7_GUEST_SIZE, "nine_slice": None,
                                      "guest_layer": True},
    "map_pin_locked_a.png": {"id": "STR-011", "kind": "item", "size": (512, 512),
                             "nine_slice": None},
    # P5 missing delivery (PR #69; 15 files, prompts verbatim from
    # P5_followup/prompts.txt) — priority 2 group head, targets match the
    # existing Generated placeholders/import canvas.
    "itm_bar_counter_vegas_a.png": {"id": "ITM-122", "kind": "item", "size": (512, 512),
                                    "nine_slice": None},
    "itm_bar_counter_palace_a.png": {"id": "ITM-123", "kind": "item", "size": (512, 512),
                                     "nine_slice": None},
    "rom_wall_right_t1_solid_a.png": {"id": "ROM-004", "kind": "room_piece",
                                      "size": (1024, 1024), "nine_slice": None},
    "wrd_ring_01.png": {"id": "WRD-009", "kind": "layer", "size": (768, 1024),
                        "nine_slice": None},
    "wrd_ring_02.png": {"id": "WRD-010", "kind": "layer", "size": (768, 1024),
                        "nine_slice": None},
    "rom_wall_left_t1_painted_a.png": {"id": "ROM-003", "kind": "room_piece",
                                       "size": (1024, 1024), "nine_slice": None},
    "rom_wall_right_t1_painted_a.png": {"id": "ROM-006", "kind": "room_piece",
                                        "size": (1024, 1024), "nine_slice": None},
    "rom_floor_wood_a.png": {"id": "ROM-025", "kind": "room_piece", "size": (1024, 512),
                             "nine_slice": None},
    "rom_floor_concrete_a.png": {"id": "ROM-026", "kind": "room_piece", "size": (1024, 512),
                                 "nine_slice": None},
    "rom_floor_tile_a.png": {"id": "ROM-027", "kind": "room_piece", "size": (1024, 512),
                             "nine_slice": None},
    "rom_floor_carpet_a.png": {"id": "ROM-028", "kind": "room_piece", "size": (1024, 512),
                               "nine_slice": None},
    "itm_hilo_table_cheap_a.png": {"id": "ITM-001", "kind": "item", "size": (512, 512),
                                   "nine_slice": None},
    "itm_mines_machine_cheap_a.png": {"id": "ITM-070", "kind": "item", "size": (512, 512),
                                      "nine_slice": None},
    "itm_chair_luxury_a.png": {"id": "ITM-021", "kind": "item", "size": (512, 512),
                               "nine_slice": None},
    "itm_steel_safe_cheap_a.png": {"id": "ITM-040", "kind": "item", "size": (512, 512),
                                   "nine_slice": None},
}

# P8 (art suitability rework, docs/qa/ART_SUITABILITY_AUDIT.md §5).
# P7-conflicting rows (P8-06 chip_stack_10_a, P8-07 whale_sit, P8-08
# map_pin_locked_a, P8-10 bar_counter_palace_a) are intentionally NOT
# here: they are requested by P7. P8-24 bulk reframe is optional and not a
# per-file prompt. `reframe: True` items ignore the old tiny placeholder
# alpha bbox and are contain-fitted into 80% of the target canvas, centred.
P8_MANIFEST = {
    # P8-19 — player base bodies + outfits (layers, 768×1024)
    "chr_player_m_body_base.png": {"id": "P8-19", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    "chr_player_f_body_base.png": {"id": "P8-19", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    "chr_player_m_outfit_01.png": {"id": "P8-19", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    "chr_player_m_outfit_02.png": {"id": "P8-19", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    "chr_player_f_outfit_01.png": {"id": "P8-19", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    "chr_player_f_outfit_02.png": {"id": "P8-19", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    # P8-18 — player hair_03 + face layers (layers, 768×1024)
    "chr_player_m_hair_03.png": {"id": "P8-18", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    "chr_player_face_01.png": {"id": "P8-18", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    "chr_player_face_02.png": {"id": "P8-18", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    "chr_player_face_03.png": {"id": "P8-18", "kind": "layer", "size": (768, 1024), "nine_slice": None},
    # P8-20 — Haydar + Necmi chibi portraits (portrait, 768×1024)
    "chr_commissioner_haydar_portrait_neutral.png": {"id": "P8-20", "kind": "portrait", "size": (768, 1024), "nine_slice": None},
    "chr_commissioner_haydar_portrait_angry.png": {"id": "P8-20", "kind": "portrait", "size": (768, 1024), "nine_slice": None},
    "chr_kara_necmi_portrait_neutral.png": {"id": "P8-20", "kind": "portrait", "size": (768, 1024), "nine_slice": None},
    "chr_kara_necmi_portrait_serious.png": {"id": "P8-20", "kind": "portrait", "size": (768, 1024), "nine_slice": None},
    "chr_kara_necmi_portrait_teasing.png": {"id": "P8-20", "kind": "portrait", "size": (768, 1024), "nine_slice": None},
    # P8-21 — seated customers (guests: center x=384 / baseline y=933 QC)
    "chr_customer_gambler_sit_01.png": {"id": "P8-21", "kind": "layer", "size": (768, 1024), "nine_slice": None, "guest_layer": True},
    "chr_customer_tourist_sit_01.png": {"id": "P8-21", "kind": "layer", "size": (768, 1024), "nine_slice": None, "guest_layer": True},
    # P8-01…05 — street props + shell cup (items, 512×512, reframe)
    "itm_street_hilo_case_a.png": {"id": "P8-01", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_street_craps_wall_a.png": {"id": "P8-02", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_street_shell_box_a.png": {"id": "P8-03", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_street_highcard_lamp_a.png": {"id": "P8-04", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_shell_cup_a.png": {"id": "P8-05", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    # P8-15 — new theme sofas (items, 512×512, reframe)
    "itm_sofa_set_coffeehouse_a.png": {"id": "P8-15", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_sofa_set_neonclub_a.png": {"id": "P8-15", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_sofa_set_vegas_a.png": {"id": "P8-15", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_sofa_set_palace_a.png": {"id": "P8-15", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    # P8-16 — old sofa family rework (items, 512×512, reframe)
    "itm_sofa_set_standard_a.png": {"id": "P8-16", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_sofa_set_luxury_a.png": {"id": "P8-16", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_sofa_set_cheap_a.png": {"id": "P8-16", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    # P8-11/12 — chandeliers (items, 512×512, reframe)
    "itm_chandelier_cheap_a.png": {"id": "P8-11", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_chandelier_luxury_a.png": {"id": "P8-12", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    # P8-13 — bathroom sinks (items, 512×512, reframe)
    "itm_toilet_sink_standard_a.png": {"id": "P8-13", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_toilet_sink_luxury_a.png": {"id": "P8-13", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_toilet_sink_cheap_a.png": {"id": "P8-13", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    # P8-14 — security cameras (items, 512×512, reframe)
    "itm_security_camera_standard_a.png": {"id": "P8-14", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_security_camera_luxury_a.png": {"id": "P8-14", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_security_camera_cheap_a.png": {"id": "P8-14", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    # P8-17 — neon signs (items, 512×512, reframe)
    "itm_neon_sign_standard_a.png": {"id": "P8-17", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_neon_sign_cheap_a.png": {"id": "P8-17", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_neon_sign_luxury_a.png": {"id": "P8-17", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    # P8-22 — roulette wheel (generic 1024×1024; crop + 80% centred fit)
    "roulette_mini_wheel_a.png": {"id": "P8-22", "kind": "generic", "size": (1024, 1024), "nine_slice": None},
    # P8-09 — wardrobe watches (512×512, reframe)
    "wrd_watch_01.png": {"id": "P8-09", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "wrd_watch_02.png": {"id": "P8-09", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    # P8-23 — stage / trash / broken furniture (items, 512×512, reframe)
    "itm_stage_platform_standard_a.png": {"id": "P8-23", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_trash_pile_v1_a.png": {"id": "P8-23", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_trash_pile_v2_a.png": {"id": "P8-23", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
    "itm_broken_furniture_a.png": {"id": "P8-23", "kind": "item", "size": (512, 512), "nine_slice": None, "reframe": True},
}

# P9 decision-card illustrations (docs/ART_REQUESTS.md "P9 - Karar kartı
# illüstrasyonları", docs/qa/ART_INSCENE_AUDIT_r9.md §4). 8 opaque full-bleed
# 768×1024 RGBA scenes; the card's left panel shows them in a 300×400 crop.
P9_MANIFEST = {
    "dec_bouncer_confrontation_a.png": {"id": "ART-P9-01", "kind": "decision_art",
                                         "size": (768, 1024), "nine_slice": None},
    "dec_police_raid_a.png": {"id": "ART-P9-02", "kind": "decision_art",
                              "size": (768, 1024), "nine_slice": None},
    "dec_thief_caught_a.png": {"id": "ART-P9-03", "kind": "decision_art",
                               "size": (768, 1024), "nine_slice": None},
    "dec_journalist_a.png": {"id": "ART-P9-04", "kind": "decision_art",
                             "size": (768, 1024), "nine_slice": None},
    "dec_rival_venue_a.png": {"id": "ART-P9-05", "kind": "decision_art",
                              "size": (768, 1024), "nine_slice": None},
    "dec_vip_customer_a.png": {"id": "ART-P9-06", "kind": "decision_art",
                               "size": (768, 1024), "nine_slice": None},
    "dec_health_inspector_a.png": {"id": "ART-P9-07", "kind": "decision_art",
                                   "size": (768, 1024), "nine_slice": None},
    "dec_debt_collector_a.png": {"id": "ART-P9-08", "kind": "decision_art",
                                 "size": (768, 1024), "nine_slice": None},
}

# Combined lookup used by classify/target_canvas/QC/report. P7, P8 and P9
# file sets are disjoint (P7-conflicting rows were removed from P8;
# P9 uses the dec_* prefix that no earlier manifest claims).
DELIVERY_MANIFEST = {**P7_MANIFEST, **P8_MANIFEST, **P9_MANIFEST}


# ---------------------------------------------------------------- parsing

def parse_prompts(text: str):
    """Return [{id, file, ratio (w,h), min_size (w,h)|None, nine_slice}]."""
    rows = []
    for block in re.split(r"(?m)^###\s+", text)[1:]:
        # IDs may carry a letter suffix (STR-003b) or a sub-index
        # (STR-007/1 for the six dice faces in P6). P7 multi-segment IDs
        # (ART-UI-01, ART-MG-02) may be prefixed by a sequence number
        # ("### 01 — ART-UI-01 — ...").
        m_id = re.match(
            r"(?:\d+\s*[.\-–—·:]\s*)?([A-Z][A-Z0-9]*(?:-[A-Z0-9]+)*-\d+[a-z]?(?:/\d+)?)",
            block)
        m_file = re.search(r"Dosya ad[ıi]:\s*(\S+)", block)
        if not (m_id and m_file):
            continue
        m_ratio = re.search(r"Oran:\s*(\d+)\s*:\s*(\d+)", block)
        m_min = re.search(r"en az\s*(\d+)[×xX](\d+)", block)
        m_nine = re.search(
            r"9-slice[^:\n]*:\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)", block)
        rows.append({
            "id": m_id.group(1),
            "file": m_file.group(1).strip(),
            "ratio": (int(m_ratio.group(1)), int(m_ratio.group(2))) if m_ratio else None,
            "min_size": (int(m_min.group(1)), int(m_min.group(2))) if m_min else None,
            "nine_slice": [int(m_nine.group(i)) for i in range(1, 5)] if m_nine else None,
        })
    return rows


def normalize_stem(stem: str) -> str:
    s = stem.lower().strip()
    s = re.sub(r"\(\d+\)\s*$", "", s)          # trailing (1), (2), ...
    s = re.sub(r"[\s\-]+", "_", s)
    s = re.sub(r"_+", "_", s).strip("_")
    s = re.sub(r"_(copy|kopya)$", "", s)
    return s


def match_files(expected, incoming_names):
    """Match incoming file names to expected rows.

    Priority per expected row: exact name -> case-insensitive name ->
    stem with different extension -> normalized stem -> ID-named file.
    Returns (rows_with_match, leftover_incoming). Each incoming file is
    used at most once; >1 candidate at the best stage is reported as
    ambiguous and not guessed.
    """
    incoming = [n for n in incoming_names if PurePosixPath(n).suffix.lower() in IMAGE_EXTS]
    by_exact = {}
    by_lower_name = {}
    by_stem = {}
    by_norm = {}
    by_id = {}
    for n in incoming:
        p = PurePosixPath(n)
        by_exact.setdefault(n, []).append(n)
        by_lower_name.setdefault(n.lower(), []).append(n)
        by_stem.setdefault(p.stem.lower(), []).append(n)
        by_norm.setdefault(normalize_stem(p.stem), []).append(n)
        key = re.sub(r"[^A-Z0-9]", "", p.stem.upper())
        by_id.setdefault(key, []).append(n)
    used = set()
    results = []
    for row in expected:
        fname = row["file"]
        stem = PurePosixPath(fname).stem
        stages = [
            ("exact", by_exact.get(fname, [])),
            ("case", by_lower_name.get(fname.lower(), [])),
            ("stem", by_stem.get(stem.lower(), [])),
            ("normalized", by_norm.get(normalize_stem(stem), [])),
            ("id", by_id.get(re.sub(r"[^A-Z0-9]", "", row["id"].upper()), [])
                   + [n for n in incoming if PurePosixPath(n).stem.upper().startswith(row["id"].upper())]),
        ]
        chosen, how, ambiguous = None, None, []
        for label, cands in stages:
            cands = [c for c in dict.fromkeys(cands) if c not in used]
            if not cands:
                continue
            if len(cands) > 1:
                ambiguous = cands
                tag = "multiple"
            else:
                chosen, how = cands[0], label
                tag = "OK" if label == "exact" else "renamed"
            break
        else:
            tag = "missing"
        if chosen:
            used.add(chosen)
        results.append({**row, "incoming": chosen, "match": how or tag,
                        "status": tag, "candidates": ambiguous})
    leftover = [n for n in incoming if n not in used]
    return results, leftover


# ------------------------------------------------------------ safe extract

def safe_extract(zip_path: Path, dest: Path):
    dest.mkdir(parents=True, exist_ok=True)
    dest_res = dest.resolve()
    extracted, skipped = [], []
    with zipfile.ZipFile(zip_path) as zf:
        for info in zf.infolist():
            name = info.filename
            if info.is_dir():
                skipped.append({"name": name, "reason": "directory"})
                continue
            if "\\" in name or ":" in name:
                skipped.append({"name": name, "reason": "unsafe-path"})
                continue
            p = PurePosixPath(name)
            if p.is_absolute() or ".." in p.parts:
                skipped.append({"name": name, "reason": "unsafe-path"})
                continue
            if p.suffix.lower() not in IMAGE_EXTS:
                skipped.append({"name": name, "reason": "non-image"})
                continue
            target = (dest_res / p.name).resolve()
            if target.parent != dest_res:
                skipped.append({"name": name, "reason": "escapes-dest"})
                continue
            if target.exists():
                skipped.append({"name": name, "reason": "name-collision"})
                continue
            with zf.open(info) as src, open(target, "wb") as out:
                shutil.copyfileobj(src, out, length=1024 * 1024)
            extracted.append(p.name)
    return extracted, skipped


# ------------------------------------------------------------------- QC

def edge_median_and_dist(arr_rgb: np.ndarray):
    h, w, _ = arr_rgb.shape
    b = max(2, int(min(h, w) * 0.01))
    strips = np.concatenate([
        arr_rgb[:b].reshape(-1, 3), arr_rgb[-b:].reshape(-1, 3),
        arr_rgb[:, :b].reshape(-1, 3), arr_rgb[:, -b:].reshape(-1, 3)])
    median = np.median(strips, axis=0)
    dist = np.linalg.norm(strips.astype(float) - FLAT_BG.astype(float), axis=1)
    return median, float(dist.mean())


def non_bg_bbox(arr_rgb: np.ndarray):
    diff = np.max(np.abs(arr_rgb.astype(int) - FLAT_BG.astype(int)), axis=2)
    mask = diff > 30
    ys, xs = np.where(mask)
    if len(xs) == 0:
        return None
    return int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())


def classify(row):
    fname = row["file"].lower()
    prefix = row["id"].split("-")[0]
    # P6 map pins are keyed-out object sprites, NOT full-scene maps:
    # without this they would keep their opaque #E6E6E6 card (BUG-R5-03).
    if fname.startswith("map_pin_"):
        return "item"
    if fname.startswith(("dice_face_", "chip_stack_", "roulette_mini_wheel_", "ui_timing_")):
        return "generic"
    # P7 reference-alignment manifest / mapping table.
    manifest = DELIVERY_MANIFEST.get(fname)
    if manifest:
        return manifest["kind"]
    if fname.startswith("chr_guest_"):
        return "layer"
    if row["id"].startswith("ART-") and fname.startswith(("ui_", "icon_ai_tool_", "card_faces_")):
        return "ui"
    if prefix in ("BGD", "MAP", "CUT", "SCR") or fname.startswith(("bgd_", "map_", "cut_", "scr_")):
        return "full_scene"
    if "portrait" in fname:
        return "portrait"
    if fname.startswith("itm_"):
        return "item"
    if fname.startswith("rom_"):
        return "room_piece"
    if fname.startswith("icon_"):
        return "icon"
    if fname.startswith(("chr_", "wrd_")):
        return "layer"
    if fname.startswith("logo_"):
        return "logo"
    return "generic"


def qc_image(path: Path, row, kind):
    with Image.open(path) as im:
        im.load()
        w, h = im.size
        orig_mode = im.mode
        has_alpha_channel = (orig_mode in ("RGBA", "LA")
                             or (orig_mode == "P" and "transparency" in im.info))
        alpha_arr = None
        if has_alpha_channel:
            rgba = im.convert("RGBA")
            alpha_arr = np.array(rgba)[:, :, 3]
            # Composite on the flat key colour for edge/bbox QC so
            # transparent deliveries are judged on visible pixels only.
            bg_im = Image.new("RGBA", (w, h), (230, 230, 230, 255))
            bg_im.alpha_composite(rgba)
            arr = np.array(bg_im.convert("RGB"))
        else:
            arr = np.array(im.convert("RGB"))
    median, edge_mean = edge_median_and_dist(arr)
    bbox = non_bg_bbox(arr)
    warnings = []
    result = {
        "id": row["id"], "file": row["file"], "size": [w, h],
        "mode": orig_mode,
        "has_alpha_channel": has_alpha_channel,
        "edge_median": [round(float(x), 1) for x in median],
        "edge_dist_mean": round(edge_mean, 2),
    }
    fname = row["file"].lower()
    if row.get("ratio"):
        rw, rh = row["ratio"]
        if abs(w / h - rw / rh) / (rw / rh) > 0.02:
            warnings.append("ratio_mismatch")
    if row.get("min_size") and (w < row["min_size"][0] or h < row["min_size"][1]):
        warnings.append("below_min_size")
    if fname == P7_MAP_FILE:
        # 1920×1080 opaque map contract
        if (w, h) != P7_MAP_SIZE:
            warnings.append("map_not_1920x1080")
        if has_alpha_channel and alpha_arr is not None and int(alpha_arr.min()) < 255:
            warnings.append("map_not_opaque")
        result["opaque_map"] = True
    if kind == "ui":
        # 9-slice / atlas / positioned UI skins: only ratio/size and
        # transparency contracts apply; no fill/touch-edge heuristics.
        if fname.startswith("ui_glow_"):
            if not has_alpha_channel or alpha_arr is None or int(alpha_arr.min()) == 255:
                warnings.append("needs_true_transparency")
        if fname in DELIVERY_MANIFEST and DELIVERY_MANIFEST[fname].get("nine_slice"):
            result["nine_slice"] = DELIVERY_MANIFEST[fname]["nine_slice"]
    if kind == "decision_art":
        # P9 full-bleed decision-card scene: opaque 768×1024 RGBA, shown in a
        # 300×400 (3:4) card panel. No keying/crop; cover crop must keep the
        # whole canvas so no face/hand inside the safe area is lost.
        if (w, h) != P9_DECISION_SIZE:
            warnings.append("decision_size_not_768x1024")
        if orig_mode != "RGBA":
            warnings.append("decision_not_rgba")
        if alpha_arr is not None and int(alpha_arr.min()) < 250:
            warnings.append("decision_transparent_bg")
        panel_ar = P9_DECISION_PANEL[0] / P9_DECISION_PANEL[1]
        src_ar = w / h if h else 0.0
        if src_ar > panel_ar:
            crop_w, crop_h = h * panel_ar, float(h)
            cx0, cy0 = (w - crop_w) / 2.0, 0.0
        else:
            crop_w, crop_h = float(w), w / panel_ar
            cx0, cy0 = 0.0, (h - crop_h) / 2.0
        x0c, y0c = int(round(cx0)), int(round(cy0))
        x1c, y1c = int(round(cx0 + crop_w)), int(round(cy0 + crop_h))
        kept = ((x1c - x0c) * (y1c - y0c)) / float(w * h) if w and h else 0.0
        result["panel_crop_box"] = [x0c, y0c, x1c, y1c]
        result["panel_crop_kept"] = round(kept, 3)
        result["safe_band_y"] = [int(round(h * 0.15)), int(round(h * 0.85))]
        if kept < 0.98:
            warnings.append("decision_cover_crop_cuts")
        band_y0 = int(round(h * 0.85))
        band = arr[band_y0:, :, :].astype(np.float32)
        if band.size:
            luma = 0.299 * band[:, :, 0] + 0.587 * band[:, :, 1] + 0.114 * band[:, :, 2]
            result["plate_band_luma"] = round(float(luma.mean()), 1)
            g = arr[band_y0:, :, :].astype(np.int16)
            diff = np.abs(np.diff(g, axis=0)).max(axis=2) if g.shape[0] > 1 else np.zeros((1, 1), dtype=np.int16)
            band_edge = float((diff > 18).mean()) if diff.size else 0.0
            result["plate_band_edge"] = round(band_edge, 3)
            if result["plate_band_luma"] > 140 or band_edge > 0.12:
                warnings.append("decision_plate_band_busy")
    is_guest_layer = (fname.startswith("chr_guest_")
                      or bool((DELIVERY_MANIFEST.get(fname) or {}).get("guest_layer")))
    if kind == "layer" and is_guest_layer:
        # Guest layer registration check: center x=384, feet baseline y=933.
        if alpha_arr is not None:
            ys, xs = np.where(alpha_arr > 10)
            lbbox = (int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())) if len(xs) else None
        else:
            lbbox = bbox
        if lbbox:
            x0, y0, x1, y1 = lbbox
            center_x = (x0 + x1) / 2.0
            result["guest_center_x"] = round(center_x, 1)
            result["guest_bottom_y"] = y1
            scale_x = w / P7_GUEST_SIZE[0]
            scale_y = h / P7_GUEST_SIZE[1]
            if abs(center_x - P7_GUEST_CENTER_X * scale_x) > 25 * scale_x:
                warnings.append("guest_off_center")
            if abs(y1 - P7_GUEST_BASELINE_Y * scale_y) > 25 * scale_y:
                warnings.append("guest_feet_off_baseline")
        else:
            warnings.append("guest_empty")
    if kind not in ("full_scene", "ui", "decision_art"):
        if edge_mean > 8:
            warnings.append("edge_bg_far")
        if bbox:
            x0, y0, x1, y1 = bbox
            fill_w, fill_h = (x1 - x0 + 1) / w, (y1 - y0 + 1) / h
            result["fill_w"], result["fill_h"] = round(fill_w, 3), round(fill_h, 3)
            fill_max = max(fill_w, fill_h)
            result["fill_max"] = round(fill_max, 3)
            result["bbox"] = [x0, y0, x1, y1]
            margins = [x0 / w, y0 / h, 1 - (x1 + 1) / w, 1 - (y1 + 1) / h]
            result["margins"] = [round(m, 4) for m in margins]
            if min(margins) < 0.005:
                warnings.append("touch_edge")
            if kind in ("item", "room_piece", "icon"):
                if fill_max < 0.60:
                    warnings.append("fill_low")
                elif fill_max > 0.92:
                    warnings.append("fill_high")
    result["warnings"] = warnings
    return result


# -------------------------------------------------------------- keying out

def flood_from_edges(cand: np.ndarray) -> np.ndarray:
    """4-connected flood of True from the image borders (scanline runs)."""
    h, w = cand.shape
    flood = np.zeros((h, w), bool)
    stack = []
    for x in range(w):
        if cand[0, x]:
            stack.append((x, 0))
        if cand[h - 1, x]:
            stack.append((x, h - 1))
    for y in range(h):
        if cand[y, 0]:
            stack.append((0, y))
        if cand[y, w - 1]:
            stack.append((w - 1, y))
    while stack:
        x, y = stack.pop()
        if flood[y, x] or not cand[y, x]:
            continue
        x0 = x
        while x0 >= 0 and cand[y, x0] and not flood[y, x0]:
            x0 -= 1
        x0 += 1
        x1 = x
        while x1 < w and cand[y, x1] and not flood[y, x1]:
            x1 += 1
        x1 -= 1
        flood[y, x0:x1 + 1] = True
        for ny in (y - 1, y + 1):
            if 0 <= ny < h:
                in_seg = False
                for xx in range(max(0, x0 - 1), min(w, x1 + 2)):
                    if cand[ny, xx] and not flood[ny, xx]:
                        if not in_seg:
                            stack.append((xx, ny))
                            in_seg = True
                    else:
                        in_seg = False
    return flood


def _clear_enclosed_bg(flood: np.ndarray, diff: np.ndarray,
                       arr: np.ndarray, bg: np.ndarray) -> np.ndarray:
    """Clear enclosed flat-bg components (negative spaces / lenses).

    A component of near-bg pixels (max channel diff <= 12) that the
    border flood could not reach is cleared only when it is uniformly
    background: mean diff <= 5.5, 95th percentile diff <= 10, and mean
    luminance not brighter than the background (+2.0). The luminance
    guard (per-channel guards reject genuine negative spaces whose
    local paper tint differs slightly from the global edge median,
    e.g. the last "E" counter of the HOUSE EDGE logo) keeps interior
    whites (casings, sclera, shirt) and skin highlights opaque.
    """
    h, w = diff.shape
    hole = (diff <= 12) & ~flood
    if not hole.any():
        return flood
    min_size = max(300, int(h * w * 0.00008))
    visited = np.zeros((h, w), bool)
    out = flood.copy()
    ys, xs = np.where(hole)
    for sy, sx in zip(ys.tolist(), xs.tolist()):
        if visited[sy, sx]:
            continue
        # Scanline flood of this one component.
        runs = []
        stack = [(sx, sy)]
        pixels = []
        while stack:
            x, y = stack.pop()
            if visited[y, x]:
                continue
            x0 = x
            while x0 >= 0 and hole[y, x0] and not visited[y, x0]:
                visited[y, x0] = True
                x0 -= 1
            x0 += 1
            x1 = x + 1
            while x1 < w and hole[y, x1] and not visited[y, x1]:
                visited[y, x1] = True
                x1 += 1
            x1 -= 1
            runs.append((y, x0, x1))
            pixels.extend((y, xx) for xx in range(x0, x1 + 1))
            for ny in (y - 1, y + 1):
                if 0 <= ny < h:
                    in_seg = False
                    for xx in range(max(0, x0 - 1), min(w, x1 + 2)):
                        if hole[ny, xx] and not visited[ny, xx]:
                            if not in_seg:
                                stack.append((xx, ny))
                                in_seg = True
                        else:
                            in_seg = False
        if len(pixels) < min_size:
            continue
        yy = np.fromiter((p[0] for p in pixels), dtype=int, count=len(pixels))
        xx = np.fromiter((p[1] for p in pixels), dtype=int, count=len(pixels))
        dvals = diff[yy, xx]
        mean_rgb = arr[yy, xx].mean(axis=0)
        if (float(dvals.mean()) <= 5.5
                and float(np.percentile(dvals, 95)) <= 10
                and float(mean_rgb.mean()) <= float(bg.astype(float).mean()) + 2.0):
            out[yy, xx] = True
    return out


def key_out_bg(im: Image.Image, tol: int = 28, band: int = 4) -> Image.Image:
    """Make the flat border background transparent via flood fill.

    Enclosed areas keep their colour (interior greys/whites enclosed by
    the dark outline are preserved), except enclosed flat-background
    negative spaces (e.g. the window between table legs, spectacle
    lenses): components whose colour is uniformly at or below the
    background level are cleared too. Brighter interior whites and
    highlights stay opaque. A soft-alpha band a few px wide around
    the flood boundary handles anti-aliased edges.
    """
    rgb = im.convert("RGB")
    arr = np.array(rgb).astype(np.int16)
    h, w, _ = arr.shape
    b = max(2, int(min(h, w) * 0.01))
    strips = np.concatenate([
        arr[:b].reshape(-1, 3), arr[-b:].reshape(-1, 3),
        arr[:, :b].reshape(-1, 3), arr[:, -b:].reshape(-1, 3)])
    bg = np.median(strips, axis=0)
    diff = np.max(np.abs(arr - bg.astype(np.int16)), axis=2)
    flood = flood_from_edges(diff <= tol)
    flood = _clear_enclosed_bg(flood, diff, arr, bg)
    alpha = np.full((h, w), 255, np.uint8)
    alpha[flood] = 0
    dil = flood.copy()
    for _ in range(band):
        d = dil.copy()
        d[1:, :] |= dil[:-1, :]
        d[:-1, :] |= dil[1:, :]
        d[:, 1:] |= dil[:, :-1]
        d[:, :-1] |= dil[:, 1:]
        dil = d
    band_mask = dil & ~flood
    alpha[band_mask] = np.clip(
        diff[band_mask].astype(float) / 160.0 * 255, 0, 255).astype(np.uint8)
    out = np.dstack([np.array(rgb), alpha])
    out[flood] = np.concatenate([bg, [0]]).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def alpha_bbox(im: Image.Image, thresh: int = 10):
    alpha = np.array(im.convert("RGBA"))[:, :, 3]
    ys, xs = np.where(alpha > thresh)
    if len(xs) == 0:
        return None
    return int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())


def pad_crop(im: Image.Image, bbox, pad_frac: float = 0.02) -> Image.Image:
    x0, y0, x1, y1 = bbox
    w, h = im.size
    pad = int(max(x1 - x0, y1 - y0) * pad_frac) + 2
    x0, y0 = max(0, x0 - pad), max(0, y0 - pad)
    x1, y1 = min(w - 1, x1 + pad), min(h - 1, y1 + pad)
    return im.crop((x0, y0, x1 + 1, y1 + 1))


def contain_resize(im: Image.Image, box_w: int, box_h: int) -> Image.Image:
    scale = min(box_w / im.size[0], box_h / im.size[1])
    nw = max(1, round(im.size[0] * scale))
    nh = max(1, round(im.size[1] * scale))
    return im.resize((nw, nh), Image.LANCZOS)


def paste_centred(canvas_size, sprite):
    canvas = Image.new("RGBA", canvas_size, (0, 0, 0, 0))
    x = (canvas_size[0] - sprite.size[0]) // 2
    y = (canvas_size[1] - sprite.size[1]) // 2
    canvas.alpha_composite(sprite, (x, y))
    return canvas


# ------------------------------------------------------------ placeholders

def snapshot_placeholders(generated: Path):
    """Map file name -> {path, size, bbox, pivot} BEFORE any writes."""
    pivots = {}
    piv_path = generated / "Items" / "pivots.json"
    if piv_path.is_file():
        try:
            pivots = json.loads(piv_path.read_text(encoding="utf-8"))
        except Exception:
            pivots = {}
    snaps = {}
    if generated.is_dir():
        for p in generated.rglob("*.png"):
            info = {"path": p, "size": None, "bbox": None,
                    "pivot": pivots.get(p.stem)}
            try:
                with Image.open(p) as im:
                    info["size"] = im.size
                    if im.mode in ("RGBA", "LA") or "A" in im.getbands():
                        info["bbox"] = alpha_bbox(im)
            except Exception:
                pass
            snaps[p.name] = info
    return snaps, piv_path


def target_canvas(row, snaps):
    fname = row["file"].lower()
    if fname == P7_MAP_FILE:
        return P7_MAP_SIZE
    manifest = DELIVERY_MANIFEST.get(fname)
    if manifest and manifest.get("size"):
        return manifest["size"]
    ph = snaps.get(row["file"])
    if ph and ph["size"]:
        return ph["size"]
    if row.get("min_size"):
        return row["min_size"]
    if row.get("ratio"):
        rw, rh = row["ratio"]
        return (1024 * rw // math.gcd(rw, rh), 1024 * rh // math.gcd(rw, rh))
    return (512, 512)


def destination_for(row, kind, snaps, generated: Path) -> Path:
    ph = snaps.get(row["file"])
    if ph:
        return ph["path"]
    sub = "Items" if kind in ("item", "room_piece") else ""
    return generated / sub / row["file"] if sub else generated / row["file"]


# -------------------------------------------------------------- processing

def process_image(raw_path: Path, row, kind, snaps, generated: Path):
    """Return (processed PIL image, destination path)."""
    dest = destination_for(row, kind, snaps, generated)
    with Image.open(raw_path) as im:
        im.load()
        src = im.copy()
    # Already-transparent source: keep its alpha, skip keying.
    has_alpha = False
    if src.mode in ("RGBA", "LA"):
        a = np.array(src.convert("RGBA"))[:, :, 3]
        has_alpha = float((a < 250).mean()) > 0.001

    if kind == "full_scene":
        size = target_canvas(row, snaps)
        rgb = src.convert("RGB")
        if rgb.size != size:
            rgb = rgb.resize(size, Image.LANCZOS)
        return rgb, dest

    if kind == "decision_art":
        # P9 full-bleed opaque scene: never key, never crop; keep RGBA and
        # only resize the whole canvas to the 768×1024 target.
        size = target_canvas(row, snaps)
        rgba = src.convert("RGBA")
        if rgba.size != size:
            rgba = rgba.resize(size, Image.LANCZOS)
        return rgba, dest

    keyed = src.convert("RGBA") if has_alpha else key_out_bg(src)
    canvas = target_canvas(row, snaps)
    ph = snaps.get(row["file"])

    if kind == "ui":
        # 9-slice / atlas / positioned UI skins: key background only when
        # the delivery is opaque, never crop or re-layout the canvas.
        if keyed.size != canvas:
            keyed = keyed.resize(canvas, Image.LANCZOS)
        return keyed, dest

    if kind == "layer":
        # No cropping: layer registration on the source canvas is kept.
        return keyed.resize(canvas, Image.LANCZOS), dest

    if kind == "room_piece":
        return keyed.resize(canvas, Image.LANCZOS), dest

    bbox = alpha_bbox(keyed)
    if bbox is None:
        return keyed.resize(canvas, Image.LANCZOS), dest
    cropped = pad_crop(keyed, bbox, 0.015)

    if kind == "portrait":
        fit = contain_resize(cropped, canvas[0], canvas[1])
        return paste_centred(canvas, fit), dest

    if kind == "icon":
        side = 512 if not ph else canvas[0]
        fit = contain_resize(cropped, int(side * 0.88), int(side * 0.88))
        return paste_centred((side, side), fit), dest

    if kind == "logo":
        # Transparent background, cropped to the artwork, centred on
        # the placeholder canvas (80% box keeps the delivered layout).
        fit = contain_resize(cropped, int(canvas[0] * 0.8), int(canvas[1] * 0.8))
        return paste_centred(canvas, fit), dest

    if kind == "item":
        # P8 rework items intentionally rescale old art that was tiny in
        # its canvas: ignore the old placeholder alpha bbox and fit the
        # processed sprite into 80% of the target canvas, centred.
        if (P8_MANIFEST.get(row["file"].lower()) or {}).get("reframe"):
            fit = contain_resize(cropped, int(canvas[0] * 0.8), int(canvas[1] * 0.8))
            return paste_centred(canvas, fit), dest
        # A placeholder whose alpha bbox covers (nearly) the whole canvas
        # is a full-bleed colour block, not a silhouette: fitting into
        # its bbox would stretch the art edge-to-edge. Fall through to
        # the 80%-of-canvas fit below instead (P6 street placeholders).
        ph_bbox = ph["bbox"] if ph else None
        bbox_usable = (
            ph_bbox and ph["size"] == canvas
            and (ph_bbox[2] - ph_bbox[0] + 1) < canvas[0] * 0.99
            and (ph_bbox[3] - ph_bbox[1] + 1) < canvas[1] * 0.99)
        if bbox_usable:
            bx0, by0, bx1, by1 = ph_bbox
            box_w, box_h = bx1 - bx0 + 1, by1 - by0 + 1
            fit = contain_resize(cropped, box_w, box_h)
            canvas_im = Image.new("RGBA", canvas, (0, 0, 0, 0))
            cx = (bx0 + bx1) // 2
            left = max(0, min(canvas[0] - fit.size[0], cx - fit.size[0] // 2))
            top = max(0, min(canvas[1] - fit.size[1], by1 - fit.size[1] + 1))
            canvas_im.alpha_composite(fit, (left, top))
            return canvas_im, dest
        # No usable placeholder bbox: fit 80% of canvas, sit on pivot row.
        fit = contain_resize(cropped, int(canvas[0] * 0.8), int(canvas[1] * 0.8))
        canvas_im = Image.new("RGBA", canvas, (0, 0, 0, 0))
        pivot = (ph or {}).get("pivot") or [0.5, 0.12]
        px = int(pivot[0] * canvas[0])
        py_top = int(canvas[1] - pivot[1] * canvas[1])
        left = max(0, min(canvas[0] - fit.size[0], px - fit.size[0] // 2))
        top = max(0, min(canvas[1] - fit.size[1], py_top - fit.size[1]))
        canvas_im.alpha_composite(fit, (left, top))
        return canvas_im, dest

    # generic: fit 80% centred
    fit = contain_resize(cropped, int(canvas[0] * 0.8), int(canvas[1] * 0.8))
    return paste_centred(canvas, fit), dest


# ------------------------------------------------------------ contact sheet

def load_font(size):
    for p in (r"C:\Windows\Fonts\arialbd.ttf", r"C:\Windows\Fonts\arial.ttf",
              "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(p, size)
        except Exception:
            continue
    return ImageFont.load_default()


def make_contact_sheet(entries, out_path: Path, cols: int = 5):
    """entries: [{label, image_path|None, sub, warn}]"""
    tile_w, tile_h, label_h = 360, 400, 64
    rows = max(1, math.ceil(len(entries) / cols))
    sheet = Image.new("RGB", (cols * tile_w, rows * tile_h), (245, 245, 245))
    draw = ImageDraw.Draw(sheet)
    f_small = load_font(15)
    for i, e in enumerate(entries):
        x, y = (i % cols) * tile_w, (i // cols) * tile_h
        draw.rectangle([x + 2, y + 2, x + tile_w - 3, y + tile_h - 3],
                       outline=(180, 180, 180))
        if e.get("image_path") and Path(e["image_path"]).is_file():
            with Image.open(e["image_path"]) as im:
                thumb = im.convert("RGB")
                thumb.thumbnail((tile_w - 16, tile_h - label_h - 16))
                sheet.paste(thumb, (x + (tile_w - thumb.width) // 2, y + 8))
        else:
            draw.text((x + 16, y + 40), "EKSIK / MISSING", font=load_font(24),
                      fill=(200, 30, 30))
        if e.get("warn"):
            draw.rectangle([x + tile_w - 118, y + 8, x + tile_w - 10, y + 34],
                           fill=(230, 180, 0))
            draw.text((x + tile_w - 110, y + 12), "! WARN", font=f_small, fill=(0, 0, 0))
        draw.text((x + 8, y + tile_h - label_h + 4), e["label"][:44], font=f_small, fill=(0, 0, 0))
        sub = e.get("sub", "")
        if sub:
            draw.text((x + 8, y + tile_h - label_h + 26), sub[:52], font=f_small, fill=(60, 60, 60))
        if e.get("warn_text"):
            draw.text((x + 8, y + tile_h - label_h + 46), e["warn_text"][:52],
                      font=f_small, fill=(180, 0, 0))
    out_path.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out_path)
    return out_path


# -------------------------------------------------------------------- main

def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description="Process a supplier art ZIP into game sprites")
    ap.add_argument("--zip", required=True, help="delivery ZIP (untrusted)")
    ap.add_argument("--package", required=True,
                    help="package id, or comma-separated ids for a multi-part "
                         "delivery whose prompts.txt files are merged, "
                         "e.g. P2 or P2_followup_part1,P2_followup_part2")
    ap.add_argument("--prompts", default=None,
                    help="prompts.txt path (default: references/out/packages/<P>/prompts.txt)")
    ap.add_argument("--repo-root", default=None,
                    help="repo root (default: two levels above this script)")
    ap.add_argument("--work-dir", default=None,
                    help="extraction dir (default: <temp>/art_delivery/<P>_raw)")
    ap.add_argument("--generated-dir", default=None,
                    help="Art/Generated dir (default: <repo>/Assets/_Project/Art/Generated)")
    ap.add_argument("--raw-copy-dir", default=None,
                    help="where to copy raw files under correct names "
                         "(default: <repo>/art_inbox/<P>)")
    ap.add_argument("--contact-sheet", default=None,
                    help="contact sheet PNG path (default: <work-dir>/../<P>_contact.png)")
    ap.add_argument("--only", default=None, help="comma-separated IDs to process (testing)")
    ap.add_argument("--exclude", default=None,
                    help="comma-separated file names (or IDs) that match/QC "
                         "normally but are NOT written out (review rejects)")
    ap.add_argument("--dry-run", action="store_true",
                    help="extract + match + QC + contact sheet only; write nothing else")
    args = ap.parse_args(argv)

    script_repo = Path(__file__).resolve().parents[2]
    repo = Path(args.repo_root).resolve() if args.repo_root else script_repo
    pkgs = [p.strip().upper() for p in args.package.split(",") if p.strip()]
    if not pkgs:
        print("ERROR: empty --package", file=sys.stderr)
        return 2
    pkg = ",".join(pkgs)
    pkg_label = "_".join(pkgs)
    if args.prompts:
        prompts_path = Path(args.prompts)
        if not prompts_path.is_file():
            print(f"ERROR: prompts file not found: {prompts_path}",
                  file=sys.stderr)
            return 2
        prompts_text = prompts_path.read_text(encoding="utf-8")
    else:
        texts = []
        for one in pkgs:
            pp = repo / "references" / "out" / "packages" / one / "prompts.txt"
            if not pp.is_file():
                pkg_root = repo / "references" / "out" / "packages"
                found = None
                if pkg_root.is_dir():
                    for cand in pkg_root.iterdir():
                        if cand.is_dir() and cand.name.upper() == one:
                            found = cand / "prompts.txt"
                            break
                if found and found.is_file():
                    pp = found
            if not pp.is_file():
                print(f"ERROR: prompts file not found: {pp}\n"
                      f"Pass --prompts explicitly (references/out is not "
                      f"tracked in git), or copy the package prompts into "
                      f"the repo first.", file=sys.stderr)
                return 2
            texts.append(pp.read_text(encoding="utf-8"))
        prompts_text = "\n\n".join(texts)
    generated = Path(args.generated_dir) if args.generated_dir else \
        repo / "Assets" / "_Project" / "Art" / "Generated"
    raw_copy_dir = Path(args.raw_copy_dir) if args.raw_copy_dir else \
        repo / "art_inbox" / pkg_label
    import tempfile
    work_dir = Path(args.work_dir) if args.work_dir else \
        Path(tempfile.gettempdir()) / "art_delivery" / f"{pkg_label}_raw"
    contact = Path(args.contact_sheet) if args.contact_sheet else \
        work_dir.parent / f"{pkg_label}_contact.png"

    expected_all = parse_prompts(prompts_text)
    only = {s.strip().upper() for s in args.only.split(",")} if args.only else None
    expected = [r for r in expected_all if only is None or r["id"].upper() in only]
    print(f"package {pkg}: {len(expected_all)} expected"
          + (f", processing subset {sorted(only)}" if only else ""))

    extracted, skipped = safe_extract(Path(args.zip), work_dir)
    print(f"extracted {len(extracted)} images -> {work_dir}")
    for s in skipped:
        print(f"  skipped: {s['name']} ({s['reason']})")

    matched, leftover = match_files(expected_all, extracted)
    if only:
        matched = [m for m in matched if m["id"].upper() in only]
    counts = {}
    for m in matched:
        counts[m["status"]] = counts.get(m["status"], 0) + 1
    print(f"match summary: {counts}; leftover={len(leftover)}")
    for m in matched:
        print(f"  {m['id']:8s} {m['file']:45s} -> {m['incoming'] or '-':45s} {m['status']}")
    for name in leftover:
        print(f"  EXTRA    {name}")

    snaps, _piv = snapshot_placeholders(generated)

    exclude = ({s.strip().lower() for s in args.exclude.split(",") if s.strip()}
               if args.exclude else set())

    def is_excluded(m):
        return (m["file"].lower() in exclude
                or m["id"].lower() in exclude)

    # QC on raw files. Keyed by file name: several expected rows can
    # share one ID (P6 STR-008 chip stacks, STR-010 seated variants).
    qc_by_file = {}
    for m in matched:
        if m["incoming"]:
            kind = classify(m)
            qc_by_file[m["file"]] = qc_image(work_dir / m["incoming"], m, kind)

    contact_entries = []
    for m in matched:
        qc = qc_by_file.get(m["file"], {})
        warns = qc.get("warnings", [])
        rejected = is_excluded(m)
        contact_entries.append({
            "label": f"{m['id']} {m['file']}",
            "image_path": str(work_dir / m["incoming"]) if m["incoming"] else None,
            "sub": f"{qc.get('size', ['?', '?'])[0]}x{qc.get('size', ['?', '?'])[1]} "
                   f"fill={qc.get('fill_max', qc.get('fill_w', ''))} edge={qc.get('edge_median', '')}",
            "warn": bool(warns) or m["status"] != "OK" or rejected,
            "warn_text": "; ".join(warns + ([] if m["status"] == "OK" else [m["status"]])
                                   + (["EXCLUDED/REJECT"] if rejected else [])),
        })
    for name in leftover:
        contact_entries.append({"label": f"EXTRA {name}",
                                "image_path": str(work_dir / name),
                                "sub": "not in expected list", "warn": True,
                                "warn_text": "extra/unrecognised"})
    make_contact_sheet(contact_entries, contact)
    print(f"contact sheet: {contact}")

    processed = []
    if not args.dry_run:
        for m in matched:
            if m["status"] in ("missing", "multiple") or not m["incoming"]:
                continue
            if is_excluded(m):
                print(f"  EXCLUDED (reject, not written): {m['file']}")
                continue
            kind = classify(m)
            img, dest = process_image(work_dir / m["incoming"], m, kind, snaps, generated)
            dest.parent.mkdir(parents=True, exist_ok=True)
            if img.mode == "RGB":
                img.save(dest, format="PNG", optimize=True)
            else:
                img.save(dest, format="PNG", optimize=False)
            processed.append({"id": m["id"], "file": m["file"], "kind": kind,
                              "dest": str(dest), "size": list(img.size),
                              "placeholder_existed": m["file"] in snaps})
            print(f"  wrote {dest} {img.size} ({kind})")
        # Raw backup copies under correct names (extras keep their name).
        raw_copy_dir.mkdir(parents=True, exist_ok=True)
        for m in matched:
            if m["incoming"]:
                shutil.copyfile(work_dir / m["incoming"], raw_copy_dir / m["file"])
        for name in leftover:
            shutil.copyfile(work_dir / name, raw_copy_dir / name)
        print(f"raw copies -> {raw_copy_dir}")
    else:
        print("dry-run: no generated/raw writes")

    # P7 UI 9-slice borders (file -> [Left, Bottom, Right, Top]) for Unity import.
    nine_slice_map = {}
    for m in matched:
        fname = m["file"].lower()
        ns = m.get("nine_slice") or (DELIVERY_MANIFEST.get(fname) or {}).get("nine_slice")
        if ns:
            nine_slice_map[m["file"]] = ns
    if nine_slice_map:
        nine_path = work_dir.parent / f"{pkg_label}_nine_slice.json"
        nine_path.write_text(json.dumps(nine_slice_map, ensure_ascii=False, indent=1),
                             encoding="utf-8")
        print(f"nine-slice borders: {nine_path}")

    report = {
        "package": pkg, "zip": str(args.zip), "skipped_zip_entries": skipped,
        "matches": [{k: m.get(k) for k in ("id", "file", "incoming", "status", "match")}
                    | {"nine_slice": m.get("nine_slice")
                       or (DELIVERY_MANIFEST.get(m["file"].lower()) or {}).get("nine_slice")}
                    for m in matched],
        "leftover": leftover, "qc": qc_by_file, "processed": processed,
        "excluded": [m["file"] for m in matched if is_excluded(m)],
        "nine_slice": nine_slice_map,
        "contact_sheet": str(contact),
    }
    report_path = work_dir.parent / f"{pkg_label}_report.json"
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"report: {report_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
