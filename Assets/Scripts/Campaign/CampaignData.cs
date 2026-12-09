using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fetih.Campaign
{
    public enum CityTier { Town, Capital, GreatCity }
    public enum VillageKind { FarmingVillage, Caravanserai, WindmillVillage, PassFort }

    [Serializable]
    public class CityDefinition
    {
        public string id;
        public string displayName;
        public string factionId;
        public float lat; // Gerçek Dünya Enlemi (°N)
        public float lon; // Gerçek Dünya Boylamı (°E)
        public CityTier tier;
        public int garrison;
        public int taxPerMonth;
        public bool isPort;
        public string archStyle; // "ottoman", "byzantine", "seljuk", "basalt", "aegean", "crusader"
    }

    [Serializable]
    public class RuralLandmark
    {
        public string name;
        public float lat;
        public float lon;
        public VillageKind kind;
    }

    public static class CampaignData
    {
        // Gerçek Dünya Coğrafi Sınırları: Adriyatik/Balkanlar -> Doğu Anadolu + Kırım & Azak Denizi!
        public const float LonMin = 19.0f;
        public const float LonMax = 44.5f;
        public const float LatMin = 34.5f;
        public const float LatMax = 47.5f;

        // Unity Terrain gerçek dünya ölçüleri (metre) — Boğazlara ve Kırım'a ferah alan sağlayan büyütülmüş ölçek!
        public const float TerrainWidth  = 2960f;
        public const float TerrainLength = 2000f;
        public const float TerrainHeight = 40f;

        // Oynanabilir Bannerlord dağ dengesi: deniz 10m, ovalar ferah ve düz, zirveler ~37m (abartısız, doğal!)
        public const float SeaLevelY = 10.0f;
        public const float SeaLevelNormalized = SeaLevelY / TerrainHeight;

        /// <summary>Gerçek Enlem/Boylam (lat, lon) -> Unity Terrain (X, Y, Z) dönüşümü.</summary>
        public static Vector3 LatLonToWorld(float lat, float lon, Terrain terrain = null)
        {
            float u = Mathf.Clamp01((lon - LonMin) / (LonMax - LonMin));
            float v = Mathf.Clamp01((lat - LatMin) / (LatMax - LatMin));
            float wx = u * TerrainWidth;
            float wz = v * TerrainLength;
            float wy = SeaLevelY;
            if (terrain != null)
                wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
            return new Vector3(wx, wy, wz);
        }

        /// <summary>Normalize [0..1] harita UV -> Unity Terrain konumu (Minimap tıklamaları için).</summary>
        public static Vector3 NormToWorld(float u, float vNorthDown, Terrain terrain = null)
        {
            float lon = Mathf.Lerp(LonMin, LonMax, Mathf.Clamp01(u));
            float lat = Mathf.Lerp(LatMax, LatMin, Mathf.Clamp01(vNorthDown));
            return LatLonToWorld(lat, lon, terrain);
        }

        public static Vector2 WorldToNorm(Vector3 worldPos)
        {
            float u = Mathf.Clamp01(worldPos.x / TerrainWidth);
            float vNorthDown = 1f - Mathf.Clamp01(worldPos.z / TerrainLength);
            return new Vector2(u, vNorthDown);
        }

        // 1432 Tarihî Devletler ve Anadolu Beylikleri (16 Devlet!)
        public static readonly Dictionary<string, (string name, Color color)> Factions = new()
        {
            ["osmanli"]     = ("Osmanlı Devleti (II. Murad)",    new Color(0.74f, 0.14f, 0.14f)),
            ["akkoyunlu"]   = ("Akkoyunlu Devleti",              new Color(0.16f, 0.40f, 0.72f)),
            ["karaman"]     = ("Karamanoğulları Beyliği",        new Color(0.11f, 0.56f, 0.48f)),
            ["candar"]      = ("Candaroğulları Beyliği",         new Color(0.16f, 0.48f, 0.28f)),
            ["dulkadir"]    = ("Dulkadiroğulları Beyliği",       new Color(0.56f, 0.18f, 0.25f)),
            ["ramazan"]     = ("Ramazanoğulları Beyliği",        new Color(0.76f, 0.30f, 0.14f)),
            ["karakoyunlu"] = ("Karakoyunlu Devleti",            new Color(0.54f, 0.46f, 0.28f)),
            ["memluk"]      = ("Memlük Sultanlığı",              new Color(0.84f, 0.64f, 0.14f)),
            ["trabzon"]     = ("Trabzon Rum İmparatorluğu",      new Color(0.68f, 0.16f, 0.22f)),
            ["bizans"]      = ("Bizans İmparatorluğu",           new Color(0.48f, 0.18f, 0.46f)),
            ["ceneviz"]     = ("Ceneviz Cumhuriyeti",            new Color(0.82f, 0.24f, 0.24f)),
            ["venedik"]     = ("Venedik Cumhuriyeti",            new Color(0.82f, 0.44f, 0.12f)),
            ["rodos"]       = ("Rodos Şövalyeleri",              new Color(0.64f, 0.16f, 0.16f)),
            ["kibris"]      = ("Kıbrıs Krallığı",                new Color(0.78f, 0.66f, 0.30f)),
            ["sirp"]        = ("Sırp Despotluğu",                new Color(0.74f, 0.58f, 0.14f)),
            ["arnavut"]     = ("Arnavut Beylikleri",             new Color(0.62f, 0.16f, 0.16f)),
            ["kirim"]       = ("Kırım Hanlığı (Hacı Giray)",     new Color(0.16f, 0.52f, 0.80f)),
        };

        // 36 Tarihî Başkent, Kale ve Liman Şehri (Birebir Gerçek GPS Enlem/Boylam!)
        public static readonly CityDefinition[] Cities =
        {
            // ---- OSMANLI DEVLETİ (1432: Sultan II. Murad) ----
            new() { id = "edirne",        displayName = "Edirne",           factionId = "osmanli",     lat = 41.72f, lon = 26.74f, tier = CityTier.Capital,   garrison = 5000, taxPerMonth = 85, archStyle = "ottoman" },
            new() { id = "bursa",         displayName = "Bursa",            factionId = "osmanli",     lat = 40.19f, lon = 29.06f, tier = CityTier.GreatCity, garrison = 3200, taxPerMonth = 70, archStyle = "ottoman" },
            new() { id = "iznik",         displayName = "İznik",            factionId = "osmanli",     lat = 40.43f, lon = 29.84f, tier = CityTier.Town,      garrison = 1400, taxPerMonth = 30, archStyle = "ottoman" },
            new() { id = "gelibolu",      displayName = "Gelibolu",         factionId = "osmanli",     lat = 40.41f, lon = 26.67f, tier = CityTier.Town,      garrison = 2100, taxPerMonth = 35, isPort = true, archStyle = "ottoman" },
            new() { id = "selanik",       displayName = "Selanik",          factionId = "osmanli",     lat = 40.64f, lon = 22.94f, tier = CityTier.GreatCity, garrison = 2600, taxPerMonth = 55, isPort = true, archStyle = "ottoman" },
            new() { id = "filibe",        displayName = "Filibe",           factionId = "osmanli",     lat = 42.14f, lon = 24.75f, tier = CityTier.Town,      garrison = 1800, taxPerMonth = 36, archStyle = "ottoman" },
            new() { id = "sofya",         displayName = "Sofya",            factionId = "osmanli",     lat = 42.70f, lon = 23.32f, tier = CityTier.Town,      garrison = 2000, taxPerMonth = 32, archStyle = "ottoman" },
            new() { id = "varna",         displayName = "Varna",            factionId = "osmanli",     lat = 43.21f, lon = 27.91f, tier = CityTier.Town,      garrison = 1500, taxPerMonth = 28, isPort = true, archStyle = "ottoman" },
            new() { id = "uskup",         displayName = "Üsküp",            factionId = "osmanli",     lat = 42.00f, lon = 21.43f, tier = CityTier.Town,      garrison = 1700, taxPerMonth = 28, archStyle = "ottoman" },
            new() { id = "manisa",        displayName = "Manisa",           factionId = "osmanli",     lat = 38.62f, lon = 27.43f, tier = CityTier.Town,      garrison = 1800, taxPerMonth = 40, archStyle = "ottoman" },
            new() { id = "izmir",         displayName = "İzmir",            factionId = "osmanli",     lat = 38.42f, lon = 27.14f, tier = CityTier.Town,      garrison = 1600, taxPerMonth = 42, isPort = true, archStyle = "ottoman" },
            new() { id = "kutahya",       displayName = "Kütahya",          factionId = "osmanli",     lat = 39.42f, lon = 29.98f, tier = CityTier.Town,      garrison = 1900, taxPerMonth = 35, archStyle = "ottoman" },
            new() { id = "ankara",        displayName = "Ankara",           factionId = "osmanli",     lat = 39.93f, lon = 32.86f, tier = CityTier.GreatCity, garrison = 2800, taxPerMonth = 52, archStyle = "seljuk" },
            new() { id = "amasya",        displayName = "Amasya",           factionId = "osmanli",     lat = 40.65f, lon = 35.83f, tier = CityTier.Town,      garrison = 2100, taxPerMonth = 42, archStyle = "ottoman" },
            new() { id = "sivas",         displayName = "Sivas",            factionId = "osmanli",     lat = 39.75f, lon = 37.02f, tier = CityTier.Town,      garrison = 2400, taxPerMonth = 44, archStyle = "seljuk" },
            new() { id = "antalya",       displayName = "Antalya",          factionId = "osmanli",     lat = 36.90f, lon = 30.71f, tier = CityTier.Town,      garrison = 1700, taxPerMonth = 38, isPort = true, archStyle = "seljuk" },

            // ---- AKKOYUNLU DEVLETİ (Doğu Anadolu'nun Güçlü Türkmen Devleti!) ----
            new() { id = "diyarbakir",    displayName = "Diyarbakır (Amid)",factionId = "akkoyunlu",   lat = 37.84f, lon = 39.96f, tier = CityTier.Capital,   garrison = 4600, taxPerMonth = 72, archStyle = "basalt" },
            new() { id = "erzincan",      displayName = "Erzincan",         factionId = "akkoyunlu",   lat = 39.75f, lon = 39.49f, tier = CityTier.Town,      garrison = 2400, taxPerMonth = 38, archStyle = "seljuk" },
            new() { id = "erzurum",       displayName = "Erzurum",          factionId = "akkoyunlu",   lat = 39.90f, lon = 41.27f, tier = CityTier.GreatCity, garrison = 3200, taxPerMonth = 46, archStyle = "seljuk" },
            new() { id = "harput",        displayName = "Harput",           factionId = "akkoyunlu",   lat = 38.70f, lon = 39.25f, tier = CityTier.Town,      garrison = 2000, taxPerMonth = 30, archStyle = "seljuk" },
            new() { id = "mardin",        displayName = "Mardin",           factionId = "akkoyunlu",   lat = 37.31f, lon = 40.74f, tier = CityTier.Town,      garrison = 2200, taxPerMonth = 34, archStyle = "seljuk" },

            // ---- ANADOLU BEYLİKLERİ & DOĞU DEVLETLERİ ----
            new() { id = "konya",         displayName = "Konya",            factionId = "karaman",     lat = 37.87f, lon = 32.49f, tier = CityTier.Capital,   garrison = 4200, taxPerMonth = 68, archStyle = "seljuk" },
            new() { id = "kayseri",       displayName = "Kayseri",          factionId = "karaman",     lat = 38.73f, lon = 35.48f, tier = CityTier.Town,      garrison = 2400, taxPerMonth = 44, archStyle = "seljuk" },
            new() { id = "alanya",        displayName = "Alanya",           factionId = "karaman",     lat = 36.55f, lon = 32.00f, tier = CityTier.Town,      garrison = 1500, taxPerMonth = 28, isPort = true, archStyle = "seljuk" },
            new() { id = "kastamonu",     displayName = "Kastamonu",        factionId = "candar",      lat = 41.39f, lon = 33.78f, tier = CityTier.Capital,   garrison = 2400, taxPerMonth = 38, archStyle = "ottoman" },
            new() { id = "sinop",         displayName = "Sinop",            factionId = "candar",      lat = 42.02f, lon = 35.15f, tier = CityTier.Town,      garrison = 1800, taxPerMonth = 34, isPort = true, archStyle = "ottoman" },
            new() { id = "maras",         displayName = "Maraş",            factionId = "dulkadir",    lat = 37.59f, lon = 36.94f, tier = CityTier.Capital,   garrison = 2600, taxPerMonth = 36, archStyle = "seljuk" },
            new() { id = "adana",         displayName = "Adana",            factionId = "ramazan",     lat = 37.00f, lon = 35.32f, tier = CityTier.Capital,   garrison = 2200, taxPerMonth = 42, archStyle = "seljuk" },
            new() { id = "van",           displayName = "Van",              factionId = "karakoyunlu", lat = 38.49f, lon = 43.62f, tier = CityTier.Capital,   garrison = 3400, taxPerMonth = 44, archStyle = "seljuk" },
            new() { id = "halep",         displayName = "Halep",            factionId = "memluk",      lat = 36.20f, lon = 37.13f, tier = CityTier.GreatCity, garrison = 4800, taxPerMonth = 78, archStyle = "seljuk" },
            new() { id = "trabzon",       displayName = "Trabzon",          factionId = "trabzon",     lat = 41.00f, lon = 39.73f, tier = CityTier.Capital,   garrison = 2600, taxPerMonth = 52, isPort = true, archStyle = "byzantine" },

            // ---- BİZANS, LATİN, BALKAN, ADALAR VE KIRIM / KARADENİZ ----
            new() { id = "konstantiniyye",displayName = "Konstantiniyye",   factionId = "bizans",      lat = 41.008f,lon = 28.80f, tier = CityTier.GreatCity, garrison = 7500, taxPerMonth = 135, isPort = true, archStyle = "byzantine" },
            new() { id = "galata",        displayName = "Galata",           factionId = "ceneviz",     lat = 41.125f,lon = 28.94f, tier = CityTier.Town,      garrison = 1200, taxPerMonth = 46, isPort = true, archStyle = "crusader" },
            new() { id = "mistra",        displayName = "Mistra",           factionId = "bizans",      lat = 37.07f, lon = 22.37f, tier = CityTier.Town,      garrison = 1600, taxPerMonth = 26, archStyle = "byzantine" },
            new() { id = "atina",         displayName = "Atina",            factionId = "venedik",     lat = 37.98f, lon = 23.73f, tier = CityTier.Town,      garrison = 1600, taxPerMonth = 30, isPort = true, archStyle = "aegean" },
            new() { id = "egriboz",       displayName = "Eğriboz",          factionId = "venedik",     lat = 38.46f, lon = 23.62f, tier = CityTier.Town,      garrison = 1800, taxPerMonth = 32, isPort = true, archStyle = "crusader" },
            new() { id = "midilli",       displayName = "Midilli",          factionId = "ceneviz",     lat = 39.11f, lon = 26.55f, tier = CityTier.Town,      garrison = 1100, taxPerMonth = 24, isPort = true, archStyle = "aegean" },
            new() { id = "kandiye",       displayName = "Kandiye (Girit)",  factionId = "venedik",     lat = 35.33f, lon = 25.14f, tier = CityTier.Town,      garrison = 2500, taxPerMonth = 38, isPort = true, archStyle = "crusader" },
            new() { id = "rodos",         displayName = "Rodos",            factionId = "rodos",       lat = 36.43f, lon = 28.20f, tier = CityTier.Town,      garrison = 3000, taxPerMonth = 34, isPort = true, archStyle = "crusader" },
            new() { id = "lefkosa",       displayName = "Lefkoşa (Kıbrıs)", factionId = "kibris",      lat = 35.19f, lon = 33.38f, tier = CityTier.Capital,   garrison = 2200, taxPerMonth = 36, archStyle = "crusader" },
            new() { id = "novobrdo",      displayName = "Novo Brdo",        factionId = "sirp",        lat = 42.62f, lon = 21.43f, tier = CityTier.Town,      garrison = 2400, taxPerMonth = 40, archStyle = "byzantine" },
            new() { id = "nis",           displayName = "Niş",              factionId = "sirp",        lat = 43.32f, lon = 21.90f, tier = CityTier.Capital,   garrison = 2800, taxPerMonth = 36, archStyle = "byzantine" },
            new() { id = "kroya",         displayName = "Akçahisar",        factionId = "arnavut",     lat = 41.51f, lon = 19.79f, tier = CityTier.Capital,   garrison = 2300, taxPerMonth = 22, archStyle = "crusader" },

            // ---- KIRIM HANLIĞI & KUZEY KARADENİZ (Fatih'in 1475 Kırım Seferi Hedefleri!) ----
            new() { id = "bahcesaray",    displayName = "Bahçesaray (Solhat)",factionId = "kirim",     lat = 44.82f, lon = 33.92f, tier = CityTier.Capital,   garrison = 4200, taxPerMonth = 62, archStyle = "ottoman" },
            new() { id = "kefe",          displayName = "Kefe (Caffa)",     factionId = "ceneviz",     lat = 45.05f, lon = 35.34f, tier = CityTier.GreatCity, garrison = 3400, taxPerMonth = 78, isPort = true, archStyle = "crusader" },
            new() { id = "gozleve",       displayName = "Gözleve",          factionId = "kirim",       lat = 45.22f, lon = 33.42f, tier = CityTier.Town,      garrison = 1800, taxPerMonth = 36, isPort = true, archStyle = "ottoman" },
            new() { id = "kerc",          displayName = "Kerç",             factionId = "ceneviz",     lat = 45.34f, lon = 36.28f, tier = CityTier.Town,      garrison = 1600, taxPerMonth = 32, isPort = true, archStyle = "crusader" },
            new() { id = "azak",          displayName = "Azak (Tana)",      factionId = "venedik",     lat = 47.06f, lon = 39.54f, tier = CityTier.Town,      garrison = 2100, taxPerMonth = 44, isPort = true, archStyle = "crusader" },
            new() { id = "akkerman",      displayName = "Akkerman",         factionId = "ceneviz",     lat = 46.20f, lon = 30.26f, tier = CityTier.Town,      garrison = 2200, taxPerMonth = 42, isPort = true, archStyle = "crusader" },
        };

        // 32 Kırsal Köy, İpek Yolu Kervansarayı, Yel Değirmeni ve Dağ Geçidi Kalesi!
        public static readonly RuralLandmark[] Landmarks =
        {
            new() { name = "Çorlu Köyü",         lat = 41.16f, lon = 27.80f, kind = VillageKind.WindmillVillage },
            new() { name = "Dimetoka",           lat = 41.35f, lon = 26.49f, kind = VillageKind.FarmingVillage },
            new() { name = "Gümülcine",          lat = 41.12f, lon = 25.40f, kind = VillageKind.FarmingVillage },
            new() { name = "Serez",              lat = 41.09f, lon = 23.55f, kind = VillageKind.FarmingVillage },
            new() { name = "Yenişehir (Teselya)",lat = 39.64f, lon = 22.42f, kind = VillageKind.FarmingVillage },
            new() { name = "Biga",               lat = 40.23f, lon = 27.24f, kind = VillageKind.WindmillVillage },
            new() { name = "Balıkesir",          lat = 39.65f, lon = 27.88f, kind = VillageKind.FarmingVillage },
            new() { name = "Aydın",              lat = 37.85f, lon = 27.84f, kind = VillageKind.WindmillVillage },
            new() { name = "Denizli",            lat = 37.78f, lon = 29.09f, kind = VillageKind.FarmingVillage },
            new() { name = "Eskişehir",          lat = 39.77f, lon = 30.52f, kind = VillageKind.Caravanserai },
            new() { name = "Afyonkarahisar",     lat = 38.75f, lon = 30.54f, kind = VillageKind.PassFort },
            new() { name = "Bolu Geçidi",        lat = 40.73f, lon = 31.61f, kind = VillageKind.PassFort },
            new() { name = "Sultanhanı Kervan.", lat = 38.25f, lon = 33.55f, kind = VillageKind.Caravanserai },
            new() { name = "Aksaray",            lat = 38.37f, lon = 34.03f, kind = VillageKind.Caravanserai },
            new() { name = "Karaman",            lat = 37.18f, lon = 33.22f, kind = VillageKind.FarmingVillage },
            new() { name = "Gülek Boğazı Kalesi",lat = 37.28f, lon = 34.78f, kind = VillageKind.PassFort },
            new() { name = "Belen Geçidi",       lat = 36.49f, lon = 36.20f, kind = VillageKind.PassFort },
            new() { name = "Tokat",              lat = 40.31f, lon = 36.55f, kind = VillageKind.Caravanserai },
            new() { name = "Samsun",             lat = 41.28f, lon = 36.33f, kind = VillageKind.FarmingVillage },
            new() { name = "Giresun",            lat = 40.91f, lon = 38.39f, kind = VillageKind.FarmingVillage },
            new() { name = "Zigana Geçidi",      lat = 40.64f, lon = 39.40f, kind = VillageKind.PassFort },
            new() { name = "Malatya",            lat = 38.35f, lon = 38.31f, kind = VillageKind.Caravanserai },
            new() { name = "Urfa (Ruha)",        lat = 37.16f, lon = 38.79f, kind = VillageKind.Caravanserai },
            new() { name = "Antep",              lat = 37.06f, lon = 37.38f, kind = VillageKind.FarmingVillage },
            new() { name = "Bayburt",            lat = 40.26f, lon = 40.22f, kind = VillageKind.PassFort },
            new() { name = "Muş Ovası",          lat = 38.74f, lon = 41.49f, kind = VillageKind.FarmingVillage },
            new() { name = "Bitlis Geçidi",      lat = 38.40f, lon = 42.11f, kind = VillageKind.PassFort },
            new() { name = "Ahlat",              lat = 38.75f, lon = 42.49f, kind = VillageKind.Caravanserai },
            new() { name = "Kars Yaylası",       lat = 40.60f, lon = 43.09f, kind = VillageKind.PassFort },
            new() { name = "Vidin",              lat = 43.99f, lon = 22.88f, kind = VillageKind.PassFort },
            new() { name = "Tırnova",            lat = 43.08f, lon = 25.63f, kind = VillageKind.FarmingVillage },
            new() { name = "Çeşme",              lat = 38.32f, lon = 26.30f, kind = VillageKind.WindmillVillage },
            new() { name = "Orkapı (Perekop)",   lat = 46.14f, lon = 33.68f, kind = VillageKind.PassFort },
            new() { name = "Sudak Kalesi",       lat = 44.86f, lon = 34.96f, kind = VillageKind.PassFort },
            new() { name = "Kırım Kervansarayı", lat = 45.45f, lon = 34.38f, kind = VillageKind.Caravanserai },
            new() { name = "Kili Limanı",        lat = 45.46f, lon = 29.26f, kind = VillageKind.FarmingVillage },
        };
    }
}
