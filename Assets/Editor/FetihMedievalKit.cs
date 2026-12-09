using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fetih.EditorTools
{
    public enum CivStyle
    {
        Ottoman,    // Edirne, Bursa, İznik, Rumeli, Candar — shallow 4-sided hipped clay roofs, whitewashed cumba + payanda brackets + kafes shutters
        Anatolian,  // Konya, Kayseri, Mardin, Erzurum, Van, Halep, Adana, Maraş — flat terraced sandstone roofs, eyvan arches, hezen beams, stone domes
        Basalt,     // Diyarbakır (Amid) — volcanic black basalt flat-roofed courtyard houses + eyvan arches + basalt domes
        Byzantine,  // Konstantiniyye, Trabzon, Mistra, Niş, Novo Brdo — opus mixtum red-brick & stone, arched ground loggias, low Mediterranean roofs
        Aegean,     // Atina, Midilli, İzmir, Antalya, Alanya — sun-bleached whitewashed lime stone houses, flat terraces, indigo-slate shutters
        Crusader,   // Galata, Rodos, Kandiye, Lefkoşa, Eğriboz, Akçahisar — tall Genoese/Venetian/Crusader ashlar palazzi, crenellated stone towers
    }

    /// <summary>
    /// 5 Farklı Tarihî 1432 Medeniyeti için Gerçekçi 2K CC0 PBR Mimari Bina Üreticisi:
    /// - Her medeniyet kendine özgü silüete, çatı formuna (alçak Osmanlı kırma çatı, düz damlı Doğu Anadolu/Selçuklu eyvan,
    ///   tuğla kemerli Bizans loggia, beyaz badanalı Ege teras, mazgallı Venedik/Ceneviz palazzo) ve 2K Poly Haven PBR normal haritasına sahiptir!
    /// - Her bina tek mesh + GPU Instanced olarak pişirilir (yüksek FPS + derin -2.4m taş temel = yamaçta sıfır havada kalma!).
    /// </summary>
    public static class FetihMedievalKit
    {
        private const string PrefabDir = "Assets/Generated/Prefabs/CivArch";
        private const string MeshDir   = "Assets/Generated/Meshes/CivArch";

        private static bool _ready;
        private static Dictionary<CivStyle, GameObject[]> _urbanPrefabs;
        private static Dictionary<CivStyle, GameObject[]> _suburbPrefabs;
        private static GameObject _watchtowerStone;
        private static GameObject _watchtowerBasalt;

        // Shared 2K CC0 Poly Haven PBR Materials
        private static Material _mAshlar, _mSandstone, _mLimestoneWarm, _mBasalt, _mByzBrick;
        private static Material _mWhitewash, _mPlasterWarm, _mEarthRoof, _mTimberDark, _mTimberWarm;
        private static Material _mShutterDark, _mShutterAegean, _mWindowRecess;
        private static Material _mRoofOttoman, _mRoofDarkTile, _mRoofByzTile, _mRoofOchreTile, _mLeadDome;

        public static CivStyle ResolveCivStyle(string archStyle, string factionId, string cityId)
        {
            if (cityId == "diyarbakir" || archStyle == "basalt") return CivStyle.Basalt;
            if (cityId == "izmir" || cityId == "antalya" || cityId == "alanya" || archStyle == "aegean") return CivStyle.Aegean;
            if (archStyle == "crusader" || factionId == "venedik" || factionId == "ceneviz" || factionId == "rodos" || factionId == "kibris")
                return CivStyle.Crusader;
            if (archStyle == "byzantine" || factionId == "bizans" || factionId == "trabzon" || factionId == "sirp")
                return CivStyle.Byzantine;
            if (archStyle == "seljuk" || factionId == "akkoyunlu" || factionId == "karaman" || factionId == "karakoyunlu" ||
                factionId == "dulkadir" || factionId == "ramazan" || factionId == "memluk")
                return CivStyle.Anatolian;
            return CivStyle.Ottoman;
        }

        public static void ConfigureTextures()
        {
            foreach (var name in new[] { "arch_sandstone", "arch_whitewash", "arch_timber" })
            {
                SetImport($"Assets/Textures/Arch/{name}.jpg",        TextureImporterType.Default,   true,  1024);
                SetImport($"Assets/Textures/Arch/{name}_normal.png", TextureImporterType.NormalMap, false, 1024);
            }
        }

        private static void SetImport(string path, TextureImporterType type, bool srgb, int size)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return;
            ti.textureType = type;
            ti.sRGBTexture = srgb;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.maxTextureSize = size;
            ti.anisoLevel = 16;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        public static void EnsureReady()
        {
            if (_ready && _urbanPrefabs != null) return;
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(MeshDir);

            Texture2D T(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);

            var ashlarT = T("Assets/Textures/Arch/arch_ashlar.jpg");
            var ashlarN = T("Assets/Textures/Arch/arch_ashlar_normal.png");
            var sandT   = T("Assets/Textures/Arch/arch_sandstone.jpg")   ?? ashlarT;
            var sandN   = T("Assets/Textures/Arch/arch_sandstone_normal.png") ?? ashlarN;
            var byzT    = T("Assets/Textures/Arch/arch_byz_wall.jpg");
            var byzN    = T("Assets/Textures/Arch/arch_byz_wall_normal.png");
            var whiteT  = T("Assets/Textures/Arch/arch_whitewash.jpg")   ?? T("Assets/Textures/Arch/arch_plaster.jpg");
            var whiteN  = T("Assets/Textures/Arch/arch_whitewash_normal.png") ?? T("Assets/Textures/Arch/arch_plaster_normal.png");
            var plastT  = T("Assets/Textures/Arch/arch_plaster.jpg");
            var plastN  = T("Assets/Textures/Arch/arch_plaster_normal.png");
            var roofT   = T("Assets/Textures/Arch/arch_roof.jpg");
            var roofN   = T("Assets/Textures/Arch/arch_roof_normal.png");
            var timbT   = T("Assets/Textures/Arch/arch_timber.jpg")      ?? T("Assets/Textures/Arch/tree_bark.jpg");
            var timbN   = T("Assets/Textures/Arch/arch_timber_normal.png") ?? T("Assets/Textures/Arch/tree_bark_normal.png");
            var earthT  = T("Assets/Textures/Terrain/steppe_albedo.jpg") ?? plastT;
            var earthN  = T("Assets/Textures/Terrain/steppe_normal.png") ?? plastN;

            _mAshlar        = FetihMeshGen.MakeMat("Civ_Ashlar",        new Color(0.84f, 0.80f, 0.72f), 0.08f, 0f, ashlarT, new Vector2(1.4f, 1.4f), null, ashlarN, 1.30f);
            _mSandstone     = FetihMeshGen.MakeMat("Civ_Sandstone",     new Color(0.86f, 0.75f, 0.58f), 0.08f, 0f, sandT,   new Vector2(1.4f, 1.4f), null, sandN,   1.35f);
            _mLimestoneWarm = FetihMeshGen.MakeMat("Civ_LimestoneWarm", new Color(0.82f, 0.77f, 0.67f), 0.09f, 0f, sandT,   new Vector2(1.5f, 1.5f), null, sandN,   1.25f);
            _mBasalt        = FetihMeshGen.MakeMat("Civ_Basalt",        new Color(0.30f, 0.29f, 0.29f), 0.10f, 0f, ashlarT, new Vector2(1.6f, 1.6f), null, ashlarN, 1.45f);
            _mByzBrick      = FetihMeshGen.MakeMat("Civ_ByzBrick",      new Color(0.86f, 0.74f, 0.66f), 0.08f, 0f, byzT,    new Vector2(1.6f, 1.4f), null, byzN,    1.30f);
            _mWhitewash     = FetihMeshGen.MakeMat("Civ_Whitewash",     new Color(0.93f, 0.91f, 0.86f), 0.06f, 0f, whiteT,  new Vector2(1.4f, 1.4f), null, whiteN,  0.90f);
            _mPlasterWarm   = FetihMeshGen.MakeMat("Civ_PlasterWarm",   new Color(0.84f, 0.77f, 0.65f), 0.06f, 0f, plastT,  new Vector2(1.4f, 1.4f), null, plastN,  0.95f);
            _mEarthRoof     = FetihMeshGen.MakeMat("Civ_EarthRoof",     new Color(0.68f, 0.60f, 0.47f), 0.05f, 0f, earthT,  new Vector2(1.8f, 1.8f), null, earthN,  1.05f);
            _mTimberDark    = FetihMeshGen.MakeMat("Civ_TimberDark",    new Color(0.38f, 0.28f, 0.20f), 0.09f, 0f, timbT,   new Vector2(1.2f, 1.2f), null, timbN,   1.15f);
            _mTimberWarm    = FetihMeshGen.MakeMat("Civ_TimberWarm",    new Color(0.52f, 0.39f, 0.27f), 0.09f, 0f, timbT,   new Vector2(1.2f, 1.2f), null, timbN,   1.10f);
            _mShutterDark   = FetihMeshGen.MakeMat("Civ_ShutterDark",   new Color(0.28f, 0.21f, 0.15f), 0.08f, 0f, timbT,   new Vector2(1f, 1f),     null, timbN,   0.95f);
            _mShutterAegean = FetihMeshGen.MakeMat("Civ_ShutterAegean", new Color(0.24f, 0.38f, 0.48f), 0.10f, 0f, timbT,   new Vector2(1f, 1f),     null, timbN,   0.85f);
            _mWindowRecess  = FetihMeshGen.MakeMat("Civ_WindowRecess",  new Color(0.14f, 0.11f, 0.09f), 0.32f, 0.10f);
            _mRoofOttoman   = FetihMeshGen.MakeMat("Civ_RoofOttoman",   new Color(0.46f, 0.31f, 0.24f), 0.07f, 0f, roofT,   new Vector2(1.8f, 1.8f), null, roofN,   1.35f);
            _mRoofDarkTile  = FetihMeshGen.MakeMat("Civ_RoofDarkTile",  new Color(0.36f, 0.28f, 0.23f), 0.07f, 0f, roofT,   new Vector2(1.8f, 1.8f), null, roofN,   1.35f);
            _mRoofByzTile   = FetihMeshGen.MakeMat("Civ_RoofByzTile",   new Color(0.45f, 0.32f, 0.25f), 0.07f, 0f, roofT,   new Vector2(1.8f, 1.8f), null, roofN,   1.35f);
            _mRoofOchreTile = FetihMeshGen.MakeMat("Civ_RoofOchreTile", new Color(0.50f, 0.40f, 0.30f), 0.07f, 0f, roofT,   new Vector2(1.8f, 1.8f), null, roofN,   1.30f);
            _mLeadDome      = FetihMeshGen.MakeMat("Civ_LeadDome",      new Color(0.36f, 0.40f, 0.43f), 0.18f, 0.16f, plastT, new Vector2(2f, 2f), null, plastN, 0.55f);

            // Build all 5 distinct historical civilization suites!
            var ottKonak   = BuildOttomanKonak("Civ_Ottoman_Konak",     _mAshlar, _mWhitewash, _mRoofOttoman,  1.25f, 1.05f);
            var ottCumba   = BuildOttomanKonak("Civ_Ottoman_Cumba",     _mAshlar, _mPlasterWarm, _mRoofDarkTile, 0.96f, 1.15f);
            var ottCottage = BuildOttomanCottage("Civ_Ottoman_Cottage", _mAshlar, _mWhitewash, _mRoofOttoman);

            var anaEyvan   = BuildAnatolianEyvan("Civ_Anatolian_Eyvan",     _mSandstone, _mEarthRoof, _mTimberDark, false);
            var anaTerrace = BuildAnatolianTerrace("Civ_Anatolian_Terrace", _mLimestoneWarm, _mEarthRoof, _mTimberDark);
            var anaDomed   = BuildAnatolianEyvan("Civ_Anatolian_Domed",     _mSandstone, _mEarthRoof, _mTimberDark, true);

            var basEyvan   = BuildAnatolianEyvan("Civ_Basalt_Eyvan",     _mBasalt, _mEarthRoof, _mTimberDark, false);
            var basTerrace = BuildAnatolianTerrace("Civ_Basalt_Terrace", _mBasalt, _mEarthRoof, _mTimberDark);
            var basDomed   = BuildAnatolianEyvan("Civ_Basalt_Domed",     _mBasalt, _mEarthRoof, _mTimberDark, true);

            var byzLoggia  = BuildByzantineLoggia("Civ_Byzantine_Loggia", _mByzBrick, _mAshlar, _mRoofByzTile);
            var byzTower   = BuildByzantineTower("Civ_Byzantine_Tower",   _mByzBrick, _mPlasterWarm, _mRoofDarkTile);

            var aegWhite   = BuildAegeanHouse("Civ_Aegean_White",  _mWhitewash, _mAshlar, _mShutterAegean, false);
            var aegVilla   = BuildAegeanHouse("Civ_Aegean_Villa",  _mWhitewash, _mAshlar, _mShutterAegean, true);

            var cruPalazzo = BuildCrusaderPalazzo("Civ_Crusader_Palazzo", _mLimestoneWarm, _mAshlar, _mRoofOchreTile, false);
            var cruTower   = BuildCrusaderPalazzo("Civ_Crusader_Tower",   _mAshlar, _mLimestoneWarm, _mRoofDarkTile, true);

            _watchtowerStone  = BuildStoneWatchtower("Civ_Watchtower_Stone",  _mAshlar,  _mTimberDark, _mLeadDome);
            _watchtowerBasalt = BuildStoneWatchtower("Civ_Watchtower_Basalt", _mBasalt,  _mTimberDark, _mLeadDome);

            _urbanPrefabs = new Dictionary<CivStyle, GameObject[]>
            {
                [CivStyle.Ottoman]   = new[] { ottKonak, ottCumba, ottCottage },
                [CivStyle.Anatolian] = new[] { anaEyvan, anaTerrace, anaDomed },
                [CivStyle.Basalt]    = new[] { basEyvan, basTerrace, basDomed },
                [CivStyle.Byzantine] = new[] { byzLoggia, byzTower },
                [CivStyle.Aegean]    = new[] { aegWhite, aegVilla },
                [CivStyle.Crusader]  = new[] { cruPalazzo, cruTower },
            };
            _suburbPrefabs = new Dictionary<CivStyle, GameObject[]>
            {
                [CivStyle.Ottoman]   = new[] { ottCottage, ottCumba },
                [CivStyle.Anatolian] = new[] { anaTerrace, anaEyvan, anaDomed },
                [CivStyle.Basalt]    = new[] { basTerrace, basEyvan },
                [CivStyle.Byzantine] = new[] { byzLoggia, aegVilla },
                [CivStyle.Aegean]    = new[] { aegWhite, aegVilla },
                [CivStyle.Crusader]  = new[] { cruPalazzo, aegVilla },
            };
            _ready = true;
        }

        // ============================================================
        //  MESH BUILDER HELPER (Outward-Verified, Multi-Material PBR!)
        // ============================================================
        private class ArchMeshBuilder
        {
            private readonly Dictionary<Material, (List<Vector3> v, List<Vector2> uv, List<int> t)> _b = new();

            private (List<Vector3> v, List<Vector2> uv, List<int> t) Get(Material m)
            {
                if (!_b.TryGetValue(m, out var d)) { d = (new(), new(), new()); _b[m] = d; }
                return d;
            }

            public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outHint, float uScale = 1f, float vScale = 1f)
            {
                var g = Get(m);
                int i = g.v.Count;
                g.v.Add(a); g.v.Add(b); g.v.Add(c); g.v.Add(d);
                g.uv.Add(new(0, 0)); g.uv.Add(new(uScale, 0)); g.uv.Add(new(uScale, vScale)); g.uv.Add(new(0, vScale));
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, outHint) >= 0f)
                { g.t.Add(i); g.t.Add(i + 1); g.t.Add(i + 2); g.t.Add(i); g.t.Add(i + 2); g.t.Add(i + 3); }
                else
                { g.t.Add(i); g.t.Add(i + 2); g.t.Add(i + 1); g.t.Add(i); g.t.Add(i + 3); g.t.Add(i + 2); }
            }

            public void Tri(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 outHint)
            {
                var g = Get(m);
                int i = g.v.Count;
                g.v.Add(a); g.v.Add(b); g.v.Add(c);
                g.uv.Add(new(0, 0)); g.uv.Add(new(1, 0)); g.uv.Add(new(0.5f, 1));
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, outHint) >= 0f) { g.t.Add(i); g.t.Add(i + 1); g.t.Add(i + 2); }
                else { g.t.Add(i); g.t.Add(i + 2); g.t.Add(i + 1); }
            }

            public void Box(Material m, Vector3 center, Vector3 size, float uvDensity = 0.55f)
            {
                float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
                float x0 = center.x - hx, x1 = center.x + hx, y0 = center.y - hy, y1 = center.y + hy, z0 = center.z - hz, z1 = center.z + hz;
                float ux = Mathf.Max(0.35f, size.x * uvDensity), uy = Mathf.Max(0.35f, size.y * uvDensity), uz = Mathf.Max(0.35f, size.z * uvDensity);
                Quad(m, new(x0,y0,z0), new(x1,y0,z0), new(x1,y1,z0), new(x0,y1,z0), Vector3.back,    ux, uy);
                Quad(m, new(x1,y0,z1), new(x0,y0,z1), new(x0,y1,z1), new(x1,y1,z1), Vector3.forward, ux, uy);
                Quad(m, new(x1,y0,z0), new(x1,y0,z1), new(x1,y1,z1), new(x1,y1,z0), Vector3.right,   uz, uy);
                Quad(m, new(x0,y0,z1), new(x0,y0,z0), new(x0,y1,z0), new(x0,y1,z1), Vector3.left,    uz, uy);
                Quad(m, new(x0,y1,z0), new(x1,y1,z0), new(x1,y1,z1), new(x0,y1,z1), Vector3.up,      ux, uz);
                Quad(m, new(x0,y0,z1), new(x1,y0,z1), new(x1,y0,z0), new(x0,y0,z0), Vector3.down,    ux, uz);
            }

            // Shallow 4-sided Mediterranean / Ottoman Hipped Roof (Dört Eğimli Alçak Kırma Çatı!)
            public void HippedRoof(Material roofMat, Material eaveMat, Vector3 centerBase, float w, float d, float peakH, float ridgeFrac = 0.42f)
            {
                float hx = w * 0.5f, hz = d * 0.5f, y0 = centerBase.y, y1 = y0 + peakH;
                float rx = hx * (w >= d ? ridgeFrac : 0.08f);
                float rz = hz * (d > w  ? ridgeFrac : 0.08f);
                Vector3 c0 = new(centerBase.x - hx, y0, centerBase.z - hz);
                Vector3 c1 = new(centerBase.x + hx, y0, centerBase.z - hz);
                Vector3 c2 = new(centerBase.x + hx, y0, centerBase.z + hz);
                Vector3 c3 = new(centerBase.x - hx, y0, centerBase.z + hz);
                Vector3 r0 = new(centerBase.x - rx, y1, centerBase.z - rz);
                Vector3 r1 = new(centerBase.x + rx, y1, centerBase.z - rz);
                Vector3 r2 = new(centerBase.x + rx, y1, centerBase.z + rz);
                Vector3 r3 = new(centerBase.x - rx, y1, centerBase.z + rz);
                // Under-eave soffit board
                Box(eaveMat, new Vector3(centerBase.x, y0 - 0.04f, centerBase.z), new Vector3(w, 0.09f, d), 0.5f);
                // 4 sloped tile faces
                Quad(roofMat, c0, c1, r1, r0, new Vector3(0, 1, -1), w * 0.5f, peakH * 1.1f);
                Quad(roofMat, c2, c3, r3, r2, new Vector3(0, 1,  1), w * 0.5f, peakH * 1.1f);
                Quad(roofMat, c1, c2, r2, r1, new Vector3( 1, 1, 0), d * 0.5f, peakH * 1.1f);
                Quad(roofMat, c3, c0, r0, r3, new Vector3(-1, 1, 0), d * 0.5f, peakH * 1.1f);
                // Ridge cap
                Box(roofMat, new Vector3(centerBase.x, y1, centerBase.z), new Vector3(rx * 2f + 0.14f, 0.10f, rz * 2f + 0.14f), 0.5f);
            }

            // Shallow Anatolian / Seljuk Vaulted Stone/Earth Dome
            public void LowDome(Material mat, Vector3 baseCenter, float radius, float height, int segs = 10, int rings = 4)
            {
                for (int r = 0; r < rings; r++)
                {
                    float t0 = (float)r / rings * Mathf.PI * 0.5f;
                    float t1 = (float)(r + 1) / rings * Mathf.PI * 0.5f;
                    float rad0 = Mathf.Cos(t0) * radius, y0 = baseCenter.y + Mathf.Sin(t0) * height;
                    float rad1 = Mathf.Cos(t1) * radius, y1 = baseCenter.y + Mathf.Sin(t1) * height;
                    for (int s = 0; s < segs; s++)
                    {
                        float a0 = (float)s / segs * Mathf.PI * 2f;
                        float a1 = (float)(s + 1) / segs * Mathf.PI * 2f;
                        Vector3 p0 = new(baseCenter.x + Mathf.Cos(a0) * rad0, y0, baseCenter.z + Mathf.Sin(a0) * rad0);
                        Vector3 p1 = new(baseCenter.x + Mathf.Cos(a1) * rad0, y0, baseCenter.z + Mathf.Sin(a1) * rad0);
                        Vector3 p2 = new(baseCenter.x + Mathf.Cos(a1) * rad1, y1, baseCenter.z + Mathf.Sin(a1) * rad1);
                        Vector3 p3 = new(baseCenter.x + Mathf.Cos(a0) * rad1, y1, baseCenter.z + Mathf.Sin(a0) * rad1);
                        Vector3 outDir = ((p0 + p1 + p2 + p3) * 0.25f - baseCenter).normalized + Vector3.up * 0.25f;
                        Quad(mat, p0, p1, p2, p3, outDir, 0.4f, 0.4f);
                    }
                }
            }

            // Recessed window with wood frame + shutter
            public void WindowRow(Material frameMat, Material recessMat, Vector3 wallCenter, Vector3 right, Vector3 outward, int count, float spacing, float winW, float winH)
            {
                float start = -(count - 1) * spacing * 0.5f;
                for (int i = 0; i < count; i++)
                {
                    Vector3 p = wallCenter + right * (start + i * spacing);
                    // Frame + shutter border
                    Vector3 fSize = Mathf.Abs(outward.z) > 0.5f
                        ? new Vector3(winW + 0.14f, winH + 0.14f, 0.10f)
                        : new Vector3(0.10f, winH + 0.14f, winW + 0.14f);
                    Vector3 rSize = Mathf.Abs(outward.z) > 0.5f
                        ? new Vector3(winW, winH, 0.13f)
                        : new Vector3(0.13f, winH, winW);
                    Box(frameMat,  p + outward * 0.02f, fSize, 0.6f);
                    Box(recessMat, p + outward * 0.03f, rSize, 0.6f);
                }
            }

            public GameObject SavePrefab(string name)
            {
                string prefabPath = $"{PrefabDir}/{name}.prefab";
                string meshPath   = $"{MeshDir}/{name}_Mesh.asset";
                var cis = new List<CombineInstance>();
                var mats = new List<Material>();
                var tmps = new List<Mesh>();

                foreach (var kv in _b)
                {
                    var sm = new Mesh();
                    sm.SetVertices(kv.Value.v);
                    sm.SetUVs(0, kv.Value.uv);
                    sm.SetTriangles(kv.Value.t, 0);
                    sm.RecalculateNormals();
                    sm.RecalculateTangents();
                    tmps.Add(sm);
                    cis.Add(new CombineInstance { mesh = sm, transform = Matrix4x4.identity });
                    mats.Add(kv.Key);
                }

                Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (combined == null) { combined = new Mesh { name = name + "_Mesh" }; AssetDatabase.CreateAsset(combined, meshPath); }
                combined.Clear();
                combined.CombineMeshes(cis.ToArray(), false, false);
                combined.RecalculateBounds();
                EditorUtility.SetDirty(combined);
                foreach (var tm in tmps) Object.DestroyImmediate(tm);

                var root = new GameObject(name);
                root.AddComponent<MeshFilter>().sharedMesh = combined;
                root.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Object.DestroyImmediate(root);
                return prefab;
            }
        }

        // ============================================================
        //  1) OSMANLI / RUMELİ (Bursa / Edirne / Safranbolu Konak & Cumba)
        // ============================================================
        private static GameObject BuildOttomanKonak(string name, Material stone, Material plaster, Material roof, float wMul, float dMul)
        {
            var b = new ArchMeshBuilder();
            float gw = 1.65f * wMul, gd = 1.50f * dMul, gh = 1.15f;
            // Deep stone foundation + ground floor
            b.Box(stone, new(0, -1.1f + gh * 0.5f, 0), new(gw, gh + 2.2f, gd));
            // Attached L-shaped lower stone courtyard wing + walled garden (authentic urban block, NOT isolated box!)
            b.Box(stone, new(gw * 0.62f, -0.78f, -gd * 0.22f), new(1.05f, 2.75f, 1.18f));
            b.HippedRoof(roof, _mTimberDark, new(gw * 0.62f, 0.60f, -gd * 0.22f), 1.24f, 1.34f, 0.38f, 0.38f);
            b.Box(stone, new(gw * 0.62f, 0.28f, gd * 0.42f), new(1.02f, 0.62f, 0.16f)); // courtyard garden wall
            // Recessed arched door on +Z
            b.Box(_mTimberDark,  new(-0.22f, 0.44f,  gd * 0.5f + 0.02f), new(0.46f, 0.88f, 0.12f));
            b.Box(_mWindowRecess,new(-0.22f, 0.42f,  gd * 0.5f + 0.04f), new(0.32f, 0.74f, 0.12f));
            // Overhanging cantilevered 2nd story (CUMBA!) + timber belt + payanda brackets
            float uw = gw + 0.34f, ud = gd + 0.36f, uh = 1.18f;
            b.Box(_mTimberDark, new(0, gh + 0.02f, 0), new(uw + 0.06f, 0.12f, ud + 0.06f));
            b.Box(plaster,      new(0, gh + uh * 0.5f + 0.06f, 0), new(uw, uh, ud));
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
            {
                b.Box(_mTimberDark, new(sx * uw * 0.49f, gh + uh * 0.5f + 0.06f, sz * ud * 0.49f), new(0.11f, uh + 0.08f, 0.11f));
                b.Box(_mTimberDark, new(sx * gw * 0.46f, gh - 0.16f, sz * gd * 0.52f), new(0.10f, 0.34f, 0.28f));
            }
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, gh + 0.66f,  ud * 0.5f), Vector3.right,   Vector3.forward, 3, 0.52f, 0.28f, 0.46f);
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, gh + 0.66f, -ud * 0.5f), Vector3.right,   Vector3.back,    2, 0.62f, 0.28f, 0.46f);
            b.WindowRow(_mShutterDark, _mWindowRecess, new( uw * 0.5f, gh + 0.66f, 0), Vector3.forward, Vector3.right,   2, 0.58f, 0.28f, 0.46f);
            b.WindowRow(_mShutterDark, _mWindowRecess, new(-uw * 0.5f, gh + 0.66f, 0), Vector3.forward, Vector3.left,    2, 0.58f, 0.28f, 0.46f);
            float roofY = gh + uh + 0.06f;
            b.HippedRoof(roof, _mTimberDark, new(0, roofY, 0), uw + 0.42f, ud + 0.42f, 0.62f, 0.45f);
            b.Box(stone, new(uw * 0.28f, roofY + 0.52f, -ud * 0.22f), new(0.24f, 0.68f, 0.24f));
            return b.SavePrefab(name);
        }

        private static GameObject BuildOttomanCottage(string name, Material stone, Material plaster, Material roof)
        {
            var b = new ArchMeshBuilder();
            b.Box(stone,   new(0, -1.0f, 0), new(1.55f, 2.35f, 1.45f));
            b.Box(plaster, new(0, 0.68f, 0), new(1.62f, 0.98f, 1.52f));
            b.Box(_mTimberDark, new(0, 0.22f, 0), new(1.66f, 0.09f, 1.56f));
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, 0.68f,  0.76f), Vector3.right, Vector3.forward, 2, 0.56f, 0.26f, 0.38f);
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, 0.68f, -0.76f), Vector3.right, Vector3.back,    2, 0.56f, 0.26f, 0.38f);
            b.HippedRoof(roof, _mTimberDark, new(0, 1.18f, 0), 2.02f, 1.92f, 0.56f, 0.40f);
            b.Box(stone, new(-0.38f, 1.62f, 0.22f), new(0.22f, 0.55f, 0.22f));
            return b.SavePrefab(name);
        }

        // ============================================================
        //  2) DOĞU ANADOLU / AKKOYUNLU / SELÇUKLU / MEMLÜK (Düz Damlı Taş Eyvan & Kubbeli Avlu!)
        // ============================================================
        private static GameObject BuildAnatolianEyvan(string name, Material stone, Material earthRoof, Material timber, bool withDome)
        {
            var b = new ArchMeshBuilder();
            float w = 2.05f, d = 1.85f, h = 1.95f;
            // Deep stone base + main flat-roofed block
            b.Box(stone, new(0, -1.1f + h * 0.5f, 0), new(w, h + 2.2f, d));
            // Recessed arched eyvan portico on front (+Z)
            b.Box(_mWindowRecess, new(0, 0.58f, d * 0.5f - 0.06f), new(0.76f, 1.12f, 0.26f));
            b.Box(stone, new(-0.56f, 0.58f, d * 0.5f + 0.06f), new(0.36f, 1.16f, 0.24f));
            b.Box(stone, new( 0.56f, 0.58f, d * 0.5f + 0.06f), new(0.36f, 1.16f, 0.24f));
            b.Box(stone, new(0, 1.24f, d * 0.5f + 0.06f), new(1.48f, 0.26f, 0.24f));
            // Deep-set narrow windows
            b.WindowRow(timber, _mWindowRecess, new(0, 1.56f,  d * 0.5f), Vector3.right,   Vector3.forward, 2, 0.84f, 0.24f, 0.36f);
            b.WindowRow(timber, _mWindowRecess, new( w * 0.5f, 1.38f, 0), Vector3.forward, Vector3.right,   2, 0.72f, 0.24f, 0.36f);
            b.WindowRow(timber, _mWindowRecess, new(-w * 0.5f, 1.38f, 0), Vector3.forward, Vector3.left,    2, 0.72f, 0.24f, 0.36f);
            // Flat compacted-earth terrace roof + 4 stone parapet walls!
            b.Box(earthRoof, new(0, h + 0.02f, 0), new(w - 0.14f, 0.08f, d - 0.14f));
            b.Box(stone, new(0, h + 0.16f,  d * 0.5f - 0.09f), new(w, 0.30f, 0.18f));
            b.Box(stone, new(0, h + 0.16f, -d * 0.5f + 0.09f), new(w, 0.30f, 0.18f));
            b.Box(stone, new( w * 0.5f - 0.09f, h + 0.16f, 0), new(0.18f, 0.30f, d));
            b.Box(stone, new(-w * 0.5f + 0.09f, h + 0.16f, 0), new(0.18f, 0.30f, d));
            // Protruding wooden ceiling beam ends (hezen!) along the roofline
            for (int k = -2; k <= 2; k++)
                b.Box(timber, new(k * 0.38f, h - 0.10f, 0), new(0.09f, 0.09f, d + 0.34f));
            if (withDome)
            {
                // Authentic Anatolian / Mesopotamian stone/mudbrick shallow dome on half of the terrace!
                b.LowDome(stone, new(-0.22f, h + 0.05f, -0.10f), 0.74f, 0.64f, 10, 4);
            }
            else
            {
                // Small upper rooftop wind-room / stair headhouse
                b.Box(stone, new(-0.48f, h + 0.44f, -0.36f), new(0.86f, 0.66f, 0.82f));
                b.Box(earthRoof, new(-0.48f, h + 0.78f, -0.36f), new(0.80f, 0.06f, 0.76f));
            }
            return b.SavePrefab(name);
        }

        private static GameObject BuildAnatolianTerrace(string name, Material stone, Material earthRoof, Material timber)
        {
            var b = new ArchMeshBuilder();
            // Stepped 2-tier flat-roofed Eastern Anatolian / Mardin house (lower courtyard + taller main wing)
            b.Box(stone, new(-0.35f, -0.45f, 0.10f), new(1.42f, 3.65f, 1.55f)); // tall block (-2.27..+1.38)
            b.Box(stone, new( 0.55f, -0.78f, -0.15f), new(1.15f, 2.75f, 1.38f)); // lower terrace wing (-2.15..+0.60 -> +1.1)
            b.Box(stone, new( 0.55f, 0.52f, -0.15f), new(1.15f, 1.05f, 1.38f));
            // Flat earth roofs + stone parapets
            b.Box(earthRoof, new(-0.35f, 1.39f, 0.10f), new(1.30f, 0.08f, 1.44f));
            b.Box(stone, new(-0.35f, 1.52f,  0.80f), new(1.42f, 0.24f, 0.15f));
            b.Box(stone, new(-0.35f, 1.52f, -0.60f), new(1.42f, 0.24f, 0.15f));
            b.Box(earthRoof, new( 0.55f, 1.06f, -0.15f), new(1.04f, 0.08f, 1.26f));
            b.Box(stone, new( 0.55f, 1.18f,  0.47f), new(1.15f, 0.20f, 0.14f));
            b.Box(stone, new( 0.55f, 1.18f, -0.77f), new(1.15f, 0.20f, 0.14f));
            // Protruding hezen timber beams + recessed arched windows
            for (int k = -1; k <= 1; k++)
                b.Box(timber, new(-0.35f + k * 0.42f, 1.26f, 0.10f), new(0.08f, 0.08f, 1.82f));
            b.WindowRow(timber, _mWindowRecess, new(-0.35f, 0.92f, 0.88f), Vector3.right, Vector3.forward, 2, 0.52f, 0.22f, 0.34f);
            b.WindowRow(timber, _mWindowRecess, new( 0.55f, 0.58f, 0.54f), Vector3.right, Vector3.forward, 1, 0.40f, 0.26f, 0.42f);
            return b.SavePrefab(name);
        }

        // ============================================================
        //  3) BİZANS / TRABZON RUM / SIRP (Kırmızı Tuğla + Taş Kemerli Loggia!)
        // ============================================================
        private static GameObject BuildByzantineLoggia(string name, Material byzBrick, Material ashlar, Material roof)
        {
            var b = new ArchMeshBuilder();
            float w = 2.00f, d = 1.58f;
            b.Box(ashlar,   new(0, -0.60f, 0), new(w, 3.20f, d));
            // Connected courtyard wing (L-shaped Byzantine city block!)
            b.Box(byzBrick, new(-w * 0.58f, -0.65f, 0.25f), new(1.05f, 2.95f, 1.15f));
            b.HippedRoof(roof, ashlar, new(-w * 0.58f, 0.84f, 0.25f), 1.24f, 1.32f, 0.36f, 0.42f);
            for (int k = -1; k <= 1; k++)
                b.Box(_mWindowRecess, new(k * 0.56f, 0.48f, d * 0.5f + 0.01f), new(0.36f, 0.78f, 0.16f));
            b.Box(ashlar,   new(0, 1.04f, 0), new(w + 0.10f, 0.14f, d + 0.10f));
            b.Box(byzBrick, new(0, 1.66f, 0), new(w + 0.04f, 1.18f, d + 0.04f));
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, 1.72f,  d * 0.5f + 0.02f), Vector3.right, Vector3.forward, 3, 0.54f, 0.24f, 0.44f);
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, 1.72f, -d * 0.5f - 0.02f), Vector3.right, Vector3.back,    3, 0.54f, 0.24f, 0.44f);
            b.HippedRoof(roof, ashlar, new(0, 2.26f, 0), w + 0.34f, d + 0.34f, 0.50f, 0.50f);
            return b.SavePrefab(name);
        }

        private static GameObject BuildByzantineTower(string name, Material byzBrick, Material plaster, Material roof)
        {
            var b = new ArchMeshBuilder();
            b.Box(byzBrick, new(0, -0.35f, 0), new(1.52f, 4.10f, 1.52f)); // -2.4..+1.7
            b.Box(plaster,  new(0, 2.15f, 0),  new(1.58f, 0.95f, 1.58f));
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, 2.16f,  0.79f), Vector3.right, Vector3.forward, 2, 0.52f, 0.22f, 0.40f);
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, 2.16f, -0.79f), Vector3.right, Vector3.back,    2, 0.52f, 0.22f, 0.40f);
            b.HippedRoof(roof, _mTimberDark, new(0, 2.64f, 0), 1.88f, 1.88f, 0.52f, 0.22f);
            return b.SavePrefab(name);
        }

        // ============================================================
        //  4) EGE / YUNAN / AKDENİZ (Beyaz Badanalı Teras & Mavi Kepenkli Taş Ev!)
        // ============================================================
        private static GameObject BuildAegeanHouse(string name, Material whitewash, Material stoneBase, Material blueShutter, bool lowTileRoof)
        {
            var b = new ArchMeshBuilder();
            b.Box(stoneBase, new(0, -1.15f, 0), new(1.76f, 2.30f, 1.52f)); // coastal stone foundation
            b.Box(whitewash, new(0, 0.78f, 0),  new(1.72f, 1.58f, 1.48f));
            b.Box(whitewash, new(0.75f, 0.42f, -0.15f), new(0.84f, 0.90f, 1.15f)); // stepped side terrace
            b.WindowRow(blueShutter, _mWindowRecess, new(0, 0.96f,  0.74f), Vector3.right, Vector3.forward, 2, 0.62f, 0.26f, 0.40f);
            b.WindowRow(blueShutter, _mWindowRecess, new(0, 0.96f, -0.74f), Vector3.right, Vector3.back,    2, 0.62f, 0.26f, 0.40f);
            b.Box(blueShutter, new(-0.42f, 0.38f, 0.75f), new(0.36f, 0.74f, 0.10f));
            if (lowTileRoof)
            {
                b.HippedRoof(_mRoofOchreTile, whitewash, new(0, 1.58f, 0), 2.02f, 1.78f, 0.44f, 0.45f);
            }
            else
            {
                // Flat sun-bleached Aegean terrace with white parapet
                b.Box(whitewash, new(0, 1.66f,  0.67f), new(1.72f, 0.20f, 0.14f));
                b.Box(whitewash, new(0, 1.66f, -0.67f), new(1.72f, 0.20f, 0.14f));
                b.Box(whitewash, new( 0.79f, 1.66f, 0), new(0.14f, 0.20f, 1.48f));
                b.Box(whitewash, new(-0.79f, 1.66f, 0), new(0.14f, 0.20f, 1.48f));
            }
            return b.SavePrefab(name);
        }

        // ============================================================
        //  5) VENEDİK / CENEVİZ / HAÇLI LATİN (Mazgallı Kesme Taş Palazzo & Kule!)
        // ============================================================
        private static GameObject BuildCrusaderPalazzo(string name, Material stoneMain, Material stoneTrim, Material roof, bool tallTower)
        {
            var b = new ArchMeshBuilder();
            float w = tallTower ? 1.48f : 1.95f;
            float d = tallTower ? 1.48f : 1.60f;
            float h = tallTower ? 3.25f : 2.35f;
            b.Box(stoneMain, new(0, -1.1f + h * 0.5f, 0), new(w, h + 2.2f, d));
            // Heavy stone cornice + Gothic arched windows
            b.Box(stoneTrim, new(0, h * 0.48f, 0), new(w + 0.12f, 0.14f, d + 0.12f));
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, h * 0.72f,  d * 0.5f), Vector3.right, Vector3.forward, tallTower ? 2 : 3, 0.52f, 0.22f, 0.48f);
            b.WindowRow(_mShutterDark, _mWindowRecess, new(0, h * 0.72f, -d * 0.5f), Vector3.right, Vector3.back,    tallTower ? 2 : 3, 0.52f, 0.22f, 0.48f);
            b.Box(_mWindowRecess, new(0, 0.48f, d * 0.5f + 0.02f), new(0.46f, 0.92f, 0.14f));
            if (tallTower)
            {
                // Crenellated stone machicolation parapet!
                b.Box(stoneTrim, new(0, h + 0.08f, 0), new(w + 0.22f, 0.24f, d + 0.22f));
                for (int sx = -1; sx <= 1; sx++)
                {
                    b.Box(stoneMain, new(sx * (w * 0.42f), h + 0.34f,  d * 0.52f), new(0.28f, 0.30f, 0.22f));
                    b.Box(stoneMain, new(sx * (w * 0.42f), h + 0.34f, -d * 0.52f), new(0.28f, 0.30f, 0.22f));
                }
            }
            else
            {
                b.HippedRoof(roof, stoneTrim, new(0, h + 0.02f, 0), w + 0.28f, d + 0.28f, 0.50f, 0.48f);
            }
            return b.SavePrefab(name);
        }

        private static GameObject BuildStoneWatchtower(string name, Material stone, Material timber, Material cap)
        {
            var b = new ArchMeshBuilder();
            b.Box(stone, new(0, 0.8f, 0), new(2.1f, 6.2f, 2.1f)); // deep foundation (-2.3..+3.9)
            b.Box(stone, new(0, 4.05f, 0), new(2.45f, 0.38f, 2.45f));
            for (int sx = -1; sx <= 1; sx++)
            {
                b.Box(stone, new(sx * 0.95f, 4.42f,  1.10f), new(0.42f, 0.42f, 0.26f));
                b.Box(stone, new(sx * 0.95f, 4.42f, -1.10f), new(0.42f, 0.42f, 0.26f));
                b.Box(stone, new( 1.10f, 4.42f, sx * 0.95f), new(0.26f, 0.42f, 0.42f));
                b.Box(stone, new(-1.10f, 4.42f, sx * 0.95f), new(0.26f, 0.42f, 0.42f));
            }
            b.HippedRoof(cap, timber, new(0, 4.28f, 0), 2.10f, 2.10f, 1.15f, 0.05f);
            return b.SavePrefab(name);
        }

        // ============================================================
        //  PUBLIC SPAWNERS (Medeniyete Özgü Gerçekçi Bina Seçimi!)
        // ============================================================
        public static GameObject SpawnCivHouse(Transform parent, Vector3 localPos, float yaw, CivStyle style, bool isSuburb, System.Random rng)
        {
            EnsureReady();
            var pool = (isSuburb ? _suburbPrefabs : _urbanPrefabs)[style];
            GameObject prefab = pool[rng.Next(pool.Length)];
            if (prefab == null) return null;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = "MedievalHouse";
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // GERÇEKÇİ BANNERLORD ÖLÇEK KONTRASI: Evler surlardan ve anıtsal camilerden 3-4 kat küçük ve sıkı dokulu!
            float baseSc = isSuburb ? 0.56f : 0.60f;
            float sc = baseSc * (0.84f + (float)rng.NextDouble() * 0.32f);
            inst.transform.localScale = new Vector3(sc, sc * (0.88f + (float)rng.NextDouble() * 0.24f), sc);
            return inst;
        }

        public static GameObject SpawnWatchtower(Transform parent, Vector3 localPos, float yaw, float scale = 1.0f, bool basalt = false)
        {
            EnsureReady();
            GameObject p = basalt ? _watchtowerBasalt : _watchtowerStone;
            if (p == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(p);
            inst.name = "MedievalWatchtower";
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        public static GameObject SpawnModularFortKeep(Transform parent, Vector3 localPos, float yaw, float scale = 0.72f)
        {
            GameObject fortFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/PolyHaven/modular_fort_01/modular_fort_01.fbx");
            if (fortFbx == null) return null;
            var wallMat = FetihMeshGen.MakeMat("PolyHaven_FortWall", Color.white, 0.08f, 0f,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_fort_01/textures/modular_fort_01_wall_diff_1k.png"), null, null,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_fort_01/textures/modular_fort_01_wall_nor_gl_1k.png"), 1.2f);
            var plasterMat = FetihMeshGen.MakeMat("PolyHaven_FortPlaster", Color.white, 0.07f, 0f,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_fort_01/textures/modular_fort_01_plaster_diff_1k.png"), null, null,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_fort_01/textures/modular_fort_01_plaster_nor_gl_1k.png"), 1.0f);
            var trimMat = FetihMeshGen.MakeMat("PolyHaven_FortTrim", Color.white, 0.08f, 0f,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_fort_01/textures/modular_fort_01_trim_diff_1k.png"), null, null,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_fort_01/textures/modular_fort_01_trim_nor_gl_1k.png"), 1.1f);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fortFbx);
            inst.name = "PolyHavenStoneFortKeep";
            inst.transform.SetParent(parent, false);
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool hasB = false;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                if (!hasB) { b = r.bounds; hasB = true; } else b.Encapsulate(r.bounds);
                var mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++)
                {
                    string mn = mats[k] != null ? mats[k].name.ToLowerInvariant() : "";
                    if (mn.Contains("plaster")) mats[k] = plasterMat;
                    else if (mn.Contains("trim")) mats[k] = trimMat;
                    else mats[k] = wallMat;
                }
                r.sharedMaterials = mats;
            }
            float maxHoriz = Mathf.Max(0.1f, Mathf.Max(b.size.x, b.size.z));
            float sc = (6.8f * scale) / maxHoriz;
            inst.transform.localScale = Vector3.one * sc;
            inst.transform.localPosition = localPos + new Vector3(-b.center.x * sc, -b.min.y * sc - 0.15f, -b.center.z * sc);
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return inst;
        }
    }
}
