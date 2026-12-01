// ============================================================
//  Modeller
//  Şu an tüm modeller prosedürel (kod ile) üretilen yer tutuculardır.
//  İleride assets/models/ klasörüne .glb dosyaları eklendiğinde
//  MODEL_FILES tablosuna yolu yazmak yeterli: otomatik yüklenir.
// ============================================================
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { STATES } from './data.js';

// Örn: konstantiniyye: 'assets/models/konstantiniyye.glb'
export const MODEL_FILES = {
  konstantiniyye: null,
  islambol: null,
  edirne: null,
  city_ottoman: null,
  city_christian: null,
  army: null,
  ship: null,
};

const gltfCache = {};
const loader = new GLTFLoader();

/** Kayıtlı .glb modellerini önceden yükler (yoksa sessizce geçer). */
export async function preloadModels() {
  const entries = Object.entries(MODEL_FILES).filter(([, url]) => url);
  await Promise.all(entries.map(([key, url]) => new Promise((resolve) => {
    loader.load(url, (g) => { gltfCache[key] = g.scene; resolve(); }, undefined, (e) => {
      console.warn('Model yüklenemedi:', url, e); resolve();
    });
  })));
}
function fromGLTF(key) {
  const src = gltfCache[key];
  if (!src) return null;
  const clone = src.clone(true);
  clone.traverse((o) => { if (o.isMesh) { o.castShadow = true; o.receiveShadow = true; } });
  return clone;
}

// ---- Malzemeler ----
const mat = (color, opts = {}) => new THREE.MeshStandardMaterial({ color, roughness: 0.85, metalness: 0.0, flatShading: true, ...opts });
const M = {
  stone: mat('#d9cfb8'),
  stoneDark: mat('#a99f88'),
  wall: mat('#c2b59b'),
  roofRed: mat('#a84a32'),
  roofTile: mat('#b8653f'),
  lead: mat('#8b97a0', { metalness: 0.3, roughness: 0.5 }),
  gold: mat('#d4af37', { metalness: 0.6, roughness: 0.35 }),
  white: mat('#f2eee4'),
  wood: mat('#6e4b2a'),
  sail: mat('#f3ead2'),
  hull: mat('#5a3a1e'),
  skin: mat('#e0b48c'),
};

function mesh(geo, material, x = 0, y = 0, z = 0) {
  const m = new THREE.Mesh(geo, material);
  m.position.set(x, y, z);
  m.castShadow = true;
  m.receiveShadow = true;
  return m;
}

// Tekrarlanabilir rastgele sayı
function rng(seed) {
  let s = seed;
  return () => { s = (s * 16807) % 2147483647; return (s - 1) / 2147483646; };
}

// ---- Yapı taşları ----
function house(r, palette) {
  const g = new THREE.Group();
  const w = 0.35 + r() * 0.3, d = 0.35 + r() * 0.3, h = 0.3 + r() * 0.35;
  g.add(mesh(new THREE.BoxGeometry(w, h, d), palette.wall, 0, h / 2, 0));
  const roof = mesh(new THREE.ConeGeometry(Math.max(w, d) * 0.78, 0.28, 4), palette.roof, 0, h + 0.14, 0);
  roof.rotation.y = Math.PI / 4;
  g.add(roof);
  return g;
}

function dome(radius, material) {
  return mesh(new THREE.SphereGeometry(radius, 20, 10, 0, Math.PI * 2, 0, Math.PI / 2), material);
}

export function minaret(height = 2.2) {
  const g = new THREE.Group();
  g.add(mesh(new THREE.CylinderGeometry(0.08, 0.1, height, 10), M.white, 0, height / 2, 0));
  g.add(mesh(new THREE.CylinderGeometry(0.14, 0.14, 0.05, 10), M.white, 0, height * 0.78, 0));
  g.add(mesh(new THREE.ConeGeometry(0.1, 0.45, 10), M.lead, 0, height + 0.22, 0));
  return g;
}

function mosque(scale = 1, minarets = 2) {
  const g = new THREE.Group();
  g.add(mesh(new THREE.BoxGeometry(1.2, 0.5, 1.2), M.white, 0, 0.25, 0));
  const d = dome(0.55, M.lead); d.position.y = 0.5; g.add(d);
  const pos = [[0.75, 0.75], [-0.75, 0.75], [0.75, -0.75], [-0.75, -0.75]];
  for (let i = 0; i < minarets; i++) { const m = minaret(1.8); m.position.set(pos[i][0], 0, pos[i][1]); g.add(m); }
  g.scale.setScalar(scale);
  return g;
}

