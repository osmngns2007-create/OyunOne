// ============================================================
//  Oyun mantığı: durum, ekonomi, siyaset, savaş, zaman akışı
// ============================================================
import { STATES, CITIES, PLAYER, MONTHS, TUTORS, COSTS } from './data.js';
import { HISTORICAL_EVENTS, RANDOM_EVENTS } from './events.js';

export const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
export const rand = (a, b) => a + Math.random() * (b - a);
const MEHMED_BIRTH = 1432 * 12 + 2; // Mart 1432
const SAVE_KEY = 'fetih_save_v1';

export class Game {
  constructor() {
    this.listeners = {};
    this.reset();
  }

  on(ev, fn) { (this.listeners[ev] ||= []).push(fn); }
  emit(ev, ...args) { (this.listeners[ev] || []).forEach((f) => f(...args)); }

  reset() {
    const states = JSON.parse(JSON.stringify(STATES));
    for (const id in states) {
      Object.assign(states[id], { atWar: false, truceUntil: 0, baseArmy: states[id].army, destroyed: false, vassal: !!states[id].vassal });
    }
    // Bizans ile II. Murad döneminden kalma antlaşma
    states.bizans.truceUntil = 1451 * 12;
    this.state = {
      year: 1432, month: 2,
      ruler: 'murad',
      murad: { alive: true, retired: false, skill: 72 },
      mehmed: { alive: true, ilim: 5, askerlik: 5, idare: 5, focus: 'ilim', tutor: null, sancak: null },
      treasury: 2500, army: 30000, navy: 10, cannons: 0, greatCannons: 0,
      stability: 65, janissary: 65, prestige: 20, warParty: 30,
      capital: 'edirne', rumeliHisari: false, urbanHired: false,
      campaignCooldown: 0, abdicated: false, fatih: false,
      states, cities: JSON.parse(JSON.stringify(CITIES)),
      fired: {}, log: [], over: false,
    };
    this.pending = [];
  }

  // ---------- Yardımcılar ----------
  get s() { return this.state; }
  get cities() { return this.state.cities; }
  get t() { return this.s.year * 12 + this.s.month; }
  get dateStr() { return `${MONTHS[this.s.month]} ${this.s.year}`; }
  city(id) { return this.cities.find((c) => c.id === id); }
  st(id) { return this.s.states[id]; }
  ownedCities(owner = PLAYER) { return this.cities.filter((c) => c.owner === owner); }

  mehmedAge() { return Math.floor((this.t - MEHMED_BIRTH) / 12); }
  muradAge() { return this.s.year - 1404 - (this.s.month < 5 ? 1 : 0); }
  rulerName() {
    if (this.s.ruler === 'murad') return 'Sultan II. Murad';
    return this.s.fatih ? 'Fatih Sultan Mehmed' : 'Sultan II. Mehmed';
  }
  rulerAge() { return this.s.ruler === 'murad' ? this.muradAge() : this.mehmedAge(); }
  mehmedTitle() {
    if (this.s.ruler === 'mehmed') return this.rulerName();
    return this.s.mehmed.sancak ? `Şehzade Mehmed (${this.s.mehmed.sancak} Sancakbeyi)` : 'Şehzade Mehmed';
  }
  commanderSkill() {
    if (this.s.ruler === 'murad') return this.s.murad.skill;
    const m = this.s.mehmed;
    return clamp(m.askerlik - (this.mehmedAge() < 16 ? 15 : 0), 5, 100);
  }

  log(msg) {
    this.s.log.unshift({ date: this.dateStr, msg });
    if (this.s.log.length > 80) this.s.log.pop();
    this.emit('log');
  }
  toast(msg, type = 'info') { this.emit('toast', msg, type); }

  spend(gold) {
    if (this.s.treasury < gold) { this.toast(`Hazine yetersiz (${gold} altın gerekli)`, 'bad'); return false; }
    this.s.treasury -= gold;
    return true;
  }

