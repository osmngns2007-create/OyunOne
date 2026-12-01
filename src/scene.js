// ============================================================
//  3D dünya: sahne, arazi, deniz, şehirler, ordular, kamera
// ============================================================
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { CSS2DRenderer, CSS2DObject } from 'three/addons/renderers/CSS2DRenderer.js';
import { MAP_W, MAP_H, heightAt, fbm } from './terrain.js';
import { STATES } from './data.js';
import { buildCityModel, buildArmy, buildShip, waveFlags } from './models.js';

export class World {
  constructor(container, game, { onSelect } = {}) {
    this.container = container;
    this.game = game;
    this.onSelect = onSelect || (() => {});
    this.cityNodes = {};
    this.animations = [];
    this.ships = [];
    this.clock = new THREE.Clock();
    this.onFrame = null;
    this._init();
  }

  _init() {
    const w = window.innerWidth, h = window.innerHeight;
    // Renderer
    this.renderer = new THREE.WebGLRenderer({ antialias: true });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    this.renderer.setSize(w, h);
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.05;
    this.container.appendChild(this.renderer.domElement);

    this.labelRenderer = new CSS2DRenderer();
    this.labelRenderer.setSize(w, h);
    this.labelRenderer.domElement.className = 'label-layer';
    this.container.appendChild(this.labelRenderer.domElement);

    // Sahne
    this.scene = new THREE.Scene();
    this.scene.background = new THREE.Color('#9fc4d8');
    this.scene.fog = new THREE.Fog('#9fc4d8', 180, 420);

    this.camera = new THREE.PerspectiveCamera(45, w / h, 0.5, 1200);
    this.camera.position.set(-30, 95, 110);

    this.controls = new OrbitControls(this.camera, this.renderer.domElement);
    this.controls.target.set(-15, 0, 5);
    this.controls.enableDamping = true;
    this.controls.dampingFactor = 0.08;
    this.controls.maxPolarAngle = 1.25;
    this.controls.minDistance = 12;
    this.controls.maxDistance = 260;
    this.controls.screenSpacePanning = false;

    // Işıklar
    this.scene.add(new THREE.HemisphereLight('#fdf4dc', '#4a5a3a', 0.9));
    const sun = new THREE.DirectionalLight('#fff1d6', 2.2);
    sun.position.set(-80, 140, 60);
    sun.castShadow = true;
    sun.shadow.mapSize.set(4096, 4096);
    const sc = sun.shadow.camera;
    sc.left = -170; sc.right = 170; sc.top = 130; sc.bottom = -130; sc.near = 10; sc.far = 400;
    sun.shadow.bias = -0.0005;
    this.scene.add(sun);

    this._buildTerrain();
    this._buildWater();
    this._buildCities();
    this._buildSelection();

    // Etkileşim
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

    this.renderer.setAnimationLoop(() => this._frame());
  }

