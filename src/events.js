// ============================================================
//  Olaylar: tarihî olaylar (tarihe bağlı) ve rastgele olaylar
//  Her olayda oyuncu seçim yapar; "tarihî" seçenek işaretlidir
//  ama oyuncu tarihi farklı yazmakta serbesttir.
// ============================================================

const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const T = (y, m) => y * 12 + m; // m: 0=Ocak

/** Meydan muharebesi çözümü; sonucu ayrı bir bildirim olarak kuyruğa ekler */
function fieldBattle(g, { enemy, skill, enemyMult = 1, name, onWin, onLose }) {
  const s = g.s, x = g.st(enemy);
  const us = s.army * (1 + skill / 100) * (0.75 + s.janissary / 200);
  const them = x.army * enemyMult;
  const p = clamp(us / (us + them), 0.05, 0.95);
  const win = Math.random() < p;
  const losses = Math.round(s.army * (win ? 0.12 : 0.3));
  s.army -= losses;
  x.army = Math.round(x.army * (win ? 0.35 : 0.8));
  if (win) { s.prestige += 15; s.janissary += 6; onWin && onWin(g); }
  else { s.prestige -= 10; s.stability -= 8; s.janissary -= 6; onLose && onLose(g); }
  g.log(`${name}: ${win ? 'ZAFER' : 'BOZGUN'} (kayıp ${losses.toLocaleString('tr')} asker, başarı şansı %${Math.round(p * 100)})`);
  g.queue({
    id: 'res_' + name + g.t, title: win ? `${name} Zaferi!` : `${name} Bozgunu`, icon: win ? '🏆' : '💀',
    text: win
      ? `Osmanlı ordusu ${x.name} kuvvetlerini dağıttı. ${losses.toLocaleString('tr')} şehit verildi. Zafer haberleri bütün memlekete yayılıyor.`
      : `Ordu ağır bir yenilgi aldı; ${losses.toLocaleString('tr')} asker kaybedildi. Divan'da huzursuzluk var.`,
    choices: [{ label: 'Devam' }],
  });
  return win;
}

