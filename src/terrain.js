// ============================================================
//  Arazi: stilize Balkanlar – Marmara – Anadolu haritası
//  Denizler basit şekillerin "işaretli mesafe" birleşimiyle tanımlanır.
// ============================================================
import { CITIES } from './data.js';

export const MAP_W = 300;
export const MAP_H = 230;

// ---- Basit değer gürültüsü ----
function hash(x, z) {
  const s = Math.sin(x * 127.1 + z * 311.7) * 43758.5453;
  return s - Math.floor(s);
}
function smooth(t) { return t * t * (3 - 2 * t); }
function noise(x, z) {
  const xi = Math.floor(x), zi = Math.floor(z);
  const xf = x - xi, zf = z - zi;
  const a = hash(xi, zi), b = hash(xi + 1, zi), c = hash(xi, zi + 1), d = hash(xi + 1, zi + 1);
  const u = smooth(xf), v = smooth(zf);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
export function fbm(x, z) {
  let v = 0, amp = 0.5, f = 1;
  for (let i = 0; i < 4; i++) { v += amp * noise(x * f, z * f); f *= 2; amp *= 0.5; }
  return v;
}

// ---- Deniz şekilleri ----
function ellipseSD(x, z, cx, cz, rx, rz) {
  const dx = (x - cx) / rx, dz = (z - cz) / rz;
  return (Math.sqrt(dx * dx + dz * dz) - 1) * Math.min(rx, rz);
}
function segmentSD(x, z, ax, az, bx, bz, w) {
  const px = x - ax, pz = z - az, vx = bx - ax, vz = bz - az;
  const t = Math.max(0, Math.min(1, (px * vx + pz * vz) / (vx * vx + vz * vz)));
  const dx = px - vx * t, dz = pz - vz * t;
  return Math.sqrt(dx * dx + dz * dz) - w;
}
function blackSeaCoast(x) {
  const k = -22;
  if (x > k) return -45 + 5 * Math.sin(x * 0.06);
  return -45 + 5 * Math.sin(k * 0.06) - (k - x) * 2;
}

/** Pozitif = kara, negatif = deniz (yaklaşık dünya birimi) */
export function landSD(x, z) {
  let d = Infinity;
  d = Math.min(d, ellipseSD(x, z, -10, 18, 35, 11));          // Marmara
  d = Math.min(d, segmentSD(x, z, 26, 12, 34, -48, 1.8));      // İstanbul Boğazı
  d = Math.min(d, segmentSD(x, z, 14, 1.5, 27, 1, 1.1));       // Haliç
  d = Math.min(d, segmentSD(x, z, -44, 21, -60, 28, 1.8));     // Çanakkale Boğazı
  d = Math.min(d, ellipseSD(x, z, -62, 62, 22, 42));           // Ege
  d = Math.min(d, ellipseSD(x, z, -88, 32, 10, 10));           // Selanik körfezi
  d = Math.min(d, (z - blackSeaCoast(x)) * 0.8);               // Karadeniz
  d = Math.min(d, x + 142);                                     // Adriyatik
  d = Math.min(d, 97 - z);                                      // Akdeniz
  return d;
}

/** Arazi yüksekliği (deniz seviyesi = 0) */
export function heightAt(x, z) {
  const sd = landSD(x, z);
  let h;
  if (sd < 0) {
    h = Math.max(-4, sd * 0.6) - 0.3;
  } else {
    const coast = Math.min(sd * 0.3, 1);
    // Balkan dağları ve Anadolu yaylası için bölgesel yükselti
    const balkan = Math.exp(-((z + 62) * (z + 62)) / 300) * (x < 10 ? 1 : 0.3) * 5;
    const anatolia = Math.max(0, Math.min(1, (x - 30) / 50)) * Math.max(0, Math.min(1, (z - 10) / 40)) * 3;
    const hills = fbm(x * 0.05, z * 0.05) * 4 + fbm(x * 0.15 + 10, z * 0.15) * 1.2;
    h = 0.4 + coast * (hills + balkan + anatolia);
  }
  // Şehirlerin etrafını düzleştir (adaları da oluşturur)
  for (const c of CITIES) {
    const dx = x - c.pos[0], dz = z - c.pos[1];
    const dist = Math.sqrt(dx * dx + dz * dz);
    const r = c.type === 'great' ? 5 : 4;
    if (dist < r + 3) {
      const t = 1 - smooth(Math.max(0, Math.min(1, (dist - r) / 3)));
      h = h + (1.0 - h) * t;
    }
  }
  return h;
}