  // ---------- Ekonomi ----------
  income() {
    const s = this.s;
    const idare = s.ruler === 'murad' ? 0.15 : s.mehmed.idare / 250;
    const tax = this.ownedCities().reduce((a, c) => a + c.tax, 0) * (0.7 + s.stability / 200) * (1 + idare);
    const tribute = Object.values(s.states).filter((x) => x.vassal && !x.destroyed).length * 40;
    return Math.round(tax + tribute);
  }
  expenses() {
    const s = this.s;
    return Math.round(s.army / 1000 * 4.5 + s.navy * 2.5 + s.cannons * 8 + s.greatCannons * 15);
  }

  // ---------- Zaman ----------
  advanceMonth() {
    const s = this.s;
    if (this.pending.length || s.over) return;
    s.month++;
    if (s.month > 11) { s.month = 0; s.year++; }

    // Ekonomi
    s.treasury += this.income() - this.expenses();
    if (s.treasury < 0) {
      s.stability -= 2; s.janissary -= 3;
      if (s.month === 0) this.toast('Hazine borçta! Asker ulufeleri ödenemiyor.', 'bad');
    }

    // İstikrar ve Yeniçeri eğilimi
    const youngSultan = s.ruler === 'mehmed' && this.mehmedAge() < 18;
    const target = clamp(55 + s.prestige / 8 - (youngSultan ? 15 : 0), 20, 80);
    s.stability += Math.sign(target - s.stability) * 0.5;
    s.janissary -= youngSultan ? 0.45 : 0.15;
    s.prestige = Math.max(0, s.prestige - 0.03);
    s.stability = clamp(s.stability, 0, 100);
    s.janissary = clamp(s.janissary, 0, 100);
    if (s.campaignCooldown > 0) s.campaignCooldown--;

    this._growMehmed();
    this._aiTurn();

    // Murad Han'ın vefatı (Şubat 1451)
    if (s.murad.alive && this.t >= 1451 * 12 + 1) this.queue(HISTORICAL_EVENTS.find((e) => e.id === 'murad_olum'));
    // Fatih'in vefatı (Mayıs 1481) — oyun sonu
    if (this.t >= 1481 * 12 + 4 && !s.fired.son) { s.fired.son = true; this.queue(HISTORICAL_EVENTS.find((e) => e.id === 'son')); }

    for (const e of HISTORICAL_EVENTS) {
      if (!s.fired[e.id] && e.when && e.when(this)) { s.fired[e.id] = true; this.queue(e); }
    }
    if (!this.pending.length && Math.random() < 0.08) {
      const pool = RANDOM_EVENTS.filter((e) => !e.when || e.when(this));
      if (pool.length) this.queue(pool[Math.floor(Math.random() * pool.length)]);
    }
    this.emit('change');
  }

  _growMehmed() {
    const m = this.s.mehmed;
    const age = this.mehmedAge();
    if (!m.alive || age < 4) return;
    const rate = age < 20 ? 1 : 0.35;
    for (const k of ['ilim', 'askerlik', 'idare']) {
      let g = (k === m.focus ? 0.22 : 0.06) * rate;
      if (m.tutor && TUTORS[m.tutor].bonus[k]) g += TUTORS[m.tutor].bonus[k] * rate;
      m[k] = clamp(m[k] + g, 0, 100);
    }
    if (m.tutor === 'aksemseddin') this.s.prestige += 0.05;
  }