export const HISTORICAL_EVENTS = [
  {
    id: 'dogum', title: 'Bir Şehzade Doğdu', icon: '👶',
    text: '30 Mart 1432, Edirne Sarayı. Sultan II. Murad\'ın Hüma Hatun\'dan bir oğlu dünyaya geldi. Adını <b>Mehmed</b> koydular. Bu çocuğun bir gün dünyanın en büyük şehrini fethedeceğini o gün henüz kimse bilmiyordu…',
    choices: [
      { label: 'Müjdeyi bütün memlekete duyur', hint: 'Prestij +5', effect: (g) => { g.s.prestige += 5; g.log('Şehzade Mehmed dünyaya geldi.'); } },
      { label: 'Fukaraya sadaka ve aş dağıt', hint: '−200 altın · İstikrar +6', effect: (g) => { g.s.treasury -= 200; g.s.stability += 6; g.log('Şehzade Mehmed dünyaya geldi; şükür sadakaları dağıtıldı.'); } },
    ],
  },
  {
    id: 'amasya', when: (g) => g.t >= T(1437, 3), title: 'Şehzade Sancağa', icon: '🏯',
    text: 'Osmanlı geleneğinde şehzadeler küçük yaşta bir sancağa gönderilir, yanlarındaki lalalar ile devlet idaresini öğrenirler. Altı yaşındaki Mehmed için karar vakti.',
    choices: [
      { label: 'Amasya Sancağı\'na gönder (tarihî)', hint: 'Mehmed: Devlet +4', effect: (g) => { g.s.mehmed.sancak = 'Amasya'; g.s.mehmed.idare += 4; g.log('Şehzade Mehmed Amasya sancağına çıkarıldı.'); } },
      { label: 'Sarayda, babasının yanında kalsın', hint: 'Mehmed: İlim +3 · İstikrar +2', effect: (g) => { g.s.mehmed.ilim += 3; g.s.stability += 2; } },
    ],
  },
  {
    id: 'alaaddin', when: (g) => g.t >= T(1443, 5), title: 'Saray Yasta', icon: '🕯️',
    text: 'Murad Han\'ın büyük oğlu ve veliahdı Şehzade Alaaddin Ali, Amasya\'da genç yaşta vefat etti. Sultan derin bir üzüntü içinde. Artık tahtın tek varisi <b>Mehmed</b>.',
    choices: [
      { label: 'Mehmed\'i Manisa Sancakbeyi yap (tarihî)', hint: 'Mehmed: Devlet +3', effect: (g) => { g.s.mehmed.sancak = 'Manisa'; g.s.mehmed.idare += 3; g.s.stability -= 4; g.log('Şehzade Alaaddin vefat etti. Mehmed Manisa\'ya gönderildi.'); } },
      { label: 'Mehmed\'i Edirne\'ye, yanına çağır', hint: 'Mehmed: İlim +2 · İstikrar −2', effect: (g) => { g.s.mehmed.sancak = null; g.s.mehmed.ilim += 2; g.s.stability -= 2; } },
    ],
  },
  {
    id: 'hoca', when: (g) => g.t >= T(1443, 7), title: 'Şehzadeye Hoca', icon: '📚',
    text: 'Şehzade Mehmed derslerine pek ilgi göstermiyor, hocalarını dinlemiyor. Murad Han, oğlunun eğitimini sıkı ellere teslim etmek istiyor. Rivayete göre seçilen hocanın eline bir de değnek verilecek…',
    choices: [
      { label: 'Molla Gürânî (tarihî)', hint: 'İlim gelişimi çok hızlanır', effect: (g) => { g.s.mehmed.tutor = 'gurani'; g.log('Molla Gürânî şehzadeye hoca tayin edildi.'); } },
      { label: 'Akşemseddin', hint: 'İlim + Devlet + Prestij', effect: (g) => { g.s.mehmed.tutor = 'aksemseddin'; g.log('Akşemseddin şehzadenin manevi rehberi oldu.'); } },
      { label: 'Zağanos Paşa', hint: 'Askerlik gelişimi çok hızlanır', effect: (g) => { g.s.mehmed.tutor = 'zaganos'; g.log('Zağanos Paşa şehzadeye lala tayin edildi.'); } },
    ],
  },
  {
    id: 'segedin', when: (g) => g.t >= T(1444, 5) && !g.st('macar').destroyed, title: 'Segedin Masası', icon: '📜',
    text: 'Macar Kralı ve Erdel Beyi Hunyadi Yanoş ile uzun süren savaşlar devleti yordu. Karamanoğlu da Anadolu\'da fırsat kolluyor. Macar elçileri 10 yıllık bir barış teklif ediyor.',
    choices: [
      { label: 'Segedin Antlaşması: 10 yıl barış (tarihî)', hint: 'Macar ile ateşkes · İstikrar +5', effect: (g) => { const x = g.st('macar'); x.atWar = false; x.truceUntil = g.t + 120; x.relation += 30; g.s.stability += 5; g.log('Segedin Antlaşması imzalandı.'); } },
      { label: 'Barışı reddet, savaş sürsün', hint: 'Macar ile savaş · Savaş Partisi +10', effect: (g) => { g.st('macar').atWar = true; g.s.warParty += 10; g.log('Macar barış teklifi reddedildi.'); } },
    ],
  },
  {
    id: 'feragat', when: (g) => g.t >= T(1444, 7) && g.s.ruler === 'murad' && !g.s.abdicated && g.mehmedAge() >= 12, title: 'Tahttan Feragat', icon: '👑',
    text: 'Oğlunun ölümüyle sarsılan, savaşlardan yorulan Murad Han dünya işlerinden el çekmek istiyor. 12 yaşındaki Mehmed\'i Çandarlı Halil Paşa\'nın gözetiminde tahta oturtup Manisa\'ya çekilmeyi düşünüyor.<br><br><i>Tahtı bırakırsan oyuna Mehmed olarak devam edersin.</i>',
    choices: [
      { label: 'Tahtı Mehmed\'e bırak (tarihî)', hint: 'Mehmed padişah olur · Genç sultan: İstikrar düşer', effect: (g) => g.abdicate() },
      { label: 'Tahtta kal', hint: 'İstikrar +3', effect: (g) => { g.s.stability += 3; g.log('Murad Han tahtta kalmaya karar verdi.'); } },
    ],
  },
  {
    id: 'varna', when: (g) => g.t >= T(1444, 9) && !g.st('macar').destroyed, title: 'Haçlı Ordusu Tuna\'yı Geçti!', icon: '⚔️',
    text: (g) => (g.s.ruler === 'mehmed'
      ? 'Papa\'nın teşvikiyle Macar Kralı Ulaszlo ve Hunyadi, Segedin\'deki yeminlerini bozarak büyük bir Haçlı ordusuyla Varna\'ya yürüyor. Divan genç padişahın komutasından endişeli. Çandarlı, Murad Han\'ın çağrılmasını öneriyor.<br><br><i>"Eğer padişah sizseniz, gelip ordunuzun başına geçin; yok eğer padişah bensem size emrediyorum, gelip ordumun başına geçin!"</i>'
      : 'Papa\'nın teşvikiyle Macar Kralı Ulaszlo ve Hunyadi, barışı bozarak büyük bir Haçlı ordusuyla Varna\'ya yürüyor. Ordunun başına geçme vakti!'),
    choices: [
      {
        label: 'Babamı ordunun başına çağır (tarihî)', hint: 'II. Murad komuta eder (yüksek beceri)',
        available: (g) => g.s.ruler === 'mehmed' && g.s.murad.alive, hide: true,
        effect: (g) => { g.st('macar').atWar = true; g.st('macar').truceUntil = 0; fieldBattle(g, { enemy: 'macar', skill: g.s.murad.skill, enemyMult: 1.2, name: 'Varna', onWin: (g) => { g.s.mehmed.askerlik += 3; } }); },
      },
      {
        label: 'Orduyu bizzat ben yöneteceğim', hint: 'Mehmed komuta eder (Askerlik becerisine bağlı)',
        available: (g) => g.s.ruler === 'mehmed', hide: true,
        effect: (g) => { g.st('macar').atWar = true; g.st('macar').truceUntil = 0; fieldBattle(g, { enemy: 'macar', skill: g.commanderSkill(), enemyMult: 1.2, name: 'Varna', onWin: (g) => { g.s.prestige += 15; g.s.mehmed.askerlik += 8; } }); },
      },
      {
        label: 'Ordunun başında Varna\'ya yürü', hint: 'II. Murad komuta eder',
        available: (g) => g.s.ruler === 'murad', hide: true,
        effect: (g) => { g.st('macar').atWar = true; g.st('macar').truceUntil = 0; fieldBattle(g, { enemy: 'macar', skill: g.s.murad.skill, enemyMult: 1.2, name: 'Varna' }); },
      },
      {
        label: 'Kalelere çekil, savunmada kal', hint: 'Prestij −12 · Macar ile savaş başlar',
        effect: (g) => { g.st('macar').atWar = true; g.st('macar').truceUntil = 0; g.s.prestige -= 12; g.s.stability -= 5; },
      },
    ],
  },
  {
    id: 'bucuktepe', when: (g) => g.t >= T(1446, 4) && g.s.ruler === 'mehmed' && g.s.murad.alive && g.mehmedAge() < 16, title: 'Buçuktepe İsyanı', icon: '🔥',
    text: 'Yeniçeriler Edirne\'de ayaklandı! Ulufelerinin artırılmasını istiyor, genç padişaha boyun eğmek istemiyorlar. Çarşılar yağmalanıyor. Çandarlı Halil Paşa gizlice Murad Han\'ı tahta geri çağırıyor.',
    choices: [
      { label: 'Tahtı babama geri ver (tarihî)', hint: 'II. Murad tekrar padişah olur', effect: (g) => { g.s.janissary += 20; g.recallFather(); } },
      { label: 'Bahşiş dağıt ve tahtta kal', hint: '−1500 altın · Yeniçeri +30 · İstikrar −8', available: (g) => g.s.treasury >= 1500, effect: (g) => { g.s.treasury -= 1500; g.s.janissary += 30; g.s.stability -= 8; g.s.warParty += 5; g.log('İsyancılara bahşiş dağıtıldı; II. Mehmed tahtta kaldı.'); } },
      {
        label: 'İsyanı kılıçla bastır', hint: 'Riskli! Başarı Askerlik becerisine bağlı',
        effect: (g) => {
          const p = clamp(0.3 + g.commanderSkill() / 200 + g.s.prestige / 400, 0.1, 0.85);
          if (Math.random() < p) { g.s.janissary = 45; g.s.stability -= 10; g.s.army = Math.round(g.s.army * 0.9); g.s.prestige += 6; g.log('Buçuktepe isyanı kanlı şekilde bastırıldı.'); g.toast('İsyan bastırıldı!', 'good'); }
          else { g.s.stability -= 15; g.recallFather(); g.toast('İsyan bastırılamadı; Murad Han tahta döndü.', 'bad'); }
        },
      },
    ],
  },
  {
    id: 'kosova', when: (g) => g.t >= T(1448, 9) && !g.st('macar').destroyed, title: 'Hunyadi Yeniden Geliyor', icon: '🐎',
    text: (g) => `Hunyadi Yanoş büyük bir orduyla Kosova Ovası'na indi. ${g.s.ruler === 'murad' && g.mehmedAge() >= 16 ? '16 yaşındaki Şehzade Mehmed de ilk büyük meydan muharebesi için ordunun yanında.' : ''}`,
    choices: [
      { label: 'Kosova\'da karşıla (tarihî)', hint: 'Meydan muharebesi', effect: (g) => { g.st('macar').atWar = true; g.st('macar').truceUntil = 0; fieldBattle(g, { enemy: 'macar', skill: g.commanderSkill(), enemyMult: 1.1, name: 'II. Kosova', onWin: (g) => { if (g.s.ruler === 'murad') g.s.mehmed.askerlik += 6; } }); } },
      { label: 'Geri çekil, sınırı savun', hint: 'Prestij −10', effect: (g) => { g.st('macar').atWar = true; g.s.prestige -= 10; } },
    ],
  },
  {
    id: 'evlilik', when: (g) => g.t >= T(1449, 2) && g.s.mehmed.alive, title: 'Dulkadir ile Akrabalık', icon: '💍',
    text: 'Dulkadiroğlu Süleyman Bey\'in kızı Sitti Mükrime Hatun ile Şehzade Mehmed\'in evlenmesi teklif ediliyor. Bu evlilik Karamanoğlu\'na karşı doğuda güçlü bir müttefik demek.',
    choices: [
      { label: 'Görkemli bir düğünle evlendir (tarihî)', hint: '−300 altın · Prestij +6 · Karaman ilişkisi −10', effect: (g) => { g.s.treasury -= 300; g.s.prestige += 6; g.st('karaman').relation -= 10; g.log('Şehzade Mehmed ile Sitti Hatun evlendi. Düğün aylarca sürdü.'); } },
      { label: 'Teklifi kibarca geri çevir', hint: 'Etkisi yok', effect: () => {} },
    ],
  },
  {
    id: 'murad_olum', title: 'Murad Han Vefat Etti', icon: '🕌',
    text: (g) => `Şubat 1451. Sultan II. Murad Edirne'de vefat etti. ${g.s.ruler === 'mehmed' ? 'Babasının vefatıyla II. Mehmed artık tek başına devletin sahibi.' : `Haber Manisa'ya ulaştığında 19 yaşındaki Mehmed atına atladı: <i>"Beni seven arkamdan gelsin!"</i> İkinci kez, bu sefer kalıcı olarak tahta çıkıyor.`}`,
    choices: [
      { label: 'Tahta çık, cülus bahşişi dağıt', hint: '−1000 altın · Yeniçeri +20', available: (g) => g.s.treasury >= 1000, effect: (g) => { g.s.treasury -= 1000; g.s.janissary += 20; muradDies(g); } },
      { label: 'Tahta çık', hint: 'Yeniçeri −5', effect: (g) => { g.s.janissary -= 5; muradDies(g); } },
    ],
  },
  {
    id: 'karaman51', when: (g) => g.t >= T(1451, 5) && g.s.ruler === 'mehmed' && !g.st('karaman').destroyed && !g.st('karaman').atWar, title: 'Karamanoğlu Fırsat Kolluyor', icon: '🗡️',
    text: 'Genç padişahın tahta çıkışını fırsat bilen Karamanoğlu İbrahim Bey, eski beylik topraklarını kışkırtıyor ve Osmanlı sınırına akınlar düzenliyor.',
    choices: [
      { label: 'Karaman üzerine sefere çık (tarihî)', hint: 'Karaman ile savaş (antlaşma cezası yok)', effect: (g) => { g.st('karaman').truceUntil = 0; g.declareWar('karaman'); } },
      { label: 'Elçi gönder, barışı koru', hint: 'Prestij −5 · Karaman ilişkisi +20', effect: (g) => { g.s.prestige -= 5; g.st('karaman').relation += 20; } },
    ],
  },
  {
    id: 'orhan', when: (g) => g.t >= T(1451, 8) && g.s.ruler === 'mehmed' && g.city('konstantiniyye').owner === 'bizans', title: 'Bizans\'ın Tehdidi', icon: '🏛️',
    text: 'İmparator XI. Konstantinos elçi gönderdi: Bizans\'ta rehin tutulan Osmanlı şehzadesi Orhan Çelebi\'nin tahsisatı iki katına çıkarılmazsa, onu taht iddiacısı olarak serbest bırakacaklarını söylüyorlar. Çandarlı sakin olunmasını öneriyor.',
    choices: [
      { label: 'Ödemeyi kabul et', hint: '−800 altın · Bizans ilişkisi +10 · Savaş Partisi −5', effect: (g) => { g.s.treasury -= 800; g.st('bizans').relation += 10; g.s.warParty -= 5; } },
      { label: 'Reddet: Bu ahdi bozmaktır! (tarihî)', hint: 'Bizans antlaşması geçersiz · Savaş Partisi +20', effect: (g) => { g.st('bizans').truceUntil = 0; g.st('bizans').relation -= 30; g.s.warParty += 20; g.log('Bizans\'ın tehdidi reddedildi. Antlaşma artık geçersiz.'); } },
    ],
  },
  {
    id: 'rumeli', when: (g) => g.t >= T(1452, 2) && g.s.ruler === 'mehmed' && !g.s.rumeliHisari && g.city('konstantiniyye').owner === 'bizans', title: 'Boğazkesen', icon: '🏰',
    text: 'Padişah, Anadolu Hisarı\'nın tam karşısına, Boğaz\'ın en dar yerine bir hisar yapılmasını istiyor. Böylece Karadeniz\'den Konstantiniyye\'ye gelecek her türlü yardım kesilebilir. Bizans elçileri itiraz ediyor.',
    choices: [
      { label: 'İnşaya başla (tarihî)', hint: '−2500 altın · Kuşatmada abluka için gerekli', available: (g) => g.s.treasury >= 2500, effect: (g) => g.buildRumeliHisari() },
      { label: 'Şimdilik bekle', hint: 'Daha sonra Eylemler menüsünden yapılabilir', effect: () => {} },
    ],
  },
  {
    id: 'urban', when: (g) => g.t >= T(1452, 6) && !g.s.urbanHired, title: 'Macar Usta Urban', icon: '💣',
    text: 'Daha önce Bizans\'a hizmet teklif eden ama ücretini alamayan top dökümcüsü Usta Urban huzura geldi: "Babil surlarını bile yıkacak bir top dökebilirim" diyor.',
    choices: [
      { label: 'Ustayı istediği ücretle tut (tarihî)', hint: '−1000 altın · Şahi Top dökülebilir', available: (g) => g.s.treasury >= 1000, effect: (g) => { g.s.treasury -= 1000; g.s.urbanHired = true; g.s.greatCannons += 1; g.log('Usta Urban hizmete alındı; ilk Şahi Top döküldü.'); } },
      { label: 'Reddet', hint: 'Usta başka kapıya gidebilir', effect: (g) => { if (Math.random() < 0.3) { g.city('konstantiniyye').walls += 1; g.log('Urban Bizans\'a geri döndü; surlar güçlendirildi.'); } } },
    ],
  },
  {
    id: 'fetih', title: 'Fetih!', icon: '🌙',
    text: (g) => `${g.dateStr}. Kuşatmanın ardından Osmanlı sancağı Theodosius surlarına dikildi. ${g.s.ruler === 'mehmed' ? 'Genç padişah' : 'Sultan'} beyaz atıyla Topkapı'dan şehre girdi ve doğruca Ayasofya'ya yöneldi.<br><br><i>"Kostantiniyye elbet fethedilecektir. Onu fetheden komutan ne güzel komutan, onu fetheden asker ne güzel askerdir."</i>`,
    choices: [
      {
        label: 'Şehrin adı İslambol olsun, payitaht buraya taşınsın', hint: 'Prestij +30 · İstikrar +10 · Galata teslim olur',
        effect: (g) => {
          const c = g.city('konstantiniyye'); c.name = 'İslambol'; c.type = 'great'; c.tax = 150;
          g.s.capital = 'konstantiniyye'; g.s.fatih = true; g.s.prestige += 30; g.s.stability += 10;
          surrenderGalata(g);
          g.log('Konstantiniyye artık İslambol! Payitaht buraya taşındı. Ayasofya camiye çevrildi.');
          g.emit('city', 'konstantiniyye'); g.emit('ruler');
        },
      },
      {
        label: 'Adı Kostantiniyye kalsın, payitaht Edirne\'de kalsın', hint: 'Prestij +20 · Galata teslim olur',
        effect: (g) => { g.s.fatih = true; g.s.prestige += 20; surrenderGalata(g); g.log('Kostantiniyye fethedildi.'); g.emit('city', 'konstantiniyye'); g.emit('ruler'); },
      },
    ],
  },
  {
    id: 'son', title: 'Bir Devrin Sonu', icon: '📖',
    text: (g) => `Mayıs 1481. ${g.rulerName()} Gebze yakınlarında, yeni bir sefer yolunda hayata gözlerini yumdu.<br><br>Geride <b>${g.ownedCities().length}</b> şehir, <b>${Math.round(g.s.prestige)}</b> prestij ve ${g.s.fired.fetih ? 'fethedilmiş bir Konstantiniyye' : 'hâlâ fethedilmeyi bekleyen bir Konstantiniyye'} bıraktı.`,
    choices: [
      { label: 'Oyunu bitir', effect: (g) => { g.s.over = true; g.emit('over'); } },
      { label: 'Serbest oyuna devam et', effect: () => {} },
    ],
  },
];

