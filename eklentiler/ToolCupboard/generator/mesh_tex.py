"""Tool Cupboard: a plank wardrobe in a dark steel frame, notes pinned on its two doors. Our own procedural model.
Units: inches, s&box frame (x forward, y left, z up), origin at the floor centre. The doors face -x: the ghost of a placed
object looks away from the player, so they face who puts it down.
Every texture is ours too.
Mesh helpers: ../../AracMasasi/generator/mesh_tex.py (everything above its "the bench" line).
Usage: python3 mesh_tex.py OUTDIR  -> OUTDIR/tool_cupboard.{obj,mtl}, OUTDIR/textures/*.png"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, "../../AracMasasi/generator/mesh_tex.py")).read().split("# ------------------------------------------------------------------ the bench")[0]
exec(src)
rng = np.random.default_rng(4)

HX, HY, H = 13.0, 21.0, 66.0            # half depth, half width, height
m = Mesh()

def board(center, half):
    """A plank: the wood texture's grain runs along v, so it stands upright on every side."""
    box(m, "planks", center, half)

# carcass: sides, back, top and bottom, each of upright boards
T = 0.8
for sy in (-1, 1):
    for k in range(3):
        w = (2 * HX - 2) / 3
        board((-HX + 1 + w * (k + 0.5), sy * (HY - T), H / 2 + 1), (w / 2 - 0.08, T, H / 2 - 2))
for k in range(5):
    w = (2 * HY - 2) / 5
    board((HX - T, -HY + 1 + w * (k + 0.5), H / 2 + 1), (T, w / 2 - 0.08, H / 2 - 2))
board((0, 0, H - 1.0), (HX - 0.6, HY - 0.6, 0.8))
board((0, 0, 3.0), (HX - 0.6, HY - 0.6, 0.8))

# two doors, three boards each, a dark gap between them
DX = -HX + 1.0
box(m, "steel", (DX + 1.6, 0, H / 2 + 1), (0.3, HY - 2, H / 2 - 3))
for side in (-1, 1):
    w = (HY - 2.2) / 3
    for k in range(3):
        y = side * (0.25 + w * (k + 0.5))
        board((DX + rng.uniform(-0.12, 0.12), y, H / 2 + 0.8), (0.7, w / 2 - 0.1, H / 2 - 3.6))
    # straps and hinges
    for z in (12, H - 11):
        box(m, "steel", (DX - 0.85, side * (HY - 2.2) * 0.62, z), (0.18, (HY - 2.2) * 0.36, 1.0))
        cylinder(m, "steel", (DX - 0.9, side * (HY - 2.0), z), 0.7, 2.0, seg=8)
        for q in (0.35, 0.6, 0.85):
            cylinder(m, "steel", (DX - 1.1, side * (HY - 2.2) * q, z), 0.35, 0.18, rot(0, 90, 0), seg=6)
    # handle: a bar on two posts
    hy = side * 2.0
    beam(m, "steel", (DX - 2.3, hy, 29), (DX - 2.3, hy, 37), 0.7)
    for z in (29.5, 36.5):
        beam(m, "steel", (DX - 0.6, hy, z), (DX - 2.4, hy, z), 0.7)

# steel frame: angle iron on every edge, corner plates, feet
for sx in (-1, 1):
    for sy in (-1, 1):
        beam(m, "steel", (sx * (HX - 0.5), sy * (HY - 0.5), 0), (sx * (HX - 0.5), sy * (HY - 0.5), H), 1.7)
for z in (2.6, H - 0.7):
    for sx in (-1, 1):
        beam(m, "steel", (sx * (HX - 0.5), -HY, z), (sx * (HX - 0.5), HY, z), 1.6)
    for sy in (-1, 1):
        beam(m, "steel", (-HX, sy * (HY - 0.5), z), (HX, sy * (HY - 0.5), z), 1.6)
for sy in (-1, 1):
    for z in (5.5, H - 3.6):
        box(m, "steel", (-HX + 0.1, sy * (HY - 2.6), z), (0.25, 2.2, 2.4))

# notes pinned on the doors: cells of the 4 x 4 atlas
notes = [(-1, 5.0, 53, 0), (-1, 10.5, 55, 1), (-1, 15.0, 51, 2), (-1, 7.5, 46, 3), (-1, 13.0, 44, 4), (-1, 5.2, 41.0, 5), (-1, 16.2, 38, 6),
         (1, 5.5, 54, 7), (1, 11.0, 51, 8), (1, 15.8, 54, 9), (1, 6.5, 46, 10), (1, 13.5, 43.5, 11), (1, 9.5, 37, 12)]
for n, (side, y, z, cell) in enumerate(notes):
    w, h = rng.uniform(1.7, 2.7), rng.uniform(2.1, 3.0)
    a = np.radians(rng.uniform(-9, 9)); cx = DX - 0.95 - 0.03 * n
    def P(u, v, bend):
        return (cx - bend, side * y + u * w * np.cos(a) - v * h * np.sin(a), z + u * w * np.sin(a) + v * h * np.cos(a))
    cu, cv = cell % 4, cell // 4
    e = 0.004
    U = lambda u, v: ((cu + (1 - u) / 2) / 4 + (e if u > 0 else -e), 1 - (cv + (1 - v) / 2) / 4 + (e if v < 0 else -e))
    corners = [(1, -1, 0.35), (-1, -1, 0.35), (-1, 1, 0.0), (1, 1, 0.0)]     # the foot of the sheet curls out
    quad(m, "notes", *[P(u, v, b) for u, v, b in corners], uvs=[U(u, v) for u, v, _ in corners])
    cylinder(m, "steel", (cx - 0.1, side * y - 0.82 * h * np.sin(a), z + 0.82 * h * np.cos(a)), 0.22, 0.12, rot(0, 90, 0), seg=6)

