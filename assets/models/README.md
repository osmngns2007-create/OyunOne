# 3D Modeller

Buraya `.glb` (tercihen) veya `.gltf` formatında modeller koy, ardından `src/models.js` içindeki `MODEL_FILES` tablosuna yolunu yaz.

| Anahtar | Ne için |
|---|---|
| `konstantiniyye` | Fetihten önceki şehir (surlar, Ayasofya kiliseyken) |
| `islambol` | Fetihten sonraki şehir (minareli Ayasofya) |
| `edirne` | Osmanlı payitahtı |
| `city_ottoman` | Genel Osmanlı şehri |
| `city_christian` | Genel Hristiyan şehri |
| `army` | Sefer yapan ordu |
| `ship` | Kadırga |

**Ölçek ipucu:** Haritada bir şehir yaklaşık 8–10 birim çapında. Modelin tabanı y=0'da, merkezi orijinde olmalı.
Blender'dan dışa aktarırken: *File → Export → glTF 2.0 (.glb)*.
