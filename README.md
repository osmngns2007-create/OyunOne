# FETİH — Konstantiniyye'den İslambol'a

Fatih Sultan Mehmed'in doğumundan (1432) başlayıp Konstantiniyye'nin fethine ve sonrasına uzanan **3D tarihî strateji oyunu** (prototip).

Oyuna **Sultan II. Murad** olarak başlarsın; devleti yönetirken Şehzade Mehmed'in eğitimiyle de ilgilenirsin. Tahtı devredebilir, geri alabilir, tarihteki olayları yeniden yaşayabilir ya da tamamen farklı bir tarih yazabilirsin: Konstantiniyye yerine Belgrad'a yürüyebilir, Karaman'ı ilhak edebilir ya da hiç savaşmadan yaşayabilirsin.

## Çalıştırma

Tarayıcı güvenlik kuralları (ES modülleri) nedeniyle oyun bir yerel sunucu üzerinden açılmalıdır:

```bash
# Proje klasöründe
python -m http.server 8000
# Tarayıcıda: http://localhost:8000
```

Windows'ta `baslat.bat` dosyasına çift tıklaman yeterli. (İlk açılışta Three.js internetten yüklenir.)

## Kontroller

| Eylem | Masaüstü | Mobil |
|---|---|---|
| Şehir seç | Sol tık | Dokun |
| Kamerayı döndür | Sol tık + sürükle | Tek parmak |
| Kaydır | Sağ tık + sürükle | İki parmak |
| Yakınlaş | Tekerlek | Çimdik |
| Duraklat / Devam | Boşluk | ⏸ butonu |

## Proje yapısı

```
index.html        Sayfa, import map (Three.js CDN)
styles.css        Arayüz stilleri (masaüstü + mobil)
src/main.js       Giriş noktası, zaman akışı
src/game.js       Oyun mantığı: ekonomi, siyaset, sefer, kayıt
src/events.js     Tarihî ve rastgele olaylar
src/data.js       Devletler, şehirler, hocalar, maliyetler
src/scene.js      3D dünya: kamera, ışık, arazi, deniz, animasyonlar
src/terrain.js    Stilize harita (Balkanlar–Marmara–Anadolu)
src/models.js     Prosedürel yer tutucu modeller + GLB yükleme kancası
src/ui.js         HUD, paneller, olay pencereleri
assets/models/    Gelecekteki 3D modeller (.glb)
```

## Kendi 3D modellerini eklemek

1. `.glb` dosyasını `assets/models/` klasörüne koy.
2. `src/models.js` içindeki `MODEL_FILES` tablosunda ilgili satıra yolunu yaz:
   ```js
   konstantiniyye: 'assets/models/konstantiniyye.glb',
   ```
3. Sayfayı yenile — prosedürel model otomatik olarak seninkiyle değişir.

Yol haritası için: [ROADMAP.md](ROADMAP.md)
