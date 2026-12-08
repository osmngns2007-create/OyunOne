// ============================================================
//  Bitki örtüsü: gerçekçi Akdeniz ve Balkan ormanları
//  Ovalar açık ve ferah kalır; ağaçlar yamaçlara, eteklere ve
//  zeytinliklere doğal ölçekte yerleşir.
// ============================================================
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { CITIES } from './data.js';
import { MAP_W, MAP_H, sampleHeight, samplePlain, slopeAt, forestMask, noise } from './terrain.js';

function prep(geo, color, tx = 0, ty = 0, tz = 0, jitter = 0) {
  let g = geo.index ? geo.toNonIndexed() : geo;
  g.deleteAttribute('uv');
  g.translate(tx, ty, tz);
  if (jitter) {
    const p = g.attributes.position;
    for (let i = 0; i < p.count; i++) {
      const x = p.getX(i), y = p.getY(i), z = p.getZ(i);
      const k = 1 + Math.sin(x * 23.1 + y * 17.3 + z * 11.7) * jitter;
      p.setXYZ(i, x * k, y + (k - 1) * 0.08, z * k);
    }
  }
  g.computeVertexNormals();
  const c = new THREE.Color(color);
  const col = new Float32Array(g.attributes.position.count * 3);
  for (let i = 0; i < col.length; i += 3) { col[i] = c.r; col[i + 1] = c.g; col[i + 2] = c.b; }
  g.setAttribute('color', new THREE.BufferAttribute(col, 3));
  return g;
}

const TRUNK = '#4f3824';
function geoConifer() {
  return mergeGeometries([
    prep(new THREE.CylinderGeometry(0.035, 0.055, 0.28, 5), TRUNK, 0, 0.14, 0),
    prep(new THREE.ConeGeometry(0.30, 0.56, 7), '#2c4a22', 0, 0.50, 0, 0.06),
    prep(new THREE.ConeGeometry(0.23, 0.46, 7), '#355628', 0, 0.78, 0, 0.06),
    prep(new THREE.ConeGeometry(0.14, 0.34, 7), '#3f632e', 0, 1.02, 0),
  ]);
}
function geoBroadleaf() {
  return mergeGeometries([
    prep(new THREE.CylinderGeometry(0.035, 0.055, 0.36, 5), TRUNK, 0, 0.18, 0),
    prep(new THREE.IcosahedronGeometry(0.32, 1), '#456b29', 0, 0.56, 0, 0.12),
    prep(new THREE.IcosahedronGeometry(0.20, 0), '#527a30', 0.14, 0.74, 0.04, 0.1),
  ]);
}
function geoOlive() {
  const crown = new THREE.IcosahedronGeometry(0.26, 1); crown.scale(1.05, 0.58, 1.05);
  return mergeGeometries([
    prep(new THREE.CylinderGeometry(0.03, 0.05, 0.24, 5), '#614f3c', 0, 0.12, 0),
    prep(crown, '#6f7e4d', 0, 0.34, 0, 0.14),
  ]);
}
function geoCypress() {
  const pts = [0, 0.58, 0.95, 0.82, 0.42, 0.02].map((r, i) => new THREE.Vector2(r * 0.11, [0, 0.08, 0.32, 0.68, 0.94, 1.12][i]));
  return mergeGeometries([
    prep(new THREE.CylinderGeometry(0.018, 0.026, 0.10, 5), TRUNK, 0, 0.05, 0),
    prep(new THREE.LatheGeometry(pts, 7), '#223d1e', 0, 0.07, 0),
  ]);
}
function geoRock() {
  return mergeGeometries([prep(new THREE.DodecahedronGeometry(0.26, 0), '#8c867a', 0, 0.08, 0, 0.24)]);
}

function cityDist(x, z) {
  let d = Infinity, cc = null;
  for (const c of CITIES) { const k = Math.hypot(x - c.pos[0], z - c.pos[1]); if (k < d) { d = k; cc = c; } }
  return [d, cc];
}