function muradDies(g) {
  const s = g.s;
  s.murad.alive = false; s.murad.retired = false;
  s.ruler = 'mehmed'; s.mehmed.sancak = null; s.abdicated = true;
  s.warParty += 10;
  g.log('II. Murad vefat etti. II. Mehmed tahta çıktı.');
  g.emit('ruler');
}

function surrenderGalata(g) {
  const gal = g.city('galata');
  if (gal.owner !== 'osmanli') {
    gal.owner = 'osmanli';
    g.st('ceneviz').destroyed = true; g.st('ceneviz').atWar = false;
    g.log('Galata Cenevizlileri şehrin anahtarlarını teslim etti.');
    g.emit('city', 'galata');
  }
}

export const RANDOM_EVENTS = [
  {
    id: 'egitim', when: (g) => g.s.ruler === 'murad' && g.mehmedAge() >= 5 && g.mehmedAge() <= 19, title: 'Şehzadenin Gelişimi', icon: '🧒',
    text: (g) => `Lalası, ${g.mehmedAge()} yaşındaki Şehzade Mehmed hakkında rapor sunuyor. Şehzade zeki ama inatçı. Hangi konuya ağırlık verilsin?`,
    choices: [
      { label: 'Diller ve ilimler', hint: 'İlim +3', effect: (g) => { g.s.mehmed.ilim += 3; } },
      { label: 'Binicilik ve kılıç', hint: 'Askerlik +3', effect: (g) => { g.s.mehmed.askerlik += 3; } },
      { label: 'Divan\'a katılsın, devleti izlesin', hint: 'Devlet +3', effect: (g) => { g.s.mehmed.idare += 3; } },
    ],
  },
  {
    id: 'egitim2', when: (g) => g.s.ruler === 'murad' && g.mehmedAge() >= 8 && g.mehmedAge() <= 19, title: 'Şehzade Babasını Ziyaret Ediyor', icon: '🤝',
    text: 'Şehzade Mehmed sancağından Edirne\'ye geldi. Babasıyla vakit geçirmek, ondan öğrenmek istiyor.',
    choices: [
      { label: 'Birlikte ava çıkın', hint: 'Askerlik +2 · İlim +1', effect: (g) => { g.s.mehmed.askerlik += 2; g.s.mehmed.ilim += 1; } },
      { label: 'Divan toplantısına oturt', hint: 'Devlet +3', effect: (g) => { g.s.mehmed.idare += 3; } },
      { label: 'Ona saray kütüphanesini aç', hint: 'İlim +3', effect: (g) => { g.s.mehmed.ilim += 3; } },
    ],
  },
  {
    id: 'hasat', title: 'Bereketli Hasat', icon: '🌾',
    text: 'Rumeli ve Anadolu\'da bu yıl hasat çok bereketli geçti. Vergiler fazlasıyla toplandı.',
    choices: [{ label: 'Hazineye aktar', hint: '+400 altın', effect: (g) => { g.s.treasury += 400; } }, { label: 'Vergiyi hafiflet', hint: 'İstikrar +6', effect: (g) => { g.s.stability += 6; } }],
  },
  {
    id: 'veba', title: 'Salgın', icon: '☠️',
    text: 'Liman şehirlerinde veba salgını baş gösterdi. Hastalık hızla yayılıyor.',
    choices: [
      { label: 'Karantina uygula', hint: '−300 altın · Ordu −2%', effect: (g) => { g.s.treasury -= 300; g.s.army *= 0.98; } },
      { label: 'Kendi haline bırak', hint: 'Ordu −7% · İstikrar −5', effect: (g) => { g.s.army *= 0.93; g.s.stability -= 5; } },
    ],
  },
  {
    id: 'yeniceri', when: (g) => g.s.janissary < 35, title: 'Yeniçeriler Kazan Kaldırdı', icon: '🍲',
    text: 'Yeniçeriler ulufelerinin artırılmasını istiyor ve kazan kaldırdı. Bu bir isyanın başlangıcı olabilir.',
    choices: [
      { label: 'Taleplerini karşıla', hint: '−800 altın · Yeniçeri +25', effect: (g) => { g.s.treasury -= 800; g.s.janissary += 25; } },
      { label: 'Elebaşlarını cezalandır', hint: 'İstikrar −10 · Yeniçeri = 40 · Ordu −5%', effect: (g) => { g.s.stability -= 10; g.s.janissary = 40; g.s.army *= 0.95; } },
    ],
  },
  {
    id: 'karaman_akin', when: (g) => !g.st('karaman').destroyed && !g.st('karaman').atWar && g.st('karaman').relation < 10, title: 'Karaman Akını', icon: '🏹',
    text: 'Karamanoğlu akıncıları Osmanlı topraklarına girip köyleri yağmaladı.',
    choices: [
      { label: 'Savaş ilan et', hint: 'Antlaşma cezası olmadan savaş', effect: (g) => { g.st('karaman').truceUntil = 0; g.declareWar('karaman'); } },
      { label: 'Görmezden gel', hint: 'İstikrar −3 · Prestij −3', effect: (g) => { g.s.stability -= 3; g.s.prestige -= 3; } },
    ],
  },
  {
    id: 'venedik_ticaret', when: (g) => !g.st('venedik').atWar, title: 'Venedik Tüccarları', icon: '⛵',
    text: 'Venedikli tüccarlar Osmanlı limanlarında ticaret ayrıcalığı istiyor.',
    choices: [
      { label: 'Ayrıcalık tanı', hint: '+350 altın · Venedik ilişkisi +15', effect: (g) => { g.s.treasury += 350; g.st('venedik').relation += 15; } },
      { label: 'Reddet', hint: 'Venedik ilişkisi −10', effect: (g) => { g.st('venedik').relation -= 10; } },
    ],
  },
  {
    id: 'deprem', title: 'Deprem', icon: '🌋',
    text: 'Şiddetli bir deprem şehirlerde büyük hasara yol açtı.',
    choices: [
      { label: 'Yaraları devlet sarsın', hint: '−500 altın · İstikrar +4', effect: (g) => { g.s.treasury -= 500; g.s.stability += 4; } },
      { label: 'Halk kendi toparlansın', hint: 'İstikrar −6', effect: (g) => { g.s.stability -= 6; } },
    ],
  },
  {
    id: 'alim', title: 'Âlimler Payitahtta', icon: '🕌',
    text: 'Uzak diyarlardan gelen âlimler ve sanatkârlar sarayda himaye bekliyor.',
    choices: [
      { label: 'Himaye et, medrese kur', hint: '−400 altın · Prestij +6 · Mehmed İlim +2', effect: (g) => { g.s.treasury -= 400; g.s.prestige += 6; g.s.mehmed.ilim += 2; } },
      { label: 'Hazine buna müsait değil', hint: 'Etkisi yok', effect: () => {} },
    ],
  },
];
