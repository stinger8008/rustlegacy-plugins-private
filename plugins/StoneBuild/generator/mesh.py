"""Low-poly stone building pieces (foundation, pillar, wall) in the size of Rust Legacy's metal pieces.
Units: inches (s&box). Built Z-up; ModelDoc maps OBJ (x, y, z) to s&box (z, x, y), checked on the compiled models.
Every block is a chamfered, slightly irregular box (convex hull), flat shaded like the 2013 models."""
import numpy as np, sys, os
from scipy.spatial import ConvexHull

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
TILE = 72.0  # inches per texture repeat


class Mesh:
    def __init__(s): s.groups = {}  # material -> list of (verts3, uv3, normal)

    def tri(s, mat, p, uv, n): s.groups.setdefault(mat, []).append((p, uv, n))

    def write(s, name):
        lines = [f"# {name}, generated", f"mtllib {name}.mtl", f"o {name}"]
        V, T, Nn, F = [], [], [], {}
        for mat, tris in s.groups.items():
            for p, uv, n in tris:
                base_v, base_t, base_n = len(V), len(T), len(Nn)
                for q in p: V.append(q)
                for t in uv: T.append(t)
                Nn.append(n)
                F.setdefault(mat, []).append((base_v, base_t, base_n))
        for x, y, z in V: lines.append(f"v {y:.4f} {z:.4f} {x:.4f}")      # s&box (x,y,z) = OBJ (z,x,y), as ModelDoc reads OBJ
        for u, v in T: lines.append(f"vt {u:.5f} {v:.5f}")
        for x, y, z in Nn: lines.append(f"vn {y:.5f} {z:.5f} {x:.5f}")
        for mat, faces in F.items():
            lines.append(f"usemtl {mat}")
            for bv, bt, bn in faces:
                lines.append("f " + " ".join(f"{bv+i+1}/{bt+i+1}/{bn+1}" for i in range(3)))
        open(os.path.join(OUT, name + ".obj"), "w").write("\n".join(lines) + "\n")
        mtl = "".join(f"newmtl {m}\nKd 0.6 0.6 0.6\nmap_Kd textures/{m}_color.png\n\n" for m in s.groups)
        open(os.path.join(OUT, name + ".mtl"), "w").write(mtl)
        return sum(len(t) for t in s.groups.values())


def uv_for(p, n, off):
    a = np.argmax(np.abs(n))
    if a == 0: u, v = p[1], p[2]
    elif a == 1: u, v = p[0], p[2]
    else: u, v = p[0], p[1]
    return ((u + off[0]) / TILE, (v + off[1]) / TILE)


def block(mesh, rng, lo, hi, mat="stone", chamfer=2.0, jitter=0.8, flat=(), topf=None, shear=0.0, shear_x0=0.0):
    """A chamfered box from lo to hi. 'flat' lists faces kept exact (e.g. '+z' for a floor top)."""
    lo, hi = np.array(lo, float), np.array(hi, float)
    c = min(chamfer, *(0.3 * (hi - lo)))
    pts = []
    for sx in (0, 1):
        for sy in (0, 1):
            for sz in (0, 1):
                s = np.array([sx, sy, sz])
                corner = np.where(s, hi, lo)
                inward = np.where(s, -1, 1) * c
                for ax in range(3):
                    q = corner.copy()
                    for o in range(3):
                        if o != ax: q[o] += inward[o]
                    pts.append(q)
    pts = np.array(pts)
    if topf is not None:
        # squash each point under a sloped top (linear in x, y): the walking surface of stairs and ramps
        for q in pts:
            t = (q[2] - lo[2]) / (hi[2] - lo[2])
            q[2] = lo[2] + t * (min(hi[2], max(lo[2] + 1.5, topf(q[0], q[1]))) - lo[2])
        jit = rng.uniform(-jitter, jitter, pts.shape)
        top = pts[:, 2] > lo[2] + 0.5 * (hi[2] - lo[2])
        jit[top, 2] = 0                       # the top stays exact
        pts += jit
    else:
        pts += rng.uniform(-jitter, jitter, pts.shape)
    # faces that must stay exact (flat floors, flush ends)
    for f in flat:
        ax = "xyz".index(f[1]); edge = hi[ax] if f[0] == "+" else lo[ax]
        on = np.abs(pts[:, ax] - edge) < c + jitter * 1.5
        on &= (pts[:, ax] > edge - c * 0.5 - jitter) if f[0] == "+" else (pts[:, ax] < edge + c * 0.5 + jitter)
        pts[on, ax] = edge
        pts[:, ax] = np.minimum(pts[:, ax], edge) if f[0] == "+" else np.maximum(pts[:, ax], edge)
    if shear: pts[:, 2] += shear * (pts[:, 0] - shear_x0)   # a slab along a slope (stair soffit)
    hull = ConvexHull(pts)
    centre = pts.mean(0)
    off = rng.uniform(0, TILE, 2)
    for simplex, eq in zip(hull.simplices, hull.equations):
        n = eq[:3]
        tri = pts[simplex]
        if np.dot(np.cross(tri[1] - tri[0], tri[2] - tri[0]), n) < 0: tri = tri[[0, 2, 1]]
        mesh.tri(mat, tri, [uv_for(q, n, off) for q in tri], n)