export function createVegetation({ count = 14000, shadows = true } = {}) {
  const group = new THREE.Group();
  const kinds = {
    conifer: { geo: geoConifer(), list: [] },
    broad: { geo: geoBroadleaf(), list: [] },
    olive: { geo: geoOlive(), list: [] },
    cypress: { geo: geoCypress(), list: [] },
    rock: { geo: geoRock(), list: [] },
  };
  const W = MAP_W - 8, H = MAP_H - 8;
  let placed = 0, tries = 0;
  while (placed < count && tries < count * 14) {
    tries++;
    const x = (Math.random() - 0.5) * W, z = (Math.random() - 0.5) * H;
    const h = sampleHeight(x, z);
    if (h < 0.38 || h > 5.8) continue;
    const [cd, city] = cityDist(x, z);
    if (cd < (city.type === 'great' ? 5.2 : 3.6)) continue;
    const sl = slopeAt(x, z);
    if (sl > 1.35) continue;
    const pl = samplePlain(x, z);
    const fm = forestMask(x, z, h);

    // Ovalarda sadece seyrek zeytinlik ve ağaç kümeleri; dağ eteklerinde sık ormanlar!
    let p = fm * 0.92 + (1 - pl) * 0.04;
    if (pl > 0.35) p = 0.015;
    if (Math.random() > p) {
      if ((h > 3.5 || sl > 0.75) && Math.random() < 0.035) {
        kinds.rock.list.push([x, h, z, 0.45 + Math.random() * 0.9]);
      }
      continue;
    }

    const south = z > 10;
    let kind;
    if (h > 2.4) kind = 'conifer';
    else if (south && h < 1.5 && Math.random() < 0.58) kind = 'olive';
    else if (pl > 0.3 && Math.random() < 0.5) kind = 'olive';
    else kind = Math.random() < 0.38 + (h - 1) * 0.18 ? 'conifer' : 'broad';

    // Doğal ölçek (harita dağlarıyla uyumlu ince ağaçlar)
    const sc = 0.48 + Math.random() * 0.36 + fm * 0.12;
    kinds[kind].list.push([x, h, z, sc]);
    placed++;
  }

  // Şehir çevrelerinde Akdeniz servileri ve zeytinlikler
  for (const c of CITIES) {
    const base = c.type === 'great' ? 5.0 : 3.4;
    for (let i = 0; i < 18; i++) {
      const a = Math.random() * Math.PI * 2, d = base + Math.random() * 2.8;
      const x = c.pos[0] + Math.cos(a) * d, z = c.pos[1] + Math.sin(a) * d;
      const h = sampleHeight(x, z);
      if (h < 0.35 || slopeAt(x, z) > 0.7) continue;
      kinds.cypress.list.push([x, h, z, 0.52 + Math.random() * 0.32]);
    }
  }

  const mat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.92, flatShading: true });
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), s = new THREE.Vector3(), p = new THREE.Vector3(), col = new THREE.Color();
  const e = new THREE.Euler();
  for (const [name, k] of Object.entries(kinds)) {
    if (!k.list.length) continue;
    const im = new THREE.InstancedMesh(k.geo, mat, k.list.length);
    k.list.forEach(([x, h, z, sc], i) => {
      e.set(name === 'rock' ? Math.random() : (Math.random() - 0.5) * 0.1, Math.random() * Math.PI * 2, name === 'rock' ? Math.random() : (Math.random() - 0.5) * 0.1);
      q.setFromEuler(e);
      const sy = name === 'rock' ? sc * (0.45 + Math.random() * 0.45) : sc * (0.9 + Math.random() * 0.25);
      s.set(sc, sy, sc);
      p.set(x, h - 0.03, z);
      m4.compose(p, q, s);
      im.setMatrixAt(i, m4);
      const v = 0.84 + noise(x * 0.3, z * 0.3) * 0.26 + Math.random() * 0.07;
      col.setRGB(v, v * (0.97 + Math.random() * 0.05), v * 0.91);
      im.setColorAt(i, col);
    });
    im.instanceMatrix.needsUpdate = true;
    if (im.instanceColor) im.instanceColor.needsUpdate = true;
    im.castShadow = shadows;
    im.receiveShadow = true;
    im.computeBoundingSphere();
    group.add(im);
  }
  return group;
}
