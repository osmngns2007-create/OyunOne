// ============================================================
//  Bitki örtüsü: çam, yaprak döken ağaç, zeytin, servi, kaya
//  InstancedMesh ile binlerce nesne tek çizim çağrısında
// ============================================================
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { CITIES } from './data.js';
import { sampleHeight, slopeAt, forestMask, noise, RIVERS } from './terrain.js';

function prep(geo, color, tx = 0, ty = 0, tz = 0, jitter = 0) {
  let g = geo.index ? geo.toNonIndexed() : geo;
  g.deleteAttribute('uv');
  g.translate(tx, ty, tz);
  if (jitter) {
    const p = g.attributes.position;
    for (let i = 0; i < p.count; i++) {
      const x = p.getX(i), y = p.getY(i), z = p.getZ(i);
      const k = 1 + Math.sin(x * 23.1 + y * 17.3 + z * 11.7) * jitter;
      p.setXYZ(i, x * k, y + (k - 1) * 0.1, z * k);
    }
  }
  g.computeVertexNormals();
  const c = new THREE.Color(color);
  const col = new Float32Array(g.attributes.position.count * 3);
  for (let i = 0; i < col.length; i += 3) { col[i] = c.r; col[i + 1] = c.g; col[i + 2] = c.b; }
  g.setAttribute('color', new THREE.BufferAttribute(col, 3));
  return g;
}

const TRUNK = '#5a3e26';
function geoConifer() {
  return mergeGeometries([
    prep(new THREE.CylinderGeometry(0.04, 0.06, 0.3, 5), TRUNK, 0, 0.15, 0),
    prep(new THREE.ConeGeometry(0.34, 0.62, 7), '#3d5f2c', 0, 0.55, 0, 0.06),
    prep(new THREE.ConeGeometry(0.26, 0.5, 7), '#46692f', 0, 0.85, 0, 0.06),
    prep(new THREE.ConeGeometry(0.16, 0.36, 7), '#4f7434', 0, 1.1, 0),
  ]);
}
function geoBroadleaf() {
  return mergeGeometries([
    prep(new THREE.CylinderGeometry(0.04, 0.06, 0.4, 5), TRUNK, 0, 0.2, 0),
    prep(new THREE.IcosahedronGeometry(0.36, 1), '#5d8a35', 0, 0.62, 0, 0.12),
    prep(new THREE.IcosahedronGeometry(0.22, 0), '#6a9a3c', 0.16, 0.82, 0.05, 0.1),
  ]);
}
function geoOlive() {
  const crown = new THREE.IcosahedronGeometry(0.3, 1); crown.scale(1, 0.6, 1);
  return mergeGeometries([
    prep(new THREE.CylinderGeometry(0.035, 0.06, 0.28, 5), '#6b5640', 0, 0.14, 0),
    prep(crown, '#8a9a62', 0, 0.38, 0, 0.15),
  ]);
}
function geoCypress() {
  const pts = [0, 0.6, 1, 0.85, 0.45, 0.02].map((r, i) => new THREE.Vector2(r * 0.13, [0, 0.1, 0.35, 0.7, 0.95, 1.1][i]));
  return mergeGeometries([
    prep(new THREE.CylinderGeometry(0.02, 0.03, 0.12, 5), TRUNK, 0, 0.06, 0),
    prep(new THREE.LatheGeometry(pts, 7), '#2d4d26', 0, 0.08, 0),
  ]);
}
function geoRock() {
  return mergeGeometries([prep(new THREE.DodecahedronGeometry(0.3, 0), '#8f877a', 0, 0.1, 0, 0.25)]);
}