  _aiTurn() {
    const s = this.s;
    const enemies = Object.entries(s.states).filter(([id, x]) => id !== PLAYER && !x.destroyed);
    for (const [, x] of enemies) {
      x.army = Math.min(x.baseArmy * 1.3, x.army * 1.004 + 20);
      if (!x.atWar) x.relation += Math.sign(-x.relation) * 0.2;
    }
    // Savaştaki düşmanların akınları
    const atWar = enemies.filter(([, x]) => x.atWar);
    for (const [id, x] of atWar) {
      if (Math.random() > 0.06) continue;
      const theirs = this.ownedCities(id);
      const ours = this.ownedCities();
      if (!theirs.length || !ours.length) continue;
      let best = null, bd = Infinity, src = null;
      for (const a of theirs) for (const b of ours) {
        const d = Math.hypot(a.pos[0] - b.pos[0], a.pos[1] - b.pos[1]);
        if (d < bd) { bd = d; best = b; src = a; }
      }
      const attack = x.army * 0.6 * rand(0.8, 1.2);
      const defense = (best.garrison + s.army * 0.25) * best.walls * (1 + this.commanderSkill() / 150);
      this.emit('raid', { from: src.id, to: best.id, stateId: id });
      if (attack > defense) {
        best.owner = id;
        x.army *= 0.85;
        s.stability -= 8; s.prestige -= 5;
        this.log(`${x.short} ordusu ${best.name}'yi ele geçirdi!`);
        this.toast(`${best.name} düştü! (${x.name})`, 'bad');
        this.emit('city', best.id);
      } else {
        x.army *= 0.7;
        s.prestige += 3;
        this.log(`${x.short} ordusunun ${best.name} saldırısı püskürtüldü.`);
        this.toast(`${best.name} önünde ${x.short} saldırısı püskürtüldü.`, 'good');
      }
      break;
    }
    // Zayıflayan düşman barış isteyebilir
    for (const [id, x] of atWar) {
      if (x.army < s.army * 0.5 && Math.random() < 0.04) {
        this.queue({
          id: 'ai_peace_' + id, title: `${x.name} Barış İstiyor`, icon: '🕊️',
          text: `${x.name} elçileri huzura geldi. Savaşın sona ermesi karşılığında 600 altın haraç ödemeyi teklif ediyorlar.`,
          choices: [
            { label: 'Barışı kabul et', hint: '+600 altın, 5 yıl ateşkes', effect: (g) => { g.makePeace(id, 600); } },
            { label: 'Reddet, savaş sürsün', hint: 'Savaş Partisi +5', effect: (g) => { g.s.warParty += 5; } },
          ],
        });
        break;
      }
    }
  }

  // ---------- Olay kuyruğu ----------
  queue(ev) {
    if (!ev) return;
    if (this.pending.some((p) => p.id === ev.id)) return;
    this.pending.push(ev);
    this.emit('event');
  }
  choose(index) {
    const ev = this.pending.shift();
    const choice = ev?.choices?.[index];
    if (choice?.effect) choice.effect(this);
    this._clampAll();
    this.emit('change');
    this.emit('event');
  }
  _clampAll() {
    const s = this.s;
    s.stability = clamp(s.stability, 0, 100);
    s.janissary = clamp(s.janissary, 0, 100);
    s.warParty = clamp(s.warParty, 0, 100);
    s.prestige = Math.max(0, s.prestige);
    s.army = Math.max(0, Math.round(s.army));
    for (const k of ['ilim', 'askerlik', 'idare']) s.mehmed[k] = clamp(s.mehmed[k], 0, 100);
    for (const x of Object.values(s.states)) { x.relation = clamp(x.relation, -100, 100); x.army = Math.round(x.army); }
  }