def course_x(rng, x0, x1, lmin, lmax):
    """Split [x0,x1] into block lengths, joints at random places."""
    xs = [x0]
    while x1 - xs[-1] > lmax:
        xs.append(xs[-1] + rng.uniform(lmin, lmax))
    if x1 - xs[-1] < lmin * 0.6 and len(xs) > 1: xs[-1] = (xs[-2] + x1) / 2
    xs.append(x1)
    return list(zip(xs[:-1], xs[1:]))


def rows(z0, z1, count, rng, var=0.15):
    h = (z1 - z0) / count
    zs = [z0] + [z0 + h * i + rng.uniform(-var, var) * h for i in range(1, count)] + [z1]
    return list(zip(zs[:-1], zs[1:]))


GAP = 0.7  # half the mortar joint


def wall(name, seed=1, hole=None):
    """hole: (x0, x1, z0, z1) of a door or window, as in the metal doorway / window."""
    rng = np.random.default_rng(seed)
    m = Mesh()
    X0, X1, T, Z0, Z1 = -90.0, 90.0, 8.5, -5.0, 156.0
    core = [(X0 + 1, X1 - 1, Z0, Z1 - 1)]
    if hole:
        hx0, hx1, hz0, hz1 = hole
        core = [(X0 + 1, hx0 - 1, Z0, Z1 - 1), (hx1 + 1, X1 - 1, Z0, Z1 - 1), (hx0 - 1, hx1 + 1, hz1 + 1, Z1 - 1)]
        if hz0 > Z0 + 5: core.append((hx0 - 1, hx1 + 1, Z0, hz0 - 1))
    for a, b, c, d in core:
        block(m, rng, (a, -T + 2.2, c), (b, T - 2.2, d), "mortar", chamfer=0, jitter=0)
    # courses: rows meet the hole's bottom and top, a lintel stone over it, a sill under a window
    if hole:
        bands = []
        if hz0 > Z0 + 5: bands += rows(Z0, hz0, max(1, round((hz0 - Z0) / 23)), rng, 0.2)
        bands += rows(max(Z0, hz0), hz1, max(1, round((hz1 - max(Z0, hz0)) / 23)), rng, 0.2)
        lint = hz1 + 16
        bands += [(hz1, lint)] + rows(lint, Z1, max(1, round((Z1 - lint) / 23)), rng, 0.2)
    else:
        bands = rows(Z0, Z1, 7, rng, 0.25)
    last = len(bands) - 1
    for i, (za, zb) in enumerate(bands):
        segs = course_x(rng, X0, X1, 22, 52)
        cut = hole and za < hz1 - 0.1 and zb > hz0 + 0.1
        if hole and abs(za - hz1) < 0.01:
            # the lintel spans the opening, the rest of the row around it
            segs = [(X0, hx0 - 10), (hx0 - 10, hx1 + 10), (hx1 + 10, X1)]
            segs = [p for a, b in segs for p in (course_x(rng, a, b, 22, 52) if b - a > 52 and a != hx0 - 10 else [(a, b)])]
        pieces = []
        for xa, xb in segs:
            if cut:
                if xb <= hx0 or xa >= hx1: pieces.append((xa, xb))
                else:
                    if xa < hx0 - 6: pieces.append((xa, hx0))
                    elif xa < hx0 and pieces: pieces[-1] = (pieces[-1][0], hx0)
                    if xb > hx1 + 6: pieces.append((hx1, xb))
                    elif xb > hx1: pieces.append((hx1, xb)) if not pieces or pieces[-1][1] <= hx1 else None
            else: pieces.append((xa, xb))
        # merge slivers made by the cut
        clean = []
        for xa, xb in pieces:
            if clean and xb - xa < 6 and abs(clean[-1][1] - xa) < 0.01: clean[-1] = (clean[-1][0], xb)
            else: clean.append((xa, xb))
        for xa, xb in clean:
            d = rng.uniform(-1.6, 1.6)  # each stone sits a bit in or out
            flat = []
            if xa == X0: flat.append("-x")
            if xb == X1: flat.append("+x")
            if i == last: flat.append("+z")
            edge = lambda x, end: hole and abs(x - end) < 0.01
            g0 = 0 if (xa == X0 or edge(xa, hx1 if hole else 0)) else GAP
            g1 = 0 if (xb == X1 or edge(xb, hx0 if hole else 0)) else GAP
            block(m, rng, (xa + g0, -T + d, za + GAP * (i > 0)),
                  (xb - g1, T + d, zb - GAP * (i < last)), flat=flat, jitter=1.4, chamfer=rng.uniform(1.8, 3.2))
    return m.write(name)


