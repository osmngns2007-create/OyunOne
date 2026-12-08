// ============================================================
//  Arayüz (HUD, paneller, olay pencereleri, bildirimler)
// ============================================================
import { STATES, FOCI, TUTORS, COSTS, PLAYER } from './data.js';

const fmt = (n) => Math.round(n).toLocaleString('tr');
const $ = (sel) => document.querySelector(sel);

function bar(value, color, label) {
  const v = Math.max(0, Math.min(100, value));
  return `<div class="stat"><div class="stat-head"><span>${label}</span><b>${Math.round(v)}</b></div>
    <div class="bar"><div class="bar-fill" style="width:${v}%;background:${color}"></div></div></div>`;
}

export class UI {
  constructor(game, world, clock) {
    this.game = game;
    this.world = world;
    this.clock = clock; // { speed, busy }
    this.selected = null;
    this.leftOpen = window.innerWidth > 800;

    document.getElementById('hud').addEventListener('click', (e) => {
      const btn = e.target.closest('[data-action]');
      if (!btn || btn.disabled) return;
      this.handle(btn.dataset.action, btn.dataset.arg);
    });
    document.getElementById('modal').addEventListener('click', (e) => {
      const btn = e.target.closest('[data-choice]');
      if (!btn || btn.disabled) return;
      this.game.choose(Number(btn.dataset.choice));
    });
    window.addEventListener('keydown', (e) => {
      if (e.code === 'Space') { e.preventDefault(); this.handle('speed', this.clock.speed ? 0 : 1); }
      if (e.code === 'Escape') this.select(null);
    });

    game.on('change', () => this.render());
    game.on('log', () => this.renderLeft());
    game.on('event', () => this.renderModal());
    game.on('toast', (m, t) => this.toast(m, t));
  }

  // ---------- Eylemler ----------
  handle(action, arg) {
    const g = this.game;
    switch (action) {
      case 'speed': this.clock.speed = Number(arg); this.renderBottom(); break;
      case 'step': if (!g.pending.length && !this.clock.busy) g.advanceMonth(); break;
      case 'recruit': g.recruit(); break;
      case 'navy': g.buildNavy(); break;
      case 'cannon': g.castCannon(); break;
      case 'bahsis': g.bahsis(); break;
      case 'rumeli': g.buildRumeliHisari(); break;
      case 'divan': g.divan(arg); break;
      case 'abdicate': this.confirm('Tahtı Bırak', 'Tahtı oğlun Mehmed\'e bırakıp Manisa\'ya çekilmek istediğine emin misin? Oyuna Mehmed olarak devam edeceksin.', () => g.abdicate()); break;
      case 'recall': this.confirm('Babanı Tahta Davet Et', 'Murad Han\'ı tahta geri çağırırsan Manisa\'ya sancakbeyi olarak dönersin. Emin misin?', () => g.recallFather()); break;
      case 'focus': g.setFocus(arg); break;
      case 'war': this.confirm('Savaş İlanı', this.warWarning(arg), () => g.declareWar(arg)); break;
      case 'peace': g.offerPeace(arg); break;
      case 'tribute': g.demandTribute(arg); break;
      case 'gift': g.sendGift(arg); break;
      case 'campaign': this.campaign(arg); break;
      case 'focuscity': this.world.focusCity(arg); break;
      case 'close': this.select(null); break;
      case 'save': g.save(); break;
      case 'load': if (g.hasSave()) g.load(); else this.toast('Kayıt bulunamadı.', 'bad'); break;
      case 'mapmode': {
        const m = this.world.cycleMapMode();
        const names = { hybrid: 'Karma (Doğal + Sınırlar)', political: 'Siyasi Harita', terrain: 'Saf Coğrafi Harita' };
        this.toast(`Harita görünümü: ${names[m]}`, 'info');
        this.renderBottom();
        break;
      }
      case 'toggleleft': this.leftOpen = !this.leftOpen; this.renderLeft(); break;
    }
  }

  warWarning(id) {
    const g = this.game, x = g.st(id);
    const w = [];
    if (x.truceUntil > g.t) w.push('⚠️ Yürürlükte bir antlaşma var: İstikrar −15, Prestij −8');
    if (x.vassal) w.push('⚠️ Haraçgüzarımız: İstikrar −8');
    if (id === 'bizans' && g.s.warParty < 50) w.push('⚠️ Çandarlı ve Divan karşı çıkacak: İstikrar −12 (Savaş Partisi en az 50 olmalı)');
    return `${x.name}'na savaş ilan edilsin mi?<br><br>${w.join('<br>') || 'Bu savaş için siyasi bir engel yok.'}`;
  }

