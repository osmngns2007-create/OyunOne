// ============================================================
//  Oyun verileri: devletler, şehirler, karakterler
//  Koordinatlar referans haritadaki gerçek konumlara göredir.
//  Harita boyutu: MAP_W = 300, MAP_H = 265 (1024x904 oranlı)
//  x: batı(-) / doğu(+)   z: kuzey(-) / güney(+)
// ============================================================

export const PLAYER = 'osmanli';

export const STATES = {
  osmanli: { name: 'Osmanlı Devleti', short: 'Osmanlı', color: '#b22222', army: 30000, relation: 100 },
  bizans: { name: 'Bizans İmparatorluğu', short: 'Bizans', color: '#6c3483', army: 8000, relation: 30 },
  ceneviz: { name: 'Ceneviz (Galata & Midilli)', short: 'Ceneviz', color: '#2874a6', army: 2500, relation: 40 },
  macar: { name: 'Macar Krallığı', short: 'Macar', color: '#1e8449', army: 28000, relation: -30 },
  sirp: { name: 'Sırp Despotluğu', short: 'Sırp', color: '#b7950b', army: 9000, relation: 10, vassal: true },
  karaman: { name: 'Anadolu Beylikleri (Karaman)', short: 'Karaman', color: '#148f77', army: 16000, relation: -15 },
  venedik: { name: 'Venedik Cumhuriyeti', short: 'Venedik', color: '#ca6f1e', army: 11000, relation: 10 },
  arnavut: { name: 'Arnavut Beylikleri', short: 'Arnavut', color: '#5d6d7e', army: 6000, relation: 0 },
  rodos: { name: 'Rodos Şövalyeleri', short: 'Rodos', color: '#922b21', army: 4500, relation: -20 },
  trabzon: { name: 'Trabzon Rum İmparatorluğu', short: 'Trabzon', color: '#a04000', army: 4000, relation: 20 },
};

// Referans harita (1024x904) piksellerinden dünya koordinatına dönüşüm
const fromPx = (px, py) => [
  Math.round(((px / 1024) - 0.5) * 300 * 10) / 10,
  Math.round(((py / 904) - 0.5) * 265 * 10) / 10,
];

// type: capital | great | city
export const CITIES = [
  { id: 'edirne', name: 'Edirne', owner: 'osmanli', pos: fromPx(656, 132), type: 'capital', tax: 60, walls: 2, garrison: 4000 },
  { id: 'filibe', name: 'Filibe', owner: 'osmanli', pos: fromPx(502, 102), type: 'city', tax: 30, walls: 1.5, garrison: 1600 },
  { id: 'uskup', name: 'Üsküp', owner: 'osmanli', pos: fromPx(244, 136), type: 'city', tax: 25, walls: 1.5, garrison: 1500 },
  { id: 'gelibolu', name: 'Gelibolu', owner: 'osmanli', pos: fromPx(672, 278), type: 'city', tax: 25, walls: 1.5, garrison: 1500, port: true },
  { id: 'selanik', name: 'Selanik', owner: 'osmanli', pos: fromPx(364, 260), type: 'city', tax: 35, walls: 2, garrison: 1800, port: true },
  { id: 'bursa', name: 'Bursa', owner: 'osmanli', pos: fromPx(866, 304), type: 'city', tax: 45, walls: 1.5, garrison: 2200 },
  { id: 'manisa', name: 'Manisa', owner: 'osmanli', pos: fromPx(748, 484), type: 'city', tax: 30, walls: 1.2, garrison: 1500 },
  { id: 'konstantiniyye', name: 'Konstantiniyye', owner: 'bizans', pos: fromPx(838, 221), type: 'great', tax: 120, walls: 6, garrison: 7000, port: true },
  { id: 'galata', name: 'Galata', owner: 'ceneviz', pos: fromPx(853, 198), type: 'city', tax: 40, walls: 2, garrison: 1000, port: true },
  { id: 'midilli', name: 'Midilli', owner: 'ceneviz', pos: fromPx(642, 434), type: 'city', tax: 22, walls: 2, garrison: 1000, port: true },
  { id: 'mistra', name: 'Mistra', owner: 'bizans', pos: fromPx(316, 686), type: 'city', tax: 25, walls: 2.2, garrison: 1500 },
  { id: 'novobrdo', name: 'Novo Brdo', owner: 'sirp', pos: fromPx(246, 42), type: 'city', tax: 35, walls: 2.5, garrison: 2500 },
  { id: 'kroya', name: 'Akçahisar', owner: 'arnavut', pos: fromPx(108, 150), type: 'city', tax: 18, walls: 3, garrison: 2000 },
  { id: 'egriboz', name: 'Eğriboz', owner: 'venedik', pos: fromPx(424, 506), type: 'city', tax: 30, walls: 2.5, garrison: 1800, port: true },
  { id: 'atina', name: 'Atina', owner: 'venedik', pos: fromPx(424, 568), type: 'city', tax: 28, walls: 2, garrison: 1500, port: true },
  { id: 'kandiye', name: 'Kandiye (Girit)', owner: 'venedik', pos: fromPx(540, 824), type: 'city', tax: 35, walls: 3, garrison: 2400, port: true },
  { id: 'rodos', name: 'Rodos', owner: 'rodos', pos: fromPx(804, 756), type: 'city', tax: 28, walls: 4, garrison: 2800, port: true },
  { id: 'kutahya', name: 'Kütahya', owner: 'karaman', pos: fromPx(972, 394), type: 'city', tax: 38, walls: 2.2, garrison: 3200 },
];

export const MONTHS = ['Ocak', 'Şubat', 'Mart', 'Nisan', 'Mayıs', 'Haziran', 'Temmuz', 'Ağustos', 'Eylül', 'Ekim', 'Kasım', 'Aralık'];

export const TUTORS = {
  gurani: { name: 'Molla Gürânî', desc: 'Sert ama büyük âlim. İlim gelişimini hızlandırır.', bonus: { ilim: 0.18, idare: 0.04 } },
  aksemseddin: { name: 'Akşemseddin', desc: 'Manevi rehber. Fetih idealini aşılar; ilim ve idare.', bonus: { ilim: 0.1, idare: 0.08 }, prestige: 0.05 },
  zaganos: { name: 'Zağanos Paşa', desc: 'Lala ve komutan. Askerlik gelişimini hızlandırır.', bonus: { askerlik: 0.18 } },
};

export const FOCI = {
  ilim: { label: 'İlim', icon: '📜', desc: 'Diller, ilahiyat, matematik' },
  askerlik: { label: 'Kılıç', icon: '⚔️', desc: 'Binicilik, okçuluk, sefer usulü' },
  idare: { label: 'Devlet', icon: '🏛️', desc: 'Divan usulü, maliye, adalet' },
};

export const COSTS = {
  recruit: { gold: 600, amount: 5000 },
  navy: { gold: 800, amount: 10 },
  cannon: { gold: 1200, amount: 1 },
  bahsis: { gold: 500 },
  gift: { gold: 300 },
  rumeliHisari: { gold: 2500 },
  urban: { gold: 1000 },
};