def pillar(name, seed=2):
    rng = np.random.default_rng(seed)
    m = Mesh()
    H = 10.5
    block(m, rng, (-H + 1.5, -H + 1.5, -4), (H - 1.5, H - 1.5, 155), "mortar", chamfer=0, jitter=0)
    for i, (za, zb) in enumerate(rows(-4.0, 156.0, 6, rng, 0.1)):
        w = H + (0.8 if i % 2 else 0.0)       # alternating quoins
        block(m, rng, (-w, -w, za + GAP * (i > 0)), (w, w, zb - GAP * (i < 5)),
              flat=["+z"] if i == 5 else [], chamfer=2.6, jitter=1.1)
    return m.write(name)


def foundation(name, seed=3):
    rng = np.random.default_rng(seed)
    m = Mesh()
    S, Z0, TOP, SKIN = 98.4, -10.0, 154.6, 11.0
    block(m, rng, (-S + 2, -S + 2, Z0), (S - 2, S - 2, TOP - 0.5), "mortar", chamfer=0, jitter=0)
    # four sides of stone courses; corners alternate which side runs through
    for side in range(4):
        for i, (za, zb) in enumerate(rows(Z0, TOP - 9, 6, rng, 0.25)):
            through = (side + i) % 2 == 0
            a0, a1 = (-S, S) if through else (-S + SKIN, S - SKIN)
            for xa, xb in course_x(rng, a0, a1, 34, 60):
                d = rng.uniform(-1.2, 1.6)
                lo = [xa + GAP * (xa != a0), S - SKIN, za + GAP * (i > 0)]
                hi = [xb - GAP * (xb != a1), S + 1.2 + d, zb - GAP]
                # rotate local (x along side, y outward) into the side's frame
                def rot(p):
                    x, y, z = p
                    return [(x, y, z), (-y, x, z), (-x, -y, z), (y, -x, z)][side]
                pa, pb = np.array(rot(lo)), np.array(rot(hi))
                block(m, rng, np.minimum(pa, pb), np.maximum(pa, pb), jitter=1.3, chamfer=rng.uniform(2, 3.4))
    # flagstone floor: flat on top so things sit on it
    xs = course_x(rng, -S, S, 40, 58)
    for xa, xb in xs:
        for ya, yb in course_x(rng, -S, S, 36, 64):
            block(m, rng, (xa + GAP * (xa != -S), ya + GAP * (ya != -S), TOP - 9),
                  (xb - GAP * (xb != S), yb - GAP * (yb != S), TOP), flat=["+z"], chamfer=1.6, jitter=0.5)
    return m.write(name)