  async campaign(cityId) {
    const g = this.game;
    if (this.clock.busy) return;
    const plan = g.planCampaign(cityId);
    if (!plan.ok) { this.toast(plan.msg, 'bad'); return; }
    this.clock.busy = true;
    this.render();
    this.world.focusCity(cityId, 40);
    const city = g.city(cityId);
    const army = await this.world.marchArmy(plan.fromId, cityId, PLAYER, 2.6);
    const res = g.resolveCampaign(cityId, plan.p);
    this.world.removeObject(army, 900);
    this.clock.busy = false;
    if (!(res.win && city.id === 'konstantiniyye')) {
      g.queue({
        id: 'campaign_' + g.t + cityId,
        title: res.win ? `${city.name} Fethedildi!` : `${city.name} Kuşatması Başarısız`,
        icon: res.win ? '🏴' : '🩸',
        text: res.win
          ? `Osmanlı ordusu ${city.name} surlarını aştı. Şehir artık Osmanlı mülkü. Kayıp: ${fmt(res.losses)} asker.`
          : `Surlar dayandı. Ordu ${fmt(res.losses)} asker kaybederek geri çekildi.`,
        choices: [{ label: 'Devam' }],
      });
    }
    this.render();
  }

  // ---------- Seçim ----------
  select(id) {
    this.selected = id;
    this.world.select(id);
    this.renderRight();
  }

  // ---------- Çizim ----------
  render() {
    this.renderTop();
    this.renderLeft();
    this.renderRight();
    this.renderBottom();
  }

  renderTop() {
    const g = this.game, s = g.s;
    const net = g.income() - g.expenses();
    $('#topbar').innerHTML = `
      <div class="tb-date"><span class="tb-label">Tarih</span><b>${g.dateStr}</b></div>
      <div class="tb-ruler"><span class="tb-label">Hükümdar</span><b>${g.rulerName()}</b><small>${g.rulerAge()} yaşında</small></div>
      <div class="tb-res" title="Hazine (aylık net)">💰 <b>${fmt(s.treasury)}</b><small class="${net >= 0 ? 'pos' : 'neg'}">${net >= 0 ? '+' : ''}${fmt(net)}</small></div>
      <div class="tb-res" title="Ordu">⚔️ <b>${fmt(s.army)}</b></div>
      <div class="tb-res" title="Donanma (gemi)">⛵ <b>${s.navy}</b></div>
      <div class="tb-res" title="Toplar (Şahi Top)">💣 <b>${s.cannons}</b>${s.greatCannons ? `<small class="gold">+${s.greatCannons} Şahi</small>` : ''}</div>
      <div class="tb-res" title="İstikrar">⚖️ <b>${Math.round(s.stability)}</b></div>
      <div class="tb-res" title="Yeniçeri Sadakati">🛡️ <b>${Math.round(s.janissary)}</b></div>
      <div class="tb-res" title="Prestij">⭐ <b>${Math.round(s.prestige)}</b></div>
      <div class="tb-divan" title="Divan dengesi: Barış Partisi (Çandarlı) ↔ Savaş Partisi (Zağanos)">
        <span>🕊️</span><div class="bar"><div class="bar-fill" style="width:${s.warParty}%;background:linear-gradient(90deg,#c9a227,#b22222)"></div></div><span>🗡️</span>
      </div>`;
  }

