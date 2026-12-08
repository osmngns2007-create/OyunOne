// ============================================================
//  Arazi: Balkanlar – Marmara – Anadolu haritası
//  - Denizler: işaretli mesafe birleşimi
//  - Nehirler: Meriç, Tuna, Sakarya, Vardar (araziye oyulur)
//  - Renk + detay normal dokusu canvas üzerinde boyanır
// ============================================================
import * as THREE from 'three';
import { CITIES } from './data.js';

export const MAP_W = 300;
export const MAP_H = 230;

// ---- Gürültü ----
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
function ridge(x, z) {
  let v = 0, amp = 0.5, f = 1;
  for (let i = 0; i < 4; i++) { v += amp * (1 - Math.abs(noise(x * f, z * f) * 2 - 1)); f *= 2.1; amp *= 0.5; }
  return v;
}

// ---- Şekiller ----
function ellipseSD(x, z, cx, cz, rx, rz) {
  const dx = (x - cx) / rx, dz = (z - cz) / rz;
  return (Math.sqrt(dx * dx + dz * dz) - 1) * Math.min(rx, rz);
}
function segDist(x, z, ax, az, bx, bz) {
  const px = x - ax, pz = z - az, vx = bx - ax, vz = bz - az;
  const t = Math.max(0, Math.min(1, (px * vx + pz * vz) / (vx * vx + vz * vz)));
  const dx = px - vx * t, dz = pz - vz * t;
  return Math.sqrt(dx * dx + dz * dz);
}
function polyDist(x, z, pts) {
  let d = Infinity;
  for (let i = 0; i < pts.length - 1; i++) d = Math.min(d, segDist(x, z, pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1]));
  return d;
}
function blackSeaCoast(x) {
  const k = -22;
  if (x > k) return -45 + 5 * Math.sin(x * 0.06) + 2 * Math.sin(x * 0.17);
  return -45 + 5 * Math.sin(k * 0.06) + 2 * Math.sin(k * 0.17) - (k - x) * 2;
}

export const RIVERS = [
  { name: 'Meriç', w: 0.7, pts: [[-92, -58], [-75, -44], [-60, -30], [-53, -20], [-53, -6], [-58, 5], [-63, 21]] },
  { name: 'Tuna', w: 1.2, pts: [[-152, -100], [-122, -94], [-98, -85.5], [-80, -70], [-62, -78], [-46, -82], [-36, -78]] },
  { name: 'Sakarya', w: 0.6, pts: [[72, 44], [60, 26], [52, 6], [56, -14], [58, -40]] },
  { name: 'Vardar', w: 0.5, pts: [[-112, -40], [-104, -15], [-96, 8], [-91, 24]] },
];

/** Pozitif = kara, negatif = deniz */
export function landSD(x, z) {
  let d = Infinity;
  d = Math.min(d, ellipseSD(x, z, -10, 18, 35, 11) + (noise(x * 0.2, z * 0.2) - 0.5) * 1.5); // Marmara
  // Kıvrımlı İstanbul Boğazı
  const bosphorusX = 26 + (12 - z) * 0.13 + Math.sin(z * 0.14) * 2.1 + Math.cos(z * 0.07) * 1.0;
  const bosphorusZ = Math.max(0, z - 12, -48 - z);
  d = Math.min(d, Math.hypot(x - bosphorusX, bosphorusZ) - 1.85);
  d = Math.min(d, segDist(x, z, 14, 1.5, 27, 1) - 1.1);       // Haliç
  d = Math.min(d, segDist(x, z, -44, 21, -60, 28) - 1.8);     // Çanakkale Boğazı
  d = Math.min(d, ellipseSD(x, z, -62, 62, 22, 42) + (noise(x * 0.12, z * 0.12) - 0.5) * 8); // Ege
  d = Math.min(d, ellipseSD(x, z, -88, 32, 10, 10));          // Selanik körfezi
  d = Math.min(d, (z - blackSeaCoast(x)) * 0.8 + (noise(x * 0.15, 3) - 0.5) * 3); // Karadeniz
  d = Math.min(d, x + 142 + (noise(3, z * 0.1) - 0.5) * 8);   // Adriyatik
  d = Math.min(d, 97 - z + (noise(x * 0.08, 7) - 0.5) * 10);  // Akdeniz
  return d;
}

