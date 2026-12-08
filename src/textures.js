// ============================================================
//  Prosedürel dokular (canvas ile üretilir, dış dosya gerektirmez)
// ============================================================
import * as THREE from 'three';
import { STATES } from './data.js';

export function canvas(w, h) {
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  return c;
}

// ---- Döşenebilir (tileable) değer gürültüsü ----
function thash(x, y, p) {
  x = ((x % p) + p) % p; y = ((y % p) + p) % p;
  const s = Math.sin(x * 127.1 + y * 311.7) * 43758.5453;
  return s - Math.floor(s);
}
function tnoise(x, y, p) {
  const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi;
  const u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
  const a = thash(xi, yi, p), b = thash(xi + 1, yi, p), c = thash(xi, yi + 1, p), d = thash(xi + 1, yi + 1, p);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
export function tfbm(x, y, p, oct = 4) {
  let v = 0, amp = 0.5, f = 1, n = 0;
  for (let i = 0; i < oct; i++) { v += amp * tnoise(x * f, y * f, p * f); n += amp; f *= 2; amp *= 0.5; }
  return v / n;
}

function tex(c, { repeat = true, srgb = true } = {}) {
  const t = new THREE.CanvasTexture(c);
  if (repeat) t.wrapS = t.wrapT = THREE.RepeatWrapping;
  if (srgb) t.colorSpace = THREE.SRGBColorSpace;
  t.anisotropy = 8;
  t.needsUpdate = true;
  return t;
}

function normalFromHeight(hf, size, strength) {
  const c = canvas(size, size), x = c.getContext('2d');
  const img = x.createImageData(size, size);
  const at = (i, j) => hf[((j + size) % size) * size + ((i + size) % size)];
  for (let j = 0; j < size; j++) for (let i = 0; i < size; i++) {
    const dx = (at(i + 1, j) - at(i - 1, j)) * strength;
    const dy = (at(i, j + 1) - at(i, j - 1)) * strength;
    const l = Math.hypot(dx, dy, 1);
    const k = (j * size + i) * 4;
    img.data[k] = (-dx / l * 0.5 + 0.5) * 255;
    img.data[k + 1] = (dy / l * 0.5 + 0.5) * 255;
    img.data[k + 2] = (1 / l * 0.5 + 0.5) * 255;
    img.data[k + 3] = 255;
  }
  x.putImageData(img, 0, 0);
  return tex(c, { srgb: false });
}

const cache = {};
function cached(key, fn) { return cache[key] || (cache[key] = fn()); }

/** Deniz dalgaları için normal haritası */
export const waterNormals = () => cached('waterN', () => {
  const S = 256, hf = new Float32Array(S * S);
  for (let j = 0; j < S; j++) for (let i = 0; i < S; i++) {
    const u = i / S, v = j / S;
    hf[j * S + i] = tfbm(u * 8, v * 8, 8, 5) + Math.sin((u + tfbm(u * 4, v * 4, 4, 2) * 0.3) * Math.PI * 2 * 6) * 0.08;
  }
  return normalFromHeight(hf, S, 6);
});

/** Kiremit çatı */
export const roofTex = () => cached('roof', () => {
  const c = canvas(128, 128), x = c.getContext('2d');
  x.fillStyle = '#a9502d'; x.fillRect(0, 0, 128, 128);
  for (let r = 0; r < 8; r++) for (let k = 0; k < 9; k++) {
    const off = (r % 2) * 8;
    x.fillStyle = `hsl(${12 + Math.random() * 8},${50 + Math.random() * 12}%,${38 + Math.random() * 14}%)`;
    x.beginPath(); x.ellipse(k * 16 + off - 8, r * 16 + 10, 8, 9, 0, 0, Math.PI); x.fill();
    x.fillStyle = 'rgba(0,0,0,0.25)'; x.fillRect(k * 16 + off - 16, r * 16 + 15, 16, 1.5);
  }
  return tex(c);
});

/** Bizans duvarı: taş sıraları ve tuğla bantlar */
export const byzWallTex = () => cached('byzwall', () => {
  const c = canvas(256, 256), x = c.getContext('2d');
  x.fillStyle = '#cbbd9c'; x.fillRect(0, 0, 256, 256);
  let y = 0, row = 0;
  while (y < 256) {
    const brick = row % 6 >= 4, h = brick ? 6 : 14, w = brick ? 18 : 28;
    for (let px = -(row % 2) * w / 2; px < 256; px += w) {
      const l = brick ? 34 + Math.random() * 8 : 66 + Math.random() * 12;
      x.fillStyle = brick ? `hsl(12,45%,${l}%)` : `hsl(40,${18 + Math.random() * 10}%,${l}%)`;
      x.fillRect(px + 1, y + 1, w - 2, h - 2);
    }
    y += h; row++;
  }
  return tex(c);
});

/** Kesme taş */
export const ashlarTex = () => cached('ashlar', () => {
  const c = canvas(256, 256), x = c.getContext('2d');
  x.fillStyle = '#b8ad95'; x.fillRect(0, 0, 256, 256);
  for (let r = 0; r < 16; r++) for (let px = -(r % 2) * 16; px < 256; px += 32) {
    x.fillStyle = `hsl(42,${14 + Math.random() * 8}%,${82 + Math.random() * 8}%)`;
    x.fillRect(px + 1, r * 16 + 1, 30, 14);
  }
  return tex(c);
});

/** Sıva */
export const plasterTex = () => cached('plaster', () => {
  const S = 128, c = canvas(S, S), x = c.getContext('2d');
  const img = x.createImageData(S, S);
  for (let j = 0; j < S; j++) for (let i = 0; i < S; i++) {
    const n = tfbm(i / S * 6, j / S * 6, 6, 4), k = (j * S + i) * 4, v = 215 + n * 40;
    img.data[k] = v; img.data[k + 1] = v * 0.97; img.data[k + 2] = v * 0.9; img.data[k + 3] = 255;
  }
  x.putImageData(img, 0, 0);
  x.fillStyle = 'rgba(80,50,30,0.55)'; x.fillRect(0, 60, S, 5); x.fillRect(0, 0, S, 3);
  return tex(c);
});

/** Çizgili yelken */
export const sailTex = (stripe = '#b22222') => cached('sail' + stripe, () => {
  const c = canvas(128, 128), x = c.getContext('2d');
  x.fillStyle = '#efe4c8'; x.fillRect(0, 0, 128, 128);
  x.fillStyle = stripe;
  for (let i = 0; i < 128; i += 32) x.fillRect(i, 0, 14, 128);
  return tex(c, { repeat: false });
});

/** Yumuşak bulut */
export const cloudTex = () => cached('cloud', () => {
  const S = 256, c = canvas(S, S), x = c.getContext('2d');
  for (let i = 0; i < 30; i++) {
    const cx = S / 2 + (Math.random() - 0.5) * S * 0.55, cy = S / 2 + (Math.random() - 0.5) * S * 0.22;
    const r = S * (0.1 + Math.random() * 0.14);
    const g = x.createRadialGradient(cx, cy, 0, cx, cy, r);
    g.addColorStop(0, 'rgba(255,255,255,0.5)'); g.addColorStop(1, 'rgba(255,255,255,0)');
    x.fillStyle = g; x.fillRect(0, 0, S, S);
  }
  // alt kısmı hafif gölgeli
  const sh = x.createLinearGradient(0, S * 0.4, 0, S * 0.75);
  sh.addColorStop(0, 'rgba(0,0,0,0)'); sh.addColorStop(1, 'rgba(120,130,150,0.25)');
  x.globalCompositeOperation = 'source-atop'; x.fillStyle = sh; x.fillRect(0, 0, S, S);
  return tex(c, { repeat: false });
});

/** Toz / duman parçacığı */
export const softDot = () => cached('dot', () => {
  const c = canvas(64, 64), x = c.getContext('2d');
  const g = x.createRadialGradient(32, 32, 0, 32, 32, 32);
  g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(1, 'rgba(255,255,255,0)');
  x.fillStyle = g; x.fillRect(0, 0, 64, 64);
  return tex(c, { repeat: false });
});

/** Seçim halkası */
export const ringTex = () => cached('ring', () => {
  const S = 256, c = canvas(S, S), x = c.getContext('2d');
  x.translate(S / 2, S / 2);
  const g = x.createRadialGradient(0, 0, S * 0.3, 0, 0, S * 0.5);
  g.addColorStop(0, 'rgba(255,215,110,0)');
  g.addColorStop(0.72, 'rgba(255,215,110,0.5)');
  g.addColorStop(0.82, 'rgba(255,240,190,1)');
  g.addColorStop(1, 'rgba(255,215,110,0)');
  x.fillStyle = g; x.beginPath(); x.arc(0, 0, S / 2, 0, Math.PI * 2); x.fill();
  x.strokeStyle = 'rgba(255,230,150,0.9)'; x.lineWidth = 3;
  for (let i = 0; i < 24; i++) {
    x.rotate(Math.PI * 2 / 24);
    x.beginPath(); x.moveTo(S * 0.33, 0); x.lineTo(S * 0.37, 0); x.stroke();
  }
  return tex(c, { repeat: false });
});

// ---- Bayraklar ----
function star(ctx, cx, cy, R, r) {
  ctx.beginPath();
  for (let i = 0; i < 10; i++) {
    const rad = i % 2 ? r : R, a = (i / 10) * Math.PI * 2 - Math.PI / 2;
    ctx.lineTo(cx + Math.cos(a) * rad, cy + Math.sin(a) * rad);
  }
  ctx.closePath(); ctx.fill();
}

export function drawFlag(x, stateId, W = 128, H = 80) {
  const color = STATES[stateId]?.color || '#888';
  x.save(); x.scale(W / 128, H / 80);
  x.fillStyle = color; x.fillRect(0, 0, 128, 80);
  if (stateId === 'osmanli') {
    x.fillStyle = '#fff'; x.beginPath(); x.arc(54, 40, 22, 0, Math.PI * 2); x.fill();
    x.fillStyle = color; x.beginPath(); x.arc(61, 40, 18, 0, Math.PI * 2); x.fill();
    x.fillStyle = '#fff'; star(x, 84, 40, 9, 4);
  } else if (stateId === 'bizans') {
    x.fillStyle = '#e8c547'; x.fillRect(58, 6, 12, 68); x.fillRect(28, 32, 72, 12);
  } else if (stateId === 'trabzon') {
    x.fillStyle = '#e8c547'; x.beginPath(); x.moveTo(64, 10); x.lineTo(90, 40); x.lineTo(64, 70); x.lineTo(38, 40); x.fill();
  } else if (stateId === 'ceneviz') {
    x.fillStyle = '#fff'; x.fillRect(0, 0, 128, 80);
    x.fillStyle = '#c0392b'; x.fillRect(54, 0, 20, 80); x.fillRect(0, 30, 128, 20);
  } else if (stateId === 'venedik') {
    x.fillStyle = '#f4d03f'; x.beginPath(); x.arc(64, 40, 20, 0, Math.PI * 2); x.fill();
    x.fillStyle = color; x.beginPath(); x.arc(64, 40, 12, 0, Math.PI * 2); x.fill();
  } else if (stateId === 'macar') {
    for (let i = 0; i < 8; i++) { x.fillStyle = i % 2 ? '#c0392b' : '#fff'; x.fillRect(0, i * 10, 64, 10); }
    x.fillStyle = '#fff'; x.fillRect(88, 14, 8, 52); x.fillRect(76, 26, 32, 7); x.fillRect(80, 42, 24, 7);
  } else if (stateId === 'sirp') {
    x.fillStyle = '#c0392b'; x.fillRect(0, 0, 128, 80);
    x.fillStyle = '#fff'; x.fillRect(58, 8, 12, 64); x.fillRect(28, 34, 72, 12);
  } else if (stateId === 'karaman') {
    x.fillStyle = '#f4d03f'; x.beginPath(); x.arc(64, 40, 18, 0, Math.PI * 2); x.fill();
    x.fillStyle = color; x.beginPath(); x.arc(70, 40, 15, 0, Math.PI * 2); x.fill();
  } else if (stateId === 'arnavut') {
    x.fillStyle = '#c0392b'; x.fillRect(0, 0, 128, 80);
    x.fillStyle = '#111'; x.beginPath(); x.moveTo(64, 14); x.lineTo(84, 40); x.lineTo(64, 66); x.lineTo(44, 40); x.fill();
  } else if (stateId === 'rodos') {
    x.fillStyle = '#922b21'; x.fillRect(0, 0, 128, 80);
    x.fillStyle = '#f5f5f5'; x.fillRect(58, 12, 12, 56); x.fillRect(36, 34, 56, 12);
  }
  x.restore();
}

export function flagTexture(stateId) {
  return cached('flag_' + stateId, () => {
    const c = canvas(128, 80);
    drawFlag(c.getContext('2d'), stateId);
    return tex(c, { repeat: false });
  });
}

export function flagDataURL(stateId) {
  return cached('flagurl_' + stateId, () => {
    const c = canvas(48, 30);
    drawFlag(c.getContext('2d'), stateId, 48, 30);
    return c.toDataURL();
  });
}
