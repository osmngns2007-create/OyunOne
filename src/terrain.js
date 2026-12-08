// ============================================================
//  Arazi: gerçek coğrafyaya göre önceden işlenmiş 16-bit
//  yükseklik haritası + 2048x1808 uydu/atlas dokusu & normal haritası
// ============================================================
import * as THREE from 'three';
import { STATES } from './data.js';

export const MAP_W = 300;
export const MAP_H = 265;
const H_MIN = -4.5;
const H_SPAN = 16.0;

// ---- Basit gürültü (ağaç varyasyonu için) ----
function hash(x, z) {
  const s = Math.sin(x * 127.1 + z * 311.7) * 43758.5453;
  return s - Math.floor(s);
}
function smooth(t) { return t * t * (3 - 2 * t); }
export function noise(x, z) {
  const xi = Math.floor(x), zi = Math.floor(z);
  const xf = x - xi, zf = z - zi;
  const a = hash(xi, zi), b = hash(xi + 1, zi), c = hash(xi, zi + 1), d = hash(xi + 1, zi + 1);
  const u = smooth(xf), v = smooth(zf);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
export function fbm(x, z, oct = 4) {
  let v = 0, amp = 0.5, f = 1;
  for (let i = 0; i < oct; i++) { v += amp * noise(x * f, z * f); f *= 2.03; amp *= 0.5; }
  return v;
}

export const GRID = { w: 0, h: 0, data: null, plain: null };

function loadImage(url) {
  return new Promise((resolve, reject) => {
    const img = new Image();
    img.crossOrigin = 'anonymous';
    img.onload = () => resolve(img);
    img.onerror = (e) => reject(new Error('Harita dosyası yüklenemedi: ' + url));
    img.src = url;
  });
}

/** 16-bit yükseklik haritasını (assets/map/heightmap.png) yükleyip belleğe alır */
export async function loadTerrainData() {
  const img = await loadImage('assets/map/heightmap.png');
  const w = img.width, h = img.height;
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  const ctx = c.getContext('2d', { willReadFrequently: true });
  ctx.drawImage(img, 0, 0);
  const px = ctx.getImageData(0, 0, w, h).data;

  const data = new Float32Array(w * h);
  const plain = new Float32Array(w * h);
  for (let i = 0; i < w * h; i++) {
    const o = i * 4;
    const val16 = (px[o] << 8) | px[o + 1];
    data[i] = (val16 / 65535) * H_SPAN + H_MIN;
    plain[i] = px[o + 2] / 255;
  }
  GRID.w = w; GRID.h = h; GRID.data = data; GRID.plain = plain;
  return GRID;
}

/** Yüksek çözünürlüklü renk ve normal haritalarını yükler */
export async function loadTerrainTextures(maxAniso = 8) {
  const loader = new THREE.TextureLoader();
  const loadTex = (url, srgb) => new Promise((resolve, reject) => {
    loader.load(url, (t) => {
      if (srgb) t.colorSpace = THREE.SRGBColorSpace;
      t.anisotropy = maxAniso;
      t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping;
      resolve(t);
    }, undefined, reject);
  });
  const [map, normalMap] = await Promise.all([
    loadTex('assets/map/albedo.jpg', true),
    loadTex('assets/map/normal.jpg', false),
  ]);
  return { map, normalMap };
}

function sampleField(arr, x, z, def = -4) {
  const { w, h } = GRID;
  const fx = (x + MAP_W / 2) / MAP_W * (w - 1);
  const fz = (z + MAP_H / 2) / MAP_H * (h - 1);
  if (fx < 0 || fz < 0 || fx > w - 1 || fz > h - 1) return def;
  const i = Math.min(w - 2, Math.floor(fx)), j = Math.min(h - 2, Math.floor(fz));
  const u = fx - i, v = fz - j;
  const r0 = j * w, r1 = (j + 1) * w;
  const a = arr[r0 + i], b = arr[r0 + i + 1], c = arr[r1 + i], d = arr[r1 + i + 1];
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}

export function sampleHeight(x, z) { return sampleField(GRID.data, x, z, -4); }
export function samplePlain(x, z) { return sampleField(GRID.plain, x, z, 0); }

export function slopeAt(x, z) {
  const e = 0.45;
  const dx = sampleHeight(x + e, z) - sampleHeight(x - e, z);
  const dz = sampleHeight(x, z + e) - sampleHeight(x, z - e);
  return Math.hypot(dx, dz) / (2 * e);
}

/** Gerçekçi orman maskesi: eteklerde ve yamaçlarda yoğun, büyük ovalarda açık */
export function forestMask(x, z, h) {
  if (h < 0.9 || h > 4.6) return 0;
  const pl = samplePlain(x, z);
  const f = fbm(x * 0.09 + 55, z * 0.09 + 12, 3);
  const alt = Math.max(0, Math.min(1, (h - 0.9) / 0.9)) * (1 - Math.max(0, Math.min(1, (h - 3.6) / 1.1)));
  return Math.max(0, Math.min(1, (f - 0.28) * 2.2)) * alt * (1 - pl * 0.88);
}

/** Deniz shader'ı için yüksek hassasiyetli derinlik dokusu (-4.5 .. +1.5 aralığı) */
export function depthTexture() {
  const { w, h, data } = GRID;
  const arr = new Uint8Array(w * h * 4);
  for (let i = 0; i < w * h; i++) {
    const v = Math.max(0, Math.min(1, (data[i] + 4.5) / 6.0)) * 255;
    const o = i * 4;
    arr[o] = v; arr[o + 1] = v; arr[o + 2] = v; arr[o + 3] = 255;
  }
  const t = new THREE.DataTexture(arr, w, h, THREE.RGBAFormat);
  t.magFilter = THREE.LinearFilter;
  t.minFilter = THREE.LinearFilter;
  t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping;
  t.needsUpdate = true;
  return t;
}

/**
 * Siyasi sınır ve hakimiyet katmanı (hybrid / political).
 * Yalnızca kara piksellerinde en yakın şehre göre sınır çizgisi ve hafif kenar tonu üretir.
 */
export function paintTerritoryOverlay(cities, mode = 'hybrid') {
  const W = 512, H = 452;
  const c = document.createElement('canvas');
  c.width = W; c.height = H;
  const ctx = c.getContext('2d');
  const img = ctx.createImageData(W, H);
  const out = img.data;

  const ownerIdx = new Int16Array(W * H);
  ownerIdx.fill(-1);
  const ownerIds = [];
  const ownerColors = [];
  const stateMap = new Map();

  const cityInfo = cities.map((ct) => {
    if (!stateMap.has(ct.owner)) {
      stateMap.set(ct.owner, ownerIds.length);
      ownerIds.push(ct.owner);
      const col = new THREE.Color(STATES[ct.owner]?.color || '#888888');
      ownerColors.push([Math.round(col.r * 255), Math.round(col.g * 255), Math.round(col.b * 255)]);
    }
    return { x: ct.pos[0], z: ct.pos[1], oi: stateMap.get(ct.owner), w: ct.type === 'great' ? 1.15 : 1.0 };
  });

  const px2x = MAP_W / W, px2z = MAP_H / H;
  for (let py = 0; py < H; py++) {
    const z = -MAP_H / 2 + (py + 0.5) * px2z;
    for (let px = 0; px < W; px++) {
      const x = -MAP_W / 2 + (px + 0.5) * px2x;
      const h = sampleHeight(x, z);
      if (h < 0.08) continue;
      let best = Infinity, oi = -1;
      for (let i = 0; i < cityInfo.length; i++) {
        const ci = cityInfo[i];
        const d = (x - ci.x) * (x - ci.x) + (z - ci.z) * (z - ci.z);
        const wd = d / (ci.w * ci.w);
        if (wd < best) { best = wd; oi = ci.oi; }
      }
      ownerIdx[py * W + px] = oi;
    }
  }

  const isPol = mode === 'political';
  for (let py = 1; py < H - 1; py++) {
    const row = py * W;
    for (let px = 1; px < W - 1; px++) {
      const idx = row + px;
      const oi = ownerIdx[idx];
      if (oi < 0) continue;
      // Komşu devlet sınırı kontrolü (1px ve 3px mesafe)
      const near1 = (ownerIdx[idx - 1] >= 0 && ownerIdx[idx - 1] !== oi)
        || (ownerIdx[idx + 1] >= 0 && ownerIdx[idx + 1] !== oi)
        || (ownerIdx[idx - W] >= 0 && ownerIdx[idx - W] !== oi)
        || (ownerIdx[idx + W] >= 0 && ownerIdx[idx + W] !== oi);
      let near3 = near1;
      if (!near3 && px > 2 && px < W - 3 && py > 2 && py < H - 3) {
        near3 = (ownerIdx[idx - 3] >= 0 && ownerIdx[idx - 3] !== oi)
          || (ownerIdx[idx + 3] >= 0 && ownerIdx[idx + 3] !== oi)
          || (ownerIdx[idx - W * 3] >= 0 && ownerIdx[idx - W * 3] !== oi)
          || (ownerIdx[idx + W * 3] >= 0 && ownerIdx[idx + W * 3] !== oi);
      }
      const rgb = ownerColors[oi];
      const o = idx * 4;
      if (near1) {
        out[o] = Math.min(255, rgb[0] + 45);
        out[o + 1] = Math.min(255, rgb[1] + 45);
        out[o + 2] = Math.min(255, rgb[2] + 35);
        out[o + 3] = isPol ? 220 : 175;
      } else if (near3) {
        out[o] = rgb[0]; out[o + 1] = rgb[1]; out[o + 2] = rgb[2];
        out[o + 3] = isPol ? 140 : 62;
      } else if (isPol) {
        out[o] = rgb[0]; out[o + 1] = rgb[1]; out[o + 2] = rgb[2];
        out[o + 3] = 88;
      }
    }
  }
  ctx.putImageData(img, 0, 0);
  return c;
}
