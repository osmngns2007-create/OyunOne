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
- **Gerçek NASA SRTM + GEBCO 4K Uydu Topografyası (`19.0°E–44.5°E × 34.5°N–44.5°N`):** Adriyatik ve Balkanlar'dan Yunanistan, Ege Adaları, Girit, Kıbrıs, Marmara, Boğazlar, Karadeniz, İç Anadolu, Toroslar ve Doğu Anadolu'ya (Diyarbakır, Erzurum, Van Gölü, Ağrı Dağı) kadar gerçek dünya yer şekilleri ve doğal, abartısız dağ oranları.
- **Özel 4K Makro+Mikro URP Arazi Shader'ı (`Fetih/BannerlordTerrain`):** 4K gerçek iklim & DEM vadi gölgeleme haritası + 4K rölyef normal haritası + yakınlaşılınca netleşen PBR mikro doku ve doğal Akdeniz atmosferik derinliği (sıfır plastik parlama).
- **16 Tarihî Devlet & Beylik (1432):** **Osmanlı Devleti**, **Akkoyunlu Devleti** (Diyarbakır, Erzincan, Erzurum, Harput, Mardin), **Karamanoğulları** (Konya, Kayseri, Alanya), **Candaroğulları** (Kastamonu, Sinop), **Dulkadiroğulları** (Maraş), **Ramazanoğulları** (Adana), **Karakoyunlu** (Van), **Memlük Sultanlığı** (Halep), **Trabzon Rum İmparatorluğu**, **Bizans**, **Ceneviz**, **Venedik**, **Rodos Şövalyeleri**, **Kıbrıs Krallığı**, **Sırp Despotluğu** ve **Arnavut Beylikleri** — her biri kendine özgü dalgalanan tarihî sancağıyla!
- **36 Mimari Şehir + 32 Kırsal Köy, Kervansaray, Yel Değirmeni & Dağ Geçidi Kalesi:** Konstantiniyye (Theodosius surları, Ayasofya, Hipodrom, Haliç Zinciri), Edirne, Bursa (Ulu Cami & Yeşil Türbe), Konya (Mevlana Yeşil Kubbe), Diyarbakır (Kara Surlar), Erzurum (Çifte Minareli Medrese), Trabzon, Van Kalesi, Halep Kalesi, Selanik (Beyaz Kule), Atina (Akropolis/Parthenon), Rodos, Rumeli & Anadolu Hisarları, 7 taş köprü.
- **50.000+ GPU-Instanced Orman & Kaya, 17 Gerçek Nehir & 11 Göl:** Tuna, Meriç, Vardar, Sakarya, Kızılırmak, Yeşilırmak, Gediz, Büyük Menderes, Seyhan, Ceyhan, Fırat, Murat, Dicle, Aras; Ohri, İznik, Ulubat, Manyas, Beyşehir, Eğirdir, Burdur, Tuz Gölü ve Van Gölü.
- **Canlı Dünya:** 22 kadırga, 10 canlı AI süvari devriye ordusu (Osmanlı, Akkoyunlu, Karaman, Candar, Dulkadir, Karakoyunlu, Sırp), süzülen bulutlar, dönen martılar, atlı Sultan II. Murad birliği, portreli HUD, hızlı şehir geçişi ve etkileşimli Minimap.