def slab_floor(m, rng, x0, x1, y0, y1, zb, zt):
    for xa, xb in course_x(rng, x0, x1, 40, 58):
        for ya, yb in course_x(rng, y0, y1, 36, 64):
            block(m, rng, (xa + GAP * (xa != x0), ya + GAP * (ya != y0), zb),
                  (xb - GAP * (xb != x1), yb - GAP * (yb != y1), zt), flat=["+z"], chamfer=1.6, jitter=0.5)


def ceiling(name, seed=4):
    rng = np.random.default_rng(seed)
    m = Mesh()
    S, ZB, ZT = 100.0, 143.0, 157.27
    block(m, rng, (-S + 2, -S + 2, ZB + 1.5), (S - 2, S - 2, ZT - 1), "mortar", chamfer=0, jitter=0)
    slab_floor(m, rng, -S, S, -S, S, ZB, ZT)
    return m.write(name)


def mass(m, rng, x0, x1, y0, y1, ztop, topf, rowh=23.0, pave=7.0):
    """Stone courses filling a box from the floor up to a sloped top, paved with slabs that follow the slope.
    Only the stones you can see: the outer ones; a mortar core fills the inside."""
    under = lambda x, y: topf(x, y) - pave
    block(m, rng, (x0 + 2, y0 + 2, -5), (x1 - 2, y1 - 2, ztop - pave), "mortar", chamfer=0, jitter=0, topf=lambda x, y: under(x, y) - 0.5)
    bands = rows(-5.0, ztop - pave, max(1, round((ztop - pave + 5) / rowh)), rng, 0.2)
    for i, (za, zb) in enumerate(bands):
        for xa, xb in course_x(rng, x0, x1, 26, 50):
            for ya, yb in course_x(rng, y0, y1, 26, 50):
                if not (xa == x0 or xb == x1 or ya == y0 or yb == y1): continue
                low = min(under(xa, ya), under(xb, ya), under(xa, yb), under(xb, yb))
                if za + GAP >= low - 1: continue                      # the slope is below this course here
                cut = zb > low
                block(m, rng, (xa + GAP * (xa != x0), ya + GAP * (ya != y0), za + GAP * (i > 0)),
                      (xb - GAP * (xb != x1), yb - GAP * (yb != y1), zb - GAP),
                      jitter=1.0, chamfer=rng.uniform(1.6, 2.8), topf=under if cut else None)
    # paving: one slab per cell, flat underneath, its top on the slope
    for xa, xb in course_x(rng, x0, x1, 34, 56):
        for ya, yb in course_x(rng, y0, y1, 30, 56):
            c = [topf(xa, ya), topf(xb, ya), topf(xa, yb), topf(xb, yb)]
            block(m, rng, (xa + GAP * (xa != x0), ya + GAP * (ya != y0), min(c) - pave),
                  (xb - GAP * (xb != x1), yb - GAP * (yb != y1), max(c)),
                  jitter=0.5, chamfer=1.4, topf=topf)


def ramp(name, seed=5):
    """Like the metal ramp: 157 high at -Y (a short flat top), down to the floor at +Y 128."""
    rng = np.random.default_rng(seed)
    m = Mesh()
    top = lambda x, y: 157.0 if y <= -88 else max(0.5, 157.0 * (128.0 - y) / 216.0)
    mass(m, rng, -98.0, 98.0, -100.0, -88.0, 157.0, top)
    mass(m, rng, -98.0, 98.0, -88.0, 128.0, 157.0, top)
    return m.write(name)


def flight(m, rng, xa, xb, y0, y1, z0, z1, steps, phys):
    """One flight from (xa, z0) up to (xb, z1): stone steps on a sloping slab, open underneath."""
    run = (xb - xa) / steps; rise = (z1 - z0) / steps; sgn = 1 if xb > xa else -1
    slope = (z1 - z0) / (xb - xa)
    for k in range(steps):
        a, b = xa + run * k, xa + run * (k + 1)
        top = z0 + rise * (k + 1)
        lo_x, hi_x = min(a, b) - 0.5, max(a, b) + 0.5
        block(m, rng, (lo_x, y0 + 1, top - rise - 9), (hi_x, y1 - 1, top), flat=["+z"], chamfer=1.8, jitter=0.6)
    # the slab under the steps, its underside parallel to the flight
    lo_x, hi_x = min(xa, xb), max(xa, xb)
    zs = z0 if xb > xa else z1          # height of the slab at lo_x
    block(m, rng, (lo_x, y0, zs - 14), (hi_x, y1, zs - 4), chamfer=1.5, jitter=0.4, shear=slope, shear_x0=lo_x)
    # collision: one smooth slope over the nosings, as the metal stairs
    phys.append(("slope", lo_x, hi_x, y0, y1, zs, slope))


