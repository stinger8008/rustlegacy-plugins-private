"""Vehicle Workbench: a welded scrap-steel bench with a plank top, an engine block, a vice, a steering wheel,
a tire and a jerry can, in the muted 2013-Rust look. Our own procedural model and textures, no game assets.
Units: inches. Built in s&box frame (x forward, y left, z up), origin at the floor centre.
OBJ written as the stone generator does: ModelDoc maps OBJ (x, y, z) to s&box (z, x, y).
Usage: python3 gen.py OUTDIR  -> OUTDIR/vehicle_workbench.{obj,mtl}, OUTDIR/textures/*.png"""
import numpy as np, sys, os
from PIL import Image

OUT = sys.argv[1]
os.makedirs(os.path.join(OUT, "textures"), exist_ok=True)
TILE = 48.0
rng = np.random.default_rng(11)


# ------------------------------------------------------------------ mesh
class Mesh:
    def __init__(s): s.groups = {}

    def tri(s, mat, p, uv, n): s.groups.setdefault(mat, []).append((p, uv, n))

    def write(s, name):
        lines = [f"# {name}, generated", f"mtllib {name}.mtl", f"o {name}"]
        V, T, N, F = [], [], [], {}
        for mat, tris in s.groups.items():
            for p, uv, n in tris:
                bv, bt, bn = len(V), len(T), len(N)
                V += list(p); T += list(uv); N.append(n)
                F.setdefault(mat, []).append((bv, bt, bn))
        for x, y, z in V: lines.append(f"v {y:.4f} {z:.4f} {x:.4f}")
        for u, v in T: lines.append(f"vt {u:.5f} {v:.5f}")
        for x, y, z in N: lines.append(f"vn {y:.5f} {z:.5f} {x:.5f}")
        for mat, faces in F.items():
            lines.append(f"usemtl {mat}")
            for bv, bt, bn in faces:
                lines.append("f " + " ".join(f"{bv+i+1}/{bt+i+1}/{bn+1}" for i in range(3)))
        open(os.path.join(OUT, name + ".obj"), "w").write("\n".join(lines) + "\n")
        open(os.path.join(OUT, name + ".mtl"), "w").write(
            "".join(f"newmtl {m}\nKd 0.6 0.6 0.6\nmap_Kd textures/{m}_color.png\n\n" for m in s.groups))
        return sum(len(t) for t in s.groups.values())


# inches per texture repeat, by material. The game's wood_planks_02 has about 8 planks across, running along v.
TILES = {"planks": 40.0, "rust": 40.0, "steel": 60.0}
CUR = {"mat": ""}

def uv_for(p, n, off):
    a = np.argmax(np.abs(n))
    u, v = [(p[1], p[2]), (p[0], p[2]), (p[0], p[1])][a]
    t = TILES.get(CUR["mat"], TILE)
    return ((u + off[0]) / t, (v + off[1]) / t)


def quad(m, mat, a, b, c, d, off=None, uvs=None):
    """Two triangles a b c, a c d (counter-clockwise seen from outside)."""
    CUR["mat"] = mat
    off = off if off is not None else rng.uniform(0, TILE, 2)
    pts = [np.array(q, float) for q in (a, b, c, d)]
    n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
    if np.linalg.norm(n) < 1e-9: n = np.cross(pts[2] - pts[0], pts[3] - pts[0])
    n = n / (np.linalg.norm(n) + 1e-12)
    uv = uvs if uvs is not None else [uv_for(q, n, off) for q in pts]
    m.tri(mat, (pts[0], pts[1], pts[2]), (uv[0], uv[1], uv[2]), n)
    m.tri(mat, (pts[0], pts[2], pts[3]), (uv[0], uv[2], uv[3]), n)


def rot(yaw=0.0, pitch=0.0, roll=0.0):
    y, p, r = np.radians([yaw, pitch, roll])
    Rz = np.array([[np.cos(y), -np.sin(y), 0], [np.sin(y), np.cos(y), 0], [0, 0, 1]])
    Ry = np.array([[np.cos(p), 0, np.sin(p)], [0, 1, 0], [-np.sin(p), 0, np.cos(p)]])
    Rx = np.array([[1, 0, 0], [0, np.cos(r), -np.sin(r)], [0, np.sin(r), np.cos(r)]])
    return Rz @ Ry @ Rx