function church(scale = 1) {
  const g = new THREE.Group();
  g.add(mesh(new THREE.BoxGeometry(1.0, 0.6, 1.4), M.stone, 0, 0.3, 0));
  const d = dome(0.38, M.roofTile); d.position.y = 0.6; g.add(d);
  g.add(mesh(new THREE.BoxGeometry(0.06, 0.4, 0.06), M.gold, 0, 1.15, 0));
  g.add(mesh(new THREE.BoxGeometry(0.25, 0.06, 0.06), M.gold, 0, 1.2, 0));
  g.scale.setScalar(scale);
  return g;
}

function tower(h = 1, r = 0.28, material = M.stoneDark) {
  const g = new THREE.Group();
  g.add(mesh(new THREE.CylinderGeometry(r, r * 1.1, h, 8), material, 0, h / 2, 0));
  g.add(mesh(new THREE.CylinderGeometry(r * 1.2, r * 1.2, 0.12, 8), material, 0, h + 0.06, 0));
  return g;
}

/** Dairesel sur halkası (kulelerle) */
function wallRing(radius, height, towers, material = M.wall) {
  const g = new THREE.Group();
  for (let i = 0; i < towers; i++) {
    const a0 = (i / towers) * Math.PI * 2, a1 = ((i + 1) / towers) * Math.PI * 2;
    const x0 = Math.cos(a0) * radius, z0 = Math.sin(a0) * radius;
    const x1 = Math.cos(a1) * radius, z1 = Math.sin(a1) * radius;
    const len = Math.hypot(x1 - x0, z1 - z0);
    const seg = mesh(new THREE.BoxGeometry(len, height, 0.18), material, (x0 + x1) / 2, height / 2, (z0 + z1) / 2);
    seg.rotation.y = -Math.atan2(z1 - z0, x1 - x0);
    g.add(seg);
    const t = tower(height * 1.45, 0.22, M.stoneDark);
    t.position.set(x0, 0, z0);
    g.add(t);
  }
  return g;
}

// ---- Bayraklar ----
const flagTextures = {};
function flagTexture(stateId) {
  if (flagTextures[stateId]) return flagTextures[stateId];
  const c = document.createElement('canvas');
  c.width = 128; c.height = 80;
  const x = c.getContext('2d');
  const color = STATES[stateId]?.color || '#888';
  x.fillStyle = color; x.fillRect(0, 0, 128, 80);
  if (stateId === 'osmanli') {
    x.fillStyle = '#fff';
    x.beginPath(); x.arc(56, 40, 22, 0, Math.PI * 2); x.fill();
    x.fillStyle = color;
    x.beginPath(); x.arc(63, 40, 18, 0, Math.PI * 2); x.fill();
    x.fillStyle = '#fff';
    star(x, 84, 40, 9, 4);
  } else if (stateId === 'bizans' || stateId === 'trabzon') {
    x.fillStyle = '#e8c547';
    x.fillRect(58, 8, 12, 64); x.fillRect(30, 34, 68, 12);
  } else if (stateId === 'ceneviz') {
    x.fillStyle = '#fff'; x.fillRect(0, 0, 128, 80);
    x.fillStyle = '#c0392b'; x.fillRect(54, 0, 20, 80); x.fillRect(0, 30, 128, 20);
  } else if (stateId === 'venedik') {
    x.fillStyle = '#f4d03f'; x.beginPath(); x.arc(64, 40, 18, 0, Math.PI * 2); x.fill();
  } else {
    x.fillStyle = 'rgba(255,255,255,0.85)'; x.fillRect(0, 54, 128, 10);
  }
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  flagTextures[stateId] = tex;
  return tex;
}
function star(ctx, cx, cy, R, r) {
  ctx.beginPath();
  for (let i = 0; i < 10; i++) {
    const rad = i % 2 ? r : R;
    const a = (i / 10) * Math.PI * 2 - Math.PI / 2;
    ctx.lineTo(cx + Math.cos(a) * rad, cy + Math.sin(a) * rad);
  }
  ctx.closePath(); ctx.fill();
}

