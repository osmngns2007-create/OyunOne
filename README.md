# FETİH: Konstantiniyye'den İslambol'a (Unity 3D — Bannerlord Tarzı)

Fatih Sultan Mehmed'in doğumundan (1432) başlayıp Sultan II. Murad ile yönetilen, ardından Fatih ile Konstantiniyye'nin fethine ve serbest alternatif tarihe uzanan **Mount & Blade: Bannerlord tarzı 3D aksiyon / RPG / strateji oyunu** (Unity C#).

> **Not:** İlk web prototipi `web-prototip` dalında arşivlenmiştir.

## Kurulum ve Çalıştırma (İlk Açılış)

1. **Unity Hub**'ı indirip kur: https://unity.com/download
2. Unity Hub → **Installs → Install Editor** kısmından **Unity 6 LTS (`6000.0.x`)** seç.
   - **Önemli (Disk Alanı):** Kurulum konumunu **`F:\Unity\Editors`** yap (`C:` diskinde yer az, `F:` diskinde ~176 GB boş alan var).
   - İstersen projeyi de OneDrive kilidi olmaması için `F:\OyunOne` klasörüne klonlayabilirsin:
     ```powershell
     git clone https://github.com/osmngns2007-create/OyunOne.git F:\OyunOne
     ```
3. Unity Hub → **Projects → Add → Add project from disk** ile `OyunOne` klasörünü seç ve aç.
4. Unity açıldığında üst menüden tek tıkla haritayı oluştur:
   - **`Fetih → 1. Sefer Haritasını Kur (Bannerlord Haritası)`**
5. **Play (▶)** tuşuna bas!

## Kontroller (Bölüm 1: Sefer Haritası)
| Eylem | Kontrol |
|---|---|
| Karakteri (Murad Han) yürüt | **Sol Tık** (hedefe git) veya **W A S D** |
| Kamerayı döndür | **Sağ Tık + Sürükle** veya **Q / E** |
| Haritada serbest gez | **Orta Tık + Sürükle** veya **Ok Tuşları** |
| Yakınlaş / Uzaklaş | **Fare Tekerleği** |
| Murad Han'a geri odaklan | **F** |
| Zamanı duraklat / hızlandır | **Boşluk / 1 / 2 / 3** |

## Proje Yapısı
- `Assets/MapData/` — Referans fotoğraftan üretilmiş 16-bit RAW yükseklik haritası (`1025×1025`), 2K uydu-atlas dokusu (`albedo.jpg`), 2K normal haritası (`normal.jpg`) ve deniz derinlik haritası (`water_depth.png`).
- `Assets/Shaders/FetihWater.shader` — URP ve Built-in uyumlu gerçekçi deniz shader'ı (derinlik rengi, dalgalar, yansıma, kıyı köpüğü).
- `Assets/Scripts/Campaign/` — Bannerlord harita kamerası (`CampaignCamera.cs`), karakter kontrolcüsü (`PlayerPartyController.cs`), şehir işaretçileri (`CityMarker.cs`), arayüz (`CampaignHUD.cs`), veri (`CampaignData.cs`).
- `Assets/Editor/FetihMapBuilder.cs` — Tek tıkla tam 3D sahneyi kuran Unity Editor aracı.
- `Assets/Art/Illustrations/` — Üretilmiş Sultan II. Murad, Şehzade Mehmed, Fatih portreleri ve tarihî olay çizimleri.
- `Assets/Models/` — Kendi `.fbx` / `.glb` 3D modellerini ekleyeceğin klasör.
