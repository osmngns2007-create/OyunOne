# FETİH: Konstantiniyye'den İslambol'a (Unity 6.3 LTS — Bannerlord Tarzı)

Fatih Sultan Mehmed'in doğumundan (1432) başlayıp Sultan II. Murad ile yönetilen, ardından Fatih ile Konstantiniyye'nin fethine, Anadolu birliğine ve serbest alternatif tarihe uzanan **Mount & Blade: Bannerlord tarzı 3D aksiyon / RPG / strateji oyunu** (Unity 6.3 LTS, URP, C#, %100 ücretsiz araçlar ve kamuya açık NASA uydu verileri).

> **Not:** İlk web prototipi `web-prototip` dalında arşivlenmiştir.

## Kurulum ve Çalıştırma

1. Projeyi **Unity 6.3 LTS (`6000.3.30f1`)** ile aç.
2. `Assets/Scenes/CampaignMap.unity` sahnesi hazır olarak kaydedilmiştir — doğrudan **Play (▶)** tuşuna bas! (Tam ekran için oyun penceresinde **Shift + Space**.)
3. Sahneyi baştan yeniden kurmak istersen üst menüden tek tıkla çalıştırabilirsin:
   - **`Fetih → 1. Sefer Haritasını Kur (Bannerlord Haritası)`**

## Kontroller (Bölüm 1: Büyük Sefer Haritası)
| Eylem | Kontrol |
|---|---|
| Karakteri (Murad Han) yürüt | **Sol Tık** (hedefe/şehre git) veya **W A S D** |
| Kamerayı döndür | **Sağ Tık + Sürükle** veya **Q / E** |
| Haritada serbest gez | **Orta Tık + Sürükle** veya **Ok Tuşları** veya **Minimap'e Tıkla** |
| Yakınlaş / Uzaklaş | **Fare Tekerleği** |
| Murad Han'a geri odaklan | **F** |
| Zamanı duraklat / hızlandır | **Boşluk / 1 / 2 / 3** |
| Minimap'i aç / kapat | **M** |
| Günün Saatini değiştir | Alt çubuktaki **☀ / 🌅 / 🌇** düğmesi (Sabah / Öğle / İkindi / Gün Batımı) |

## Bölüm 1 Özellikleri (1432 Balkanlar → Tam Anadolu & Doğu Anadolu Sefer Haritası)
- **Gerçek NASA SRTM + GEBCO 4K Uydu Topografyası (`19.0°E–44.5°E × 34.5°N–44.5°N`):** Adriyatik ve Balkanlar'dan Yunanistan, Ege Adaları, Girit, Kıbrıs, Marmara, Boğazlar, Karadeniz, İç Anadolu, Toroslar ve Doğu Anadolu'ya (Diyarbakır, Erzurum, Van Gölü, Ağrı Dağı) kadar gerçek dünya yer şekilleri; **Bannerlord oyun mantığına göre dengelenmiş oynanabilir dağ yükseklikleri** ve geniş akıcı vadiler.
- **2K Gerçek Fotoğraf CC0 PBR Dokular & Triplanar URP Arazi Shader'ı (`Fetih/BannerlordTerrain`):** Poly Haven'dan ücretsiz kamu malı (CC0) **10 adet 2K gerçek fotoğraf PBR Albedo + Normal haritası** (çayır, orman zemini, sarp kayalık, bozkır, arnavut kaldırımı yol, kesme kale taşı, Bizans kırmızı tuğlası, kiremit çatı, sıva, ağaç kabuğu); dik yamaçlarda sıfır esneme için **Triplanar kaya projeksiyonu** ve tekrar izini yok eden çift ölçekli anti-tiling.
- **16 Tarihî Devlet & Beylik (1432):** **Osmanlı Devleti**, **Akkoyunlu Devleti** (Diyarbakır, Erzincan, Erzurum, Harput, Mardin), **Karamanoğulları** (Konya, Kayseri, Alanya), **Candaroğulları** (Kastamonu, Sinop), **Dulkadiroğulları** (Maraş), **Ramazanoğulları** (Adana), **Karakoyunlu** (Van), **Memlük Sultanlığı** (Halep), **Trabzon Rum İmparatorluğu**, **Bizans**, **Ceneviz**, **Venedik**, **Rodos Şövalyeleri**, **Kıbrıs Krallığı**, **Sırp Despotluğu** ve **Arnavut Beylikleri** — her biri kendine özgü dalgalanan tarihî sancağıyla!
- **36 Geniş, Çok Mahalleli & Teraslı Ortaçağ Şehri + 32 Kırsal Köy & Kervansaray:** Otomatik teraslanmış düz şehir zeminleri, 2,5 kat büyütülmüş çokgen sur sistemleri, ikiz kuleli kemerli şehir kapıları, 2K arnavut kaldırımlı iç meydanlar, bedesten çarşıları, cumbalı iki katlı Osmanlı evleri, sur dışı varoş mahalleleri ve anıtsal yapılar (Konstantiniyye Theodosius üçlü surları, Ayasofya, Hipodrom, Bozdoğan Kemeri; Edirne Üç Şerefeli & Eski Cami; Bursa Ulu Cami & Yeşil Türbe; Konya Mevlana Yeşil Kubbe; Diyarbakır Bazalt Kara Surlar; Erzurum Çifte Minareli Medrese; Trabzon; Van Kalesi; Halep Kalesi; Selanik Beyaz Kule; Atina Parthenon; Rodos; 7 taş köprü).
- **50.000+ GPU-Instanced Orman & Kaya, 17 Gerçek Nehir & 11 Göl:** Tuna, Meriç, Vardar, Sakarya, Kızılırmak, Yeşilırmak, Gediz, Büyük Menderes, Seyhan, Ceyhan, Fırat, Murat, Dicle, Aras; Ohri, İznik, Ulubat, Manyas, Beyşehir, Eğirdir, Burdur, Tuz Gölü ve Van Gölü.
- **Canlı Dünya:** 22 kadırga, 10 canlı AI süvari devriye ordusu (Osmanlı, Akkoyunlu, Karaman, Candar, Dulkadir, Karakoyunlu, Sırp), süzülen bulutlar, dönen martılar, atlı Sultan II. Murad birliği, portreli HUD, hızlı şehir geçişi ve etkileşimli Minimap.