def box(m, mat, center, half, R=None):
    c, h = np.array(center, float), np.array(half, float)
    R = np.eye(3) if R is None else R
    P = lambda sx, sy, sz: c + R @ (h * np.array([sx, sy, sz]))
    off = rng.uniform(0, TILE, 2)
    quad(m, mat, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), off)      # +x
    quad(m, mat, P(-1, 1, -1), P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), off)  # -x
    quad(m, mat, P(1, 1, -1), P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), off)      # +y
    quad(m, mat, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), off)  # -y
    quad(m, mat, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), off)      # +z
    quad(m, mat, P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), P(-1, -1, -1), off)  # -z


def beam(m, mat, a, b, size):
    """A square tube from point a to point b."""
    a, b = np.array(a, float), np.array(b, float)
    d = b - a; L = np.linalg.norm(d); f = d / L
    up = np.array([0, 0, 1.0]) if abs(f[2]) < 0.9 else np.array([1.0, 0, 0])
    s = np.cross(up, f); s /= np.linalg.norm(s); u = np.cross(f, s)
    R = np.stack([f, s, u], 1)
    box(m, mat, (a + b) / 2, (L / 2, size / 2, size / 2), R)


def ring(m, mat, center, R_major, r_minor, axis_R=None, seg=20, sides=8, scale_uv=1.0):
    """A torus (tire, steering wheel), lying in its local xy plane."""
    c = np.array(center, float); A = np.eye(3) if axis_R is None else axis_R
    def P(i, j):
        t = 2 * np.pi * i / seg; s = 2 * np.pi * j / sides
        rr = R_major + r_minor * np.cos(s)
        return c + A @ np.array([rr * np.cos(t), rr * np.sin(t), r_minor * np.sin(s)])
    for i in range(seg):
        for j in range(sides):
            uvs = [(i / seg * 4 * scale_uv, j / sides), ((i + 1) / seg * 4 * scale_uv, j / sides),
                   ((i + 1) / seg * 4 * scale_uv, (j + 1) / sides), (i / seg * 4 * scale_uv, (j + 1) / sides)]
            quad(m, mat, P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), uvs=uvs)


def cylinder(m, mat, center, radius, half_len, axis_R=None, seg=14, caps=True):
    """A cylinder along its local z."""
    c = np.array(center, float); A = np.eye(3) if axis_R is None else axis_R
    P = lambda t, z: c + A @ np.array([radius * np.cos(t), radius * np.sin(t), z])
    for i in range(seg):
        t0, t1 = 2 * np.pi * i / seg, 2 * np.pi * (i + 1) / seg
        circ = 2 * np.pi * radius / TILE
        uvs = [(i / seg * circ, 0), ((i + 1) / seg * circ, 0), ((i + 1) / seg * circ, 2 * half_len / TILE), (i / seg * circ, 2 * half_len / TILE)]
        quad(m, mat, P(t0, -half_len), P(t1, -half_len), P(t1, half_len), P(t0, half_len), uvs=uvs)
        if caps:
            top = c + A @ np.array([0, 0, half_len]); bot = c + A @ np.array([0, 0, -half_len])
            n = A @ np.array([0, 0, 1.0])
            cu = lambda t: (0.5 + 0.5 * np.cos(t) * radius / TILE, 0.5 + 0.5 * np.sin(t) * radius / TILE)
            m.tri(mat, (top, P(t0, half_len), P(t1, half_len)), ((0.5, 0.5), cu(t0), cu(t1)), n)
            m.tri(mat, (bot, P(t1, -half_len), P(t0, -half_len)), ((0.5, 0.5), cu(t1), cu(t0)), -n)


# ------------------------------------------------------------------ the bench
m = Mesh()
LX, LY, TOP = 20.0, 48.0, 36.0       # half depth, half length, height of the top

# plank top: one slab, the game's plank texture draws the boards along y
box(m, "planks", (0, 0, TOP - 1.0), (LX + 0.5, LY + 1.5, 1.0))
# welded frame: legs, rims under the top, lower shelf rails, cross braces
for sx in (-1, 1):
    for sy in (-1, 1):
        beam(m, "rust", (sx * (LX - 2), sy * (LY - 3), 0), (sx * (LX - 2), sy * (LY - 3), TOP - 2), 3.0)
        box(m, "rust", (sx * (LX - 2), sy * (LY - 3), 0.4), (3.0, 3.0, 0.4))             # foot plates