  renderLeft() {
    const g = this.game, s = g.s, m = s.mehmed;
    const el = $('#left-panel');
    if (!this.leftOpen) {
      el.className = 'panel collapsed';
      el.innerHTML = `<button class="btn btn-icon" data-action="toggleleft" title="Paneli aç">☰</button>`;
      return;
    }
    el.className = 'panel';
    const age = g.mehmedAge();
    const isRuler = s.ruler === 'mehmed';
    const foci = Object.entries(FOCI).map(([k, f]) =>
      `<button class="chip ${m.focus === k ? 'active' : ''}" data-action="focus" data-arg="${k}" title="${f.desc}">${f.icon} ${f.label}</button>`).join('');
    const tutor = m.tutor ? `<div class="muted">Hocası: <b>${TUTORS[m.tutor].name}</b></div>` : '';
    const logs = s.log.slice(0, 7).map((l) => `<li><span>${l.date}</span>${l.msg}</li>`).join('');
    el.innerHTML = `
      <div class="panel-head"><h3>${isRuler ? '👑' : '🧒'} ${g.mehmedTitle()}</h3>
        <button class="btn btn-icon" data-action="toggleleft" title="Paneli kapat">✕</button></div>
      <div class="muted">${age >= 0 ? `${age} yaşında` : ''} ${!isRuler && s.murad.alive ? '· Veliaht' : ''}</div>
      ${tutor}
      ${bar(m.ilim, '#5dade2', '📜 İlim')}
      ${bar(m.askerlik, '#e74c3c', '⚔️ Askerlik')}
      ${bar(m.idare, '#f4d03f', '🏛️ Devlet İdaresi')}
      ${age >= 4 ? `<div class="sub">Eğitim odağı</div><div class="chips">${foci}</div>` : '<div class="muted small">Eğitim 4 yaşında başlar.</div>'}
      ${!isRuler && s.murad.alive ? `<div class="muted small">Murad Han: ${g.muradAge()} yaşında · Komuta ${s.murad.skill}</div>` : ''}
      ${isRuler && s.murad.alive ? `<div class="muted small">Murad Han Manisa'da inzivada (${g.muradAge()} yaşında)</div>` : ''}
      <div class="sub">📖 Tarihin Akışı</div>
      <div class="hint">${g.historyHint()}</div>
      <div class="sub">🗒️ Vakayiname</div>
      <ul class="log">${logs || '<li class="muted">Henüz kayıt yok.</li>'}</ul>`;
  }

  renderRight() {
    const g = this.game, el = $('#right-panel');
    if (!this.selected) { el.classList.add('hidden'); return; }
    el.classList.remove('hidden');
    const c = g.city(this.selected), x = g.st(c.owner), own = c.owner === PLAYER;
    const color = STATES[c.owner].color;
    let status = '';
    if (!own) {
      if (x.atWar) status = '<span class="tag tag-war">Savaşta</span>';
      else if (x.vassal) status = '<span class="tag tag-vassal">Haraçgüzar</span>';
      else if (x.truceUntil > g.t) status = `<span class="tag tag-truce">Antlaşma (${Math.floor(x.truceUntil / 12)})</span>`;
      else status = '<span class="tag">Barış</span>';
    }
    const isCapital = g.s.capital === c.id;
    let actions = '';
    if (!own) {
      const odds = x.atWar ? g.siegeOdds(c.id) : null;
      const pct = odds ? Math.round(odds.p * 100) : 0;
      const busy = this.clock.busy || g.s.campaignCooldown > 0;
      actions = `
        <div class="sub">Siyaset</div>
        <div class="kv"><span>${x.name}</span><b>Ordu ${fmt(x.army)}</b></div>
        <div class="kv"><span>İlişki</span><b class="${x.relation >= 0 ? 'pos' : 'neg'}">${Math.round(x.relation)}</b></div>
        <div class="btn-grid">
          ${x.atWar
            ? `<button class="btn" data-action="peace" data-arg="${c.owner}">🕊️ Barış Teklif Et</button>`
            : `<button class="btn btn-red" data-action="war" data-arg="${c.owner}">⚔️ Savaş İlan Et</button>`}
          ${!x.atWar && !x.vassal ? `<button class="btn" data-action="tribute" data-arg="${c.owner}">📜 Haraç İste</button>` : ''}
          <button class="btn" data-action="gift" data-arg="${c.owner}">🎁 Hediye (${COSTS.gift.gold})</button>
        </div>
        ${odds ? `
          <div class="sub">Sefer</div>
          <div class="odds"><div class="bar"><div class="bar-fill" style="width:${pct}%;background:${pct > 60 ? '#27ae60' : pct > 35 ? '#e67e22' : '#c0392b'}"></div></div><b>%${pct}</b></div>
          <div class="kv small"><span>Saldırı gücü</span><b>${fmt(odds.attack)}</b></div>
          <div class="kv small"><span>Savunma gücü</span><b>${fmt(odds.defense)}</b></div>
          ${odds.notes.map((n) => `<div class="note">• ${n}</div>`).join('')}
          <button class="btn btn-gold wide" data-action="campaign" data-arg="${c.id}" ${busy ? 'disabled' : ''}>
            ${g.s.campaignCooldown > 0 ? `Ordu dinleniyor (${g.s.campaignCooldown} ay)` : '🏹 Sefere Çık'}</button>` : '<div class="note">Sefere çıkmak için önce savaş ilan etmelisin.</div>'}`;
    }
    el.innerHTML = `
      <div class="panel-head">
        <h3><span class="dot" style="background:${color}"></span>${c.name}${isCapital ? ' 👑' : ''}</h3>
        <button class="btn btn-icon" data-action="close">✕</button>
      </div>
      <div class="muted">${x.name} ${status}</div>
      <div class="kv"><span>Vergi geliri</span><b>${c.tax}/ay</b></div>
      <div class="kv"><span>Sur gücü</span><b>${'▮'.repeat(Math.round(c.walls))}${'▯'.repeat(Math.max(0, 6 - Math.round(c.walls)))}</b></div>
      <div class="kv"><span>Garnizon</span><b>${fmt(c.garrison)}</b></div>
      ${actions}
      <button class="btn wide ghost" data-action="focuscity" data-arg="${c.id}">🎯 Şehre odaklan</button>`;
  }

  renderBottom() {
    const g = this.game, s = g.s, sp = this.clock.speed;
    const speedBtn = (v, label, title) => `<button class="btn btn-sq ${sp === v ? 'active' : ''}" data-action="speed" data-arg="${v}" title="${title}">${label}</button>`;
    const canAbdicate = s.ruler === 'murad' && g.mehmedAge() >= 12;
    const canRecall = s.ruler === 'mehmed' && s.murad.alive;
    $('#bottombar').innerHTML = `
      <div class="time">
        ${speedBtn(0, '⏸', 'Duraklat (Boşluk)')}${speedBtn(1, '▶', 'Normal')}${speedBtn(2, '▶▶', 'Hızlı')}${speedBtn(4, '▶▶▶', 'Çok hızlı')}
        <button class="btn" data-action="step" title="Bir ay ilerlet">+1 Ay</button>
      </div>
      <div class="actions">
        <button class="btn" data-action="recruit" title="${COSTS.recruit.gold} altın">⚔️ Asker Topla <small>${COSTS.recruit.gold}</small></button>
        <button class="btn" data-action="navy" title="${COSTS.navy.gold} altın">⛵ Donanma <small>${COSTS.navy.gold}</small></button>
        <button class="btn" data-action="cannon" title="${COSTS.cannon.gold} altın">💣 ${s.urbanHired ? 'Şahi Top' : 'Top Dök'} <small>${COSTS.cannon.gold}</small></button>
        <button class="btn" data-action="bahsis" title="Yeniçeri +15">🪙 Bahşiş <small>${COSTS.bahsis.gold}</small></button>
        ${!s.rumeliHisari ? `<button class="btn" data-action="rumeli" title="Boğaz'ı kontrol et: Konstantiniyye ablukası için gerekli">🏰 Rumeli Hisarı <small>${COSTS.rumeliHisari.gold}</small></button>` : ''}
        <button class="btn" data-action="divan" data-arg="peace" title="Çandarlı Halil Paşa'yı destekle: İstikrar +4, Savaş Partisi −12">🕊️ Barışçılar</button>
        <button class="btn" data-action="divan" data-arg="war" title="Zağanos Paşa'yı destekle: İstikrar −4, Savaş Partisi +12">🗡️ Savaşçılar</button>
        ${canAbdicate ? '<button class="btn btn-gold" data-action="abdicate">👑 Tahtı Mehmed\'e Bırak</button>' : ''}
        ${canRecall ? '<button class="btn" data-action="recall">👑 Babanı Tahta Çağır</button>' : ''}
      </div>
      <div class="sys">
        <button class="btn" data-action="mapmode" title="Harita görünümünü değiştir (Karma / Siyasi / Coğrafi)">🗺️ ${this.world.mapMode === 'political' ? 'Siyasi' : this.world.mapMode === 'terrain' ? 'Coğrafi' : 'Karma'}</button>
        <button class="btn btn-sq" data-action="save" title="Kaydet">💾</button>
        <button class="btn btn-sq" data-action="load" title="Yükle">📂</button>
      </div>`;
  }

  renderModal() {
    const g = this.game, el = $('#modal');
    const ev = g.pending[0];
    if (!ev) { el.classList.add('hidden'); el.innerHTML = ''; return; }
    const text = typeof ev.text === 'function' ? ev.text(g) : ev.text;
    const choices = ev.choices.map((c, i) => {
      const ok = !c.available || c.available(g);
      if (!ok && c.hide) return '';
      return `<button class="choice ${ok ? '' : 'disabled'}" data-choice="${i}" ${ok ? '' : 'disabled'}>
        <span>${c.label}</span>${c.hint ? `<small>${ok ? c.hint : 'Koşullar sağlanmıyor · ' + c.hint}</small>` : ''}</button>`;
    }).join('');
    el.innerHTML = `<div class="event-card">
      <div class="event-icon">${ev.icon || '📜'}</div>
      <div class="event-date">${g.dateStr}</div>
      <h2>${ev.title}</h2>
      <div class="event-text">${text}</div>
      <div class="choices">${choices}</div>
    </div>`;
    el.classList.remove('hidden');
  }

  confirm(title, text, onYes) {
    this.game.queue({
      id: 'confirm_' + Date.now(), title, icon: '❓', text,
      choices: [{ label: 'Evet', effect: onYes }, { label: 'Vazgeç' }],
    });
  }

  toast(msg, type = 'info') {
    const box = $('#toasts');
    const d = document.createElement('div');
    d.className = `toast ${type}`;
    d.innerHTML = msg;
    box.appendChild(d);
    setTimeout(() => d.classList.add('out'), 3200);
    setTimeout(() => d.remove(), 3800);
    while (box.children.length > 5) box.firstChild.remove();
  }
}