export function flag(stateId, poleH = 2) {
  const g = new THREE.Group();
  g.add(mesh(new THREE.CylinderGeometry(0.035, 0.035, poleH, 6), M.wood, 0, poleH / 2, 0));
  const geo = new THREE.PlaneGeometry(0.9, 0.56, 8, 1);
  geo.translate(0.45, 0, 0);
  const cloth = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({ map: flagTexture(stateId), side: THREE.DoubleSide, roughness: 0.9 }));
  cloth.position.y = poleH - 0.3;
  cloth.castShadow = true;
  cloth.userData.wave = true;
  cloth.userData.base = geo.attributes.position.array.slice();
  g.add(cloth);
  return g;
}

/** Bayrak dalgalanması (her karede çağrılır) */
export function waveFlags(root, t) {
  root.traverse((o) => {
    if (!o.userData.wave) return;
    const pos = o.geometry.attributes.position;
    const base = o.userData.base;
    for (let i = 0; i < pos.count; i++) {
      const bx = base[i * 3];
      pos.array[i * 3 + 2] = Math.sin(bx * 6 - t * 5 + o.id) * 0.08 * bx;
    }
    pos.needsUpdate = true;
  });
}

// ---- Şehirler ----
function scatterHouses(g, r, count, rMin, rMax, palette) {
  for (let i = 0; i < count; i++) {
    const a = r() * Math.PI * 2;
    const d = rMin + Math.sqrt(r()) * (rMax - rMin);
    const h = house(r, palette);
    h.position.set(Math.cos(a) * d, 0, Math.sin(a) * d);
    h.rotation.y = r() * Math.PI;
    g.add(h);
  }
}

function buildKonstantiniyye(muslim) {
  const custom = fromGLTF(muslim ? 'islambol' : 'konstantiniyye');
  if (custom) return custom;
  const g = new THREE.Group();
  const r = rng(1453);
  // Theodosius surları (çift halka)
  g.add(wallRing(4.6, 0.75, 22));
  g.add(wallRing(4.0, 0.55, 18, M.stone));
  // Ayasofya
  const ayasofya = new THREE.Group();
  ayasofya.add(mesh(new THREE.BoxGeometry(2.2, 0.9, 2.0), muslim ? M.white : M.stone, 0, 0.45, 0));
  const big = dome(0.95, M.lead); big.position.y = 0.9; ayasofya.add(big);
  const half1 = dome(0.6, M.lead); half1.position.set(0.9, 0.7, 0); ayasofya.add(half1);
  const half2 = dome(0.6, M.lead); half2.position.set(-0.9, 0.7, 0); ayasofya.add(half2);
  if (muslim) {
    [[1.2, 1.1], [-1.2, 1.1], [1.2, -1.1], [-1.2, -1.1]].forEach(([x, z]) => {
      const m = minaret(2.6); m.position.set(x, 0, z); ayasofya.add(m);
    });
    const crescent = mesh(new THREE.TorusGeometry(0.12, 0.03, 6, 12, Math.PI * 1.4), M.gold, 0, 2.05, 0);
    ayasofya.add(crescent);
  } else {
    ayasofya.add(mesh(new THREE.BoxGeometry(0.06, 0.45, 0.06), M.gold, 0, 2.05, 0));
    ayasofya.add(mesh(new THREE.BoxGeometry(0.28, 0.06, 0.06), M.gold, 0, 2.12, 0));
  }
  ayasofya.position.set(0.8, 0, 0.6);
  g.add(ayasofya);
  // Saray / hipodrom
  const palace = mesh(new THREE.BoxGeometry(1.4, 0.5, 0.8), M.stoneDark, -1.2, 0.25, 1.6);
  g.add(palace);
  g.add(mesh(new THREE.BoxGeometry(0.5, 0.06, 2.6), M.stone, -1.6, 0.03, -0.6));
  const palette = muslim ? { wall: M.white, roof: M.roofTile } : { wall: M.stone, roof: M.roofRed };
  scatterHouses(g, r, 46, 1.6, 3.7, palette);
  if (muslim) {
    const m2 = mosque(0.8, 2); m2.position.set(-1.6, 0, -1.8); g.add(m2);
  }
  return g;
}

function buildEdirne() {
  const custom = fromGLTF('edirne');
  if (custom) return custom;
  const g = new THREE.Group();
  const r = rng(1361);
  const m = mosque(1.3, 4); m.position.set(0.3, 0, 0.2); g.add(m);
  // Saray
  const s = new THREE.Group();
  s.add(mesh(new THREE.BoxGeometry(1.6, 0.45, 1.0), M.white, 0, 0.225, 0));
  s.add(mesh(new THREE.BoxGeometry(1.7, 0.08, 1.1), M.roofTile, 0, 0.5, 0));
  const t = tower(1.0, 0.18, M.white); t.position.set(0.7, 0, 0.4); s.add(t);
  s.position.set(-1.6, 0, -1.0);
  g.add(s);
  scatterHouses(g, r, 30, 1.4, 3.3, { wall: M.white, roof: M.roofTile });
  return g;
}