  // ---------- Hükümdar eylemleri ----------
  recruit() {
    if (!this.spend(COSTS.recruit.gold)) return;
    this.s.army += COSTS.recruit.amount;
    this.toast(`${COSTS.recruit.amount.toLocaleString('tr')} asker yazıldı.`, 'good');
    this.emit('change');
  }
  buildNavy() {
    if (!this.spend(COSTS.navy.gold)) return;
    this.s.navy += COSTS.navy.amount;
    this.toast(`Tersanede ${COSTS.navy.amount} kadırga denize indirildi.`, 'good');
    this.emit('navy'); this.emit('change');
  }
  castCannon() {
    if (!this.spend(COSTS.cannon.gold)) return;
    if (this.s.urbanHired) { this.s.greatCannons++; this.toast('Usta Urban bir Şahi Top döktü!', 'good'); }
    else { this.s.cannons++; this.toast('Bir kuşatma topu döküldü.', 'good'); }
    this.emit('change');
  }
  bahsis() {
    if (!this.spend(COSTS.bahsis.gold)) return;
    this.s.janissary = clamp(this.s.janissary + 15, 0, 100);
    this.toast('Yeniçerilere cülus/sefer bahşişi dağıtıldı.', 'good');
    this.emit('change');
  }
  buildRumeliHisari() {
    if (this.s.rumeliHisari) return;
    if (!this.spend(COSTS.rumeliHisari.gold)) return;
    this.s.rumeliHisari = true;
    this.st('bizans').relation -= 30;
    this.s.warParty += 10;
    this.log('Boğazkesen (Rumeli Hisarı) inşa edildi. Boğaz artık Osmanlı denetiminde.');
    this.toast('Rumeli Hisarı tamamlandı! Boğaz kontrol altında.', 'good');
    this.emit('change');
  }
  divan(side) {
    const s = this.s;
    if (side === 'war') { s.warParty += 12; s.stability -= 4; this.toast('Zağanos ve Şahabeddin Paşaların savaş fikri güçlendi.'); }
    else { s.warParty -= 12; s.stability += 4; this.toast('Çandarlı Halil Paşa\'nın barış siyaseti güçlendi.'); }
    this._clampAll(); this.emit('change');
  }
  setFocus(f) { this.s.mehmed.focus = f; this.emit('change'); }

  abdicate() {
    const s = this.s;
    if (s.ruler !== 'murad' || this.mehmedAge() < 12) return;
    s.ruler = 'mehmed'; s.abdicated = true; s.murad.retired = true;
    s.warParty += 15;
    this.log('Murad Han tahtı oğlu Mehmed\'e bırakarak Manisa\'ya çekildi.');
    this.toast('II. Mehmed tahta çıktı!', 'good');
    this.emit('ruler'); this.emit('change');
  }
  recallFather() {
    const s = this.s;
    if (s.ruler !== 'mehmed' || !s.murad.alive) return;
    s.ruler = 'murad'; s.murad.retired = false; s.mehmed.sancak = 'Manisa';
    s.warParty -= 10;
    this.log('Murad Han yeniden tahta geçti. Şehzade Mehmed Manisa\'ya gönderildi.');
    this.toast('II. Murad yeniden tahtta.', 'info');
    this.emit('ruler'); this.emit('change');
  }

