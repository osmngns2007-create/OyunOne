// ============================================================
//  3D dünya: sahne, ışık, gökyüzü, arazi, siyasi sınırlar,
//  deniz, bitki örtüsü, Boğaz hisarları, etiketler, kamera
// ============================================================
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { CSS2DRenderer, CSS2DObject } from 'three/addons/renderers/CSS2DRenderer.js';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { ShaderPass } from 'three/addons/postprocessing/ShaderPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import {
  MAP_W, MAP_H, loadTerrainData, loadTerrainTextures, sampleHeight, paintTerritoryOverlay,
} from './terrain.js';
import {
  MAP_LABELS, RUMELI_HISARI_POS, ANADOLU_HISARI_POS, MARMARA_NAVY_CENTER,
} from './geography.js';
import { STATES } from './data.js';
import {
  buildCityModel, buildArmy, buildShip, buildRumeliHisari, buildAnadoluHisari, waveFlags,
} from './models.js';
import { createWater } from './water.js';
import { SKY, createSky, skyEnvironment, createClouds, createBirds } from './atmosphere.js';
import { createVegetation } from './vegetation.js';
import { ringTex, flagDataURL } from './textures.js';

export const QUALITY_KEY = 'fetih_quality';
export function getQuality() {
  const q = localStorage.getItem(QUALITY_KEY);
  if (q) return q;
  return (window.innerWidth < 800 || matchMedia('(pointer: coarse)').matches) ? 'low' : 'high';
}

const GradeShader = {
  uniforms: { tDiffuse: { value: null }, uVignette: { value: 0.72 }, uSat: { value: 1.08 } },
  vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.0); }',
  fragmentShader: /* glsl */`
    uniform sampler2D tDiffuse; uniform float uVignette; uniform float uSat; varying vec2 vUv;
    void main(){
      vec4 c = texture2D(tDiffuse, vUv);
      float l = dot(c.rgb, vec3(0.2126, 0.7152, 0.0722));
      c.rgb = mix(vec3(l), c.rgb, uSat);
      c.rgb *= mix(vec3(0.95, 0.99, 1.05), vec3(1.04, 1.0, 0.94), smoothstep(0.05, 0.9, l));
      vec2 d = vUv - 0.5;
      c.rgb *= 1.0 - dot(d, d) * uVignette;
      gl_FragColor = c;
    }`,
};

export class World {
  constructor(container, game, { onSelect, onStatus } = {}) {
    this.container = container;
    this.game = game;
    this.onSelect = onSelect || (() => {});
    this.status = onStatus || (() => {});
    this.quality = getQuality();
    this.mapMode = 'hybrid'; // 'hybrid' | 'political' | 'terrain'
    this.cityNodes = {};
    this.regionLabels = [];
    this.animations = [];
    this.ships = [];
    this.updatables = [];
    this.rumeliNode = null;
    this.clock = new THREE.Clock();
    this.onFrame = null;
    this.sunDir = new THREE.Vector3(-0.62, 0.54, -0.52).normalize();
  }

  /** Ağır üretim adımlarını sırayla yapar; aralarda ekran güncellenir */
  async init() {
    const tick = (msg) => { this.status(msg); return new Promise((r) => requestAnimationFrame(() => setTimeout(r, 0))); };
    await tick('Renderer hazırlanıyor…');
    this._initRenderer();
    await tick('Gerçek coğrafya ve yükseklik haritası yükleniyor…');
    await loadTerrainData();
    await tick('Yüksek çözünürlüklü arazi dokuları hazırlanıyor…');
    await this._buildTerrain();
    await tick('Denizler ve gökyüzü…');
    this._buildSkyAndWater();
    await tick('Ormanlar dikiliyor…');
    const veg = createVegetation({ count: this.quality === 'high' ? 16000 : 6500, shadows: this.quality === 'high' });
    this.scene.add(veg);
    this.scene.add(this.clouds = createClouds());
    this.scene.add(this.birds = createBirds());
    this.updatables.push(this.clouds, this.birds);
    await tick('Şehirler ve hisarlar kuruluyor…');
    this._buildCities();
    this._buildFortresses();
    this._buildRegionLabels();
    this._buildSelection();
    this._initInput();
    this.renderer.setAnimationLoop(() => this._frame());
  }