for sx in (-1, 1):
    beam(m, "rust", (sx * (LX - 1.5), -LY, TOP - 3), (sx * (LX - 1.5), LY, TOP - 3), 2.0)   # long rims
    beam(m, "rust", (sx * (LX - 2), -(LY - 3), 9), (sx * (LX - 2), LY - 3, 9), 2.0)          # shelf rails
for sy in (-1, 1):
    beam(m, "rust", (-LX, sy * (LY - 3), TOP - 3), (LX, sy * (LY - 3), TOP - 3), 2.0)
    beam(m, "rust", (-(LX - 2), sy * (LY - 3), 9), (LX - 2, sy * (LY - 3), 9), 2.0)
    beam(m, "rust", (-(LX - 2), sy * (LY - 3), 10), (LX - 2, sy * (LY - 3), TOP - 4), 1.5)   # X braces on the ends
    beam(m, "rust", (LX - 2, sy * (LY - 3), 10), (-(LX - 2), sy * (LY - 3), TOP - 4), 1.5)
# lower shelf: planks on the rails
box(m, "planks", (0, 0, 10.6), (LX - 2.5, LY - 4, 0.6))

# engine block on the top, centre-left: block, sump, heads with bolts, a pulley and a fan belt
EX, EY = -2.0, -6.0
box(m, "rust", (EX, EY, TOP + 7), (8, 11, 6), rot(8))
box(m, "rust", (EX, EY, TOP + 1.2), (6, 9, 1.2), rot(8))
for k in range(4):
    yy = EY - 7.5 + k * 5
    box(m, "rust", (EX + 0.8 * (yy - EY) * np.sin(np.radians(8)), yy, TOP + 14.2), (6.4, 2.2, 1.4), rot(8))
box(m, "steel", (EX + 1.5, EY, TOP + 16.4), (3.5, 10, 0.9), rot(8))       # valve cover
cylinder(m, "steel", (EX - 9.5, EY - 1.4, TOP + 6), 4.0, 1.0, rot(8, 90, 0), seg=16)   # pulley on the front of the block
cylinder(m, "rubber", (EX - 9.6, EY - 1.4, TOP + 6), 4.3, 0.6, rot(8, 90, 0), seg=16, caps=False)
cylinder(m, "rust", (EX + 9, EY + 6, TOP + 9), 1.3, 3.0, rot(8, 90, 0), seg=10)       # exhaust stub
# spark plug leads
for k in range(4):
    yy = EY - 7.5 + k * 5
    beam(m, "rubber", (EX + 5, yy, TOP + 15), (EX + 8, yy + 2, TOP + 12), 0.5)

# bench vice at the front right corner
VX, VY = -LX + 4, LY - 9
box(m, "paint", (VX, VY, TOP + 1.5), (4, 4, 1.5))
box(m, "paint", (VX, VY, TOP + 5), (3, 2, 2.5))
box(m, "steel", (VX - 4.5, VY, TOP + 6), (1.5, 2.8, 2.5))           # front jaw
box(m, "steel", (VX + 2.6, VY, TOP + 6), (0.6, 2.8, 2.5))           # rear jaw
cylinder(m, "steel", (VX - 8.5, VY, TOP + 5.5), 0.6, 2.5, rot(0, 90, 0), seg=8)  # screw
beam(m, "steel", (VX - 11, VY - 4, TOP + 5.5), (VX - 11, VY + 4, TOP + 5.5), 0.6)  # handle

# steering wheel lying on the top, front left
SX, SY = -LX + 9, -LY + 10
ring(m, "rubber", (SX, SY, TOP + 1.2), 6.2, 0.9, rot(0, 0, 0), seg=22, sides=7)
cylinder(m, "steel", (SX, SY, TOP + 1.0), 1.6, 0.9, seg=10)
for a in (90, 210, 330):
    t = np.radians(a)
    beam(m, "steel", (SX, SY, TOP + 1.1), (SX + 5.8 * np.cos(t), SY + 5.8 * np.sin(t), TOP + 1.1), 0.9)