  // ---------- Diplomasi ----------
  declareWar(id) {
    const s = this.s, x = this.st(id);
    if (x.atWar || x.destroyed) return;
    let msg = `${x.name}'na savaş ilan edildi.`;
    if (x.truceUntil > this.t) { s.stability -= 15; s.prestige -= 8; msg += ' Antlaşma bozuldu (İstikrar −15, Prestij −8).'; }
    if (x.vassal) { s.stability -= 8; x.vassal = false; msg += ' Haraçgüzar bağı koptu.'; }
    if (id === 'bizans' && s.warParty < 50) { s.stability -= 12; msg += ' Çandarlı ve Divan bu savaşa karşı! (İstikrar −12)'; }
    x.atWar = true; x.truceUntil = 0; x.relation = Math.min(x.relation, -60);
    // Bizans'a savaş: Ceneviz tarafsız ama gergin, Venedik endişeli
    if (id === 'bizans') { this.st('venedik').relation -= 15; this.st('ceneviz').relation -= 10; }
    this._clampAll();
    this.log(msg); this.toast(msg, 'bad'); this.emit('change');
  }
  makePeace(id, tribute = 0) {
    const x = this.st(id);
    x.atWar = false; x.truceUntil = this.t + 60; x.relation = Math.max(x.relation, -10);
    if (tribute) this.s.treasury += tribute;
    this.log(`${x.name} ile barış yapıldı${tribute ? ` (${tribute} altın savaş tazminatı)` : ''}.`);
    this.emit('change');
  }
  offerPeace(id) {
    const s = this.s, x = this.st(id);
    const p = clamp(0.3 + (s.army - x.army) / (s.army + x.army) * 0.5 + x.relation / 300, 0.1, 0.9);
    if (Math.random() < p) {
      const tribute = s.army > x.army * 1.5 ? 400 : 0;
      this.makePeace(id, tribute);
      this.toast(`${x.short} barışı kabul etti.`, 'good');
    } else {
      s.prestige -= 3;
      this.toast(`${x.short} barış teklifini reddetti.`, 'bad');
    }
    this._clampAll(); this.emit('change');
  }
  demandTribute(id) {
    const s = this.s, x = this.st(id);
    if (x.vassal || x.atWar) return;
    const p = clamp((s.army / (x.army + 1)) * 0.12 + x.relation / 250 + s.prestige / 400, 0.03, 0.85);
    if (Math.random() < p) {
      x.vassal = true; s.prestige += 8;
      this.log(`${x.name} haraç vermeyi kabul ederek Osmanlı'ya tâbi oldu.`);
      this.toast(`${x.short} artık haraçgüzar!`, 'good');
    } else {
      x.relation -= 25; s.prestige -= 2;
      this.toast(`${x.short} haraç talebini reddetti.`, 'bad');
    }
    this._clampAll(); this.emit('change');
  }
  sendGift(id) {
    if (!this.spend(COSTS.gift.gold)) return;
    this.st(id).relation += 15;
    this.toast(`${this.st(id).short} sarayına hediyeler gönderildi.`, 'good');
    this._clampAll(); this.emit('change');
  }

  // ---------- Sefer ----------
  siegeOdds(cityId) {
    const s = this.s, c = this.city(cityId), x = this.st(c.owner);
    const skill = this.commanderSkill();
    const attack = s.army * (1 + skill / 100) * (0.75 + s.janissary / 200);
    const cannonPower = s.cannons * 0.35 + s.greatCannons * 0.9;
    let walls = c.walls / (1 + cannonPower);
    let defense = (x.army * 0.35 + c.garrison) * Math.max(1, walls);
    const notes = [];
    if (c.id === 'konstantiniyye') {
      const blockade = s.rumeliHisari && s.navy >= 40;
      if (!blockade) { defense *= 1.6; notes.push('Deniz yolu açık: şehir ikmal alıyor (Rumeli Hisarı + 40 gemi gerekli)'); }
      else notes.push('Abluka tam: Boğaz ve Marmara kontrolde');
      if (!s.greatCannons) notes.push('Theodosius surları Şahi Top olmadan zor aşılır');
    }
    const p = clamp(attack / (attack + defense), 0.05, 0.95);
    return { p, attack: Math.round(attack), defense: Math.round(defense), notes };
  }

  planCampaign(cityId) {
    const s = this.s, c = this.city(cityId), x = this.st(c.owner);
    if (c.owner === PLAYER) return { ok: false, msg: 'Bu şehir zaten bizim.' };
    if (!x.atWar) return { ok: false, msg: `Önce ${x.short}'a savaş ilan etmelisin.` };
    if (s.campaignCooldown > 0) return { ok: false, msg: `Ordu dinleniyor (${s.campaignCooldown} ay).` };
    if (s.army < 5000) return { ok: false, msg: 'Sefer için en az 5.000 asker gerekli.' };
    const ours = this.ownedCities();
    let from = ours[0], bd = Infinity;
    for (const o of ours) { const d = Math.hypot(o.pos[0] - c.pos[0], o.pos[1] - c.pos[1]); if (d < bd) { bd = d; from = o; } }
    s.campaignCooldown = 3;
    return { ok: true, fromId: from.id, ...this.siegeOdds(cityId) };
  }