/** Arazi yüksekliği (analitik; oyunda sampleHeight kullan) */
export function heightAt(x, z) {
  const sd = landSD(x, z);
  let h;
  if (sd < 0) {
    h = Math.max(-4.5, sd * 0.55) - 0.25;
  } else {
    const coast = smooth(Math.min(sd * 0.25, 1));
    const balkan = Math.exp(-((z + 62) * (z + 62)) / 260) * (x < 10 ? 1 : 0.25) * 5.5;
    const rhodope = Math.exp(-((x + 80) ** 2 + (z + 20) ** 2) / 500) * 4;
    const pindus = Math.exp(-((x + 122) ** 2) / 200) * (z > -60 ? 1 : 0) * 4.5;
    const anatolia = Math.max(0, Math.min(1, (x - 30) / 50)) * Math.max(0, Math.min(1, (z - 10) / 40)) * 3;
    const pontic = Math.exp(-((z + 28) ** 2) / 120) * Math.max(0, Math.min(1, (x - 40) / 30)) * 5;
    const m = balkan + rhodope + pindus + pontic;
    const hills = fbm(x * 0.045, z * 0.045) * 3.2 + fbm(x * 0.14 + 10, z * 0.14) * 0.9;
    const peaks = ridge(x * 0.06, z * 0.06) * m * 0.9;
    h = 0.35 + coast * (hills + m * 0.45 + peaks + anatolia);
  }
  // Nehir yatakları
  if (h > 0) {
    for (const r of RIVERS) {
      const d = polyDist(x, z, r.pts);
      if (d < r.w + 2.5) {
        const t = 1 - smooth(Math.max(0, Math.min(1, (d - r.w * 0.5) / 2.5)));
        h = h + (-0.35 - h) * t;
      }
    }
  }
  // Şehirlerin etrafını düzleştir (yalnızca kara; ada şehirleri denizden yükselir)
  for (const c of CITIES) {
    const dx = x - c.pos[0], dz = z - c.pos[1];
    const dist = Math.sqrt(dx * dx + dz * dz);
    const r = c.type === 'great' ? 6 : 4.2;
    if (dist < r + 3.5 && (h > 0.02 || c.island)) {
      const t = 1 - smooth(Math.max(0, Math.min(1, (dist - r) / 3.5)));
      h = h + (1.0 - h) * t;
    }
  }
  return h;
}

// ---- Yükseklik ızgarası (hızlı örnekleme) ----
export const GRID = { w: 601, h: 461, data: null };
export function buildHeightGrid() {
  const { w, h } = GRID;
  const data = new Float32Array(w * h);
  for (let j = 0; j < h; j++) {
    const z = -MAP_H / 2 + (j / (h - 1)) * MAP_H;
    for (let i = 0; i < w; i++) {
      const x = -MAP_W / 2 + (i / (w - 1)) * MAP_W;
      let v = heightAt(x, z);
      const wob = (fbm(x * 0.035 + 7, z * 0.035 + 3, 3) - 0.5) * 16;
      const ex = Math.min(x + MAP_W / 2, MAP_W / 2 - x) + wob;
      const ez = Math.min(z + MAP_H / 2, MAP_H / 2 - z) + wob;
      const edge = smooth(Math.max(0, Math.min(1, Math.min(ex, ez) / 18)));
      v = v * edge + -4 * (1 - edge);
      data[j * w + i] = v;
    }
  }
  GRID.data = data;
  return GRID;
}

/** Izgaradan çift doğrusal yükseklik */
export function sampleHeight(x, z) {
  const { w, h, data } = GRID;
  const fx = (x + MAP_W / 2) / MAP_W * (w - 1), fz = (z + MAP_H / 2) / MAP_H * (h - 1);
  if (fx < 0 || fz < 0 || fx > w - 1 || fz > h - 1) return -4;
  const i = Math.min(w - 2, Math.floor(fx)), j = Math.min(h - 2, Math.floor(fz));
  const u = fx - i, v = fz - j;
  const a = data[j * w + i], b = data[j * w + i + 1], c = data[(j + 1) * w + i], d = data[(j + 1) * w + i + 1];
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
export function slopeAt(x, z) {
  const e = 0.6;
  const dx = sampleHeight(x + e, z) - sampleHeight(x - e, z);
  const dz = sampleHeight(x, z + e) - sampleHeight(x, z - e);
  return Math.hypot(dx, dz) / (2 * e);
}

// ---- Yollar ----
const ROADS = [
  ['edirne', 'gelibolu'], ['edirne', 'konstantiniyye'], ['edirne', 'varna'], ['edirne', 'selanik'],
  ['edirne', 'semendire'], ['semendire', 'belgrad'], ['selanik', 'kroya'], ['selanik', 'mistra'],
  ['bursa', 'manisa'], ['bursa', 'konya'], ['konya', 'trabzon'], ['manisa', 'konya'],
];

// ---- Renk paleti ----
const C = (hex) => { const c = new THREE.Color(hex); return [c.r, c.g, c.b]; };
const PAL = {
  seabedDeep: C('#2f4a48'), seabed: C('#b3a47a'), beach: C('#e2d2a0'),
  grass: C('#7f9a45'), grassDry: C('#a8a058'), meadow: C('#93ad52'),
  forest: C('#4b6a2c'), hill: C('#6f7d40'), rock: C('#8c8170'), rockDark: C('#6c6457'),
  snow: C('#f2f0ea'), steppe: C('#c4ad6a'),
  wheat: C('#d6b45a'), field2: C('#9cb552'), plowed: C('#977650'), olive: C('#8a9358'),
};
const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);