def stairs(name, seed=6):
    """Like the wood stairs, so they stack: a bottom landing in -Y at the floor, a flight rising along +X to a landing
    at 80 across the whole cell, the second flight in +Y rising back along -X to a top landing at 160. The top landing
    sits beside the bottom landing of the stairs above, at the same height. Open underneath.
    Collision: smooth slopes and landings (stone_stairs_phys.obj)."""
    rng = np.random.default_rng(seed)
    m = Mesh(); phys = []
    L0, L1, L2 = 3.0, 80.0, 160.0
    XB, XM = -55.0, 30.0        # where the flights meet the end landings and the middle landing
    flight(m, rng, XB, XM, -98.0, 0.0, L0, L1, 6, phys)      # the two halves meet in the middle: no gap between them
    flight(m, rng, XM, XB, 0.0, 96.0, L1, L2, 6, phys)
    # landings: stone slabs, nothing under the upper two (the building's pillars hold them)
    slab_floor(m, rng, -100.0, XB, -98.0, 0.0, L0 - 8, L0)
    slab_floor(m, rng, XM, 104.0, -98.0, 96.0, L1 - 10, L1)
    slab_floor(m, rng, -100.0, XB, 0.0, 96.0, L2 - 10, L2)
    phys.append(("box", -100.0, XB, -98.0, 0.0, L0 - 8, L0))
    phys.append(("box", XM, 104.0, -98.0, 96.0, L1 - 10, L1))
    phys.append(("box", -100.0, XB, 0.0, 96.0, L2 - 10, L2))
    n = m.write(name)
    p = Mesh(); prng = np.random.default_rng(0)
    for kind, x0, x1, y0, y1, za, zb in phys:
        if kind == "box": block(p, prng, (x0, y0, za), (x1, y1, zb), chamfer=0, jitter=0)
        else: block(p, prng, (x0, y0, za - 12), (x1, y1, za + 1), chamfer=0, jitter=0, shear=zb, shear_x0=x0)
    p.write(name + "_phys")
    return n

GARAGE = (-75.0, 75.0, -5.0, 122.0)   # opening a car goes through: 150 wide, 127 high from the floor


def boards(m, rng, x0, x1, z0, z1, mat, wmin, wmax, t):
    """Vertical boards side by side, each a little in or out (the wood wall's look)."""
    for xa, xb in course_x(rng, x0, x1, wmin, wmax):
        d = rng.uniform(-0.8, 0.8)
        block(m, rng, (xa + 0.3, -t + d, z0 + rng.uniform(0, 2)), (xb - 0.3, t + d, z1 - rng.uniform(0, 3)), mat, chamfer=0.8, jitter=0.5)


def wood_garage(name, seed=11):
    rng = np.random.default_rng(seed)
    m = Mesh()
    hx0, hx1, hz0, hz1 = GARAGE
    boards(m, rng, -90.0, hx0, -5.0, 158.0, "wood", 7, 9, 2.4)
    boards(m, rng, hx1, 90.0, -5.0, 158.0, "wood", 7, 9, 2.4)
    boards(m, rng, hx0, hx1, hz1, 158.0, "wood", 13, 20, 2.4)
    for side in (-1, 1):
        y0, y1 = (2.2, 6.4) if side > 0 else (-6.4, -2.2)
        block(m, rng, (-89, y0, hz1 - 2), (89, y1, hz1 + 9), "wood", chamfer=0.8, jitter=0.4)     # lintel
        block(m, rng, (-89, y0, 143), (89, y1, 151), "wood", chamfer=0.8, jitter=0.4)             # top rail
        for x in (-86.0, 86.0):                                                                  # side posts
            block(m, rng, (x - 4, y0, -5), (x + 4, y1, hz1 - 2), "wood", chamfer=0.8, jitter=0.4)
    return m.write(name)