  _buildTerrain() {
    const segX = 260, segZ = 200;
    const geo = new THREE.PlaneGeometry(MAP_W, MAP_H, segX, segZ);
    geo.rotateX(-Math.PI / 2);
    const pos = geo.attributes.position;
    const colors = new Float32Array(pos.count * 3);
    const c = new THREE.Color();
    const sand = new THREE.Color('#d9c48f'), grass = new THREE.Color('#7a9a45'), forest = new THREE.Color('#4d6b2f'),
      rock = new THREE.Color('#8c806c'), snow = new THREE.Color('#ece8de'), seabed = new THREE.Color('#b9a879'),
      steppe = new THREE.Color('#b5a560');
    for (let i = 0; i < pos.count; i++) {
      const x = pos.getX(i), z = pos.getZ(i);
      let h = heightAt(x, z);
      // Harita kenarlarını denize indir
      const ex = Math.min(x + MAP_W / 2, MAP_W / 2 - x), ez = Math.min(z + MAP_H / 2, MAP_H / 2 - z);
      const edge = Math.min(1, Math.min(ex, ez) / 12);
      h = h * edge + (-3) * (1 - edge);
      pos.setY(i, h);
      const n = fbm(x * 0.2, z * 0.2) - 0.5;
      if (h < 0.15) c.copy(seabed).lerp(sand, Math.max(0, (h + 2) / 2.2));
      else if (h < 0.7) c.copy(sand).lerp(grass, (h - 0.15) / 0.55);
      else if (h < 3.2) {
        c.copy(grass).lerp(forest, Math.max(0, Math.min(1, (h - 1.2) / 2 + n)));
        if (x > 40 && z > 20) c.lerp(steppe, 0.55); // Anadolu bozkırı
      } else if (h < 5.5) c.copy(forest).lerp(rock, (h - 3.2) / 2.3);
      else c.copy(rock).lerp(snow, Math.min(1, (h - 5.5) / 1.5));
      c.offsetHSL(0, 0, n * 0.06);
      colors.set([c.r, c.g, c.b], i * 3);
    }
    geo.setAttribute('color', new THREE.BufferAttribute(colors, 3));
    geo.computeVertexNormals();
    const terrain = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.95, flatShading: true }));
    terrain.receiveShadow = true;
    terrain.castShadow = true;
    this.scene.add(terrain);
    this.terrain = terrain;
  }

  _buildWater() {
    const geo = new THREE.PlaneGeometry(MAP_W * 3, MAP_H * 3, 1, 1);
    geo.rotateX(-Math.PI / 2);
    this.water = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({
      color: '#2f7aa0', transparent: true, opacity: 0.82, roughness: 0.18, metalness: 0.15,
    }));
    this.water.position.y = 0.02;
    this.water.receiveShadow = true;
    this.scene.add(this.water);
  }

  _buildCities() {
    for (const city of this.game.cities) {
      const node = new THREE.Group();
      const [x, z] = city.pos;
      node.position.set(x, 1.0, z);
      this.scene.add(node);

      const pick = new THREE.Mesh(new THREE.CylinderGeometry(city.type === 'great' ? 5 : 3.5, 3.5, 4, 12),
        new THREE.MeshBasicMaterial({ visible: false }));
      pick.position.y = 1.5;
      pick.userData.cityId = city.id;
      node.add(pick);

      const div = document.createElement('div');
      div.className = 'city-label' + (city.type !== 'city' ? ' major' : '');
      div.addEventListener('click', (e) => { e.stopPropagation(); this.onSelect(city.id); });
      const label = new CSS2DObject(div);
      label.position.set(0, city.type === 'great' ? 5 : 3.6, 0);
      node.add(label);

      this.cityNodes[city.id] = { node, pick, label, div, model: null };
      this.refreshCity(city.id);
    }
  }

  /** Şehir sahibi/adı değiştiğinde modeli yeniden kurar */
  refreshCity(id) {
    const city = this.game.cities.find((c) => c.id === id);
    const n = this.cityNodes[id];
    if (n.model) n.node.remove(n.model);
    n.model = buildCityModel(city);
    n.node.add(n.model);
    const st = STATES[city.owner];
    n.div.innerHTML = `<span class="dot" style="background:${st.color}"></span>${city.name}`;
    n.div.title = `${city.name} — ${st.name}`;
  }

  _buildSelection() {
    const geo = new THREE.RingGeometry(1, 1.15, 48);
    geo.rotateX(-Math.PI / 2);
    this.selRing = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ color: '#f5d061', transparent: true, opacity: 0.9, depthWrite: false }));
    this.selRing.visible = false;
    this.scene.add(this.selRing);
  }

  select(id) {
    Object.values(this.cityNodes).forEach((n) => n.div.classList.remove('selected'));
    if (!id) { this.selRing.visible = false; return; }
    const city = this.game.cities.find((c) => c.id === id);
    const n = this.cityNodes[id];
    n.div.classList.add('selected');
    this.selRing.visible = true;
    const s = city.type === 'great' ? 5.6 : 3.4;
    this.selRing.scale.set(s, 1, s);
    this.selRing.position.set(city.pos[0], 1.08, city.pos[1]);
  }

  focusCity(id, dist = 34) {
    const city = this.game.cities.find((c) => c.id === id);
    const target = new THREE.Vector3(city.pos[0], 1, city.pos[1]);
    const dir = this.camera.position.clone().sub(this.controls.target).normalize();
    const camTo = target.clone().add(dir.multiplyScalar(dist));
    camTo.y = Math.max(camTo.y, target.y + dist * 0.55);
    this.fly = { t: 0, dur: 1.1, fromT: this.controls.target.clone(), toT: target, fromP: this.camera.position.clone(), toP: camTo };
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
    // hedefin hemen önünde dur
    const dir = to.clone().sub(from).normalize();
    to.sub(dir.clone().multiplyScalar(b.type === 'great' ? 6.5 : 4.2));
    army.rotation.y = Math.atan2(dir.x, dir.z) - Math.PI / 2;
    return new Promise((resolve) => {
      this.animations.push({
        t: 0,
        update: (dt, anim) => {
          anim.t += dt / duration;
          const k = Math.min(1, anim.t);
          const e = k < 0.5 ? 2 * k * k : 1 - Math.pow(-2 * k + 2, 2) / 2;
          const p = from.clone().lerp(to, e);
          p.y = Math.max(0.15, heightAt(p.x, p.z)) + Math.abs(Math.sin(anim.t * 40)) * 0.06;
          army.position.copy(p);
          if (k >= 1 && !anim.done) { anim.done = true; resolve(army); }
          return k < 1;
        },
      });
    });
  }

  removeObject(obj, delay = 0) {
    setTimeout(() => this.scene.remove(obj), delay);
  }

  /** Donanma görseli: Marmara'da gemiler */
  setNavy(count) {
    const n = Math.min(12, Math.ceil(count / 10));
    while (this.ships.length < n) {
      const s = buildShip('osmanli');
      const i = this.ships.length;
      const x = -38 + (i % 6) * 4.2, z = 15 + Math.floor(i / 6) * 4 + (i % 2) * 1.2;
      s.position.set(x, 0.05, z);
      s.rotation.y = 0.3;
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
    this.animations = this.animations.filter((a) => a.update(dt, a));
    this.ships.forEach((s) => {
      s.position.y = 0.05 + Math.sin(t * 1.6 + s.userData.phase) * 0.05;
      s.rotation.z = Math.sin(t * 1.2 + s.userData.phase) * 0.04;
    });
    if (this.selRing.visible) this.selRing.material.opacity = 0.55 + Math.sin(t * 4) * 0.35;
    waveFlags(this.scene, t);
    if (this.onFrame) this.onFrame(dt);
    this.controls.update();
    this.renderer.render(this.scene, this.camera);
    this.labelRenderer.render(this.scene, this.camera);
  }
}