print("triangles", m.write("tool_cupboard"))

# the notes: yellowed paper, scribbled lines, sketches
N = 1024; C = N // 4
sheet = Image.new("RGB", (N, N))
for cell in range(16):
    r = np.random.default_rng(100 + cell)
    base = np.array([(222, 212, 186), (232, 226, 208), (205, 192, 158), (214, 214, 206)][cell % 4], float)
    y, x = np.mgrid[0:C, 0:C] / C
    shade = 1 - 0.22 * np.clip(np.maximum(abs(x - .5), abs(y - .5)) * 2 - 0.7, 0, 1) - 0.10 * r.random() * y
    grain = np.asarray(Image.fromarray((r.random((32, 32)) * 255).astype(np.uint8)).resize((C, C), Image.BICUBIC)) / 255.0
    im = Image.fromarray(np.clip(base[None, None] * (shade * (0.92 + 0.12 * grain))[..., None], 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(im); ink = [(52, 50, 58), (40, 52, 92), (110, 40, 34)][cell % 3]
    top = 34
    if cell % 4 == 1:                                    # a floor plan
        d.rectangle((40, 46, 210, 170), outline=ink, width=5); d.line((120, 46, 120, 120), fill=ink, width=5); d.line((120, 120, 210, 120), fill=ink, width=5)
        top = 190
    elif cell % 4 == 3:                                  # a sketch with a cross
        d.ellipse((60, 50, 190, 160), outline=ink, width=5); d.line((95, 80, 155, 130), fill=(150, 40, 30), width=7); d.line((155, 80, 95, 130), fill=(150, 40, 30), width=7)
        top = 180
    for ly in range(top, C - 24, 19):
        px = 26
        while px < C - 40 - r.integers(0, 60):
            wl = int(r.integers(14, 44))
            pts = [(px + k * 4, ly + r.normal(0, 2.2)) for k in range(wl // 4 + 1)]
            d.line(pts, fill=ink, width=3); px += wl + 9
    sheet.paste(im, ((cell % 4) * C, (cell // 4) * C))
os.makedirs(os.path.join(OUT, "textures"), exist_ok=True)
sheet.save(os.path.join(OUT, "textures", "notes_color.png"))
Image.new("RGB", (16, 16), (128, 128, 255)).save(os.path.join(OUT, "textures", "notes_normal.png"))
Image.new("L", (16, 16), 235).save(os.path.join(OUT, "textures", "notes_rough.png"))

# wood and steel: our own too (the editor cannot find the game's shared materials when it compiles the addon)
def soft(cells, size, seed):
    r = np.random.default_rng(seed)
    a = (r.random(cells) * 255).astype(np.uint8)
    a = np.concatenate([a, a[:1]], 0); a = np.concatenate([a, a[:, :1]], 1)          # tiles
    return np.asarray(Image.fromarray(a).resize((size + size // cells[1], size + size // cells[0]), Image.BICUBIC))[:size, :size] / 255.0

def normals(h, k):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k
    n = np.stack([-dx, dy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8))

def write(name, col, height, rough, k):
    t = os.path.join(OUT, "textures", name)
    Image.fromarray((np.clip(col, 0, 1) * 255).astype(np.uint8)).save(t + "_color.png")
    normals(height, k).save(t + "_normal.png")
    Image.fromarray((np.clip(rough, 0, 1) * 255).astype(np.uint8)).save(t + "_rough.png")

S = 1024
fibre = 0.5 * soft((8, 256), S, 1) + 0.3 * soft((16, 512), S, 2) + 0.2 * soft((4, 64), S, 3)     # grain along v
stain = soft((5, 7), S, 4)
wood = np.array([0.46, 0.285, 0.15])[None, None] * (0.45 + 0.85 * fibre)[..., None] * (0.78 + 0.35 * stain)[..., None]
write("planks", wood, fibre, 0.72 + 0.2 * fibre, 2.0)
S = 512
grit = 0.5 * soft((128, 128), S, 5) + 0.5 * soft((32, 32), S, 6); blot = soft((9, 9), S, 7)
rust = np.clip((blot - 0.66) * 4, 0, 1)[..., None] * 0.7
iron = np.array([0.17, 0.17, 0.18])[None, None] * (0.75 + 0.5 * grit)[..., None]
write("steel", iron * (1 - rust) + np.array([0.27, 0.15, 0.08])[None, None] * (0.7 + 0.6 * grit)[..., None] * rust, grit, 0.55 + 0.3 * grit, 1.2)
for name in ("planks", "steel", "notes"):
    os.makedirs(os.path.join(OUT, "materials"), exist_ok=True)
    open(os.path.join(OUT, "materials", name + ".vmat"), "w").write(f'''// Tool Cupboard, own procedural texture
Layer0
{{
	shader "shaders/complex.shader"
	TextureColor "models/toolcupboard/textures/{name}_color.png"
	TextureNormal "models/toolcupboard/textures/{name}_normal.png"
	TextureRoughness "models/toolcupboard/textures/{name}_rough.png"
	g_flMetalness "0.0"
}}
''')