  resolveCampaign(cityId, p) {
    const s = this.s, c = this.city(cityId), x = this.st(c.owner);
    const win = Math.random() < p;
    const lossRate = win ? rand(0.06, 0.16) : rand(0.2, 0.35);
    const losses = Math.round(s.army * lossRate);
    s.army -= losses;
    if (this.s.ruler === 'mehmed') s.mehmed.askerlik = clamp(s.mehmed.askerlik + 2, 0, 100);
    if (win) {
      x.army *= 0.65;
      s.prestige += c.type === 'great' ? 40 : 8;
      s.janissary += 6;
      const oldName = c.name, oldOwner = x.name;
      this.conquer(c);
      this.log(`${oldName} fethedildi! (${oldOwner})`);
    } else {
      s.prestige -= 6; s.janissary -= 8; s.stability -= 4;
      this.log(`${c.name} kuşatması başarısız oldu.`);
    }
    this._clampAll(); this.emit('change');
    return { win, losses, city: c };
  }

  conquer(c) {
    const prev = c.owner;
    c.owner = PLAYER;
    this.emit('city', c.id);
    if (c.id === 'konstantiniyye') this.queue(HISTORICAL_EVENTS.find((e) => e.id === 'fetih'));
    const x = this.st(prev);
    if (!this.ownedCities(prev).length) {
      x.destroyed = true; x.atWar = false;
      this.log(`${x.name} tarih sahnesinden silindi.`);
    }
  }

  // ---------- Tarih rehberi ----------
  historyHint() {
    const t = this.t, s = this.s;
    const steps = [
      [1437 * 12, '1437: Küçük Mehmed, sancağa çıkarılıp devlet idaresini öğrenmeye başladı.'],
      [1443 * 12 + 6, '1443: Ağabeyi Alaaddin Ali\'nin ölümüyle Mehmed tek veliaht oldu; Molla Gürânî hocası atandı.'],
      [1444 * 12 + 8, '1444: Segedin barışının ardından Murad Han tahtı 12 yaşındaki Mehmed\'e bıraktı.'],
      [1444 * 12 + 11, 'Kasım 1444: Haçlılar barışı bozdu. Mehmed babasını çağırdı; Varna Zaferi kazanıldı.'],
      [1446 * 12 + 6, '1446: Buçuktepe Yeniçeri ayaklanması üzerine Murad Han tahta geri döndü.'],
      [1448 * 12 + 10, '1448: II. Kosova Savaşı — genç Mehmed babasının yanında savaştı.'],
      [1451 * 12 + 2, '1451: Murad Han vefat etti; Mehmed ikinci kez ve kalıcı olarak tahta çıktı.'],
      [1452 * 12 + 8, '1452: Boğazkesen (Rumeli Hisarı) inşa edildi; Usta Urban Şahi topları döktü.'],
      [1453 * 12 + 5, '29 Mayıs 1453: 53 gün süren kuşatmanın ardından Konstantiniyye fethedildi.'],
      [1481 * 12 + 5, 'Fetih sonrası: Sırbistan, Mora, Trabzon, Kırım, Otranto… Cihan devleti yolunda.'],
    ];
    if (s.fired.fetih) return 'Konstantiniyye artık İslambol! Tarihte Fatih bundan sonra Sırbistan, Mora, Trabzon ve Otranto\'yu aldı. Sen nereye yöneleceksin?';
    const next = steps.find(([when]) => when > t);
    return next ? next[1] : steps[steps.length - 1][1];
  }

  // ---------- Kayıt ----------
  save() {
    localStorage.setItem(SAVE_KEY, JSON.stringify(this.state));
    this.toast('Oyun kaydedildi.', 'good');
  }
  hasSave() { return !!localStorage.getItem(SAVE_KEY); }
  load() {
    const raw = localStorage.getItem(SAVE_KEY);
    if (!raw) return false;
    this.state = JSON.parse(raw);
    for (const c of this.state.cities) {
      const ref = CITIES.find((x) => x.id === c.id);
      if (ref) c.pos = ref.pos.slice();
    }
    this.pending = [];
    this.emit('reload'); this.emit('change');
    this.toast('Kayıt yüklendi.', 'good');
    return true;
  }
}