  _initRenderer() {
    const w = window.innerWidth, h = window.innerHeight;
    const high = this.quality === 'high';
    this.renderer = new THREE.WebGLRenderer({ antialias: !high, powerPreference: 'high-performance' });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, high ? 1.75 : 1.25));
    this.renderer.setSize(w, h);
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.02;
    this.container.appendChild(this.renderer.domElement);

    this.labelRenderer = new CSS2DRenderer();
    this.labelRenderer.setSize(w, h);
    this.labelRenderer.domElement.className = 'label-layer';
    this.container.appendChild(this.labelRenderer.domElement);

    this.scene = new THREE.Scene();
    this.scene.fog = new THREE.Fog(SKY.horizon, 210, 560);

    this.camera = new THREE.PerspectiveCamera(42, w / h, 0.3, 2200);
    this.camera.position.set(-15, 115, 125);
    this.controls = new OrbitControls(this.camera, this.renderer.domElement);
    this.controls.target.set(0, 0, 5);
    this.controls.enableDamping = true;
    this.controls.dampingFactor = 0.08;
    this.controls.maxPolarAngle = 1.28;
    this.controls.minDistance = 8;
    this.controls.maxDistance = 240;
    this.controls.screenSpacePanning = false;
    this.controls.zoomSpeed = 1.2;

    // Işıklar
    this.hemi = new THREE.HemisphereLight('#d4e4f4', '#6d5c40', 0.52);
    this.scene.add(this.hemi);
    const sun = new THREE.DirectionalLight('#ffe4ba', 3.0);
    sun.castShadow = true;
    sun.shadow.mapSize.set(high ? 4096 : 2048, high ? 4096 : 2048);
    sun.shadow.bias = -0.0004;
    sun.shadow.normalBias = 0.04;
    sun.shadow.camera.near = 1;
    sun.shadow.camera.far = 640;
    this.scene.add(sun, sun.target);
    this.sun = sun;
    this._shadowExtent = 0;

    // Son işleme
    if (high) {
      try {
        const rt = new THREE.WebGLRenderTarget(w, h, { type: THREE.HalfFloatType, samples: 4 });
        this.composer = new EffectComposer(this.renderer, rt);
        this.composer.setPixelRatio(this.renderer.getPixelRatio());
        this.composer.setSize(w, h);
        this.composer.addPass(new RenderPass(this.scene, this.camera));
        this.composer.addPass(new UnrealBloomPass(new THREE.Vector2(w, h), 0.18, 0.5, 0.92));
        this.composer.addPass(new ShaderPass(GradeShader));
        this.composer.addPass(new OutputPass());
      } catch (e) {
        console.warn('Post-processing devre dışı:', e);
        this.composer = null;
      }
    }
  }

  async _buildTerrain() {
    const high = this.quality === 'high';
    const { map, normalMap } = await loadTerrainTextures(this.renderer.capabilities.getMaxAnisotropy());

    const seg = high ? [512, 452] : [320, 282];
    const geo = new THREE.PlaneGeometry(MAP_W, MAP_H, seg[0], seg[1]);
    geo.rotateX(-Math.PI / 2);
    const pos = geo.attributes.position;
    for (let i = 0; i < pos.count; i++) pos.setY(i, sampleHeight(pos.getX(i), pos.getZ(i)));
    geo.computeVertexNormals();

    const terrain = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({
      map, normalMap, normalScale: new THREE.Vector2(1.15, 1.15), roughness: 0.90, metalness: 0,
    }));
    terrain.receiveShadow = true;
    terrain.castShadow = true;
    this.scene.add(terrain);
    this.terrain = terrain;

    // Siyasi sınır ve bölge renk katmanı (aynı arazi geometrisi üstüne bindirilir)
    const borderMat = new THREE.MeshBasicMaterial({
      transparent: true,
      depthWrite: false,
      polygonOffset: true,
      polygonOffsetFactor: -1,
      polygonOffsetUnits: -1,
      fog: true,
    });
    this.borderMesh = new THREE.Mesh(geo, borderMat);
    this.borderMesh.position.y = 0.035;
    this.borderMesh.renderOrder = 2;
    this.scene.add(this.borderMesh);
    this.refreshBorders();

    // Haritanın dışındaki derin deniz tabanı
    const floor = new THREE.Mesh(
      new THREE.PlaneGeometry(MAP_W * 6, MAP_H * 6).rotateX(-Math.PI / 2),
      new THREE.MeshStandardMaterial({ color: '#143040', roughness: 1 }),
    );
    floor.position.y = -5.2;
    this.scene.add(floor);

    // Antik harita masası çerçevesi (koyu ceviz + eskitilmiş altın kenarlık)
    this._buildMapFrame();
  }

  _buildMapFrame() {
    const group = new THREE.Group();
    const wood = new THREE.MeshStandardMaterial({ color: '#2b1c12', roughness: 0.78, metalness: 0.08 });
    const brass = new THREE.MeshStandardMaterial({ color: '#b8943a', roughness: 0.36, metalness: 0.75 });
    const fw = 5.5, fh = 3.2;
    const hw = MAP_W / 2, hh = MAP_H / 2;

    const bars = [
      [MAP_W + fw * 2, fh, fw, 0, -fh / 2 + 0.55, -hh - fw / 2],
      [MAP_W + fw * 2, fh, fw, 0, -fh / 2 + 0.55, hh + fw / 2],
      [fw, fh, MAP_H, -hw - fw / 2, -fh / 2 + 0.55, 0],
      [fw, fh, MAP_H, hw + fw / 2, -fh / 2 + 0.55, 0],
    ];
    for (const [w, h, d, x, y, z] of bars) {
      const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), wood);
      m.position.set(x, y, z);
      m.receiveShadow = true;
      group.add(m);
    }

    // İç altın pirinç şerit
    const bw = 0.65, bh = 0.32;
    const trims = [
      [MAP_W + bw * 2, bh, bw, 0, 0.65, -hh - bw / 2],
      [MAP_W + bw * 2, bh, bw, 0, 0.65, hh + bw / 2],
      [bw, bh, MAP_H, -hw - bw / 2, 0.65, 0],
      [bw, bh, MAP_H, hw + bw / 2, 0.65, 0],
    ];
    for (const [w, h, d, x, y, z] of trims) {
      const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), brass);
      m.position.set(x, y, z);
      group.add(m);
    }

    // Dört köşe pirinç rozet
    for (const sx of [-1, 1]) for (const sz of [-1, 1]) {
      const cap = new THREE.Mesh(new THREE.BoxGeometry(fw + 0.8, 0.5, fw + 0.8), brass);
      cap.position.set(sx * (hw + fw / 2), 0.72, sz * (hh + fw / 2));
      group.add(cap);
    }
    this.scene.add(group);
  }

  /** Siyasi sınır katmanını şehir sahipliklerine göre yeniden boyar */
  refreshBorders() {
    if (!this.borderMesh) return;
    if (this.mapMode === 'terrain') {
      this.borderMesh.visible = false;
      return;
    }
    const canvas = paintTerritoryOverlay(this.game.cities, this.mapMode);
    const old = this.borderMesh.material.map;
    const tex = new THREE.CanvasTexture(canvas);
    tex.colorSpace = THREE.SRGBColorSpace;
    tex.anisotropy = this.renderer.capabilities.getMaxAnisotropy();
    this.borderMesh.material.map = tex;
    this.borderMesh.material.needsUpdate = true;
    this.borderMesh.visible = true;
    if (old) old.dispose();
  }

  setMapMode(mode) {
    this.mapMode = mode;
    this.refreshBorders();
  }

  cycleMapMode() {
    const modes = ['hybrid', 'political', 'terrain'];
    const next = modes[(modes.indexOf(this.mapMode) + 1) % modes.length];
    this.setMapMode(next);
    return next;
  }

  _buildSkyAndWater() {
    this.sky = createSky(this.sunDir);
    this.scene.add(this.sky);
    this.scene.environment = skyEnvironment(this.renderer, this.sunDir);
    this.scene.environmentIntensity = 0.55;
    this.water = createWater(this.sunDir, SKY);
    this.scene.add(this.water);
  }

  _buildCities() {
    for (const city of this.game.cities) {
      const node = new THREE.Group();
      const [x, z] = city.pos;
      const y = Math.max(0.45, sampleHeight(x, z));
      node.position.set(x, y, z);
      this.scene.add(node);

      const pick = new THREE.Mesh(
        new THREE.CylinderGeometry(city.type === 'great' ? 5.6 : 3.4, 3.4, 4, 12),
        new THREE.MeshBasicMaterial({ visible: false }),
      );
      pick.position.y = 1.6;
      pick.userData.cityId = city.id;
      node.add(pick);

      const div = document.createElement('div');
      div.className = 'city-label' + (city.type !== 'city' ? ' major' : '');
      div.addEventListener('click', (e) => { e.stopPropagation(); this.onSelect(city.id); });
      const label = new CSS2DObject(div);
      label.position.set(0, city.type === 'great' ? 3.4 : city.id === 'galata' ? 5.2 : 2.9, 0);
      node.add(label);

      this.cityNodes[city.id] = { node, pick, label, div, model: null, major: city.type !== 'city' };
      this.refreshCity(city.id);
    }
  }

  /** Boğaz hisarları: Anadolu Hisarı başlangıçta var, Rumeli Hisarı inşa edilince belirir */
  _buildFortresses() {
    const [ax, az] = ANADOLU_HISARI_POS;
    const ah = buildAnadoluHisari();
    ah.scale.multiplyScalar(0.55);
    ah.position.set(ax, Math.max(0.25, sampleHeight(ax, az)), az);
    this.scene.add(ah);

    const [rx, rz] = RUMELI_HISARI_POS;
    const rh = buildRumeliHisari();
    rh.scale.multiplyScalar(0.55);
    rh.position.set(rx, Math.max(0.25, sampleHeight(rx, rz)), rz);
    rh.visible = !!this.game.s.rumeliHisari;
    this.scene.add(rh);
    this.rumeliNode = rh;
  }

  setRumeliHisari(built) {
    if (this.rumeliNode) this.rumeliNode.visible = !!built;
  }

  /** Deniz ve bölge harita etiketleri (uzak görünümde kartografik görünüm) */
  _buildRegionLabels() {
    for (const item of MAP_LABELS) {
      const [x, z] = item.pos;
      const y = item.sea ? 0.35 : Math.max(2.5, sampleHeight(x, z) + 1.8);
      const div = document.createElement('div');
      div.className = 'map-region-label' + (item.sea ? ' sea' : ' land');
      div.textContent = item.text;
      div.style.fontSize = `${Math.round(13 * item.size)}px`;
      const obj = new CSS2DObject(div);
      obj.position.set(x, y, z);
      this.scene.add(obj);
      this.regionLabels.push({ div, sea: item.sea });
    }
  }

  /** Şehir sahibi/adı değiştiğinde modeli yeniden kurar */
  refreshCity(id) {
    const city = this.game.cities.find((c) => c.id === id);
    const n = this.cityNodes[id];
    if (!n || !city) return;
    if (n.model) n.node.remove(n.model);
    n.model = buildCityModel(city);
    n.model.scale.setScalar(city.type === 'great' ? 0.82 : 0.68);
    n.node.add(n.model);
    const st = STATES[city.owner];
    const capital = this.game.s.capital === id;
    n.div.innerHTML = `<img class="lbl-flag" src="${flagDataURL(city.owner)}" alt=""><span class="lbl-name">${city.name}</span>${capital ? '<span class="lbl-crown">♛</span>' : ''}`;
    n.div.style.setProperty('--owner', st.color);
    n.div.title = `${city.name} — ${st.name}`;
  }

  _buildSelection() {
    const geo = new THREE.PlaneGeometry(1, 1);
    geo.rotateX(-Math.PI / 2);
    this.selRing = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({
      map: ringTex(), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false,
    }));
    this.selRing.visible = false;
    this.selRing.renderOrder = 5;
    this.scene.add(this.selRing);
  }

  select(id) {
    Object.values(this.cityNodes).forEach((n) => n.div.classList.remove('selected'));
    if (!id) { this.selRing.visible = false; return; }
    const city = this.game.cities.find((c) => c.id === id);
    this.cityNodes[id].div.classList.add('selected');
    this.selRing.visible = true;
    const s = city.type === 'great' ? 13 : 8;
    const y = Math.max(0.45, sampleHeight(city.pos[0], city.pos[1]));
    this.selRing.scale.set(s, 1, s);
    this.selRing.position.set(city.pos[0], y + 0.08, city.pos[1]);
  }

  focusCity(id, dist = 36) {
    const city = this.game.cities.find((c) => c.id === id);
    if (!city) return;
    const y = Math.max(0.45, sampleHeight(city.pos[0], city.pos[1]));
    const target = new THREE.Vector3(city.pos[0], y, city.pos[1]);
    const dir = this.camera.position.clone().sub(this.controls.target).normalize();
    const camTo = target.clone().add(dir.multiplyScalar(dist));
    camTo.y = Math.max(camTo.y, target.y + dist * 0.55);
    this.fly = { t: 0, dur: 1.15, fromT: this.controls.target.clone(), toT: target, fromP: this.camera.position.clone(), toP: camTo };
  }

  _initInput() {
    this.raycaster = new THREE.Raycaster();
    this.pointer = new THREE.Vector2();
    let down = null;
    const el = this.renderer.domElement;
    el.addEventListener('pointerdown', (e) => { down = { x: e.clientX, y: e.clientY }; });
    el.addEventListener('pointerup', (e) => {
      if (!down) return;
      const moved = Math.hypot(e.clientX - down.x, e.clientY - down.y);
      down = null;
      if (moved < 6 && e.button === 0) this._pick(e.clientX, e.clientY);
    });
    window.addEventListener('resize', () => this._resize());
  }

  _pick(cx, cy) {
    this.pointer.set((cx / window.innerWidth) * 2 - 1, -(cy / window.innerHeight) * 2 + 1);
    this.raycaster.setFromCamera(this.pointer, this.camera);
    const picks = Object.values(this.cityNodes).map((n) => n.pick);
    const hit = this.raycaster.intersectObjects(picks, false)[0];
    this.onSelect(hit ? hit.object.userData.cityId : null);
  }

  /** Bir ordunun şehirden şehire yürüyüşünü canlandırır */
  marchArmy(fromId, toId, stateId, duration = 2.4) {
    const a = this.game.cities.find((c) => c.id === fromId);
    const b = this.game.cities.find((c) => c.id === toId);
    const army = buildArmy(stateId);
    this.scene.add(army);
    const from = new THREE.Vector3(a.pos[0], 0, a.pos[1]);
    const to = new THREE.Vector3(b.pos[0], 0, b.pos[1]);
    const dir = to.clone().sub(from).normalize();
    to.sub(dir.clone().multiplyScalar(b.type === 'great' ? 7 : 4.2));
    army.rotation.y = Math.atan2(dir.x, dir.z) - Math.PI / 2;
    return new Promise((resolve) => {
      this.animations.push({
        t: 0,
        update: (dt, anim) => {
          anim.t += dt / duration;
          const k = Math.min(1, anim.t);
          const e = k < 0.5 ? 2 * k * k : 1 - Math.pow(-2 * k + 2, 2) / 2;
          const p = from.clone().lerp(to, e);
          p.y = Math.max(0.15, sampleHeight(p.x, p.z)) + Math.abs(Math.sin(anim.t * 40)) * 0.06;
          army.position.copy(p);
          if (k >= 1 && !anim.done) { anim.done = true; resolve(army); }
          return k < 1;
        },
      });
    });
  }

  removeObject(obj, delay = 0) { setTimeout(() => this.scene.remove(obj), delay); }

  /** Donanma görseli: Marmara'nın açık sularında kadırgalar */
  setNavy(count) {
    const n = Math.min(12, Math.ceil(count / 10));
    const [mx, mz] = MARMARA_NAVY_CENTER;
    while (this.ships.length < n) {
      const s = buildShip('osmanli');
      const i = this.ships.length;
      const sx = mx - 6 + (i % 6) * 2.4;
      const sz = mz - 1.2 + Math.floor(i / 6) * 2.6 + (i % 2) * 0.7;
      s.position.set(sx, 0.05, sz);
      s.rotation.y = 0.25;
      s.scale.setScalar(0.85);
      s.userData.phase = i * 0.7;
      this.scene.add(s);
      this.ships.push(s);
    }
    while (this.ships.length > n) this.scene.remove(this.ships.pop());
  }

  _resize() {
    const w = window.innerWidth, h = window.innerHeight;
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.renderer.setSize(w, h);
    this.labelRenderer.setSize(w, h);
    if (this.composer) this.composer.setSize(w, h);
  }

  /** Gölge kamerasını görüş alanına göre sıkıştırır (yakında keskin gölgeler) */
  _updateShadow() {
    const tgt = this.controls.target;
    const dist = this.camera.position.distanceTo(tgt);
    const ext = THREE.MathUtils.clamp(dist * 0.85, 16, 185);
    this.sun.target.position.copy(tgt);
    this.sun.position.copy(tgt).addScaledVector(this.sunDir, 230);
    if (Math.abs(ext - this._shadowExtent) > ext * 0.08) {
      const c = this.sun.shadow.camera;
      c.left = -ext; c.right = ext; c.top = ext; c.bottom = -ext;
      c.updateProjectionMatrix();
      this._shadowExtent = ext;
    }
  }

  _updateLabels() {
    const d = this.camera.position.distanceTo(this.controls.target);
    for (const n of Object.values(this.cityNodes)) {
      const hide = !n.major && d > 220;
      n.div.classList.toggle('far', hide);
      n.div.classList.toggle('near', d < 40);
    }
    // Deniz/bölge etiketleri uzaklaştıkça zarifçe belirir, çok yakınlaşınca kaybolur
    const regOp = THREE.MathUtils.clamp((d - 52) / 55, 0, 1);
    for (const r of this.regionLabels) {
      r.div.style.opacity = (regOp * (r.sea ? 0.52 : 0.42)).toFixed(2);
    }
  }

  _frame() {
    const dt = Math.min(this.clock.getDelta(), 0.1);
    const t = this.clock.elapsedTime;
    if (this.fly) {
      this.fly.t += dt / this.fly.dur;
      const k = Math.min(1, this.fly.t);
      const e = 1 - Math.pow(1 - k, 3);
      this.controls.target.lerpVectors(this.fly.fromT, this.fly.toT, e);
      this.camera.position.lerpVectors(this.fly.fromP, this.fly.toP, e);
      if (k >= 1) this.fly = null;
    }
    if (this.cinematic) this.cinematic(dt, t);
    this.animations = this.animations.filter((a) => a.update(dt, a));
    this.ships.forEach((s) => {
      s.position.y = 0.05 + Math.sin(t * 1.6 + s.userData.phase) * 0.05;
      s.rotation.z = Math.sin(t * 1.2 + s.userData.phase) * 0.04;
    });
    if (this.selRing.visible) {
      this.selRing.rotation.y += dt * 0.4;
      this.selRing.material.opacity = 0.7 + Math.sin(t * 3) * 0.3;
    }
    this.water.userData.update(t);
    this.sky.position.copy(this.camera.position);
    for (const u of this.updatables) u.userData.update(dt, this.camera, t);
    waveFlags(this.scene, t);
    if (this.onFrame) this.onFrame(dt);
    this.controls.update();
    this.controls.target.x = THREE.MathUtils.clamp(this.controls.target.x, -142, 142);
    this.controls.target.z = THREE.MathUtils.clamp(this.controls.target.z, -124, 124);
    this._updateShadow();
    this._updateLabels();
    if (this.composer) this.composer.render();
    else this.renderer.render(this.scene, this.camera);
    this.labelRenderer.render(this.scene, this.camera);
  }
}
