// ============================================================
//  Giriş noktası: oyunu, 3D dünyayı ve arayüzü birbirine bağlar
// ============================================================
import { Game } from './game.js';
import { World } from './scene.js';
import { UI } from './ui.js';
import { preloadModels } from './models.js';
import { HISTORICAL_EVENTS } from './events.js';

const MONTH_SECONDS = 2.4; // 1x hızda bir ayın gerçek süresi
const clock = { speed: 0, busy: false };
const game = new Game();

await preloadModels();

let ui = null;
const world = new World(document.getElementById('scene-root'), game, {
  onSelect: (id) => { if (started) ui.select(id); },
});
ui = new UI(game, world, clock);
world.setNavy(game.s.navy);

// Oyun olayları → 3D dünya
game.on('city', (id) => world.refreshCity(id));
game.on('navy', () => world.setNavy(game.s.navy));
game.on('change', () => world.setNavy(game.s.navy));
game.on('raid', ({ from, to, stateId }) => {
  world.marchArmy(from, to, stateId, 2).then((a) => world.removeObject(a, 900));
});
game.on('reload', () => {
  game.cities.forEach((c) => world.refreshCity(c.id));
  world.setNavy(game.s.navy);
  ui.select(null);
});
game.on('over', () => { clock.speed = 0; ui.render(); });

// Zaman akışı
let started = false;
let acc = 0;
world.onFrame = (dt) => {
  if (!started || clock.speed === 0 || clock.busy || game.pending.length || game.s.over) return;
  acc += dt * clock.speed;
  if (acc >= MONTH_SECONDS) { acc = 0; game.advanceMonth(); }
};

// Başlangıç ekranı
document.getElementById('loading').classList.add('hidden');
const titleCard = document.querySelector('.title-card');
if (game.hasSave()) {
  const b = document.createElement('button');
  b.className = 'btn btn-lg';
  b.textContent = 'Kayıtlı Oyuna Devam Et';
  b.style.marginLeft = '10px';
  document.getElementById('btn-start').after(b);
  b.addEventListener('click', () => { startGame(); game.load(); });
}
document.getElementById('btn-start').addEventListener('click', () => {
  startGame();
  game.s.fired.dogum = true;
  game.queue(HISTORICAL_EVENTS.find((e) => e.id === 'dogum'));
});

function startGame() {
  started = true;
  document.getElementById('title-screen').classList.add('hidden');
  document.getElementById('hud').classList.remove('hidden');
  ui.render();
  world.focusCity('edirne', 70);
  titleCard.remove();
}

// Konsoldan hata ayıklama için
window.fetih = { game, world, ui, clock };
