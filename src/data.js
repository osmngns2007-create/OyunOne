// ============================================================
//  Oyun verileri: devletler, şehirler, karakterler
//  Harita koordinatları stilize edilmiştir (gerçek ölçekli değildir).
//  x: batı(-) / doğu(+)   z: kuzey(-) / güney(+)
// ============================================================

export const PLAYER = 'osmanli';

export const STATES = {
  osmanli: { name: 'Osmanlı Devleti', short: 'Osmanlı', color: '#b22222', army: 30000, relation: 100 },
  bizans: { name: 'Bizans İmparatorluğu', short: 'Bizans', color: '#6c3483', army: 8000, relation: 30 },
  ceneviz: { name: 'Ceneviz (Galata)', short: 'Ceneviz', color: '#2874a6', army: 1500, relation: 40 },
  macar: { name: 'Macar Krallığı', short: 'Macar', color: '#1e8449', army: 28000, relation: -30 },
  sirp: { name: 'Sırp Despotluğu', short: 'Sırp', color: '#b7950b', army: 9000, relation: 10, vassal: true },
  karaman: { name: 'Karamanoğulları', short: 'Karaman', color: '#148f77', army: 16000, relation: -15 },
  venedik: { name: 'Venedik Cumhuriyeti', short: 'Venedik', color: '#ca6f1e', army: 9000, relation: 10 },
  arnavut: { name: 'Arnavut Beylikleri', short: 'Arnavut', color: '#5d6d7e', army: 6000, relation: 0 },
  trabzon: { name: 'Trabzon Rum İmparatorluğu', short: 'Trabzon', color: '#a04000', army: 4000, relation: 20 },
};

// type: capital | great | city
export const CITIES = [
  { id: 'edirne', name: 'Edirne', owner: 'osmanli', pos: [-45, -12], type: 'capital', tax: 60, walls: 2, garrison: 4000 },
  { id: 'gelibolu', name: 'Gelibolu', owner: 'osmanli', pos: [-54, 12], type: 'city', tax: 25, walls: 1.5, garrison: 1500, port: true },
  { id: 'bursa', name: 'Bursa', owner: 'osmanli', pos: [12, 42], type: 'city', tax: 45, walls: 1.5, garrison: 2000 },
  { id: 'selanik', name: 'Selanik', owner: 'osmanli', pos: [-97, 18], type: 'city', tax: 35, walls: 2, garrison: 1500 },
  { id: 'varna', name: 'Varna', owner: 'osmanli', pos: [-14, -44], type: 'city', tax: 20, walls: 1.5, garrison: 1200 },
  { id: 'manisa', name: 'Manisa', owner: 'osmanli', pos: [-28, 72], type: 'city', tax: 30, walls: 1.2, garrison: 1500 },
  { id: 'konstantiniyye', name: 'Konstantiniyye', owner: 'bizans', pos: [19, 8], type: 'great', tax: 120, walls: 6, garrison: 7000 },
  { id: 'galata', name: 'Galata', owner: 'ceneviz', pos: [24, -4], type: 'city', tax: 40, walls: 2, garrison: 1000 },
  { id: 'mistra', name: 'Mistra', owner: 'bizans', pos: [-112, 78], type: 'city', tax: 25, walls: 2, garrison: 1500 },
  { id: 'semendire', name: 'Semendire', owner: 'sirp', pos: [-78, -76], type: 'city', tax: 30, walls: 2.5, garrison: 2500 },
  { id: 'belgrad', name: 'Belgrad', owner: 'macar', pos: [-98, -92], type: 'city', tax: 40, walls: 3.5, garrison: 5000 },
  { id: 'konya', name: 'Konya', owner: 'karaman', pos: [78, 72], type: 'city', tax: 40, walls: 2, garrison: 3500 },
  { id: 'trabzon', name: 'Trabzon', owner: 'trabzon', pos: [104, -36], type: 'city', tax: 35, walls: 3, garrison: 2500 },
  { id: 'kroya', name: 'Akçahisar', owner: 'arnavut', pos: [-128, -18], type: 'city', tax: 15, walls: 3, garrison: 2000 },
  { id: 'egriboz', name: 'Eğriboz', owner: 'venedik', pos: [-80, 52], type: 'city', tax: 30, walls: 2.5, garrison: 1800, port: true, island: true },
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