# wrenches on the top, back right
for k, (wx, wy, wyaw) in enumerate(((9.0, 22.0, 20.0), (12.5, 26.0, -10.0))):
    R = rot(wyaw)
    box(m, "steel", (wx, wy, TOP + 0.35), (0.6, 6.5, 0.3), R)
    for e in (-1, 1):
        box(m, "steel", np.array((wx, wy, TOP + 0.4)) + R @ np.array((0, e * 6.8, 0)), (1.2, 1.0, 0.35), R)

# tire on the lower shelf, leaning, and a jerry can
ring(m, "rubber", (2, -LY + 19, 15.2), 10.5, 4.2, rot(0, 0, 0) @ rot(0, 6, 0), seg=22, sides=10)
ring(m, "steel", (2, -LY + 19, 15.3), 6.2, 1.0, rot(0, 6, 0), seg=18, sides=6)          # rim
box(m, "paint", (0, LY - 17, 18), (4, 7, 7.5))                          # jerry can
box(m, "paint", (0, LY - 17, 26.2), (2.5, 4.5, 0.7))
cylinder(m, "rust", (0, LY - 21, 27.0), 0.9, 0.9, seg=8)
box(m, "rust", (0, LY - 14, 26.9), (1.2, 2.5, 0.5))                    # handle

tris = m.write("vehicle_workbench")
print("triangles", tris)


# ------------------------------------------------------------------ textures
N = 512

def fnoise(n, beta, seed, aniso=(1, 1)):
    r = np.random.default_rng(seed)
    fx = np.fft.fftfreq(n)[:, None] * aniso[0]; fy = np.fft.fftfreq(n)[None, :] * aniso[1]
    f = np.sqrt(fx ** 2 + fy ** 2); f[0, 0] = 1
    spec = (r.normal(size=(n, n)) + 1j * r.normal(size=(n, n))) / f ** beta
    spec[0, 0] = 0
    img = np.real(np.fft.ifft2(spec)); img -= img.min(); img /= img.max()
    return img

def normal_from_height(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.stack([-dx, -dy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return ((n * 0.5 + 0.5) * 255).astype(np.uint8)

def save(name, col, height, rough, nstrength=3.0):
    T = os.path.join(OUT, "textures")
    Image.fromarray((np.clip(col, 0, 1) * 255).astype(np.uint8)).save(f"{T}/{name}_color.png")
    Image.fromarray(normal_from_height(height, nstrength)).save(f"{T}/{name}_normal.png")
    Image.fromarray((np.clip(rough, 0, 1) * 255).astype(np.uint8)).save(f"{T}/{name}_rough.png")

# weathered planks: grain along v (the plank length runs along the texture's u in the planar uv of the top)
grain = fnoise(N, 1.4, 1, aniso=(1, 14))
fine = fnoise(N, 0.8, 2)
wood = np.array([0.42, 0.31, 0.20])[None, None] * (0.65 + 0.5 * grain[..., None]) * (0.9 + 0.2 * fine[..., None])
wood = wood * 0.85 + 0.15 * np.array([0.45, 0.44, 0.40])   # grey sun-bleached

# rusty steel: dark grey, orange rust where the blotch noise is high
blot = fnoise(N, 1.6, 3); spec = fnoise(N, 0.6, 4)
rust = np.clip((blot - 0.48) * 5, 0, 1) * (0.6 + 0.4 * spec)
steel = np.array([0.33, 0.33, 0.34])[None, None] * (0.8 + 0.3 * spec[..., None])
rustc = np.array([0.45, 0.22, 0.09])[None, None] * (0.7 + 0.5 * spec[..., None])
metal = steel * (1 - rust[..., None]) + rustc * rust[..., None]

# rubber
rn = fnoise(N, 0.9, 5)
rubber = np.array([0.08, 0.08, 0.085])[None, None] * (0.8 + 0.5 * rn[..., None])
save("rubber", rubber, rn, 0.9 + 0.1 * rn, 1.5)

# chipped red paint over steel
chip = fnoise(N, 1.3, 6)
chipped = np.clip((chip - 0.62) * 8, 0, 1)
red = np.array([0.52, 0.10, 0.07])[None, None] * (0.8 + 0.3 * fine[..., None])
paint = red * (1 - chipped[..., None]) + metal * chipped[..., None]
save("paint", paint, 1 - chipped * 0.5, 0.55 + 0.35 * chipped, 3.0)
print("textures done")
