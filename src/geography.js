// ============================================================
//  Coğrafi sabitler: referans harita (1024x904) ile 1:1 uyumlu
//  dünya boyutları, hisar konumları, donanma ve bölge etiketleri
// ============================================================

export const MAP_W = 300;
export const MAP_H = 265;

/** Referans harita (1024x904) pikselinden 3D dünya [x, z] koordinatına */
export function fromPx(px, py) {
  return [
    Math.round(((px / 1024) - 0.5) * MAP_W * 10) / 10,
    Math.round(((py / 904) - 0.5) * MAP_H * 10) / 10,
  ];
}

// Boğaz'ın en dar noktası (Rumeli & Anadolu Hisarları)
export const RUMELI_HISARI_POS = fromPx(856, 204);
export const ANADOLU_HISARI_POS = fromPx(867, 206);
export const MARMARA_NAVY_CENTER = fromPx(760, 260);

// Stratejik harita bölge & deniz yazıları (uzak kamerada belirir)
export const MAP_LABELS = [
  { text: 'KARADENİZ', pos: fromPx(905, 82), sea: true, size: 1.25 },
  { text: 'MARMARA DENİZİ', pos: fromPx(765, 262), sea: true, size: 0.85 },
  { text: 'EGE DENİZİ', pos: fromPx(518, 455), sea: true, size: 1.3 },
  { text: 'AKDENİZ', pos: fromPx(165, 815), sea: true, size: 1.3 },
  { text: 'İYON DENİZİ', pos: fromPx(65, 580), sea: true, size: 1.05 },
  { text: 'RUMELİ', pos: fromPx(495, 118), sea: false, size: 1.35 },
  { text: 'TRAKYA', pos: fromPx(710, 178), sea: false, size: 1.0 },
  { text: 'ANADOLU', pos: fromPx(865, 418), sea: false, size: 1.4 },
  { text: 'TESELYA', pos: fromPx(308, 398), sea: false, size: 0.9 },
  { text: 'MORA', pos: fromPx(310, 645), sea: false, size: 1.0 },
  { text: 'ARNAVUTLUK', pos: fromPx(128, 225), sea: false, size: 0.95 },
  { text: 'GİRİT', pos: fromPx(518, 845), sea: false, size: 1.0 },
];
