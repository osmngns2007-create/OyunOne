# FETİH: Konstantiniyye'den İslambol'a (Unity 6.3 LTS — Bannerlord Tarzı)

Fatih Sultan Mehmed'in doğumundan (1432) başlayıp Sultan II. Murad ile yönetilen, ardından Fatih ile Konstantiniyye'nin fethine ve serbest alternatif tarihe uzanan **Mount & Blade: Bannerlord tarzı 3D aksiyon / RPG / strateji oyunu** (Unity 6.3 LTS, URP, C#, %100 ücretsiz araçlar).

> **Not:** İlk web prototipi `web-prototip` dalında arşivlenmiştir.

## Kurulum ve Çalıştırma

1. Projeyi **Unity 6.3 LTS (`6000.3.30f1`)** ile aç.
2. `Assets/Scenes/CampaignMap.unity` sahnesi hazır olarak kaydedilmiştir — doğrudan **Play (▶)** tuşuna bas! (Tam ekran için oyun penceresinde **Shift + Space**.)
3. Sahneyi baştan yeniden kurmak istersen üst menüden tek tıkla çalıştırabilirsin:
   - **`Fetih → 1. Sefer Haritasını Kur (Bannerlord Haritası)`**

## Kontroller (Bölüm 1: Sefer Haritası)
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

## Bölüm 1 Özellikleri (Sefer Haritası)
- **Unity 6 URP Pipeline:** HDR, MSAA 4×, 4 kademeli yumuşak gölgeler, ACES tonemapping, Bloom ve doğal Akdeniz renk derecelendirmesi.
- **2049×2049 Hidrolik Erozyonlu 3D Arazi:** Referans haritaya birebir sadık kıyılar, 25 gerçek sıradağ (Pindos, Olimpos, Rodop, Uludağ, Kaz Dağları, Batı Toroslar) ve 12 düz verimli ova.
- **8 Katmanlı Mat PBR Zemin:** Çayır, tarla, orman tabanı, Anadolu bozkırı, katmanlı kireçtaşı kayalık, alp karı, Akdeniz kumsalı ve Roma/Osmanlı taş yolları (URP `MaskMap` ile sıfır plastik parlama).
- **25.000+ GPU-Instanced 3D Orman & Kaya:** Organik oyulmuş Akdeniz çamı, Balkan meşesi, Ege zeytini, Osmanlı servisi ve dağ kireçtaşı kayaları.
- **Gerçekçi Su Sistemi:** 3 katmanlı normal haritalı deniz, kıyı köpüğü, 12 organik kıvrımlı akan 3D nehir (Meriç, Tunca, Arda, Vardar, Gediz, Büyük Menderes, Susurluk, Sakarya vb.) ve 5 doğal göl (Ohri, Prespa, İznik, Ulubat, Manyas).
- **18 Mimari Şehir & Tarihî Sancaklar:** Konstantiniyye (üç katlı Theodosius surları, Ayasofya, Hipodrom, Valens Kemeri), Edirne (Üç Şerefeli & Eski Cami, Edirne Sarayı), Galata Kulesi, Bursa (Ulu Cami & Yeşil Türbe), Atina (Akropolis/Parthenon), Rodos Kalesi, Rumeli & Anadolu Hisarları, Haliç Zinciri, nehirlere dik taş köprüler ve 7 devletin dalgalanan tarihî sancakları.
- **Canlı Dünya & HUD:** 12 Osmanlı kadırgası, süzülen bulutlar, dönen martılar, atlı Sultan II. Murad + 2 Sipahi muhafızı + nal tozu, portreli üst çubuk, hızlı şehir geçişi, stratejik bölge isimleri ve etkileşimli Minimap.
