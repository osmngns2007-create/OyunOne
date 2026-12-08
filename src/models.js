// ============================================================
//  Modeller: detaylı prosedürel mimari (architecture.js) +
//  custom .glb yükleme desteği (assets/models/)
// ============================================================
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { STATES } from './data.js';
import { flagTexture, sailTex } from './textures.js';
import { buildCityArchitecture, buildRumeliHisari, buildAnadoluHisari } from './architecture.js';

export { buildRumeliHisari, buildAnadoluHisari };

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

const mat = (color, opts = {}) => new THREE.MeshStandardMaterial({ color, roughness: 0.85, metalness: 0.0, flatShading: true, ...opts });
const M = {
  wood: mat('#6e4b2a'),
  hull: mat('#5a3a1e'),
  skin: mat('#e0b48c'),
  white: mat('#f2eee4'),
};

function mesh(geo, material, x = 0, y = 0, z = 0) {
  const m = new THREE.Mesh(geo, material);
  m.position.set(x, y, z);
  m.castShadow = true;
  m.receiveShadow = true;
  return m;
}

// ---- Bayraklar ----
const waveList = [];
export function flag(stateId, poleH = 2) {
  const g = new THREE.Group();
  g.add(mesh(new THREE.CylinderGeometry(0.032, 0.036, poleH, 5), M.wood, 0, poleH / 2, 0));
  const geo = new THREE.PlaneGeometry(0.86, 0.54, 4, 1);
  geo.translate(0.43, 0, 0);
  const cloth = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({
    map: flagTexture(stateId), side: THREE.DoubleSide, roughness: 0.88,
  }));
  cloth.position.y = poleH - 0.28;
  cloth.castShadow = false;
  cloth.userData.wave = true;
  cloth.userData.base = geo.attributes.position.array.slice();
  waveList.push(cloth);
  g.add(cloth);
  return g;
}

/** Bayrak dalgalanması (scene.traverse olmadan doğrudan önbellekten) */
let _waveTick = 0;
export function waveFlags(root, t) {
  if ((_waveTick++ & 1) !== 0) return;
  for (let k = waveList.length - 1; k >= 0; k--) {
    const o = waveList[k];
    if (!o.parent) { waveList.splice(k, 1); continue; }
    const pos = o.geometry.attributes.position;
    const base = o.userData.base;
    for (let i = 0; i < pos.count; i++) {
      const bx = base[i * 3];
      pos.array[i * 3 + 2] = Math.sin(bx * 6 - t * 5 + o.id) * 0.08 * bx;
    }
    pos.needsUpdate = true;
  }
}

/** Bir şehrin tüm görsel grubunu üretir */
export function buildCityModel(city) {
  const g = new THREE.Group();
  let custom = null;
  if (city.id === 'konstantiniyye') custom = fromGLTF(city.owner === 'osmanli' ? 'islambol' : 'konstantiniyye');
  else if (city.id === 'edirne' && city.owner === 'osmanli') custom = fromGLTF('edirne');
  else custom = fromGLTF(city.owner === 'osmanli' ? 'city_ottoman' : 'city_christian');

  if (custom) {
    g.add(custom);
    const f = flag(city.owner, city.type === 'great' ? 3.2 : 2.2);
    f.position.set(0, 0, -1.0);
    g.add(f);
    return g;
  }

  const { group, flags } = buildCityArchitecture(city);
  // Gerçek coğrafi ölçekle uyumlu zarif boyutlandırma
  const scale = city.type === 'great' ? 0.88 : city.type === 'capital' ? 0.85 : 0.82;
  group.scale.setScalar(scale);
  g.add(group);

  for (const fp of flags) {
    const f = flag(city.owner, fp.pole ? 2.2 : 1.25);
    f.scale.setScalar((fp.s || 1) * scale);
    f.position.set(fp.x * scale, fp.y * scale, fp.z * scale);
    g.add(f);
  }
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
    s.add(mesh(new THREE.CylinderGeometry(0.11, 0.11, 0.06, 8), M.white, 0, 0.56, 0));
    s.add(mesh(new THREE.CylinderGeometry(0.012, 0.012, 0.8, 4), M.wood, 0.14, 0.4, 0));
    s.position.set(x, 0, z);
    g.add(s);
  });
  const f = flag(stateId, 1.4);
  f.scale.setScalar(0.8);
  f.position.set(0, 0, 0.1);
  g.add(f);
  g.scale.setScalar(1.45);
  return g;
}

// ---- Kadırga ----
export function buildShip(stateId = 'osmanli') {
  const custom = fromGLTF('ship');
  if (custom) return custom;
  const g = new THREE.Group();
  const stripe = STATES[stateId]?.color || '#b8252a';
  g.add(mesh(new THREE.BoxGeometry(1.5, 0.26, 0.42), M.hull, 0, 0.1, 0));
  const bow = mesh(new THREE.ConeGeometry(0.21, 0.52, 4), M.hull, 0.96, 0.1, 0);
  bow.rotation.z = -Math.PI / 2;
  bow.rotation.x = Math.PI / 4;
  g.add(bow);
  g.add(mesh(new THREE.CylinderGeometry(0.03, 0.035, 1.35, 6), M.wood, 0, 0.78, 0));
  const sail = mesh(
    new THREE.PlaneGeometry(0.92, 0.72),
    new THREE.MeshStandardMaterial({ map: sailTex(stripe), side: THREE.DoubleSide, roughness: 0.88 }),
    0, 0.86, 0,
  );
  sail.rotation.y = Math.PI / 2;
  g.add(sail);
  const f = flag(stateId, 0.55);
  f.scale.setScalar(0.5);
  f.position.set(0, 1.38, 0);
  g.add(f);
  return g;
}
