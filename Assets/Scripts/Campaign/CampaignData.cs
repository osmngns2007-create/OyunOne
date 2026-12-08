using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fetih.Campaign
{
    public enum CityTier { Town, Capital, GreatCity }

    [Serializable]
    public class CityDefinition
    {
        public string id;
        public string displayName;
        public string factionId;
        public float px; // 1024x904 referans harita X pikseli
        public float py; // 1024x904 referans harita Y pikseli
        public CityTier tier;
        public int garrison;
        public int taxPerMonth;
        public bool isPort;
    }

    public static class CampaignData
    {
        // Unity Terrain gerçek dünya ölçüleri (metre) — 1024:904 referans harita oranıyla birebir
        public const float TerrainWidth = 1500f;
        public const float TerrainLength = 1324f;
        public const float TerrainHeight = 140f;

        // Heightmap aralığı [-4.5, +11.5] (toplam 16.0 birim) -> deniz seviyesi = 4.5 / 16.0
        public const float SeaLevelNormalized = 4.5f / 16.0f;
        public const float SeaLevelY = SeaLevelNormalized * TerrainHeight; // 39.375m

        public const float RefImageWidth = 1024f;
        public const float RefImageHeight = 904f;

        /// <summary>Referans harita (1024x904) pikselinden Unity Terrain (X, Z) koordinatına dönüşüm.</summary>
        public static Vector3 PxToWorld(float px, float py, Terrain terrain = null)
        {
            float wx = (px / RefImageWidth) * TerrainWidth;
            float wz = (1f - (py / RefImageHeight)) * TerrainLength;
            float wy = SeaLevelY;
            if (terrain != null)
                wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
            return new Vector3(wx, wy, wz);
        }

        public static readonly Dictionary<string, (string name, Color color)> Factions = new()
        {
            ["osmanli"] = ("Osmanlı Devleti", new Color(0.72f, 0.14f, 0.14f)),
            ["bizans"]  = ("Bizans İmparatorluğu", new Color(0.45f, 0.21f, 0.55f)),
            ["ceneviz"] = ("Ceneviz Cumhuriyeti", new Color(0.16f, 0.45f, 0.65f)),
            ["sirp"]    = ("Sırp Despotluğu", new Color(0.74f, 0.60f, 0.08f)),
            ["arnavut"] = ("Arnavut Beylikleri", new Color(0.38f, 0.44f, 0.52f)),
            ["venedik"] = ("Venedik Cumhuriyeti", new Color(0.80f, 0.44f, 0.12f)),
            ["karaman"] = ("Anadolu Beylikleri", new Color(0.09f, 0.56f, 0.47f)),
            ["rodos"]   = ("Rodos Şövalyeleri", new Color(0.60f, 0.16f, 0.14f)),
        };

        // Fotoğraftaki birebir gerçek konumlar
        public static readonly CityDefinition[] Cities =
        {
            new() { id = "edirne",        displayName = "Edirne",          factionId = "osmanli", px = 661, py = 128, tier = CityTier.Capital,   garrison = 4000, taxPerMonth = 60 },
            new() { id = "konstantiniyye",displayName = "Konstantiniyye",  factionId = "bizans",  px = 850, py = 200, tier = CityTier.GreatCity, garrison = 7000, taxPerMonth = 120, isPort = true },
            new() { id = "galata",        displayName = "Galata",          factionId = "ceneviz", px = 858, py = 191, tier = CityTier.Town,      garrison = 1000, taxPerMonth = 40,  isPort = true },
            new() { id = "gelibolu",      displayName = "Gelibolu",        factionId = "osmanli", px = 672, py = 278, tier = CityTier.Town,      garrison = 1500, taxPerMonth = 25,  isPort = true },
            new() { id = "bursa",         displayName = "Bursa",           factionId = "osmanli", px = 866, py = 304, tier = CityTier.Town,      garrison = 2200, taxPerMonth = 45 },
            new() { id = "manisa",        displayName = "Manisa",          factionId = "osmanli", px = 748, py = 484, tier = CityTier.Town,      garrison = 1500, taxPerMonth = 30 },
            new() { id = "filibe",        displayName = "Filibe",          factionId = "osmanli", px = 502, py = 102, tier = CityTier.Town,      garrison = 1600, taxPerMonth = 30 },
            new() { id = "uskup",         displayName = "Üsküp",           factionId = "osmanli", px = 244, py = 136, tier = CityTier.Town,      garrison = 1500, taxPerMonth = 25 },
            new() { id = "selanik",       displayName = "Selanik",         factionId = "osmanli", px = 364, py = 260, tier = CityTier.Town,      garrison = 1800, taxPerMonth = 35,  isPort = true },
            new() { id = "novobrdo",      displayName = "Novo Brdo",       factionId = "sirp",    px = 246, py = 42,  tier = CityTier.Town,      garrison = 2500, taxPerMonth = 35 },
            new() { id = "kroya",         displayName = "Akçahisar",       factionId = "arnavut", px = 108, py = 150, tier = CityTier.Town,      garrison = 2000, taxPerMonth = 18 },
            new() { id = "mistra",        displayName = "Mistra",          factionId = "bizans",  px = 316, py = 686, tier = CityTier.Town,      garrison = 1500, taxPerMonth = 25 },
            new() { id = "egriboz",       displayName = "Eğriboz",         factionId = "venedik", px = 424, py = 506, tier = CityTier.Town,      garrison = 1800, taxPerMonth = 30,  isPort = true },
            new() { id = "atina",         displayName = "Atina",           factionId = "venedik", px = 440, py = 548, tier = CityTier.Town,      garrison = 1500, taxPerMonth = 28,  isPort = true },
            new() { id = "midilli",       displayName = "Midilli",         factionId = "ceneviz", px = 642, py = 434, tier = CityTier.Town,      garrison = 1000, taxPerMonth = 22,  isPort = true },
            new() { id = "kandiye",       displayName = "Kandiye (Girit)", factionId = "venedik", px = 540, py = 824, tier = CityTier.Town,      garrison = 2400, taxPerMonth = 35,  isPort = true },
            new() { id = "rodos",         displayName = "Rodos",           factionId = "rodos",   px = 810, py = 728, tier = CityTier.Town,      garrison = 2800, taxPerMonth = 28,  isPort = true },
            new() { id = "kutahya",       displayName = "Kütahya",         factionId = "karaman", px = 972, py = 394, tier = CityTier.Town,      garrison = 3200, taxPerMonth = 38 },
        };
    }
}