/** Ormanlık maskesi (ağaç dağıtımı da bunu kullanır) */
export function forestMask(x, z, h) {
  const anat = clamp01((x - 35) / 30) * clamp01((z - 15) / 25);
  return clamp01((fbm(x * 0.05 + 40, z * 0.05) - 0.5) * 5) * clamp01((h - 0.9) * 0.8) * (1 - anat * 0.7);
}

/** Arazi renk ve detay-normal dokularını üretir */
export function paintTerrain(TW = 1536, TH = 1178) {
  const color = document.createElement('canvas'); color.width = TW; color.height = TH;
  const cx = color.getContext('2d');
  const img = cx.createImageData(TW, TH);
  const out = img.data;
  const detail = new Float32Array(TW * TH);
  const px2x = MAP_W / TW, px2z = MAP_H / TH;

  let r = 0, g = 0, b = 0;
  const mixTo = (c, t) => { r += (c[0] - r) * t; g += (c[1] - g) * t; b += (c[2] - b) * t; };

  for (let py = 0; py < TH; py++) {
    const z = -MAP_H / 2 + (py + 0.5) * px2z;
    for (let px = 0; px < TW; px++) {
      const x = -MAP_W / 2 + (px + 0.5) * px2x;
      const h = sampleHeight(x, z);
      const k = py * TW + px;
      let d = 0;
      const n2 = noise(x * 1.6, z * 1.6);
      if (h < 0.05) {
        const t = clamp01((h + 2.8) / 2.8);
        r = PAL.seabedDeep[0]; g = PAL.seabedDeep[1]; b = PAL.seabedDeep[2];
        mixTo(PAL.seabed, t);
        d = n2 * 0.2;
      } else {
        const n1 = noise(x * 0.35, z * 0.35), n3 = noise(x * 0.08, z * 0.08);
        const sl = slopeAt(x, z);
        r = PAL.grass[0]; g = PAL.grass[1]; b = PAL.grass[2];
        mixTo(PAL.grassDry, clamp01(n3 * 1.4 - 0.25));
        mixTo(PAL.meadow, clamp01(n1 - 0.55) * 1.5);
        const anat = clamp01((x - 35) / 30) * clamp01((z - 15) / 25);
        if (anat > 0) mixTo(PAL.steppe, anat * 0.75);
        const fm = forestMask(x, z, h);
        if (fm > 0) mixTo(PAL.forest, fm * 0.85);
        if (h > 2.2) mixTo(PAL.hill, clamp01((h - 2.2) / 2) * 0.6);
        const rockT = clamp01(clamp01((sl - 0.55) * 2.2) + clamp01((h - 4.6) / 1.2));
        if (rockT > 0) mixTo(n2 > 0.5 ? PAL.rock : PAL.rockDark, rockT);
        const snowT = clamp01((h - 6.4 + n1 * 0.8) / 0.7);
        if (snowT > 0) mixTo(PAL.snow, snowT);
        if (h < 0.55) mixTo(PAL.beach, clamp01((0.55 - h) / 0.4) * (sl < 0.6 ? 1 : 0.3));
        d = n2 * 0.25 + fm * noise(x * 4, z * 4) * 0.7 + rockT * noise(x * 3, z * 6) * 0.9;
        // Tarlalar
        if (h < 2.6 && sl < 0.35) {
          let best = Infinity;
          for (const c of CITIES) {
            const dist = Math.hypot(x - c.pos[0], z - c.pos[1]);
            if (dist < best) best = dist;
          }
          const fieldZone = clamp01((19 - best) / 6) * clamp01((best - 5.5) / 1.5);
          if (fieldZone > 0) {
            const u = (x * 0.87758 - z * 0.47943) / 1.6, v = (x * 0.47943 + z * 0.87758) / 1.1;
            const fu = Math.floor(u), fv = Math.floor(v);
            const cell = hash(fu, fv);
            const edge = Math.min(u - fu, v - fv);
            if (cell < fieldZone * 0.95 && edge > 0.06) {
              const fc = cell < 0.25 ? PAL.wheat : cell < 0.5 ? PAL.field2 : cell < 0.7 ? PAL.plowed : PAL.olive;
              mixTo(fc, 0.85);
              d = Math.sin((cell < 0.5 ? u : v) * 40) * 0.12;
            }
          }
        }
      }
      const j = (n2 - 0.5) * 0.06;
      const o = k * 4;
      out[o] = clamp01(r + j) * 255;
      out[o + 1] = clamp01(g + j) * 255;
      out[o + 2] = clamp01(b + j * 0.6) * 255;
      out[o + 3] = 255;
      detail[k] = d;
    }
  }
  cx.putImageData(img, 0, 0);

  // Yollar
  const toPx = (x, z) => [(x + MAP_W / 2) / px2x, (z + MAP_H / 2) / px2z];
  cx.lineCap = 'round'; cx.lineJoin = 'round';
  for (const [a, bId] of ROADS) {
    const A = CITIES.find((c) => c.id === a), B = CITIES.find((c) => c.id === bId);
    const steps = Math.ceil(Math.hypot(B.pos[0] - A.pos[0], B.pos[1] - A.pos[1]) / 1.5);
    const nx = -(B.pos[1] - A.pos[1]), nz = B.pos[0] - A.pos[0], nl = Math.hypot(nx, nz);
    for (let pass = 0; pass < 2; pass++) {
      cx.strokeStyle = pass ? 'rgba(200,176,128,0.9)' : 'rgba(90,70,45,0.35)';
      cx.lineWidth = pass ? 2.5 : 5;
      cx.beginPath();
      let drawing = false;
      for (let i = 0; i <= steps; i++) {
        const t = i / steps;
        const wob = Math.sin(t * Math.PI) * (noise(t * 6, a.length + bId.length) - 0.5) * 14;
        const x = A.pos[0] + (B.pos[0] - A.pos[0]) * t + nx / nl * wob;
        const z = A.pos[1] + (B.pos[1] - A.pos[1]) * t + nz / nl * wob;
        const [X, Y] = toPx(x, z);
        if (sampleHeight(x, z) < 0.25) { drawing = false; continue; }
        if (!drawing) { cx.moveTo(X, Y); drawing = true; } else cx.lineTo(X, Y);
      }
      cx.stroke();
    }
  }

  // Detay normal haritası
  const nCanvas = document.createElement('canvas'); nCanvas.width = TW; nCanvas.height = TH;
  const nctx = nCanvas.getContext('2d');
  const nimg = nctx.createImageData(TW, TH);
  const nout = nimg.data;
  const S = 5;
  for (let py = 0; py < TH; py++) {
    const row = py * TW;
    const up = Math.max(0, py - 1) * TW, dn = Math.min(TH - 1, py + 1) * TW;
    for (let px = 0; px < TW; px++) {
      const k = row + px;
      const l = detail[row + Math.max(0, px - 1)], rr = detail[row + Math.min(TW - 1, px + 1)];
      const dx = (rr - l) * S, dz = (detail[dn + px] - detail[up + px]) * S;
      const inv = 1 / Math.hypot(dx, dz, 1);
      const o = k * 4;
      nout[o] = (-dx * inv * 0.5 + 0.5) * 255;
      nout[o + 1] = (dz * inv * 0.5 + 0.5) * 255;
      nout[o + 2] = (inv * 0.5 + 0.5) * 255;
      nout[o + 3] = 255;
    }
  }
  nctx.putImageData(nimg, 0, 0);
  return { color, normal: nCanvas };
}

/** Deniz shader'ı için derinlik dokusu (R kanalı: yükseklik) */
export function depthTexture() {
  const { w, h, data } = GRID;
  const arr = new Uint8Array(w * h * 4);
  for (let i = 0; i < w * h; i++) {
    const v = Math.max(0, Math.min(1, (data[i] + 4.5) / 6)) * 255;
    const o = i * 4;
    arr[o] = v; arr[o + 1] = v; arr[o + 2] = v; arr[o + 3] = 255;
  }
  const t = new THREE.DataTexture(arr, w, h, THREE.RGBAFormat);
  t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearFilter;
  t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping;
  t.needsUpdate = true;
  return t;
}