function buildCity(city) {
  const ottoman = city.owner === 'osmanli';
  const custom = fromGLTF(ottoman ? 'city_ottoman' : 'city_christian');
  if (custom) return custom;
  const g = new THREE.Group();
  const r = rng(Math.abs(Math.round(city.id.length * 977 + city.pos[0] * 13 + city.pos[1] * 7)) + 11);
  const palette = ottoman ? { wall: M.white, roof: M.roofTile } : { wall: M.stone, roof: M.roofRed };
  if (city.walls >= 2) g.add(wallRing(2.7, 0.45, 12));
  const keep = tower(1.0, 0.35); keep.position.set(-0.6, 0, -0.4); g.add(keep);
  if (ottoman) { const m = mosque(0.75, 1); m.position.set(0.6, 0, 0.4); g.add(m); }
  else { const c = church(0.8); c.position.set(0.6, 0, 0.4); g.add(c); }
  scatterHouses(g, r, 16, 1.0, 2.3, palette);
  return g;
}

/** Bir şehrin tüm görsel grubunu üretir */
export function buildCityModel(city) {
  const g = new THREE.Group();
  let body;
  if (city.id === 'konstantiniyye') body = buildKonstantiniyye(city.owner === 'osmanli');
  else if (city.id === 'edirne' && city.owner === 'osmanli') body = buildEdirne();
  else body = buildCity(city);
  g.add(body);
  const f = flag(city.owner, city.type === 'great' ? 3.2 : 2.4);
  f.position.set(city.type === 'great' ? -0.2 : 0, 0, city.type === 'great' ? -0.4 : -1.2);
  g.add(f);
  return g;
}

// ---- Ordu ----
export function buildArmy(stateId) {
  const custom = fromGLTF('army');
  if (custom) return custom;
  const g = new THREE.Group();
  const color = STATES[stateId]?.color || '#999';
  const cloth = mat(color);
  const spots = [[0, 0], [0.45, 0.2], [-0.45, 0.2], [0.25, -0.35], [-0.25, -0.35], [0, 0.55], [0.6, -0.2], [-0.6, -0.2]];
  spots.forEach(([x, z]) => {
    const s = new THREE.Group();
    s.add(mesh(new THREE.CylinderGeometry(0.1, 0.13, 0.4, 6), cloth, 0, 0.2, 0));
    s.add(mesh(new THREE.SphereGeometry(0.09, 8, 6), M.skin, 0, 0.48, 0));
    s.add(mesh(new THREE.CylinderGeometry(0.11, 0.11, 0.06, 8), M.white, 0, 0.56, 0)); // börk/sarık
    s.add(mesh(new THREE.CylinderGeometry(0.012, 0.012, 0.8, 4), M.wood, 0.14, 0.4, 0));
    s.position.set(x, 0, z);
    g.add(s);
  });
  const f = flag(stateId, 1.4); f.scale.setScalar(0.8); f.position.set(0, 0, 0.1); g.add(f);
  g.scale.setScalar(1.6);
  return g;
}

// ---- Gemi ----
export function buildShip(stateId = 'osmanli') {
  const custom = fromGLTF('ship');
  if (custom) return custom;
  const g = new THREE.Group();
  const hull = mesh(new THREE.BoxGeometry(1.6, 0.28, 0.45), M.hull, 0, 0.1, 0);
  g.add(hull);
  const bow = mesh(new THREE.ConeGeometry(0.22, 0.5, 4), M.hull, 1.0, 0.1, 0);
  bow.rotation.z = -Math.PI / 2; bow.rotation.x = Math.PI / 4; g.add(bow);
  g.add(mesh(new THREE.CylinderGeometry(0.03, 0.03, 1.3, 6), M.wood, 0, 0.8, 0));
  const sail = mesh(new THREE.PlaneGeometry(0.9, 0.7), new THREE.MeshStandardMaterial({ color: '#f3ead2', side: THREE.DoubleSide, flatShading: true }), 0, 0.85, 0);
  sail.rotation.y = Math.PI / 2;
  g.add(sail);
  const f = flag(stateId, 0.5); f.scale.setScalar(0.5); f.position.set(0, 1.4, 0); g.add(f);
  return g;
}