def metal_garage(name, seed=12):
    rng = np.random.default_rng(seed)
    m = Mesh()
    hx0, hx1, hz0, hz1 = GARAGE
    def sheets(x0, x1, z0, z1, wmin, wmax):
        for i, (xa, xb) in enumerate(course_x(rng, x0, x1, wmin, wmax)):
            d = 1.4 if i % 2 else -1.4                                   # overlapping sheets, one in front of the other
            block(m, rng, (xa - 1.5, -1.0 + d, z0 + rng.uniform(0, 2)), (xb + 1.5, 1.0 + d, z1 - rng.uniform(0, 2)), "metal", chamfer=0.4, jitter=0.6)
    for zs in ((-5.0, 75.0), (72.0, 157.0)):
        sheets(-90.0, hx0, zs[0], zs[1], 14, 16)
        sheets(hx1, 90.0, zs[0], zs[1], 14, 16)
    sheets(hx0 - 2, hx1 + 2, hz1, 157.0, 40, 52)
    for side in (-1, 1):                                                 # steel frame round the opening, both faces
        y0, y1 = (2.6, 6.0) if side > 0 else (-6.0, -2.6)
        block(m, rng, (hx0 - 5, y0, hz1), (hx1 + 5, y1, hz1 + 5), "metal2", chamfer=0.5, jitter=0.2)
        block(m, rng, (hx0 - 5, y0, -5), (hx0, y1, hz1), "metal2", chamfer=0.5, jitter=0.2)
        block(m, rng, (hx1, y0, -5), (hx1 + 5, y1, hz1), "metal2", chamfer=0.5, jitter=0.2)
    return m.write(name)


def garage_door(name, seed=13):
    """Up-and-over door: width along Y, hanging down from its origin (its top edge, the hinge), thickness along X."""
    rng = np.random.default_rng(seed)
    m = Mesh()
    W, H = 76.0, 125.0
    slats = 5
    for i in range(slats):
        za, zb = -H + H / slats * i, -H + H / slats * (i + 1)
        block(m, rng, (-1.6, -W, za + 0.4), (1.6, W, zb - 0.4), "metal", chamfer=0.6, jitter=0.15)
        block(m, rng, (1.4, -W + 4, (za + zb) / 2 - 2), (3.0, W - 4, (za + zb) / 2 + 2), "metal2", chamfer=0.4, jitter=0.1)   # rib
    for y in (-W + 2.5, W - 2.5, 0.0):                                   # stiles and a middle bar on the inside
        block(m, rng, (-3.2, y - 2.5, -H + 1), (-1.4, y + 2.5, -1), "metal2", chamfer=0.4, jitter=0.1)
    block(m, rng, (-3.2, -W + 25, -H * 0.55 - 3), (3.6, -W + 35, -H * 0.55 + 3), "metal2", chamfer=0.6, jitter=0.1)        # handle
    return m.write(name)


def garage_door_ghost(name, seed=0):
    """What the player sees while placing a garage door: the door in the wall's frame (along X, from the floor)."""
    rng = np.random.default_rng(seed)
    m = Mesh()
    block(m, rng, (-76, -2, -4), (76, 2, 123), "metal", chamfer=0, jitter=0)
    return m.write(name)


def garage_marker(name, seed=0):
    """A speck: the see-through model of the Garage Door's placing, so only the door shown in the aimed wall is seen."""
    rng = np.random.default_rng(seed)
    m = Mesh()
    block(m, rng, (-0.2, -0.2, -0.2), (0.2, 0.2, 0.2), "metal", chamfer=0, jitter=0)
    return m.write(name)


PIECES = {
    "stone_foundation": foundation, "stone_pillar": pillar, "stone_wall": wall,
    "stone_doorway": lambda n: wall(n, 7, (-28.8, 27.4, -5.0, 91.9)),
    "stone_window": lambda n: wall(n, 8, (-34.3, 35.4, 42.4, 102.6)),
    "stone_ceiling": ceiling, "stone_ramp": ramp, "stone_stairs": stairs,
    "stone_garage": lambda n: wall(n, 14, GARAGE), "wood_garage": wood_garage, "metal_garage": metal_garage, "garage_door": garage_door, "garage_door_ghost": garage_door_ghost, "garage_marker": garage_marker,
}
for nm in (sys.argv[2:] or PIECES):
    print(nm, PIECES[nm](nm), "triangles")