function cityDist(x, z) {
  let d = Infinity, cc = null;
  for (const c of CITIES) { const k = Math.hypot(x - c.pos[0], z - c.pos[1]); if (k < d) { d = k; cc = c; } }
  return [d, cc];
}
function riverDist(x, z) {
  let d = Infinity;
  for (const r of RIVERS) for (let i = 0; i < r.pts.length - 1; i++) {
    const [ax, az] = r.pts[i], [bx, bz] = r.pts[i + 1];
    const vx = bx - ax, vz = bz - az, t = Math.max(0, Math.min(1, ((x - ax) * vx + (z - az) * vz) / (vx * vx + vz * vz)));
    d = Math.min(d, Math.hypot(x - ax - vx * t, z - az - vz * t));
  }
  return d;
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
  const W = 290, H = 220;
  let placed = 0, tries = 0;
  while (placed < count && tries < count * 12) {
    tries++;
    const x = (Math.random() - 0.5) * W, z = (Math.random() - 0.5) * H;
    const h = sampleHeight(x, z);
    if (h < 0.5 || h > 6.4) continue;
    const [cd, city] = cityDist(x, z);
    if (cd < (city.type === 'great' ? 7.5 : 5)) continue;
    if (riverDist(x, z) < 1.1) continue;
    const sl = slopeAt(x, z);
    const fm = forestMask(x, z, h);
    const anat = Math.max(0, Math.min(1, (x - 35) / 30)) * Math.max(0, Math.min(1, (z - 15) / 25));
    const nearCity = cd < 18 ? 0.25 : 1; // tarlalar
    let p = (0.035 + fm * 0.95) * nearCity * (1 - anat * 0.8);
    if (sl > 1.1) p *= 0.3;
    if (Math.random() > p) {
      if ((h > 3.6 || sl > 0.8) && Math.random() < 0.05) kinds.rock.list.push([x, h, z, 0.6 + Math.random() * 1.4]);
      continue;
    }
    let kind;
    const warm = z > 18 && h < 1.8;
    if (h > 2.9 || z < -55) kind = 'conifer';
    else if (warm && Math.random() < 0.6) kind = 'olive';
    else kind = Math.random() < 0.35 + (h - 1) * 0.15 ? 'conifer' : 'broad';
    kinds[kind].list.push([x, h, z, 0.75 + Math.random() * 0.6 + fm * 0.2]);
    placed++;
  }
  // Şehir çevresinde servi kümeleri (mezarlıklar, bahçeler)
  for (const c of CITIES) {
    const base = c.type === 'great' ? 7.2 : 5;
    for (let i = 0; i < 26; i++) {
      const a = Math.random() * Math.PI * 2, d = base + Math.random() * 3.5;
      const x = c.pos[0] + Math.cos(a) * d, z = c.pos[1] + Math.sin(a) * d;
      const h = sampleHeight(x, z);
      if (h < 0.5) continue;
      kinds.cypress.list.push([x, h, z, 0.8 + Math.random() * 0.5]);
    }
  }

  const mat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.9, flatShading: true });
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), s = new THREE.Vector3(), p = new THREE.Vector3(), col = new THREE.Color();
  const e = new THREE.Euler();
  for (const [name, k] of Object.entries(kinds)) {
    if (!k.list.length) continue;
    const im = new THREE.InstancedMesh(k.geo, mat, k.list.length);
    k.list.forEach(([x, h, z, sc], i) => {
      e.set(name === 'rock' ? Math.random() : (Math.random() - 0.5) * 0.12, Math.random() * Math.PI * 2, name === 'rock' ? Math.random() : (Math.random() - 0.5) * 0.12);
      q.setFromEuler(e);
      const sy = name === 'rock' ? sc * (0.5 + Math.random() * 0.5) : sc * (0.9 + Math.random() * 0.25);
      s.set(sc, sy, sc);
      p.set(x, h - 0.04, z);
      m4.compose(p, q, s);
      im.setMatrixAt(i, m4);
      const v = 0.82 + noise(x * 0.3, z * 0.3) * 0.3 + Math.random() * 0.08;
      col.setRGB(v, v * (0.97 + Math.random() * 0.06), v * 0.9);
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
