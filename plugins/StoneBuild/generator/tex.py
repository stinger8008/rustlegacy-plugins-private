"""Procedural, tileable stone + mortar textures in a muted 2013-Rust look (our own, no game assets)."""
import numpy as np, sys, os
from PIL import Image

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
N = 512
rng = np.random.default_rng(7)

def fnoise(n, beta, seed):
    """Tileable fractal noise via FFT: power ~ 1/f^beta."""
    r = np.random.default_rng(seed)
    fx = np.fft.fftfreq(n)[:, None]; fy = np.fft.fftfreq(n)[None, :]
    f = np.sqrt(fx**2 + fy**2); f[0, 0] = 1
    spec = (r.normal(size=(n, n)) + 1j * r.normal(size=(n, n))) / f**beta
    spec[0, 0] = 0
    img = np.real(np.fft.ifft2(spec))
    img -= img.min(); img /= img.max()
    return img

def cracks(n, count, seed):
    """Thin dark random-walk cracks, wrapped so the tile stays seamless."""
    r = np.random.default_rng(seed)
    c = np.zeros((n, n))
    for _ in range(count):
        x, y = r.uniform(0, n, 2); a = r.uniform(0, 2 * np.pi)
        for _ in range(int(r.uniform(40, 160))):
            a += r.normal(0, 0.12)
            x = (x + np.cos(a)) % n; y = (y + np.sin(a)) % n
            c[int(y), int(x)] = 1
    # soften by wrapped box blur
    for _ in range(2):
        c = (c + np.roll(c, 1, 0) + np.roll(c, -1, 0) + np.roll(c, 1, 1) + np.roll(c, -1, 1)) / 5
    return np.clip(c * 3, 0, 1)

def normal_from_height(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    nz = np.ones_like(h)
    l = np.sqrt(dx**2 + dy**2 + nz**2)
    n = np.stack([-dx / l, dy / l, nz / l], -1)   # DirectX/Source style green
    return ((n * 0.5 + 0.5) * 255).astype(np.uint8)

def save(name, arr):
    Image.fromarray(arr).save(os.path.join(out, name))

# ---- stone ----
big = fnoise(N, 1.6, 1)
mid = fnoise(N, 1.1, 2)
fine = fnoise(N, 0.6, 3)
cr = cracks(N, 14, 4) * 0.6
pits = (fnoise(N, 0.2, 5) > 0.82).astype(float) * 0.5
h = 0.5 * big + 0.3 * mid + 0.2 * fine - 0.2 * cr - 0.1 * pits
h = (h - h.min()) / (h.max() - h.min())

base = np.array([112, 108, 100], float)      # grey, a little warm
moss = np.array([92, 98, 78], float)          # greenish dirt in the low spots
light = np.array([150, 146, 136], float)
t = h[..., None]
col = base * (1 - t) + light * t
dirt = np.clip((0.45 - big) * 2.2, 0, 1)[..., None] * 0.55
col = col * (1 - dirt) + moss * dirt
col *= (0.85 + 0.3 * fine[..., None])
col *= (1 - 0.35 * cr[..., None]) * (1 - 0.25 * pits[..., None])
col *= (0.8 + 0.4 * mid[..., None])
col = np.clip(col, 0, 255).astype(np.uint8)
save("stone_color.png", col)
save("stone_normal.png", normal_from_height(h, 6.0))
rough = np.clip(200 + (0.5 - fine) * 60 + cr * 40, 0, 255).astype(np.uint8)
save("stone_rough.png", np.stack([rough] * 3, -1))

# ---- mortar ----
m = 0.6 * fnoise(N, 0.9, 11) + 0.4 * fnoise(N, 0.4, 12)
mc = np.array([70, 66, 60], float) * (0.8 + 0.4 * m[..., None])
save("mortar_color.png", np.clip(mc, 0, 255).astype(np.uint8))
save("mortar_normal.png", normal_from_height(m, 3.0))
mr = np.full((N, N), 235, np.uint8)
save("mortar_rough.png", np.stack([mr] * 3, -1))
print("ok")
