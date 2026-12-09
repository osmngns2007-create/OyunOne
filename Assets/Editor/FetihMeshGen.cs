using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Fetih.Campaign;

namespace Fetih.EditorTools
{
    /// <summary>
    /// Gerçekçi, büyük ölçekli Bannerlord seviyesi 3D şehir ve mimari üretici:
    /// - Tüm duvar, kiremit, sıva, kaldırım ve gövdelerde gerçek 2K fotoğraflanmış CC0 Albedo + Normal Map
    /// - Yuvarlak oyuncak halkalar yerine asimetrik çokgen kale surları + ikiz kuleli kemerli şehir kapıları
    /// - 2K Arnavut kaldırımlı şehir meydanları, Bedesten (Kapalı Çarşı), Hamam, Şadırvanlı Avlu
    /// - Gerçek Osmanlı Cumbalı Ev (3 katmanlı taş alt kat + çıkmalı sıvalı üst kat + kiremit beşik çatı)
    /// - Sur içi yoğun mahalleler + sur dışı genişleyen VAROŞ mahalleleri, pazar çadırları ve servi bahçeleri!
    /// </summary>
    public static class FetihMeshGen
    {
        private const string GenDir = "Assets/Generated";
        private const string MatDir = "Assets/Generated/Materials";
        private const string PrefabDir = "Assets/Generated/Prefabs";

        public struct ArchMaterials
        {
            public Material byzWall;
            public Material ashlar;
            public Material stoneDark;
            public Material basaltDark;
            public Material seljukStone;
            public Material roofTile;
            public Material roofTileDark;
            public Material roofSlate;
            public Material leadDome;
            public Material marble;
            public Material gold;
            public Material hagiaBrick;
            public Material wood;
            public Material turquoise;
            public Material plaster;
            public Material plasterWarm;
            public Material cobblePlaza;
            public Material tentCream;
            public Material tentCrimson;
            public Material rockOutcrop;
            public Material bark;
            public Material pineLeaf;
            public Material oakLeaf;
            public Material oliveLeaf;
            public Material cypressLeaf;
            public Material sail;
            public Material horseWhite;
            public Material horseBrown;
            public Material kaftanRed;
            public Material kaftanBlue;
            public Material kaftanTeal;
            public Material turban;
            public Material iron;
            public Dictionary<string, Material> factionBanners;
        }

        private static Shader GetLitShader()
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                var urp = Shader.Find("Universal Render Pipeline/Lit");
                if (urp != null) return urp;
            }
            return Shader.Find("Standard");
        }

        public static Material MakeMat(
            string name, Color color, float smoothness = 0.12f, float metallic = 0f,
            Texture2D mainTex = null, Vector2? tiling = null, Shader customShader = null,
            Texture2D normalMap = null, float bumpScale = 1.0f)
        {
            Directory.CreateDirectory(MatDir);
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = customShader != null ? customShader : GetLitShader();
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
                if (tiling.HasValue)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                    if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling.Value);
                }
            }
            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static ArchMaterials CreateMaterials()
        {
            var byzTex      = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_byz_wall.jpg");
            var byzNor      = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_byz_wall_normal.png");
            var ashlarTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_ashlar.jpg");
            var ashlarNor   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_ashlar_normal.png");
            var roofTex     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_roof.jpg");
            var roofNor     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_roof_normal.png");
            var plasterTex  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_plaster.jpg");
            var plasterNor  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_plaster_normal.png");
            var barkTex     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/tree_bark.jpg");
            var barkNor     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/tree_bark_normal.png");
            var cobbleTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/road_albedo.jpg");
            var cobbleNor   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/road_normal.png");
            var rockTex     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/rock_albedo.jpg");
            var rockNor     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/rock_normal.png");
            var coniferTex  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Foliage/conifer_card_rgba.png");
            var coniferNor  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Foliage/fir_twig_normal.png");
            var cypressTex  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Foliage/cypress_card_rgba.png");
            var oakTex      = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Foliage/broadleaf_card_rgba.png");
            var oakNor      = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Foliage/oak_leaves_normal.png");
            var foliageSh   = Shader.Find("Fetih/RealisticFoliage") ?? GetLitShader();
            var bannerSh    = Shader.Find("Fetih/WavingBanner");

            Material MakeFoliageMat(string name, Texture2D cardTex, Texture2D normTex, Color tint, Color varTint, Color sssCol, float cutoff = 0.34f)
            {
                var mat = MakeMat(name, tint, 0.05f, 0f, cardTex, null, foliageSh, normTex, 0.80f);
                if (mat.HasProperty("_VarColor"))          mat.SetColor("_VarColor", varTint);
                if (mat.HasProperty("_TranslucencyColor")) mat.SetColor("_TranslucencyColor", sssCol);
                if (mat.HasProperty("_Cutoff"))            mat.SetFloat("_Cutoff", cutoff);
                if (mat.HasProperty("_WindAmp"))           mat.SetFloat("_WindAmp", 0.048f);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            var banners = new Dictionary<string, Material>();
            var bannerFiles = new (string fid, string file)[]
            {
                ("osmanli", "banner_ottoman.png"), ("akkoyunlu", "banner_akkoyunlu.png"),
                ("karaman", "banner_karaman.png"), ("candar", "banner_candar.png"),
                ("dulkadir", "banner_dulkadir.png"), ("ramazan", "banner_ramazan.png"),
                ("karakoyunlu", "banner_karakoyunlu.png"), ("memluk", "banner_memluk.png"),
                ("trabzon", "banner_trabzon.png"), ("bizans", "banner_byzantine.png"),
                ("ceneviz", "banner_genoa.png"), ("venedik", "banner_venice.png"),
                ("rodos", "banner_knights.png"), ("kibris", "banner_kibris.png"),
                ("sirp", "banner_serbia.png"), ("arnavut", "banner_arnavut.png"),
                ("kirim", "banner_kirim.png"),
            };
            foreach (var bf in bannerFiles)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Arch/{bf.file}");
                banners[bf.fid] = MakeMat($"BannerWave_{bf.fid}", Color.white, 0.08f, 0f, tex, null, bannerSh);
            }

            return new ArchMaterials
            {
                byzWall        = MakeMat("Arch_ByzWall",    new Color(0.95f, 0.90f, 0.84f), 0.08f, 0f, byzTex,    new Vector2(2.2f, 1.2f), null, byzNor, 1.25f),
                ashlar         = MakeMat("Arch_Ashlar",     new Color(0.96f, 0.93f, 0.86f), 0.10f, 0f, ashlarTex, new Vector2(1.8f, 1.4f), null, ashlarNor, 1.25f),
                stoneDark      = MakeMat("Arch_StoneDark",  new Color(0.68f, 0.64f, 0.58f), 0.08f, 0f, ashlarTex, new Vector2(1.8f, 1.4f), null, ashlarNor, 1.30f),
                basaltDark     = MakeMat("Arch_BasaltDark", new Color(0.32f, 0.31f, 0.31f), 0.10f, 0f, ashlarTex, new Vector2(2.0f, 1.4f), null, ashlarNor, 1.40f),
                seljukStone    = MakeMat("Arch_Seljuk",     new Color(0.92f, 0.80f, 0.64f), 0.10f, 0f, ashlarTex, new Vector2(1.8f, 1.4f), null, ashlarNor, 1.20f),
                roofTile       = MakeMat("Arch_RoofTile",   new Color(0.56f, 0.42f, 0.34f), 0.08f, 0f, roofTex,   new Vector2(1.4f, 1.4f), null, roofNor, 1.35f),
                roofTileDark   = MakeMat("Arch_RoofDark",   new Color(0.41f, 0.33f, 0.28f), 0.08f, 0f, roofTex,   new Vector2(1.4f, 1.4f), null, roofNor, 1.35f),
                roofSlate      = MakeMat("Arch_RoofSlate",  new Color(0.48f, 0.46f, 0.42f), 0.09f, 0f, roofTex,   new Vector2(1.4f, 1.4f), null, roofNor, 1.25f),
                leadDome       = MakeMat("Arch_LeadDome",   new Color(0.36f, 0.40f, 0.43f), 0.16f, 0.14f, plasterTex, new Vector2(2f, 2f), null, plasterNor, 0.50f),
                marble         = MakeMat("Arch_Marble",     new Color(0.93f, 0.91f, 0.86f), 0.20f, 0f, plasterTex, new Vector2(1.4f, 1.4f), null, plasterNor, 0.35f),
                gold           = MakeMat("Arch_Gold",       new Color(0.78f, 0.62f, 0.22f), 0.62f, 0.78f),
                hagiaBrick     = MakeMat("Arch_Hagia",      new Color(0.70f, 0.49f, 0.39f), 0.08f, 0f, byzTex,    new Vector2(2.4f, 2.4f), null, byzNor, 1.15f),
                wood           = MakeMat("Arch_Wood",       new Color(0.36f, 0.26f, 0.18f), 0.08f, 0f, barkTex,   new Vector2(1f, 1f), null, barkNor, 0.9f),
                turquoise      = MakeMat("Arch_Turquoise",  new Color(0.16f, 0.38f, 0.34f), 0.22f, 0.06f, plasterTex, new Vector2(2f, 2f), null, plasterNor, 0.55f),
                plaster        = MakeMat("Arch_Plaster",    new Color(0.82f, 0.78f, 0.70f), 0.05f, 0f, plasterTex, new Vector2(1.5f, 1.5f), null, plasterNor, 0.85f),
                plasterWarm    = MakeMat("Arch_PlasterWarm",new Color(0.75f, 0.67f, 0.56f), 0.05f, 0f, plasterTex, new Vector2(1.5f, 1.5f), null, plasterNor, 0.85f),
                cobblePlaza    = MakeMat("Arch_CobblePlaza",new Color(0.74f, 0.70f, 0.62f), 0.06f, 0f, cobbleTex,  new Vector2(6f, 6f), null, cobbleNor, 1.15f),
                tentCream      = MakeMat("Arch_TentCream",  new Color(0.78f, 0.73f, 0.62f), 0.05f, 0f),
                tentCrimson    = MakeMat("Arch_TentCrimson",new Color(0.52f, 0.17f, 0.15f), 0.05f, 0f),
                rockOutcrop    = MakeMat("Env_RockOutcrop", new Color(0.86f, 0.83f, 0.78f), 0.04f, 0f, rockTex,   new Vector2(1.4f, 1.4f), null, rockNor, 1.25f),
                bark           = MakeMat("Tree_Bark",       new Color(0.44f, 0.34f, 0.25f), 0.04f, 0f, barkTex,   new Vector2(1f, 2f), null, barkNor, 1.0f),
                pineLeaf       = MakeFoliageMat("Tree_Pine",    coniferTex, coniferNor, new Color(0.34f, 0.48f, 0.25f), new Color(0.24f, 0.36f, 0.18f), new Color(0.18f, 0.30f, 0.10f), 0.14f),
                oakLeaf        = MakeFoliageMat("Tree_Oak",     oakTex,     oakNor,     new Color(0.44f, 0.56f, 0.26f), new Color(0.36f, 0.45f, 0.20f), new Color(0.24f, 0.34f, 0.10f), 0.18f),
                oliveLeaf      = MakeFoliageMat("Tree_Olive",   oakTex,     oakNor,     new Color(0.46f, 0.52f, 0.34f), new Color(0.38f, 0.44f, 0.28f), new Color(0.22f, 0.28f, 0.14f), 0.18f),
                cypressLeaf    = MakeFoliageMat("Tree_Cypress", cypressTex, coniferNor, new Color(0.26f, 0.40f, 0.21f), new Color(0.20f, 0.32f, 0.16f), new Color(0.14f, 0.24f, 0.08f), 0.14f),
                sail           = MakeMat("Ship_Sail",       new Color(0.86f, 0.81f, 0.70f), 0.06f, 0f),
                horseWhite     = MakeMat("Horse_White",     new Color(0.85f, 0.82f, 0.77f), 0.22f, 0f),
                horseBrown     = MakeMat("Horse_Brown",     new Color(0.36f, 0.21f, 0.12f), 0.20f, 0f),
                kaftanRed      = MakeMat("Kaftan_Red",      new Color(0.58f, 0.09f, 0.10f), 0.16f, 0f),
                kaftanBlue     = MakeMat("Kaftan_Blue",     new Color(0.14f, 0.32f, 0.56f), 0.16f, 0f),
                kaftanTeal     = MakeMat("Kaftan_Teal",     new Color(0.10f, 0.34f, 0.34f), 0.16f, 0f),
                turban         = MakeMat("Turban_White",    new Color(0.88f, 0.85f, 0.80f), 0.08f, 0f),
                iron           = MakeMat("Metal_Iron",      new Color(0.32f, 0.34f, 0.37f), 0.58f, 0.76f),
                factionBanners = banners,
            };
        }

        // ============================================================
        //  1) 4 DOLGUN YAPRAK-KARTLI 3D AĞAÇ + SOLID 360° PHOTOSCANNED 3D KAYA PREFABI!
        // ============================================================
        public static GameObject[] CreateTreePrefabs(ArchMaterials m)
        {
            Directory.CreateDirectory(PrefabDir);
            return new[]
            {
                BuildFoliageCardTreePrefab("Tree_Pine",    m.bark, m.pineLeaf,    0),
                BuildFoliageCardTreePrefab("Tree_Oak",     m.bark, m.oakLeaf,     1),
                BuildFoliageCardTreePrefab("Tree_Olive",   m.bark, m.oliveLeaf,   2),
                BuildFoliageCardTreePrefab("Tree_Cypress", m.bark, m.cypressLeaf, 3),
                BuildPolyHavenRockPrefab("Boulder_01",
                    "Assets/Models/PolyHaven/boulder_01/boulder_01.fbx",
                    "Assets/Models/PolyHaven/boulder_01/textures/boulder_01_diff_1k.jpg",
                    "Assets/Models/PolyHaven/boulder_01/textures/boulder_01_nor_gl_1k.exr",
                    m.rockOutcrop, 0.34f),
            };
        }

        private static GameObject BuildPolyHavenRockPrefab(string name, string fbxPath, string diffPath, string norPath, Material fallbackMat, float targetSize)
        {
            string prefabPath = $"{PrefabDir}/{name}.prefab";
            string meshDir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(meshDir);
            string meshPath = $"{meshDir}/{name}_Mesh.asset";

            var diffTex = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            var norTex  = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
            Material rockMat = diffTex != null
                ? MakeMat($"Mat_{name}", new Color(0.92f, 0.90f, 0.86f), 0.06f, 0f, diffTex, null, null, norTex, 1.25f)
                : fallbackMat;

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            Mesh srcMesh = null;
            if (fbx != null)
            {
                var mf = fbx.GetComponentInChildren<MeshFilter>();
                if (mf != null) srcMesh = mf.sharedMesh;
            }

            Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (combined == null) { combined = new Mesh { name = name + "_Mesh" }; AssetDatabase.CreateAsset(combined, meshPath); }
            combined.Clear();

            if (srcMesh != null)
            {
                Bounds b = srcMesh.bounds;
                float maxDim = Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
                float sc = (targetSize * 6.5f) / maxDim;
                Vector3 centerOff = new Vector3(-b.center.x, -b.min.y - b.size.y * 0.36f, -b.center.z);
                var verts = srcMesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 v = (verts[i] + centerOff) * sc;
                    v.y *= 0.48f; // Yere gömülü alçak doğal kaya kütlesi (dikey sivri diş yok!)
                    verts[i] = v;
                }
                combined.vertices = verts;
                combined.normals  = srcMesh.normals;
                combined.tangents = srcMesh.tangents;
                combined.uv       = srcMesh.uv;
                combined.triangles = srcMesh.triangles;
                combined.RecalculateBounds();
            }
            else
            {
                var temp = new GameObject(name + "_Tmp");
                var filters = new List<MeshFilter> { AddOrganicLump(temp.transform, "CragMain", new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 1.5f, 1.8f), rockMat, 71, 0.34f) };
                Mesh tmpM = CombineGroup(filters);
                combined.vertices = tmpM.vertices; combined.normals = tmpM.normals; combined.uv = tmpM.uv; combined.triangles = tmpM.triangles;
                combined.RecalculateNormals(); combined.RecalculateBounds();
                Object.DestroyImmediate(tmpM); Object.DestroyImmediate(temp);
            }
            EditorUtility.SetDirty(combined);

            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = combined;
            root.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // Gerçek fotoğraflı Alpha-Cutout Dal/Yaprak Kartlı AAA 3D Ağaç Üretici (SIFIR brokoli küre & koni!)
        private static GameObject BuildFoliageCardTreePrefab(string name, Material barkMat, Material leafMat, int kind)
        {
            string prefabPath = $"{PrefabDir}/{name}.prefab";
            string meshDir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(meshDir);
            string meshPath = $"{meshDir}/{name}_CardMesh.asset";

            var tempRoot = new GameObject(name + "_Tmp");
            var barkObjs = new List<MeshFilter>();
            var cardVerts = new List<Vector3>();
            var cardUvs   = new List<Vector2>();
            var cardTris  = new List<int>();
            var rng = new System.Random(name.GetHashCode() ^ 1453);

            void AddFoliageCard(Vector3 pivot, Quaternion rot, float width, float height, float bendY = -0.14f)
            {
                // Slightly curved 2-segment leaf card (6 verts, 4 tris) so silhouettes stay full from ANY camera angle!
                int i0 = cardVerts.Count;
                float hw = width * 0.5f;
                Vector3[] lp =
                {
                    new(-hw, 0f,     0f),
                    new( hw, 0f,     0f),
                    new(-hw, height * 0.52f, bendY * 0.35f),
                    new( hw, height * 0.52f, bendY * 0.35f),
                    new(-hw, height, bendY),
                    new( hw, height, bendY),
                };
                Vector2[] lu = { new(0, 0), new(1, 0), new(0, 0.52f), new(1, 0.52f), new(0, 1), new(1, 1) };
                for (int k = 0; k < 6; k++) { cardVerts.Add(pivot + rot * lp[k]); cardUvs.Add(lu[k]); }
                cardTris.AddRange(new[] { i0, i0 + 2, i0 + 1, i0 + 1, i0 + 2, i0 + 3, i0 + 2, i0 + 4, i0 + 3, i0 + 3, i0 + 4, i0 + 5 });
            }

            if (kind == 0) // PINE / FIR (dolgun, gür, katmanlı Bannerlord çamı!)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.07f, 0.22f, 4.2f, 6, new Vector3(0, 1.9f, 0)).GetComponent<MeshFilter>());
                float[] tierY   = { 0.85f, 1.65f, 2.45f, 3.25f, 3.95f };
                float[] tierW   = { 3.50f, 3.05f, 2.55f, 1.95f, 1.35f };
                float[] tierH   = { 3.15f, 2.75f, 2.30f, 1.85f, 1.60f };
                int[]   tierCnt = { 7, 6, 6, 5, 4 };
                for (int t = 0; t < tierY.Length; t++)
                {
                    for (int k = 0; k < tierCnt[t]; k++)
                    {
                        float yaw = (k / (float)tierCnt[t]) * 360f + t * 31f + (float)(rng.NextDouble() * 20 - 10);
                        float pitch = t < 4 ? (54f - t * 6f + (float)(rng.NextDouble() * 12 - 6)) : 18f;
                        float roll = (float)(rng.NextDouble() * 22 - 11);
                        Vector3 p = new Vector3(0f, tierY[t] + (float)(rng.NextDouble() * 0.20 - 0.10), 0f);
                        AddFoliageCard(p, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(pitch, 0, roll), tierW[t], tierH[t], -0.26f);
                    }
                }
                // Crossed dense vertical core & spire cards so tree never looks hollow!
                for (int c = 0; c < 3; c++)
                    AddFoliageCard(new Vector3(0, 0.95f, 0), Quaternion.Euler(0, c * 60f, 0), 2.85f, 4.75f, -0.04f);
            }
            else if (kind == 1) // OAK / BROADLEAF (gür, geniş, dolgun meşe tacı!)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.14f, 0.28f, 1.65f, 6, new Vector3(0, 0.72f, 0)).GetComponent<MeshFilter>());
                for (int b = 0; b < 3; b++)
                {
                    var limb = AddCone(tempRoot, $"Limb{b}", barkMat, 0.06f, 0.13f, 1.25f, 5, new Vector3(0, 1.45f, 0));
                    limb.transform.localRotation = Quaternion.Euler(36f, b * 120f + 15f, 0f);
                    barkObjs.Add(limb.GetComponent<MeshFilter>());
                }
                // Dense crossed inner canopy + 28 lush overlapping outer leaf clusters!
                for (int c = 0; c < 4; c++)
                    AddFoliageCard(new Vector3(0, 1.15f, 0), Quaternion.Euler(8f, c * 45f, 0), 3.30f, 3.10f, -0.10f);
                for (int i = 0; i < 28; i++)
                {
                    float u = (i + 0.5f) / 28f;
                    float phi = Mathf.Acos(1f - 1.45f * u);
                    float theta = i * 2.39996f;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi) * 0.75f, Mathf.Sin(phi) * Mathf.Sin(theta));
                    float rad = 0.55f + (float)rng.NextDouble() * 0.95f;
                    Vector3 center = new Vector3(0f, 2.35f, 0f) + dir * rad;
                    float sz = 2.25f + (float)rng.NextDouble() * 0.80f;
                    Quaternion q = Quaternion.LookRotation(dir + Vector3.up * 0.15f) * Quaternion.Euler(42f + (float)(rng.NextDouble() * 40 - 20), (float)(rng.NextDouble() * 360), (float)(rng.NextDouble() * 36 - 18));
                    AddFoliageCard(center - q * new Vector3(0, sz * 0.45f, 0), q, sz, sz, -0.22f);
                }
            }
            else if (kind == 2) // MEDITERRANEAN OLIVE (gür gümüşi-yeşil Akdeniz zeytini!)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.13f, 0.25f, 1.10f, 6, new Vector3(0, 0.48f, 0)).GetComponent<MeshFilter>());
                for (int c = 0; c < 3; c++)
                    AddFoliageCard(new Vector3(0, 0.75f, 0), Quaternion.Euler(10f, c * 60f, 0), 2.85f, 2.30f, -0.08f);
                for (int i = 0; i < 22; i++)
                {
                    float u = (i + 0.5f) / 22f;
                    float phi = Mathf.Acos(1f - 1.32f * u);
                    float theta = i * 2.39996f;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta) * 1.18f, Mathf.Cos(phi) * 0.55f, Mathf.Sin(phi) * Mathf.Sin(theta) * 1.18f);
                    float rad = 0.48f + (float)rng.NextDouble() * 0.78f;
                    Vector3 center = new Vector3(0f, 1.55f, 0f) + dir * rad;
                    float sz = 1.95f + (float)rng.NextDouble() * 0.65f;
                    Quaternion q = Quaternion.LookRotation(dir + Vector3.up * 0.2f) * Quaternion.Euler(40f + (float)(rng.NextDouble() * 36 - 18), (float)(rng.NextDouble() * 360), 0f);
                    AddFoliageCard(center - q * new Vector3(0, sz * 0.45f, 0), q, sz, sz, -0.18f);
                }
            }
            else // CYPRESS (gür Akdeniz & Osmanlı servisi!)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.06f, 0.12f, 1.8f, 5, new Vector3(0, 0.8f, 0)).GetComponent<MeshFilter>());
                for (int i = 0; i < 6; i++)
                {
                    float yaw = i * 30f;
                    AddFoliageCard(new Vector3(0, 0.45f, 0), Quaternion.Euler(3f, yaw, 0f),  1.75f, 4.45f, -0.05f);
                    AddFoliageCard(new Vector3(0, 1.45f, 0), Quaternion.Euler(4f, yaw + 15f, 0f), 1.35f, 3.55f, -0.04f);
                }
            }

            Mesh barkMesh = CombineGroup(barkObjs);
            Mesh leafMesh = new Mesh();
            leafMesh.SetVertices(cardVerts);
            leafMesh.SetUVs(0, cardUvs);
            leafMesh.SetTriangles(cardTris, 0);
            leafMesh.RecalculateNormals();
            leafMesh.RecalculateTangents();
            leafMesh.RecalculateBounds();

            Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (combined == null) { combined = new Mesh { name = name + "_CardMesh" }; AssetDatabase.CreateAsset(combined, meshPath); }
            combined.Clear();
            combined.CombineMeshes(new[]
            {
                new CombineInstance { mesh = barkMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = leafMesh, transform = Matrix4x4.identity },
            }, false, false);
            combined.RecalculateTangents();
            combined.RecalculateBounds();
            EditorUtility.SetDirty(combined);
            Object.DestroyImmediate(barkMesh); Object.DestroyImmediate(leafMesh); Object.DestroyImmediate(tempRoot);

            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = combined;
            root.AddComponent<MeshRenderer>().sharedMaterials = new[] { barkMat, leafMat };
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static MeshFilter AddOrganicLump(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, int seed, float jagged)
        {
            Mesh m = BuildSculptedLumpMesh(seed, jagged);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return mf;
        }

        private static Mesh BuildSculptedLumpMesh(int seed, float jagged)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var baseV = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1,-t, 0), new(1,-t, 0),
                new(0,-1, t), new(0, 1, t), new(0,-1,-t), new(0, 1,-t),
                new(t, 0,-1), new(t, 0, 1), new(-t, 0,-1), new(-t, 0, 1),
            };
            for (int i = 0; i < baseV.Count; i++) baseV[i] = baseV[i].normalized;
            var tris = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            var midCache = new Dictionary<long, int>();
            int GetMid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (midCache.TryGetValue(key, out int idx)) return idx;
                Vector3 v = (baseV[a] + baseV[b]).normalized;
                idx = baseV.Count; baseV.Add(v); midCache[key] = idx; return idx;
            }
            var subTris = new List<int>(tris.Count * 4);
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                int ab = GetMid(a, b), bc = GetMid(b, c), ca = GetMid(c, a);
                subTris.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            var verts = new Vector3[baseV.Count];
            var uvs = new Vector2[baseV.Count];
            for (int i = 0; i < baseV.Count; i++)
            {
                Vector3 d = baseV[i];
                float h1 = Mathf.Sin(d.x * 4.3f + seed * 1.7f) * Mathf.Cos(d.z * 3.9f - seed * 0.9f);
                float h2 = Mathf.Sin(d.y * 5.7f + d.x * 2.8f + seed * 2.3f);
                float r = 1f + (h1 * 0.55f + h2 * 0.45f) * jagged;
                if (d.y < -0.35f) r *= 0.86f;
                verts[i] = d * r;
                uvs[i] = new Vector2(Mathf.Atan2(d.z, d.x) / (Mathf.PI * 2f) + 0.5f, d.y * 0.5f + 0.5f);
            }
            var mesh = new Mesh { vertices = verts, uv = uvs, triangles = subTris.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CombineGroup(List<MeshFilter> filters)
        {
            var cis = new CombineInstance[filters.Count];
            for (int i = 0; i < filters.Count; i++)
                cis[i] = new CombineInstance { mesh = filters[i].sharedMesh, transform = filters[i].transform.localToWorldMatrix };
            var m = new Mesh(); m.CombineMeshes(cis, true, true); return m;
        }

        // ---- 2-Katlı Osmanlı Cumbalı Ortaçağ Evi Mesh'i (3-Submesh: Taş Alt Kat + Çıkmalı Sıvalı Üst Kat + Kiremit Çatı) ----
        private static Mesh GetOrCreateCumbaHouseMesh()
        {
            string dir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/CumbaHouse_Mesh_v2.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var baseTris = new List<int>();   // submesh 0: stone lower story
            var upperTris = new List<int>();  // submesh 1: cantilevered plastered upper story (cumba!)
            var roofTris = new List<int>();   // submesh 2: overhanging terracotta pitched roof

            // Outward-verified quad/tri helpers (NEVER back-face culled in Unity left-handed coordinates!)
            void AddQuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outwardHint, List<int> list)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new(0, 0)); uvs.Add(new(1, 0)); uvs.Add(new(1, 1)); uvs.Add(new(0, 1));
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, outwardHint) >= 0f)
                {
                    list.Add(i); list.Add(i + 1); list.Add(i + 2);
                    list.Add(i); list.Add(i + 2); list.Add(i + 3);
                }
                else
                {
                    list.Add(i); list.Add(i + 2); list.Add(i + 1);
                    list.Add(i); list.Add(i + 3); list.Add(i + 2);
                }
            }
            void AddTriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 outwardHint, List<int> list)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(new(0, 0)); uvs.Add(new(1, 0)); uvs.Add(new(0.5f, 1));
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, outwardHint) >= 0f) { list.Add(i); list.Add(i + 1); list.Add(i + 2); }
                else { list.Add(i); list.Add(i + 2); list.Add(i + 1); }
            }
            void AddBoxSides(float hw, float hd, float y0, float y1, List<int> list)
            {
                Vector3 b0 = new(-hw, y0, -hd), b1 = new(hw, y0, -hd), b2 = new(hw, y0, hd), b3 = new(-hw, y0, hd);
                Vector3 t0 = new(-hw, y1, -hd), t1 = new(hw, y1, -hd), t2 = new(hw, y1, hd), t3 = new(-hw, y1, hd);
                AddQuadOut(b0, b1, t1, t0, Vector3.back,    list); // South (-Z)
                AddQuadOut(b2, b3, t3, t2, Vector3.forward, list); // North (+Z)
                AddQuadOut(b1, b2, t2, t1, Vector3.right,   list); // East (+X)
                AddQuadOut(b3, b0, t0, t3, Vector3.left,    list); // West (-X)
            }

            // Taş zemin kat (eğimde gömülü)
            AddBoxSides(0.46f, 0.58f, -1.2f, 0.68f, baseTris);
            // Çıkmalı (cumbalı) sıvalı üst kat!
            float uw = 0.56f, ud = 0.68f, uy0 = 0.68f, uy1 = 1.42f, yPeak = 2.06f;
            AddBoxSides(uw, ud, uy0, uy1, upperTris);
            AddTriOut(new(-uw, uy1, -ud), new(uw, uy1, -ud), new(0, yPeak, -ud), Vector3.back,    upperTris);
            AddTriOut(new(uw, uy1, ud),   new(-uw, uy1, ud), new(0, yPeak, ud),  Vector3.forward, upperTris);
            // Taşkın saçaklı kiremit beşik çatı (hem üst hem alt yüzey dolu, SIFIR şeffaf yüz!)
            float ovX = 0.16f, ovZ = 0.15f, yEave = uy1 - 0.10f;
            AddQuadOut(new(-uw - ovX, yEave, -ud - ovZ), new(-uw - ovX, yEave, ud + ovZ), new(0, yPeak + 0.05f, ud + ovZ), new(0, yPeak + 0.05f, -ud - ovZ), new Vector3(-1, 1, 0), roofTris);
            AddQuadOut(new( uw + ovX, yEave,  ud + ovZ), new( uw + ovX, yEave, -ud - ovZ), new(0, yPeak + 0.05f, -ud - ovZ), new(0, yPeak + 0.05f, ud + ovZ), new Vector3( 1, 1, 0), roofTris);

            m = new Mesh { name = "CumbaHouse_Mesh", subMeshCount = 3 };
            m.SetVertices(verts); m.SetUVs(0, uvs);
            m.SetTriangles(baseTris, 0);
            m.SetTriangles(upperTris, 1);
            m.SetTriangles(roofTris, 2);
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Mesh GetOrCreateConeMesh(string key, float rTop, float rBot, float h, int segs)
        {
            string dir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/Cone_{key}.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;
            m = new Mesh { name = $"Cone_{key}" };
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float hh = h * 0.5f;
            for (int i = 0; i <= segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                verts.Add(new Vector3(cs * rBot, -hh, sn * rBot));
                verts.Add(new Vector3(cs * rTop,  hh, sn * rTop));
                uvs.Add(new Vector2((float)i / segs, 0f)); uvs.Add(new Vector2((float)i / segs, 1f));
            }
            for (int i = 0; i < segs; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static GameObject AddCone(GameObject parent, string name, Material mat, float rTop, float rBot, float h, int segs, Vector3 localPos)
        {
            string key = $"{rTop:F2}_{rBot:F2}_{h:F2}_{segs}".Replace('.', 'p');
            Mesh mesh = GetOrCreateConeMesh(key, rTop, rBot, h, segs);
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static Mesh GetOrCreateBannerMesh()
        {
            string dir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/BannerMesh.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;
            m = new Mesh { name = "BannerMesh" };
            int nx = 10, ny = 2;
            var verts = new Vector3[(nx + 1) * (ny + 1)];
            var uvs = new Vector2[(nx + 1) * (ny + 1)];
            var tris = new List<int>();
            for (int y = 0; y <= ny; y++)
            for (int x = 0; x <= nx; x++)
            {
                int i = y * (nx + 1) + x;
                float u = (float)x / nx, v = (float)y / ny;
                verts[i] = new Vector3(u * 3.8f, (v - 0.5f) * 2.2f, 0f);
                uvs[i] = new Vector2(u, v);
            }
            for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                int i = y * (nx + 1) + x;
                tris.Add(i); tris.Add(i + nx + 1); tris.Add(i + 1);
                tris.Add(i + 1); tris.Add(i + nx + 1); tris.Add(i + nx + 2);
            }
            m.vertices = verts; m.uv = uvs; m.triangles = tris.ToArray();
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static void AddWavingBanner(Transform parent, Vector3 pos, float poleH, float scale, Material bannerMat, Material goldMat)
        {
            scale *= 0.68f;
            poleH *= 0.80f;
            AddPart(PrimitiveType.Cylinder, "FlagPole", parent, pos + Vector3.up * (poleH * 0.5f),
                new Vector3(0.14f * scale, poleH * 0.5f, 0.14f * scale), goldMat);
            AddPart(PrimitiveType.Sphere, "FlagFinial", parent, pos + Vector3.up * (poleH + 0.16f * scale),
                Vector3.one * (0.30f * scale), goldMat);
            var cloth = new GameObject("FlagCloth");
            cloth.transform.SetParent(parent, false);
            cloth.transform.localPosition = pos + Vector3.up * (poleH - 1.15f * scale);
            cloth.transform.localScale = Vector3.one * scale;
            cloth.AddComponent<MeshFilter>().sharedMesh = GetOrCreateBannerMesh();
            var mr = cloth.AddComponent<MeshRenderer>();
            mr.sharedMaterial = bannerMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---- Çok Katlı, Köşe Burçlu, Mazgallı / Kırma Çatılı Tarihî Saray & İç Kale (SIFIR düz küp!) ----
        private static void AddCitadelKeep(Transform p, string name, Vector3 pos, Vector3 size, Material wallMat, Material trimMat, Material roofMat, Material darkMat, bool pitchedRoof)
        {
            var g = new GameObject(name).transform;
            g.SetParent(p, false);
            g.localPosition = pos;
            float w = size.x, h = size.y, d = size.z;

            // Şevli taş temel + ana kale gövdesi + üst taş silme kornişi
            AddPart(PrimitiveType.Cube, "KeepPlinth", g, new Vector3(0f, 0.35f, 0f), new Vector3(w * 1.07f, 1.0f, d * 1.07f), trimMat);
            AddPart(PrimitiveType.Cube, "KeepBody",   g, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), wallMat);
            AddPart(PrimitiveType.Cube, "KeepCornice",g, new Vector3(0f, h + 0.08f, 0f), new Vector3(w * 1.06f, 0.22f, d * 1.06f), trimMat);

            // 4 cephede koyu gömülü kemerli pencere sıraları
            for (int row = 0; row < 2; row++)
            {
                float wy = h * (0.44f + row * 0.28f);
                for (int wx = -1; wx <= 1; wx++)
                {
                    AddPart(PrimitiveType.Cube, "WinS", g, new Vector3(wx * w * 0.26f, wy, -d * 0.505f), new Vector3(w * 0.11f, h * 0.14f, 0.08f), darkMat);
                    AddPart(PrimitiveType.Cube, "WinN", g, new Vector3(wx * w * 0.26f, wy,  d * 0.505f), new Vector3(w * 0.11f, h * 0.14f, 0.08f), darkMat);
                }
                for (int wz = -1; wz <= 1; wz += 2)
                {
                    AddPart(PrimitiveType.Cube, "WinE", g, new Vector3( w * 0.505f, wy, wz * d * 0.22f), new Vector3(0.08f, h * 0.14f, d * 0.12f), darkMat);
                    AddPart(PrimitiveType.Cube, "WinW", g, new Vector3(-w * 0.505f, wy, wz * d * 0.22f), new Vector3(0.08f, h * 0.14f, d * 0.12f), darkMat);
                }
            }

            // 4 köşede taş köşe kulesi (bartizan)
            float tw = Mathf.Clamp(Mathf.Min(w, d) * 0.22f, 0.72f, 1.15f);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 tp = new Vector3(sx * (w * 0.48f), h * 0.56f, sz * (d * 0.48f));
                AddPart(PrimitiveType.Cube, "CornerTurret", g, tp, new Vector3(tw, h * 1.12f, tw), trimMat);
                if (pitchedRoof && roofMat != null)
                    AddCone(g.gameObject, "TurretCap", roofMat, 0.04f, tw * 0.72f, tw * 1.1f, 4, new Vector3(tp.x, h * 1.12f + tw * 0.52f, tp.z));
                else
                    AddPart(PrimitiveType.Cube, "TurretCrown", g, new Vector3(tp.x, h * 1.14f, tp.z), new Vector3(tw * 1.14f, 0.20f, tw * 1.14f), wallMat);
            }

            if (pitchedRoof && roofMat != null)
            {
                // Gerçek kırma çatı (4-kenarlı konik çatı pramidimsi)
                AddCone(g.gameObject, "PalaceHipRoof", roofMat, Mathf.Min(w, d) * 0.22f, Mathf.Max(w, d) * 0.72f, h * 0.34f, 4, new Vector3(0f, h + h * 0.17f + 0.12f, 0f)).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }
            else
            {
                // İnce taş siper duvarı + mazgallar + geri çekilmiş iç çatı avlusu
                AddPart(PrimitiveType.Cube, "RoofDeck", g, new Vector3(0f, h + 0.16f, 0f), new Vector3(w * 0.90f, 0.10f, d * 0.90f), darkMat);
                int mxCount = 5;
                for (int i = 0; i < mxCount; i++)
                {
                    float t = -0.38f + (0.76f * i) / (mxCount - 1);
                    AddPart(PrimitiveType.Cube, "KeepMerlonS", g, new Vector3(t * w, h + 0.36f, -d * 0.48f), new Vector3(w * 0.11f, 0.38f, 0.28f), wallMat);
                    AddPart(PrimitiveType.Cube, "KeepMerlonN", g, new Vector3(t * w, h + 0.36f,  d * 0.48f), new Vector3(w * 0.11f, 0.38f, 0.28f), wallMat);
                    AddPart(PrimitiveType.Cube, "KeepMerlonE", g, new Vector3( w * 0.48f, h + 0.36f, t * d), new Vector3(0.28f, 0.38f, d * 0.11f), wallMat);
                    AddPart(PrimitiveType.Cube, "KeepMerlonW", g, new Vector3(-w * 0.48f, h + 0.36f, t * d), new Vector3(0.28f, 0.38f, d * 0.11f), wallMat);
                }
            }
        }

        private static Mesh GetOrCreateGablePrismMesh()
        {
            string dir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/PedimentPrism_v2.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;
            m = new Mesh { name = "PedimentPrism" };
            Vector3[] v = {
                new(-0.5f, 0f, -0.5f), new( 0.5f, 0f, -0.5f), new( 0.5f, 0f,  0.5f), new(-0.5f, 0f,  0.5f),
                new(-0.5f, 1f,  0.0f), new( 0.5f, 1f,  0.0f)
            };
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new(0,0)); uvs.Add(new(1,0)); uvs.Add(new(1,1)); uvs.Add(new(0,1));
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), hint) >= 0f)
                { tris.Add(i); tris.Add(i+1); tris.Add(i+2); tris.Add(i); tris.Add(i+2); tris.Add(i+3); }
                else
                { tris.Add(i); tris.Add(i+2); tris.Add(i+1); tris.Add(i); tris.Add(i+3); tris.Add(i+2); }
            }
            void T(Vector3 a, Vector3 b, Vector3 c, Vector3 hint)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(new(0,0)); uvs.Add(new(1,0)); uvs.Add(new(0.5f,1));
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), hint) >= 0f)
                { tris.Add(i); tris.Add(i+1); tris.Add(i+2); }
                else
                { tris.Add(i); tris.Add(i+2); tris.Add(i+1); }
            }
            Q(v[0], v[1], v[5], v[4], new Vector3(0, 1, -1)); // South roof slope
            Q(v[2], v[3], v[4], v[5], new Vector3(0, 1,  1)); // North roof slope
            T(v[3], v[0], v[4], Vector3.left);                // West triangular pediment
            T(v[1], v[2], v[5], Vector3.right);               // East triangular pediment
            Q(v[0], v[3], v[2], v[1], Vector3.down);          // Bottom soffit
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ============================================================
        //  2) GENİŞ YAYILIMLI, ÇOK MAHALLELİ GERÇEKÇİ ŞEHİR MİMARİSİ!
        // ============================================================
        private static CivStyle _activeCiv = CivStyle.Ottoman;

        public static void PopulateCityArchitecture(CityDefinition c, Transform slot, ArchMaterials m, Terrain terrain, System.Func<Vector3, bool> isDryLandSafe = null, float fitScale = 1.0f)
        {
            _activeCiv = FetihMedievalKit.ResolveCivStyle(c.archStyle, c.factionId, c.id);
            Material bannerMat = m.factionBanners.TryGetValue(c.factionId, out var bm) ? bm : m.factionBanners["osmanli"];
            var rng = new System.Random(c.id.GetHashCode() ^ 1453);

            // Gerçekçi Bannerlord şehir ölçeği (Konstantiniyye heybetli imparatorluk başkenti, Galata zarif Ceneviz koloni kalesi!)
            bool isMajor = c.tier == CityTier.GreatCity || c.tier == CityTier.Capital;
            float baseS = c.id == "konstantiniyye" ? 0.72f : (c.id == "galata" ? 0.46f : (isMajor ? 0.80f : 0.70f));
            float cityScale = baseS * Mathf.Clamp(fitScale, 0.62f, 1.0f);
            slot.localScale = Vector3.one * cityScale;

            // Arnavut kaldırımlı taş şehir zemini (sadece surların İÇİNE tam oturur — denize/göle taşmaz!)
            float plazaRx = c.id == "konstantiniyye" ? 16.0f : (isMajor ? 14.2f : 11.2f);
            float plazaRz = plazaRx * (0.78f + (float)rng.NextDouble() * 0.12f);
            BuildCobblePlaza(slot, plazaRx * 0.94f, plazaRz * 0.94f, m.cobblePlaza, c.id.GetHashCode());

            if (c.id == "konstantiniyye")      BuildKonstantiniyye(slot, m, bannerMat, rng);
            else if (c.id == "edirne")         BuildEdirne(slot, m, bannerMat, rng);
            else if (c.id == "galata")         BuildGalata(slot, m, bannerMat, rng);
            else if (c.id == "bursa")          BuildBursa(slot, m, bannerMat, rng);
            else if (c.id == "konya")          BuildKonya(slot, m, bannerMat, rng);
            else if (c.id == "diyarbakir")     BuildDiyarbakir(slot, m, bannerMat, rng);
            else if (c.id == "erzurum")        BuildErzurum(slot, m, bannerMat, rng);
            else if (c.id == "trabzon")        BuildTrabzon(slot, m, bannerMat, rng);
            else if (c.id == "van")            BuildVanCastle(slot, m, bannerMat, rng);
            else if (c.id == "halep")          BuildAleppo(slot, m, bannerMat, rng);
            else if (c.id == "selanik")        BuildSelanik(slot, m, bannerMat, rng);
            else if (c.id == "atina")          BuildAthens(slot, m, bannerMat, rng);
            else if (c.id == "rodos")          BuildRhodes(slot, m, bannerMat, rng);
            else if (c.archStyle == "seljuk")  BuildSeljukMetropolis(slot, m, bannerMat, isMajor, rng, plazaRx, plazaRz);
            else if (c.archStyle == "ottoman") BuildOttomanMetropolis(slot, m, bannerMat, isMajor, rng, plazaRx, plazaRz);
            else                               BuildFortressMetropolis(slot, m, bannerMat, c.archStyle == "byzantine", isMajor, rng, plazaRx, plazaRz);

            // Tarihî gerçekçilik: Ortaçağ'da yaşam surların İÇİNDEYDİ; sur dışında sadece ana kapı önünde birkaç kervan/pazar çadırı!
            ScatterOuterSuburbs(slot, plazaRx + 1.8f, plazaRx + 4.8f, isMajor ? 4 : 2, m, rng, terrain, isDryLandSafe);

            if (c.isPort) AddHarborDistrict(slot, plazaRz + 0.5f, m, terrain);
        }

        private static void BuildCobblePlaza(Transform parent, float rx, float rz, Material cobbleMat, int seed)
        {
            string dir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/Plaza_{Mathf.Abs(seed % 9973)}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh { name = "CityPlaza" }; AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear();

            const int segs = 20;
            var verts = new Vector3[segs + 1];
            var uvs = new Vector2[segs + 1];
            var tris = new int[segs * 3];
            verts[0] = new Vector3(0, 0.14f, 0); uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                float wob = 1f + Mathf.Sin(a * 3f + seed * 0.1f) * 0.10f + Mathf.Cos(a * 5f - seed * 0.2f) * 0.05f;
                float x = Mathf.Cos(a) * rx * wob;
                float z = Mathf.Sin(a) * rz * wob;
                verts[i + 1] = new Vector3(x, 0.12f, z);
                uvs[i + 1] = new Vector2(0.5f + x / (rx * 2f), 0.5f + z / (rz * 2f));
                tris[i * 3] = 0; tris[i * 3 + 1] = ((i + 1) % segs) + 1; tris[i * 3 + 2] = i + 1;
            }
            mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject("CobblePlaza");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = cobbleMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---- Asimetrik Çokgen Ortaçağ Kale Surları + 2 İkiz Kuleli Şehir Kapısı ----
        private static void BuildOrganicFortressWalls(Transform p, float rx, float rz, float h, int segs, Material wallMat, Material towerMat, bool pointedRoofs, int seed, Material woodMat)
        {
            var pts = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                float wob = 1f + Mathf.Sin(a * 3f + seed * 0.1f) * 0.11f + Mathf.Cos(a * 2f - seed * 0.3f) * 0.06f;
                pts[i] = new Vector3(Mathf.Cos(a) * rx * wob, 0f, Mathf.Sin(a) * rz * wob);
            }

            int gate1 = 0;
            int gate2 = segs / 2;

            for (int i = 0; i < segs; i++)
            {
                Vector3 p0 = pts[i];
                Vector3 p1 = pts[(i + 1) % segs];
                Vector3 mid = (p0 + p1) * 0.5f;
                float len = Vector3.Distance(p0, p1);
                float yaw = -Mathf.Atan2(p1.z - p0.z, p1.x - p0.x) * Mathf.Rad2Deg;

                if (i == gate1 || i == gate2)
                {
                    // İkiz Kuleli Gerçekçi Kemerli Şehir Kapısı (-5.5m derin taş temelli!)
                    var gate = new GameObject("CityGatehouse").transform;
                    gate.SetParent(p, false);
                    gate.localPosition = mid;
                    gate.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    AddPart(PrimitiveType.Cube, "GateArchTop",  gate, new Vector3(0, h * 0.82f, 0), new Vector3(len + 0.3f, h * 0.48f, 1.35f), wallMat);
                    AddPart(PrimitiveType.Cube, "GateArchL",    gate, new Vector3(-len * 0.26f, h * 0.32f - 2.6f, 0), new Vector3(len * 0.32f, h * 0.72f + 5.2f, 1.35f), wallMat);
                    AddPart(PrimitiveType.Cube, "GateArchR",    gate, new Vector3( len * 0.26f, h * 0.32f - 2.6f, 0), new Vector3(len * 0.32f, h * 0.72f + 5.2f, 1.35f), wallMat);
                    AddPart(PrimitiveType.Cube, "GateDoorWood", gate, new Vector3(0, h * 0.30f, 0), new Vector3(1.65f, h * 0.66f, 0.32f), woodMat);
                    AddPart(PrimitiveType.Cube, "GateTowerL",   gate, new Vector3(-len * 0.36f, h * 0.62f - 2.6f, 0), new Vector3(1.55f, h * 1.48f + 5.2f, 1.75f), towerMat);
                    AddPart(PrimitiveType.Cube, "GateTowerR",   gate, new Vector3( len * 0.36f, h * 0.62f - 2.6f, 0), new Vector3(1.55f, h * 1.48f + 5.2f, 1.75f), towerMat);
                    AddPart(PrimitiveType.Cube, "GateCollarL",  gate, new Vector3(-len * 0.36f, h * 1.34f, 0), new Vector3(1.75f, 0.22f, 1.95f), wallMat);
                    AddPart(PrimitiveType.Cube, "GateCollarR",  gate, new Vector3( len * 0.36f, h * 1.34f, 0), new Vector3(1.75f, 0.22f, 1.95f), wallMat);
                }
                else
                {
                    // Gerçekçi ince kale suru + şevli taş temel eteği (talus) + yürüme yolu silmesi + 9 ince mazgal!
                    var seg = AddPart(PrimitiveType.Cube, "WallSeg", p, mid + Vector3.up * (h * 0.5f - 2.75f), new Vector3(len + 0.45f, h + 5.5f, 0.68f), wallMat);
                    seg.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    // Şevli alt taş destek (suru zemine organik olarak kenetler!)
                    var talus = AddPart(PrimitiveType.Cube, "WallTalus", p, mid + Vector3.up * (-2.35f), new Vector3(len + 0.50f, 5.4f, 1.15f), towerMat);
                    talus.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    // Taş korkuluk silmesi + 9 ince tarihî mazgal (büyük LEGO küplerine son!)
                    AddPart(PrimitiveType.Cube, "ParapetTrim", seg.transform, new Vector3(0f, 0.495f, 0f), new Vector3(1.01f, 0.025f, 1.24f), towerMat);
                    for (int k = -4; k <= 4; k++)
                        AddPart(PrimitiveType.Cube, "Merlon", seg.transform, new Vector3(k * 0.105f, 0.522f, 0f), new Vector3(0.055f, 0.038f, 1.06f), wallMat);
                }

                // İnce, zarif çok katmanlı köşe burçları (taş bilezikli + gerçekçi orantılı!)
                if (i % 2 == 0)
                {
                    AddCone(p.gameObject, "WallBastion", towerMat, 0.86f, 1.04f, h * 1.42f + 5.5f, 10, p0 + Vector3.up * (h * 0.70f - 2.75f));
                    AddCone(p.gameObject, "BastionCollar", wallMat, 1.02f, 0.92f, 0.26f, 10, p0 + Vector3.up * (h * 1.38f));
                    if (pointedRoofs)
                        AddCone(p.gameObject, "BastionLeadCap", towerMat, 0.06f, 0.96f, h * 0.34f, 10, p0 + Vector3.up * (h * 1.62f));
                }
                else
                {
                    var sq = AddPart(PrimitiveType.Cube, "SquareBastion", p, p0 + Vector3.up * (h * 0.66f - 2.75f), new Vector3(1.52f, h * 1.36f + 5.5f, 1.52f), towerMat);
                    sq.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    var col = AddPart(PrimitiveType.Cube, "SquareCollar", p, p0 + Vector3.up * (h * 1.32f), new Vector3(1.74f, 0.22f, 1.74f), wallMat);
                    col.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                }
            }
        }

        // ---- Gerçek Dilimli & Pencereli Kasnaklı Osmanlı/Bizans Kurşun Kubbesi (SIFIR plastik mavi top!) ----
        private static void AddRibbedDome(Transform p, Vector3 basePos, float radius, float height, Material drumMat, Material domeMat, Material trimMat = null)
        {
            var g = new GameObject("RibbedDome").transform;
            g.SetParent(p, false);
            g.localPosition = basePos;
            // 16-gen taş kasnak + taş silme bileziği
            float drumH = height * 0.34f;
            AddCone(g.gameObject, "Drum", drumMat, radius * 0.98f, radius * 1.02f, drumH, 16, new Vector3(0f, drumH * 0.5f, 0f));
            AddCone(g.gameObject, "Cornice", trimMat != null ? trimMat : drumMat, radius * 1.06f, radius * 1.06f, 0.14f, 16, new Vector3(0f, drumH, 0f));
            // Kasnak çevresinde koyu kemerli aydınlatma pencereleri
            for (int w = 0; w < 8; w++)
            {
                float a = w * (Mathf.PI * 0.25f);
                var win = AddPart(PrimitiveType.Cube, "DrumWin", g, new Vector3(Mathf.Cos(a) * radius * 0.98f, drumH * 0.52f, Mathf.Sin(a) * radius * 0.98f),
                    new Vector3(radius * 0.24f, drumH * 0.52f, 0.12f), drumMat);
                win.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
            }
            // 3 kademeli dilimli kurşun kubbe (gerçek mimari profil!)
            float y0 = drumH + 0.04f;
            float domeH = height * 0.66f;
            AddCone(g.gameObject, "DomeLow",  domeMat, radius * 0.80f, radius * 0.98f, domeH * 0.44f, 16, new Vector3(0f, y0 + domeH * 0.22f, 0f));
            AddCone(g.gameObject, "DomeMid",  domeMat, radius * 0.44f, radius * 0.80f, domeH * 0.36f, 16, new Vector3(0f, y0 + domeH * 0.62f, 0f));
            AddCone(g.gameObject, "DomeTop",  domeMat, radius * 0.06f, radius * 0.44f, domeH * 0.22f, 16, new Vector3(0f, y0 + domeH * 0.91f, 0f));
        }

        // ---- Kapalı Çarşı (Bedesten) & Hamam ----
        private static void BuildBedestenAndHamam(Transform p, Vector3 pos, ArchMaterials m, Material stoneMat)
        {
            var bz = new GameObject("BedestenBazaar").transform;
            bz.SetParent(p, false); bz.localPosition = pos;
            AddPart(PrimitiveType.Cube, "BazaarHall", bz, new Vector3(0, 0.7f, 0), new Vector3(5.6f, 2.8f, 3.8f), stoneMat);
            for (int ix = -1; ix <= 1; ix++) for (int iz = -1; iz <= 1; iz += 2)
                AddRibbedDome(bz, new Vector3(ix * 1.65f, 2.05f, iz * 0.90f), 0.72f, 0.82f, stoneMat, m.leadDome);
        }

        private static void AddHarborDistrict(Transform p, float distZ, ArchMaterials m, Terrain terrain)
        {
            // En yakın deniz yönünü bul ve rıhtımı tam su kıyısına oturt!
            Vector3 bestDir = Vector3.back;
            if (terrain != null)
            {
                float lowest = float.MaxValue;
                for (int a = 0; a < 12; a++)
                {
                    float rad = a * (Mathf.PI * 2f / 12f);
                    Vector3 d = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    Vector3 probe = p.TransformPoint(d * (distZ + 7.5f));
                    float h = terrain.SampleHeight(probe);
                    if (h < lowest) { lowest = h; bestDir = d; }
                }
                if (lowest > CampaignData.SeaLevelY + 0.8f) return; // Kıyı uzak ise boşluğa iskele koyma
            }

            var harbor = new GameObject("HarborDistrict").transform;
            harbor.SetParent(p, false);
            harbor.localPosition = bestDir * distZ;
            harbor.localRotation = Quaternion.LookRotation(-bestDir, Vector3.up);
            if (terrain != null)
            {
                float invS = 1f / Mathf.Max(0.01f, p.lossyScale.x);
                harbor.localPosition = new Vector3(harbor.localPosition.x, (CampaignData.SeaLevelY - p.position.y) * invS, harbor.localPosition.z);
            }

            AddPart(PrimitiveType.Cube, "StoneQuay", harbor, new Vector3(0f, 0.25f, 1.2f), new Vector3(11.0f, 1.6f, 2.4f), m.stoneDark);
            GameObject pierFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/PolyHaven/modular_wooden_pier/modular_wooden_pier.fbx");
            if (pierFbx != null)
            {
                var pPlanks = MakeMat("PolyHaven_PierPlanks", Color.white, 0.08f, 0f,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_wooden_pier/textures/modular_wooden_pier_planks_diff_1k.png"), null, null,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_wooden_pier/textures/modular_wooden_pier_planks_nor_gl_1k.png"), 1.0f);
                var pPoles = MakeMat("PolyHaven_PierPoles", Color.white, 0.08f, 0f,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_wooden_pier/textures/modular_wooden_pier_poles_diff_1k.png"), null, null,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/modular_wooden_pier/textures/modular_wooden_pier_poles_nor_gl_1k.png"), 1.0f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pierFbx);
                    inst.name = "WoodenPier3D";
                    inst.transform.SetParent(harbor, false);
                    inst.transform.localPosition = new Vector3(s * 2.6f, -0.25f, -2.0f);
                    inst.transform.localScale = Vector3.one * 0.36f;
                    foreach (var r in inst.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int k = 0; k < mats.Length; k++)
                            mats[k] = (r.name.ToLowerInvariant().Contains("pole") || k == 1) ? pPoles : pPlanks;
                        r.sharedMaterials = mats;
                    }
                }
            }
            else
            {
                for (int s = -1; s <= 1; s += 2)
                    AddPart(PrimitiveType.Cube, "PierDeck", harbor, new Vector3(s * 3.2f, 0.45f, -3.0f), new Vector3(1.9f, 0.22f, 5.6f), m.wood);
            }
            AddPart(PrimitiveType.Cube, "Warehouse", harbor, new Vector3(-3.8f, 1.25f, 2.2f), new Vector3(3.4f, 1.8f, 2.1f), m.ashlar);
            AddPart(PrimitiveType.Cube, "WarehouseRoof", harbor, new Vector3(-3.8f, 2.25f, 2.2f), new Vector3(3.7f, 0.42f, 2.4f), m.roofTileDark);
        }

        // ---- Sur İçi Yoğun Mahalleler + Sur Dışı Varoşlar (2x DAHA YOĞUN, GERÇEKÇİ ÖLÇEKLİ 5 MEDENİYET MİMARİSİ!) ----
        private static void ScatterUrbanDistrict(Transform p, int count, float rx, float rz, ArchMaterials m, System.Random rng, Vector3[] avoid, float avoidR, bool easternStyle = false)
        {
            FetihMedievalKit.EnsureReady();
            int denseCount = Mathf.RoundToInt(count * 2.05f);
            for (int i = 0; i < denseCount; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 0.16f + Mathf.Sqrt((float)rng.NextDouble()) * 0.74f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * rx * r, 0f, Mathf.Sin(a) * rz * r);
                if (Mathf.Abs(pos.z) < 1.05f && Mathf.Abs(pos.x) > 3.5f) continue;
                bool bad = false;
                foreach (var av in avoid) if (Vector3.Distance(pos, av) < avoidR) { bad = true; break; }
                if (bad) continue;

                float streetYaw = ((i % 4) * 90f) + (float)(rng.NextDouble() * 12.0 - 6.0);
                FetihMedievalKit.SpawnCivHouse(p, pos, streetYaw, _activeCiv, false, rng);
            }
        }

        private static void ScatterOuterSuburbs(Transform p, float minR, float maxR, int count, ArchMaterials m, System.Random rng, Terrain terrain, System.Func<Vector3, bool> isDryLandSafe)
        {
            FetihMedievalKit.EnsureReady();
            Vector3 rootPos = p.position;
            float invScale = 1f / Mathf.Max(0.01f, p.lossyScale.x);

            // Kapı yolları boyunca 4 doğal varoş mahallesi — DENİZ, GÖL, NEHİR ve DİK YAMAÇ TAM KONTROLLÜ!
            float[] clusterAngles = { 0.0f, 1.57f, 3.14f, 4.71f };
            int placed = 0, tries = 0;
            while (placed < count && tries < count * 8)
            {
                tries++;
                float baseA = clusterAngles[tries % clusterAngles.Length];
                float a = baseA + (float)(rng.NextDouble() - 0.5) * 0.90f;
                float d = minR + (float)Mathf.Pow((float)rng.NextDouble(), 0.78f) * (maxR - minR);
                Vector3 localXZ = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d * 0.86f);
                Vector3 worldPos = p.TransformPoint(localXZ);

                float localY = 0f;
                if (isDryLandSafe != null && !isDryLandSafe(worldPos)) continue;
                if (terrain != null)
                {
                    float wy = terrain.SampleHeight(worldPos) + terrain.transform.position.y;
                    if (wy < CampaignData.SeaLevelY + 0.75f) continue;
                    float hE = terrain.SampleHeight(worldPos + new Vector3(2.8f, 0, 0));
                    float hW = terrain.SampleHeight(worldPos + new Vector3(-2.8f, 0, 0));
                    float hN = terrain.SampleHeight(worldPos + new Vector3(0, 0, 2.8f));
                    float hS = terrain.SampleHeight(worldPos + new Vector3(0, 0, -2.8f));
                    if (hE < CampaignData.SeaLevelY + 0.45f || hW < CampaignData.SeaLevelY + 0.45f ||
                        hN < CampaignData.SeaLevelY + 0.45f || hS < CampaignData.SeaLevelY + 0.45f) continue;
                    if (Mathf.Abs(hE - hW) > 1.85f || Mathf.Abs(hN - hS) > 1.85f) continue;
                    localY = (wy - rootPos.y) * invScale;
                }

                Vector3 pos = new Vector3(localXZ.x, localY, localXZ.z);
                float yaw = baseA * Mathf.Rad2Deg + (float)(rng.NextDouble() * 22.0 - 11.0);
                // Surlar dışında dağınık mahalle YOK — yalnızca kapı önünde kervan/pazar çadırları!
                AddCone(p.gameObject, "MarketTent", (placed % 2 == 0) ? m.tentCream : m.tentCrimson, 0.08f, 1.05f, 1.15f, 4, pos + Vector3.up * 0.58f);
                placed++;
            }
        }

        private static void SpawnCumbaHouse(Transform parent, Mesh mesh, Vector3 pos, float yaw, float minS, float maxS, System.Random rng, Material stoneMat, Material wallMat, Material roofMat)
        {
            var hGo = new GameObject("MedievalHouse");
            hGo.transform.SetParent(parent, false);
            hGo.transform.localPosition = pos;
            hGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float sx = minS + (float)rng.NextDouble() * (maxS - minS);
            float sy = minS * 0.85f + (float)rng.NextDouble() * ((maxS - minS) * 0.75f);
            float sz = minS + (float)rng.NextDouble() * (maxS - minS);
            hGo.transform.localScale = new Vector3(sx, sy, sz);
            hGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            hGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { stoneMat, wallMat, roofMat };
        }

        // ---- ÖZEL TARİHÎ BAŞKENTLER ----
        private static void BuildKonstantiniyye(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Üç Katlı Büyük Theodosius Kara & Deniz Surları (dev imparatorluk başkenti!)
            BuildOrganicFortressWalls(p, 17.8f, 14.2f, 3.2f, 18, m.byzWall, m.stoneDark, true, 1453, m.wood);
            BuildOrganicFortressWalls(p, 14.8f, 11.8f, 4.4f, 16, m.byzWall, m.byzWall, false, 1453, m.wood);
            // Altın Kapı (çift mermer kuleli zafer takı — düz kutu değil!)
            AddCitadelKeep(p, "GoldenGate", new Vector3(-16.5f, 0f, -3.2f), new Vector3(2.8f, 4.8f, 3.8f), m.marble, m.ashlar, null, m.wood, false);

            // AYASOFYA (gerçek pencereli taş kasnak + dilimli kurşun kubbe + yarım kubbeler + payandalar!)
            var hs = new GameObject("HagiaSophia").transform;
            hs.SetParent(p, false); hs.localPosition = new Vector3(5.2f, 0f, 1.4f);
            AddPart(PrimitiveType.Cube, "Nave", hs, new Vector3(0, 2.0f, 0), new Vector3(7.2f, 4.8f, 6.2f), m.hagiaBrick);
            AddRibbedDome(hs, new Vector3(0f, 4.35f, 0f), 2.55f, 3.15f, m.hagiaBrick, m.leadDome, m.marble);
            AddRibbedDome(hs, new Vector3( 2.65f, 3.65f, 0f), 1.65f, 1.95f, m.hagiaBrick, m.leadDome);
            AddRibbedDome(hs, new Vector3(-2.65f, 3.65f, 0f), 1.65f, 1.95f, m.hagiaBrick, m.leadDome);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                AddPart(PrimitiveType.Cube, "Buttress", hs, new Vector3(sx * 2.5f, 2.6f, sz * 2.9f), new Vector3(1.2f, 5.2f, 1.0f), m.hagiaBrick);
            AddPart(PrimitiveType.Cube, "CrossV", hs, new Vector3(0, 7.95f, 0), new Vector3(0.16f, 1.0f, 0.16f), m.gold);
            AddPart(PrimitiveType.Cube, "CrossH", hs, new Vector3(0, 8.22f, 0), new Vector3(0.58f, 0.16f, 0.16f), m.gold);

            // Hipodrom + Dikilitaş + Valens Su Kemeri + Büyük Çarşı
            AddPart(PrimitiveType.Cube, "Hippodrome", p, new Vector3(1.8f, 0.5f, -5.8f), new Vector3(8.4f, 1.1f, 2.8f), m.stoneDark);
            AddCone(p.gameObject, "Obelisk", m.marble, 0.08f, 0.36f, 3.6f, 4, new Vector3(1.8f, 2.6f, -5.8f));
            for (int i = 0; i < 8; i++)
                AddPart(PrimitiveType.Cube, "AqueductPier", p, new Vector3(-9.5f + i * 1.45f, 1.5f, 3.6f), new Vector3(0.45f, 3.4f, 0.7f), m.byzWall);
            AddPart(PrimitiveType.Cube, "AqueductTop", p, new Vector3(-4.4f, 3.35f, 3.6f), new Vector3(10.8f, 0.6f, 0.78f), m.byzWall);
            BuildBedestenAndHamam(p, new Vector3(-5.2f, 0f, -2.5f), m, m.byzWall);

            ScatterUrbanDistrict(p, 78, 13.6f, 10.8f, m, rng, new[] { new Vector3(5.2f, 0, 1.4f), new Vector3(1.8f, 0, -5.8f), new Vector3(-5.2f, 0, -2.5f) }, 4.6f);
            AddWavingBanner(p, new Vector3(-13.8f, 4.8f, 0f), 5.4f, 0.92f, banner, m.gold);
        }

        private static void BuildEdirne(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Osmanlı Başkenti Edirne: İç Kale + Üç Şerefeli Cami + Eski Cami + Edirne Sarayı + Bedesten + 75 Ev!
            BuildOrganicFortressWalls(p, 15.2f, 12.6f, 2.8f, 14, m.ashlar, m.stoneDark, false, 1361, m.wood);
            BuildMosque(p, new Vector3(0.8f, 0f, 1.2f), 1.42f, 4, m, m.ashlar);
            // Eski Cami (9 dilimli kubbeli)
            for (int ix = -1; ix <= 1; ix++) for (int iz = -1; iz <= 1; iz++)
                AddRibbedDome(p, new Vector3(-7.4f + ix * 1.45f, 2.35f, -2.6f + iz * 1.45f), 0.66f, 0.76f, m.ashlar, m.leadDome);
            AddPart(PrimitiveType.Cube, "OldMosqueBase", p, new Vector3(-7.4f, 1.0f, -2.6f), new Vector3(4.8f, 2.8f, 4.8f), m.ashlar);
            // Edirne Sarayı + Adalet Kasrı + Bedesten
            AddCitadelKeep(p, "Palace", new Vector3(7.6f, 0f, 4.6f), new Vector3(5.2f, 3.2f, 3.8f), m.ashlar, m.stoneDark, m.leadDome, m.wood, true);
            AddCone(p.gameObject, "AdaletTower", m.ashlar, 0.72f, 0.92f, 6.8f, 8, new Vector3(9.6f, 3.2f, 5.6f));
            AddCone(p.gameObject, "AdaletSpire", m.leadDome, 0.04f, 0.88f, 2.2f, 8, new Vector3(9.6f, 7.6f, 5.6f));
            BuildBedestenAndHamam(p, new Vector3(-1.2f, 0f, -6.4f), m, m.ashlar);

            ScatterUrbanDistrict(p, 68, 13.8f, 11.4f, m, rng, new[] { new Vector3(0.8f, 0, 1.2f), new Vector3(-7.4f, 0, -2.6f), new Vector3(7.6f, 0, 4.6f), new Vector3(-1.2f, 0, -6.4f) }, 4.2f);
            AddWavingBanner(p, new Vector3(7.6f, 3.2f, 4.6f), 8.2f, 1.45f, banner, m.gold);
        }

        private static void BuildDiyarbakir(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Akkoyunlu Başkenti Amid (Diyarbakır): Devasa Siyah Bazalt Kara Surlar + İç Kale + Ulu Cami + Bedesten!
            BuildOrganicFortressWalls(p, 15.8f, 13.2f, 3.6f, 16, m.basaltDark, m.basaltDark, false, 2121, m.wood);
            BuildMosque(p, new Vector3(0.6f, 0f, 0.8f), 1.25f, 2, m, m.basaltDark);
            AddCitadelKeep(p, "AkkoyunluPalace", new Vector3(-6.8f, 0f, -3.6f), new Vector3(5.0f, 4.0f, 4.2f), m.basaltDark, m.stoneDark, null, m.wood, false);
            BuildBedestenAndHamam(p, new Vector3(6.2f, 0f, -4.2f), m, m.basaltDark);
            ScatterUrbanDistrict(p, 66, 14.2f, 11.8f, m, rng, new[] { new Vector3(0.6f, 0, 0.8f), new Vector3(-6.8f, 0, -3.6f), new Vector3(6.2f, 0, -4.2f) }, 4.2f, true);
            AddWavingBanner(p, new Vector3(-6.8f, 3.8f, -3.6f), 7.8f, 1.40f, banner, m.gold);
        }

        private static void BuildKonya(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 15.4f, 12.8f, 3.0f, 14, m.seljukStone, m.stoneDark, false, 4242, m.wood);
            BuildMosque(p, new Vector3(-4.2f, 0f, 1.8f), 1.22f, 2, m, m.seljukStone);
            // Mevlana Dergâhı & Yeşil Kubbe
            AddCone(p.gameObject, "MevlanaBase", m.seljukStone, 1.55f, 1.68f, 3.2f, 12, new Vector3(5.2f, 1.4f, -1.5f));
            AddCone(p.gameObject, "YesilKubbe",  m.turquoise,   0.14f, 1.68f, 3.9f, 12, new Vector3(5.2f, 4.9f, -1.5f));
            AddPart(PrimitiveType.Sphere, "MevlanaAlem", p, new Vector3(5.2f, 7.0f, -1.5f), Vector3.one * 0.44f, m.gold);
            BuildBedestenAndHamam(p, new Vector3(0.5f, 0f, -5.8f), m, m.seljukStone);
            ScatterUrbanDistrict(p, 66, 13.8f, 11.4f, m, rng, new[] { new Vector3(-4.2f, 0, 1.8f), new Vector3(5.2f, 0, -1.5f), new Vector3(0.5f, 0, -5.8f) }, 4.2f, true);
            AddWavingBanner(p, new Vector3(-4.2f, 3.6f, 4.5f), 7.6f, 1.38f, banner, m.gold);
        }

        private static void BuildBursa(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 14.8f, 12.0f, 2.8f, 14, m.ashlar, m.stoneDark, false, 1326, m.wood);
            AddPart(PrimitiveType.Cube, "UluCamiBase", p, new Vector3(-2.6f, 1.1f, 0.5f), new Vector3(6.8f, 3.2f, 5.2f), m.ashlar);
            for (int ix = 0; ix < 4; ix++) for (int iz = 0; iz < 3; iz++)
                AddRibbedDome(p, new Vector3(-4.9f + ix * 1.55f, 2.70f, -1.1f + iz * 1.55f), 0.68f, 0.78f, m.ashlar, m.leadDome);
            AddMinaret(p, new Vector3(1.2f, 0f, 2.8f), 8.2f, m);
            AddMinaret(p, new Vector3(-6.4f, 0f, 2.8f), 8.2f, m);
            AddCone(p.gameObject, "YesilTurbe", m.ashlar, 1.65f, 1.75f, 2.8f, 8, new Vector3(6.4f, 1.2f, 2.6f));
            AddRibbedDome(p, new Vector3(6.4f, 2.55f, 2.6f), 1.55f, 1.85f, m.ashlar, m.turquoise);
            BuildBedestenAndHamam(p, new Vector3(1.5f, 0f, -5.6f), m, m.ashlar);
            ScatterUrbanDistrict(p, 62, 13.4f, 10.8f, m, rng, new[] { new Vector3(-2.6f, 0, 0.5f), new Vector3(6.4f, 0, 2.6f), new Vector3(1.5f, 0, -5.6f) }, 4.2f);
            AddWavingBanner(p, new Vector3(-2.6f, 3.4f, 0.5f), 7.2f, 1.30f, banner, m.gold);
        }

        private static void BuildErzurum(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 14.0f, 11.4f, 3.0f, 12, m.seljukStone, m.stoneDark, false, 2525, m.wood);
            AddCitadelKeep(p, "MedresePortal", new Vector3(0f, 0f, 0.5f), new Vector3(5.0f, 4.0f, 5.2f), m.seljukStone, m.stoneDark, null, m.wood, false);
            AddMinaret(p, new Vector3(-2.0f, 1.8f, 2.9f), 7.6f, m, m.turquoise);
            AddMinaret(p, new Vector3( 2.0f, 1.8f, 2.9f), 7.6f, m, m.turquoise);
            BuildBedestenAndHamam(p, new Vector3(-5.8f, 0f, -4.0f), m, m.seljukStone);
            ScatterUrbanDistrict(p, 54, 12.6f, 10.2f, m, rng, new[] { new Vector3(0, 0, 0.5f), new Vector3(-5.8f, 0, -4.0f) }, 4.0f, true);
            AddWavingBanner(p, new Vector3(0f, 4.2f, 0.5f), 7.0f, 1.30f, banner, m.gold);
        }

        private static void BuildTrabzon(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 13.4f, 10.6f, 3.2f, 12, m.byzWall, m.stoneDark, true, 6161, m.wood);
            AddCitadelKeep(p, "KomnenosPalace", new Vector3(-2.4f, 0f, 1.5f), new Vector3(4.5f, 4.6f, 3.6f), m.byzWall, m.stoneDark, m.roofTileDark, m.wood, true);
            AddPart(PrimitiveType.Cube, "TrabzonHagia", p, new Vector3(3.4f, 1.4f, -1.6f), new Vector3(3.6f, 3.0f, 4.2f), m.ashlar);
            AddRibbedDome(p, new Vector3(3.4f, 2.90f, -1.6f), 1.35f, 1.75f, m.ashlar, m.roofTileDark, m.marble);
            ScatterUrbanDistrict(p, 52, 12.0f, 9.4f, m, rng, new[] { new Vector3(-2.4f, 0, 1.5f), new Vector3(3.4f, 0, -1.6f) }, 3.8f);
            AddWavingBanner(p, new Vector3(-2.4f, 4.6f, 1.5f), 6.8f, 1.25f, banner, m.gold);
        }

        private static void BuildVanCastle(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 13.6f, 11.0f, 3.0f, 12, m.seljukStone, m.stoneDark, false, 6565, m.wood);
            AddCone(p.gameObject, "VanRock", m.stoneDark, 4.8f, 6.8f, 3.8f, 10, new Vector3(-3.2f, 1.2f, 1.4f));
            AddCitadelKeep(p, "VanKeep", new Vector3(-3.2f, 2.8f, 1.4f), new Vector3(3.6f, 3.4f, 4.6f), m.seljukStone, m.stoneDark, null, m.wood, false);
            BuildMosque(p, new Vector3(4.2f, 0f, -1.8f), 1.0f, 1, m, m.seljukStone);
            ScatterUrbanDistrict(p, 48, 12.2f, 9.8f, m, rng, new[] { new Vector3(-3.2f, 0, 1.4f), new Vector3(4.2f, 0, -1.8f) }, 4.6f, true);
            AddWavingBanner(p, new Vector3(-3.2f, 6.0f, 1.4f), 6.5f, 1.30f, banner, m.gold);
        }

        private static void BuildAleppo(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 15.6f, 13.0f, 3.2f, 14, m.seljukStone, m.stoneDark, false, 7979, m.wood);
            AddCone(p.gameObject, "AleppoGlacis", m.seljukStone, 5.4f, 8.2f, 4.2f, 14, new Vector3(-1.5f, 1.4f, 1.2f));
            AddCitadelKeep(p, "AleppoCitadel", new Vector3(-1.5f, 3.2f, 1.2f), new Vector3(4.8f, 3.2f, 4.8f), m.seljukStone, m.stoneDark, null, m.wood, false);
            BuildMosque(p, new Vector3(6.8f, 0f, -2.5f), 1.1f, 2, m, m.seljukStone);
            BuildBedestenAndHamam(p, new Vector3(-5.8f, 0f, -5.2f), m, m.seljukStone);
            ScatterUrbanDistrict(p, 68, 14.2f, 11.6f, m, rng, new[] { new Vector3(-1.5f, 0, 1.2f), new Vector3(6.8f, 0, -2.5f), new Vector3(-5.8f, 0, -5.2f) }, 5.6f, true);
            AddWavingBanner(p, new Vector3(-1.5f, 6.0f, 1.2f), 7.2f, 1.35f, banner, m.gold);
        }

        private static void BuildSelanik(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 14.6f, 11.8f, 3.0f, 14, m.byzWall, m.stoneDark, false, 2310, m.wood);
            BuildMosque(p, new Vector3(-2.2f, 0f, 1.6f), 1.15f, 2, m, m.ashlar);
            AddCone(p.gameObject, "WhiteTower", m.marble, 1.85f, 1.98f, 7.6f, 14, new Vector3(9.4f, 3.2f, -6.2f));
            BuildBedestenAndHamam(p, new Vector3(3.8f, 0f, 2.2f), m, m.ashlar);
            ScatterUrbanDistrict(p, 60, 13.2f, 10.6f, m, rng, new[] { new Vector3(-2.2f, 0, 1.6f), new Vector3(3.8f, 0, 2.2f), new Vector3(9.4f, 0, -6.2f) }, 4.0f);
            AddWavingBanner(p, new Vector3(9.4f, 7.0f, -6.2f), 5.8f, 1.20f, banner, m.gold);
        }

        private static void BuildGalata(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 11.4f, 9.2f, 2.8f, 12, m.stoneDark, m.stoneDark, false, 1348, m.wood);
            AddCone(p.gameObject, "GalataTower", m.stoneDark, 1.35f, 1.68f, 9.8f, 14, new Vector3(0, 4.6f, 0));
            AddCone(p.gameObject, "GalataRoof",  m.leadDome,  0.06f, 1.60f, 3.2f, 14, new Vector3(0, 11.0f, 0));
            ScatterUrbanDistrict(p, 38, 10.0f, 8.0f, m, rng, new[] { Vector3.zero }, 3.2f);
            AddWavingBanner(p, new Vector3(0, 12.6f, 0), 4.6f, 1.05f, banner, m.gold);
        }

        private static void BuildAthens(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 12.8f, 10.4f, 2.4f, 12, m.stoneDark, m.stoneDark, false, 447, m.wood);
            AddCone(p.gameObject, "AcropolisRock", m.rockOutcrop, 5.2f, 7.0f, 3.8f, 10, new Vector3(-1.2f, 1.1f, 1.0f));
            // 3 kademeli Pentelik mermer Parthenon + Dorik sütunlar + iç cella + gerçek üçgen alınlıklı Yunan çatısı!
            AddPart(PrimitiveType.Cube, "Stylobate1", p, new Vector3(-1.2f, 3.08f, 1.0f), new Vector3(6.6f, 0.24f, 3.8f), m.marble);
            AddPart(PrimitiveType.Cube, "Stylobate2", p, new Vector3(-1.2f, 3.30f, 1.0f), new Vector3(6.2f, 0.24f, 3.4f), m.marble);
            AddPart(PrimitiveType.Cube, "ParthenonCella", p, new Vector3(-1.2f, 4.45f, 1.0f), new Vector3(4.2f, 2.10f, 2.0f), m.marble);
            for (int i = 0; i < 6; i++)
            {
                AddPart(PrimitiveType.Cylinder, "ColN", p, new Vector3(-3.7f + i * 1.0f, 4.50f, 2.42f), new Vector3(0.28f, 1.12f, 0.28f), m.marble);
                AddPart(PrimitiveType.Cylinder, "ColS", p, new Vector3(-3.7f + i * 1.0f, 4.50f, -0.42f), new Vector3(0.28f, 1.12f, 0.28f), m.marble);
            }
            for (int j = 0; j < 2; j++)
            {
                float cz = 0.52f + j * 0.96f;
                AddPart(PrimitiveType.Cylinder, "ColW", p, new Vector3(-3.7f, 4.50f, cz), new Vector3(0.28f, 1.12f, 0.28f), m.marble);
                AddPart(PrimitiveType.Cylinder, "ColE", p, new Vector3( 1.3f, 4.50f, cz), new Vector3(0.28f, 1.12f, 0.28f), m.marble);
            }
            AddPart(PrimitiveType.Cube, "Architrave", p, new Vector3(-1.2f, 5.75f, 1.0f), new Vector3(6.3f, 0.36f, 3.45f), m.marble);
            var ped = new GameObject("ParthenonPediment");
            ped.transform.SetParent(p, false);
            ped.transform.localPosition = new Vector3(-1.2f, 5.92f, 1.0f);
            ped.transform.localScale = new Vector3(6.45f, 1.15f, 3.60f);
            ped.AddComponent<MeshFilter>().sharedMesh = GetOrCreateGablePrismMesh();
            ped.AddComponent<MeshRenderer>().sharedMaterial = m.marble;
            ScatterUrbanDistrict(p, 46, 11.4f, 9.2f, m, rng, new[] { new Vector3(-1.2f, 0, 1.0f) }, 6.4f);
            AddWavingBanner(p, new Vector3(-1.2f, 7.0f, 1.0f), 5.2f, 1.10f, banner, m.gold);
        }

        private static void BuildRhodes(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildOrganicFortressWalls(p, 12.6f, 10.4f, 3.6f, 12, m.stoneDark, m.stoneDark, true, 1309, m.wood);
            AddCitadelKeep(p, "GrandMasterPalace", new Vector3(-1.5f, 0f, 1.2f), new Vector3(5.0f, 5.0f, 4.5f), m.stoneDark, m.ashlar, null, m.wood, false);
            ScatterUrbanDistrict(p, 44, 11.2f, 9.2f, m, rng, new[] { new Vector3(-1.5f, 0, 1.2f) }, 4.2f);
            AddWavingBanner(p, new Vector3(-1.5f, 5.4f, 1.2f), 6.4f, 1.25f, banner, m.gold);
        }

        private static void BuildSeljukMetropolis(Transform p, ArchMaterials m, Material banner, bool large, System.Random rng, float rx, float rz)
        {
            BuildOrganicFortressWalls(p, rx, rz, large ? 3.0f : 2.5f, large ? 14 : 12, m.seljukStone, m.stoneDark, false, rng.Next(), m.wood);
            BuildMosque(p, new Vector3(-2.4f, 0f, 1.6f), large ? 1.18f : 0.96f, large ? 2 : 1, m, m.seljukStone);
            BuildBedestenAndHamam(p, new Vector3(4.2f, 0f, -2.4f), m, m.seljukStone);
            ScatterUrbanDistrict(p, large ? 58 : 42, rx - 1.4f, rz - 1.2f, m, rng, new[] { new Vector3(-2.4f, 0, 1.6f), new Vector3(4.2f, 0, -2.4f) }, 3.8f, true);
            AddWavingBanner(p, new Vector3(-2.4f, 3.5f, 1.6f), 6.8f, 1.25f, banner, m.gold);
        }

        private static void BuildOttomanMetropolis(Transform p, ArchMaterials m, Material banner, bool large, System.Random rng, float rx, float rz)
        {
            BuildOrganicFortressWalls(p, rx, rz, large ? 2.8f : 2.3f, large ? 14 : 12, m.ashlar, m.stoneDark, false, rng.Next(), m.wood);
            BuildMosque(p, new Vector3(-1.8f, 0f, 1.5f), large ? 1.20f : 0.98f, large ? 2 : 1, m, m.ashlar);
            BuildBedestenAndHamam(p, new Vector3(4.4f, 0f, -2.6f), m, m.ashlar);
            ScatterUrbanDistrict(p, large ? 60 : 44, rx - 1.4f, rz - 1.2f, m, rng, new[] { new Vector3(-1.8f, 0, 1.5f), new Vector3(4.4f, 0, -2.6f) }, 3.8f);
            AddWavingBanner(p, new Vector3(-1.8f, 3.5f, 1.5f), 6.8f, 1.25f, banner, m.gold);
        }

        private static void BuildFortressMetropolis(Transform p, ArchMaterials m, Material banner, bool orthodox, bool large, System.Random rng, float rx, float rz)
        {
            BuildOrganicFortressWalls(p, rx, rz, large ? 3.2f : 2.8f, 12, orthodox ? m.byzWall : m.stoneDark, m.stoneDark, !orthodox, rng.Next(), m.wood);
            FetihMedievalKit.SpawnWatchtower(p, new Vector3(-2.8f, 0f, -1.6f), 25f, 1.15f);
            FetihMedievalKit.SpawnModularFortKeep(p, new Vector3(3.2f, 0f, 1.8f), 110f, 0.72f);
            ScatterUrbanDistrict(p, large ? 52 : 38, rx - 1.4f, rz - 1.2f, m, rng, new[] { new Vector3(-2.8f, 0, -1.6f), new Vector3(3.2f, 0, 1.8f) }, 4.2f);
            AddWavingBanner(p, new Vector3(-2.8f, 6.2f, -1.6f), 6.4f, 1.22f, banner, m.gold);
        }

        public static GameObject CreateRuralLandmark(RuralLandmark lm, ArchMaterials m)
        {
            var go = new GameObject($"Rural_{lm.name}");
            var rng = new System.Random(lm.name.GetHashCode() ^ 1432);
            go.transform.localScale = Vector3.one * 0.85f;
            FetihMedievalKit.EnsureReady();

            // Bölgesel medeniyete göre otantik kırsal köy mimarisi!
            CivStyle villageCiv = lm.lon > 39.6f && lm.lat < 38.4f ? CivStyle.Basalt
                : (lm.lon > 31.2f ? CivStyle.Anatolian
                : (lm.lat < 39.2f && lm.lon < 29.0f ? CivStyle.Aegean : CivStyle.Ottoman));

            if (lm.kind == VillageKind.Caravanserai)
            {
                BuildDetailedCaravanserai(go.transform, m);
            }
            else if (lm.kind == VillageKind.PassFort)
            {
                BuildOrganicFortressWalls(go.transform, 5.2f, 4.5f, 2.5f, 6, m.stoneDark, m.seljukStone, false, lm.name.GetHashCode(), m.wood);
                FetihMedievalKit.SpawnWatchtower(go.transform, Vector3.zero, 15f, 1.15f, villageCiv == CivStyle.Basalt);
                FetihMedievalKit.SpawnModularFortKeep(go.transform, new Vector3(2.2f, 0f, -1.2f), 45f, 0.48f);
            }
            else
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float d = 2.0f + (float)rng.NextDouble() * 5.2f;
                    FetihMedievalKit.SpawnCivHouse(go.transform, new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d),
                        (float)(rng.NextDouble() * 360.0), villageCiv, true, rng);
                }
                if (lm.kind == VillageKind.WindmillVillage)
                {
                    AddCone(go, "MillTower", m.marble, 0.95f, 1.25f, 5.6f, 10, new Vector3(0, 1.4f, 0));
                    AddCone(go, "MillCap",   m.wood,   0.04f, 1.12f, 1.2f, 10, new Vector3(0, 4.7f, 0));
                    var b1 = AddPart(PrimitiveType.Cube, "Sail1", go.transform, new Vector3(0, 3.6f, 1.15f), new Vector3(4.6f, 0.38f, 0.08f), m.sail);
                    var b2 = AddPart(PrimitiveType.Cube, "Sail2", go.transform, new Vector3(0, 3.6f, 1.15f), new Vector3(0.38f, 4.6f, 0.08f), m.sail);
                    b1.transform.localRotation = Quaternion.Euler(0, 0, 24f);
                    b2.transform.localRotation = Quaternion.Euler(0, 0, 24f);
                }
            }
            return go;
        }

        private static void BuildMosque(Transform p, Vector3 pos, float s, int minarets, ArchMaterials m, Material wallMat)
        {
            var g = new GameObject("Mosque").transform;
            g.SetParent(p, false); g.localPosition = pos;
            // Revaklı avlu (şadırvanlı külliye avlusu!)
            AddPart(PrimitiveType.Cube, "CourtyardW", g, new Vector3(-2.3f * s, 0.55f * s, -3.2f * s), new Vector3(0.45f * s, 1.3f * s, 3.4f * s), wallMat);
            AddPart(PrimitiveType.Cube, "CourtyardE", g, new Vector3( 2.3f * s, 0.55f * s, -3.2f * s), new Vector3(0.45f * s, 1.3f * s, 3.4f * s), wallMat);
            AddPart(PrimitiveType.Cube, "CourtyardS", g, new Vector3(0f, 0.55f * s, -4.8f * s), new Vector3(5.0f * s, 1.3f * s, 0.45f * s), wallMat);
            AddCone(g.gameObject, "Sadirvan", m.leadDome, 0.06f * s, 0.72f * s, 0.85f * s, 8, new Vector3(0, 0.9f * s, -3.2f * s));

            AddPart(PrimitiveType.Cube, "Hall", g, new Vector3(0, 1.2f * s, 0), new Vector3(4.6f * s, 3.4f * s, 4.6f * s), wallMat);
            AddRibbedDome(g, new Vector3(0, 2.85f * s, 0), 2.02f * s, 2.45f * s, wallMat, m.leadDome, m.marble);
            AddPart(PrimitiveType.Sphere, "Alem", g, new Vector3(0, 5.45f * s, 0), Vector3.one * (0.28f * s), m.gold);
            Vector3[] mpos = {
                new Vector3(2.6f * s, 0, 2.5f * s), new Vector3(-2.6f * s, 0, 2.5f * s),
                new Vector3(2.6f * s, 0, -2.5f * s), new Vector3(-2.6f * s, 0, -2.5f * s),
            };
            for (int i = 0; i < Mathf.Min(minarets, 4); i++)
                AddMinaret(g, mpos[i], (i < 2 ? 7.8f : 6.6f) * s, m);
        }

        private static void AddMinaret(Transform p, Vector3 pos, float h, ArchMaterials m, Material capOverride = null)
        {
            AddCone(p.gameObject, "MinaretShaft", m.ashlar, 0.24f, 0.34f, h * 0.78f, 8, pos + Vector3.up * (h * 0.39f));
            AddCone(p.gameObject, "Serefe", m.marble, 0.48f, 0.32f, 0.25f, 8, pos + Vector3.up * (h * 0.65f));
            AddCone(p.gameObject, "MinaretCap", capOverride != null ? capOverride : m.leadDome, 0.03f, 0.28f, h * 0.24f, 8, pos + Vector3.up * (h * 0.90f));
        }

        // ============================================================
        //  3) BOĞAZ HİSARLARI, KÖPRÜ, KADIRGA, MARTI & SÜVARİ BİRLİKLERİ
        // ============================================================
        // ---- Müze Kalitesinde Anadolu Selçuklu / Osmanlı Sultan Hanı Kervansarayı! ----
        // 12 payanda burçlu yüksek kesme taş duvarlar + mukarnaslı anıtsal Taç Kapı + revaklı avlu + ortada 4 kemerli kubbeli Köşk Mescid + tonozlu fener-kubbeli kışlık kapalı han + kervan çadırları!
        private static void BuildDetailedCaravanserai(Transform root, ArchMaterials m)
        {
            float w = 9.4f, d = 11.4f, h = 3.1f;
            float hw = w * 0.5f, hd = d * 0.5f;

            // Arnavut kaldırımlı iç avlu zemini & şevli temel
            AddPart(PrimitiveType.Cube, "HanPlinth", root, new Vector3(0f, -1.4f, 0f), new Vector3(w + 1.0f, 3.1f, d + 1.0f), m.stoneDark);
            AddPart(PrimitiveType.Cube, "HanCourtyard", root, new Vector3(0f, 0.16f, -1.0f), new Vector3(w - 0.8f, 0.12f, d - 0.8f), m.cobblePlaza);

            // 4 Yüksek Kesme Taş Dış Kale Duvarı + üst taş silme + ince mazgallar
            AddPart(PrimitiveType.Cube, "WallN", root, new Vector3(0f, h * 0.5f,  hd), new Vector3(w + 0.4f, h, 0.68f), m.seljukStone);
            AddPart(PrimitiveType.Cube, "WallS_L", root, new Vector3(-hw * 0.62f, h * 0.5f, -hd), new Vector3(w * 0.38f, h, 0.68f), m.seljukStone);
            AddPart(PrimitiveType.Cube, "WallS_R", root, new Vector3( hw * 0.62f, h * 0.5f, -hd), new Vector3(w * 0.38f, h, 0.68f), m.seljukStone);
            AddPart(PrimitiveType.Cube, "WallE", root, new Vector3( hw, h * 0.5f, 0f), new Vector3(0.68f, h, d + 0.4f), m.seljukStone);
            AddPart(PrimitiveType.Cube, "WallW", root, new Vector3(-hw, h * 0.5f, 0f), new Vector3(0.68f, h, d + 0.4f), m.seljukStone);

            // Duvar üst kornişi + ince tarihî mazgallar
            AddPart(PrimitiveType.Cube, "TrimN", root, new Vector3(0f, h + 0.08f,  hd), new Vector3(w + 0.6f, 0.18f, 0.86f), m.ashlar);
            AddPart(PrimitiveType.Cube, "TrimE", root, new Vector3( hw, h + 0.08f, 0f), new Vector3(0.86f, 0.18f, d + 0.6f), m.ashlar);
            AddPart(PrimitiveType.Cube, "TrimW", root, new Vector3(-hw, h + 0.08f, 0f), new Vector3(0.86f, 0.18f, d + 0.6f), m.ashlar);
            for (int k = -4; k <= 4; k++)
            {
                AddPart(PrimitiveType.Cube, "MerlonE", root, new Vector3( hw, h + 0.28f, k * 1.15f), new Vector3(0.32f, 0.32f, 0.48f), m.seljukStone);
                AddPart(PrimitiveType.Cube, "MerlonW", root, new Vector3(-hw, h + 0.28f, k * 1.15f), new Vector3(0.32f, 0.32f, 0.48f), m.seljukStone);
            }
            for (int k = -3; k <= 3; k++)
                AddPart(PrimitiveType.Cube, "MerlonN", root, new Vector3(k * 1.15f, h + 0.28f, hd), new Vector3(0.48f, 0.32f, 0.32f), m.seljukStone);

            // 12 Çokgen/Silindirik Selçuklu Payanda Burcu (4 köşe + yan duvar payandaları — Sultan Hanı silueti!)
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                    AddCone(root.gameObject, "CornerButtress", m.ashlar, 0.56f, 0.68f, h + 0.7f, 8, new Vector3(sx * (hw + 0.15f), (h + 0.5f) * 0.5f, sz * (hd + 0.15f)));
                for (int k = -1; k <= 1; k++)
                    AddCone(root.gameObject, "SideButtress", m.stoneDark, 0.42f, 0.54f, h + 0.15f, 6, new Vector3(sx * (hw + 0.26f), h * 0.5f, k * 3.1f));
            }
            AddCone(root.gameObject, "BackButtressL", m.stoneDark, 0.42f, 0.54f, h + 0.15f, 6, new Vector3(-2.1f, h * 0.5f, hd + 0.26f));
            AddCone(root.gameObject, "BackButtressR", m.stoneDark, 0.42f, 0.54f, h + 0.15f, 6, new Vector3( 2.1f, h * 0.5f, hd + 0.26f));

            // ANITSAL SELÇUKLU TAÇ KAPISI (kademeli oyma taş çerçeve + derin kemerli niş + ahşap çift kanat kapı!)
            var tk = new GameObject("MonumentalTacKapi").transform;
            tk.SetParent(root, false); tk.localPosition = new Vector3(0f, 0f, -hd - 0.35f);
            AddPart(PrimitiveType.Cube, "PortalFrameL",   tk, new Vector3(-1.15f, 2.25f, 0f), new Vector3(0.85f, 4.6f, 1.35f), m.marble);
            AddPart(PrimitiveType.Cube, "PortalFrameR",   tk, new Vector3( 1.15f, 2.25f, 0f), new Vector3(0.85f, 4.6f, 1.35f), m.marble);
            AddPart(PrimitiveType.Cube, "PortalHeader",   tk, new Vector3(0f, 3.85f, 0f),     new Vector3(3.15f, 1.45f, 1.38f), m.marble);
            AddPart(PrimitiveType.Cube, "PortalCornice",  tk, new Vector3(0f, 4.65f, 0f),     new Vector3(3.40f, 0.24f, 1.54f), m.seljukStone);
            AddPart(PrimitiveType.Cube, "PortalMuqarnas", tk, new Vector3(0f, 2.72f, 0.15f),  new Vector3(1.52f, 0.90f, 0.70f), m.ashlar);
            AddPart(PrimitiveType.Cube, "PortalOakDoor",  tk, new Vector3(0f, 1.25f, 0.35f),  new Vector3(1.42f, 2.40f, 0.28f), m.wood);

            // Revaklı İç Avlu Kemerleri (Doğu & Batı konaklama odaları + kemerli sütunlu revaklar!)
            for (int side = -1; side <= 1; side += 2)
            {
                AddPart(PrimitiveType.Cube, "ArcadeRoof", root, new Vector3(side * (hw - 1.15f), 2.15f, -1.6f), new Vector3(1.85f, 0.28f, 6.8f), m.seljukStone);
                for (int pIdx = 0; pIdx < 4; pIdx++)
                    AddPart(PrimitiveType.Cube, "ArcadePier", root, new Vector3(side * (hw - 1.95f), 1.05f, -4.4f + pIdx * 1.85f), new Vector3(0.32f, 2.05f, 0.32f), m.ashlar);
            }

            // ORTADA KÖŞK MESCİD (4 taş ayak üzerinde yükseltilmiş sekizgen avlu mescidi + dilimli taş kubbe!)
            var km = new GameObject("KoskMescid").transform;
            km.SetParent(root, false); km.localPosition = new Vector3(0f, 0f, -1.75f);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                AddPart(PrimitiveType.Cube, "MescidPier", km, new Vector3(sx * 0.72f, 0.65f, sz * 0.72f), new Vector3(0.32f, 1.35f, 0.32f), m.ashlar);
            AddPart(PrimitiveType.Cube, "MescidRoom", km, new Vector3(0f, 1.85f, 0f), new Vector3(1.92f, 1.25f, 1.92f), m.marble);
            AddRibbedDome(km, new Vector3(0f, 2.48f, 0f), 0.88f, 1.05f, m.ashlar, m.seljukStone, m.marble);
            AddPart(PrimitiveType.Sphere, "MescidAlem", km, new Vector3(0f, 3.60f, 0f), Vector3.one * 0.16f, m.gold);

            // KAPALI KIŞLIK HAN (arkadaki 3 nefli tonozlu büyük kapalı salon + ortasında fener kubbe!)
            var wh = new GameObject("WinterHall").transform;
            wh.SetParent(root, false); wh.localPosition = new Vector3(0f, 0f, 3.05f);
            AddPart(PrimitiveType.Cube, "WinterHallBase", wh, new Vector3(0f, 1.65f, 0f), new Vector3(w - 0.9f, 3.3f, 4.4f), m.seljukStone);
            AddPart(PrimitiveType.Cube, "CentralNave",    wh, new Vector3(0f, 3.45f, 0f), new Vector3(2.8f, 0.75f, 4.5f), m.ashlar);
            AddRibbedDome(wh, new Vector3(0f, 3.80f, 0f), 1.32f, 1.55f, m.ashlar, m.seljukStone, m.marble);
            AddPart(PrimitiveType.Cube, "WinterDoor",     wh, new Vector3(0f, 1.15f, -2.22f), new Vector3(1.25f, 2.15f, 0.22f), m.wood);

            // İpek Yolu Kervan Atmosferi: Taç Kapı önünde 2 küçük tüccar çadırı ve denk sandıkları!
            AddCone(root.gameObject, "CaravanTent1", m.tentCream,   0.06f, 0.92f, 0.98f, 4, new Vector3(-3.3f, 0.49f, -hd - 2.3f));
            AddCone(root.gameObject, "CaravanTent2", m.tentCrimson, 0.06f, 0.82f, 0.88f, 4, new Vector3( 3.1f, 0.44f, -hd - 2.1f));
            AddPart(PrimitiveType.Cube, "CargoCrates1", root, new Vector3(-2.1f, 0.25f, -hd - 1.5f), new Vector3(0.65f, 0.48f, 0.45f), m.wood);
            AddPart(PrimitiveType.Cube, "CargoCrates2", root, new Vector3( 2.2f, 0.22f, -hd - 1.4f), new Vector3(0.55f, 0.42f, 0.55f), m.wood);
        }

        public static GameObject CreateBosphorusFortress(string name, bool isRumeli, ArchMaterials m)
        {
            var go = new GameObject(name);
            go.transform.localScale = Vector3.one * (isRumeli ? 0.46f : 0.44f);
            BuildOrganicFortressWalls(go.transform, isRumeli ? 5.6f : 4.2f, isRumeli ? 4.8f : 3.6f, isRumeli ? 2.8f : 2.3f, 6, m.stoneDark, m.ashlar, true, name.GetHashCode(), m.wood);
            if (isRumeli)
            {
                AddCone(go, "Tower1", m.ashlar, 1.25f, 1.40f, 6.4f, 12, new Vector3(0, 3.0f, 4.6f));
                AddCone(go, "Cap1", m.leadDome, 0.05f, 1.40f, 2.2f, 12, new Vector3(0, 7.2f, 4.6f));
                AddCone(go, "Tower2", m.ashlar, 1.30f, 1.45f, 6.8f, 12, new Vector3(4.3f, 3.2f, -2.5f));
                AddCone(go, "Cap2", m.leadDome, 0.05f, 1.45f, 2.3f, 12, new Vector3(4.3f, 7.7f, -2.5f));
                AddCone(go, "Tower3", m.ashlar, 1.15f, 1.30f, 6.0f, 12, new Vector3(-4.1f, 2.8f, -2.5f));
                AddCone(go, "Cap3", m.leadDome, 0.05f, 1.30f, 2.0f, 12, new Vector3(-4.1f, 6.8f, -2.5f));
            }
            else
            {
                // Gerçek Anadolu Hisarı: 4 köşe kuleli, mazgallı, pencereli tarihî dikdörtgen iç kale (SIFIR düz küp!)
                AddCitadelKeep(go.transform, "AnadoluKeep", Vector3.zero, new Vector3(3.4f, 4.8f, 3.2f), m.ashlar, m.stoneDark, null, m.wood, false);
            }
            AddWavingBanner(go.transform, new Vector3(0, isRumeli ? 7.4f : 5.2f, 0), 4.0f, 0.78f, m.factionBanners["osmanli"], m.gold);
            return go;
        }

        public static GameObject CreateOttomanGalley(string name, ArchMaterials m, string factionId = "osmanli")
        {
            var go = new GameObject(name);
            Material bMat = m.factionBanners.TryGetValue(factionId, out var bm) ? bm : m.factionBanners["osmanli"];

            GameObject shipFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/PolyHaven/dutch_ship_medium/dutch_ship_medium.fbx");
            if (shipFbx != null)
            {
                var hullMat = MakeMat("PolyHaven_ShipHull", Color.white, 0.12f, 0.05f,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/dutch_ship_medium/textures/dutch_ship_medium_hull_diff_1k.png"), null, null,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/dutch_ship_medium/textures/dutch_ship_medium_hull_nor_gl_1k.png"), 1.0f);
                var sailMat = MakeMat("PolyHaven_ShipSail", new Color(0.92f, 0.88f, 0.80f), 0.06f, 0f,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/dutch_ship_medium/textures/dutch_ship_medium_sails_diff_1k.png"), null, null,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/dutch_ship_medium/textures/dutch_ship_medium_sails_nor_gl_1k.png"), 0.8f);
                var rigMat = MakeMat("PolyHaven_ShipRig", new Color(0.58f, 0.50f, 0.38f), 0.06f, 0.1f,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/dutch_ship_medium/textures/dutch_ship_medium_rigging_diff_1k.png"), null, null,
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/PolyHaven/dutch_ship_medium/textures/dutch_ship_medium_rigging_nor_gl_1k.png"), 0.8f);

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(shipFbx);
                inst.name = "HistoricShip3D";
                inst.transform.SetParent(go.transform, false);

                // Normalize Poly Haven ship bounds to ~8.5m campaign-map sailing ship!
                Bounds b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasB = false;
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                {
                    if (!hasB) { b = r.bounds; hasB = true; } else b.Encapsulate(r.bounds);
                    string rn = r.name.ToLowerInvariant();
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++)
                    {
                        string mn = mats[k] != null ? mats[k].name.ToLowerInvariant() : rn;
                        if (mn.Contains("sail") || rn.Contains("sail")) mats[k] = sailMat;
                        else if (mn.Contains("rig") || mn.Contains("rope") || rn.Contains("rig")) mats[k] = rigMat;
                        else mats[k] = hullMat;
                    }
                    r.sharedMaterials = mats;
                }
                float maxHoriz = Mathf.Max(0.1f, Mathf.Max(b.size.x, b.size.z));
                float sc = 8.2f / maxHoriz;
                inst.transform.localScale = Vector3.one * sc;
                inst.transform.localPosition = new Vector3(-b.center.x * sc, -b.min.y * sc - 0.55f, -b.center.z * sc);

                float mastTopY = (b.size.y * sc) - 0.45f;
                AddWavingBanner(go.transform, new Vector3(0f, Mathf.Clamp(mastTopY, 4.5f, 8.5f), 0f), 1.5f, 0.52f, bMat, m.gold);
                return go;
            }

            go.transform.localScale = Vector3.one * 0.85f;
            AddPart(PrimitiveType.Cube, "Hull", go.transform, new Vector3(0, 0.50f, 0), new Vector3(1.7f, 0.85f, 6.2f), m.wood);
            var prow = AddCone(go, "Prow", m.wood, 0.05f, 0.90f, 2.3f, 4, new Vector3(0, 0.60f, 4.0f));
            prow.transform.localRotation = Quaternion.Euler(90f, 45f, 0f);
            AddPart(PrimitiveType.Cylinder, "Mast", go.transform, new Vector3(0, 3.1f, 0.2f), new Vector3(0.15f, 2.9f, 0.15f), m.wood);
            var sail = AddPart(PrimitiveType.Cube, "Sail", go.transform, new Vector3(0, 3.5f, 0.5f), new Vector3(3.2f, 2.5f, 0.08f), m.sail);
            sail.transform.localRotation = Quaternion.Euler(8f, 18f, 6f);
            AddWavingBanner(go.transform, new Vector3(0, 5.9f, 0.2f), 1.3f, 0.44f, bMat, m.gold);
            return go;
        }

        public static GameObject CreateStoneBridge(string name, Vector3 pos, float yaw, float length, ArchMaterials m)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            AddPart(PrimitiveType.Cube, "Deck", go.transform, new Vector3(0, 1.1f, 0), new Vector3(2.4f, 0.38f, length), m.ashlar);
            AddPart(PrimitiveType.Cube, "ParapetL", go.transform, new Vector3(-1.1f, 1.5f, 0), new Vector3(0.22f, 0.54f, length), m.stoneDark);
            AddPart(PrimitiveType.Cube, "ParapetR", go.transform, new Vector3( 1.1f, 1.5f, 0), new Vector3(0.22f, 0.54f, length), m.stoneDark);
            for (int i = -2; i <= 2; i++)
                AddPart(PrimitiveType.Cube, "Pier", go.transform, new Vector3(0, 0.35f, i * (length * 0.22f)), new Vector3(2.6f, 1.6f, 0.80f), m.stoneDark);
            return go;
        }

        public static void BuildSultanMuradWarband(Transform visualRoot, ArchMaterials m)
        {
            visualRoot.localScale = Vector3.one * 0.82f;
            BuildMountedRider(visualRoot, Vector3.zero, 1.15f, m.horseWhite, m.kaftanRed, m.turban, m.gold, m.iron, true, m.factionBanners["osmanli"]);
            BuildMountedRider(visualRoot, new Vector3(-3.0f, 0f, -3.1f), 0.90f, m.horseBrown, m.kaftanTeal, m.turban, m.gold, m.iron, false, null);
            BuildMountedRider(visualRoot, new Vector3( 3.0f, 0f, -3.1f), 0.90f, m.horseBrown, m.kaftanRed,  m.turban, m.gold, m.iron, false, null);
        }

        public static void BuildFactionPatrol(Transform visualRoot, string factionId, ArchMaterials m)
        {
            visualRoot.localScale = Vector3.one * 0.70f;
            Material kMat = factionId == "akkoyunlu" ? m.kaftanBlue : (factionId == "karaman" ? m.kaftanTeal : m.kaftanRed);
            Material bMat = m.factionBanners.TryGetValue(factionId, out var bm) ? bm : m.factionBanners["osmanli"];
            BuildMountedRider(visualRoot, Vector3.zero, 1.05f, m.horseBrown, kMat, m.turban, m.gold, m.iron, true, bMat);
            BuildMountedRider(visualRoot, new Vector3(-2.6f, 0f, -2.6f), 0.88f, m.horseBrown, kMat, m.turban, m.gold, m.iron, false, null);
        }

        private static void BuildMountedRider(Transform parent, Vector3 offset, float s, Material horseMat, Material kaftanMat, Material turbanMat, Material goldMat, Material ironMat, bool hasBanner, Material bannerMat)
        {
            var g = new GameObject("Rider").transform;
            g.SetParent(parent, false); g.localPosition = offset; g.localScale = Vector3.one * s;

            var body = AddPart(PrimitiveType.Capsule, "HorseBody", g, new Vector3(0, 1.85f, 0), new Vector3(1.02f, 1.52f, 1.02f), horseMat);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart(PrimitiveType.Cube, "Caparison", g, new Vector3(0, 1.72f, -0.08f), new Vector3(1.16f, 0.92f, 1.65f), kaftanMat);
            AddPart(PrimitiveType.Cube, "GoldTrim",  g, new Vector3(0, 1.24f, -0.08f), new Vector3(1.19f, 0.12f, 1.68f), goldMat);
            var neck = AddPart(PrimitiveType.Capsule, "HorseNeck", g, new Vector3(0, 2.72f, 1.12f), new Vector3(0.52f, 0.95f, 0.52f), horseMat);
            neck.transform.localRotation = Quaternion.Euler(34f, 0f, 0f);
            var head = AddPart(PrimitiveType.Cube, "HorseHead", g, new Vector3(0, 3.25f, 1.72f), new Vector3(0.40f, 0.46f, 0.94f), horseMat);
            head.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            var tail = AddPart(PrimitiveType.Capsule, "HorseTail", g, new Vector3(0, 1.55f, -1.65f), new Vector3(0.22f, 0.72f, 0.22f), horseMat);
            tail.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            foreach (var lp in new[] { new Vector3(-0.34f, 0.85f, 0.82f), new Vector3(0.34f, 0.85f, 0.82f), new Vector3(-0.34f, 0.85f, -0.92f), new Vector3(0.34f, 0.85f, -0.92f) })
                AddPart(PrimitiveType.Cylinder, "Leg", g, lp, new Vector3(0.20f, 0.85f, 0.20f), horseMat);

            AddPart(PrimitiveType.Capsule, "Torso", g, new Vector3(0, 3.35f, -0.1f), new Vector3(0.92f, 1.05f, 0.92f), kaftanMat);
            var cape = AddPart(PrimitiveType.Cube, "Cape", g, new Vector3(0, 3.1f, -0.68f), new Vector3(0.95f, 1.5f, 0.10f), kaftanMat);
            cape.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            AddPart(PrimitiveType.Sphere, "Kavuk", g, new Vector3(0, 4.72f, -0.1f), new Vector3(0.88f, 0.84f, 0.88f), turbanMat);
            AddPart(PrimitiveType.Sphere, "Sorguc", g, new Vector3(0, 5.22f, 0.26f), new Vector3(0.20f, 0.36f, 0.15f), goldMat);
            var sword = AddPart(PrimitiveType.Cube, "Kilic", g, new Vector3(-0.62f, 2.95f, 0.3f), new Vector3(0.09f, 0.14f, 1.72f), ironMat);
            sword.transform.localRotation = Quaternion.Euler(18f, -10f, 0f);

            if (hasBanner && bannerMat != null)
                AddWavingBanner(g, new Vector3(0.92f, 2.2f, -0.6f), 6.0f, 0.92f, bannerMat, goldMat);
            else
            {
                var lance = AddPart(PrimitiveType.Cylinder, "Lance", g, new Vector3(0.62f, 3.95f, 0.4f), new Vector3(0.07f, 2.35f, 0.07f), ironMat);
                lance.transform.localRotation = Quaternion.Euler(14f, 0f, -6f);
            }
        }

        public static Mesh GetOrCreateGullMesh()
        {
            string dir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/GullMesh.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;
            m = new Mesh { name = "GullMesh" };
            m.vertices = new[] { new Vector3(0,0,0.55f), new Vector3(0,0,-0.50f), new Vector3(-1.35f,0.28f,-0.15f), new Vector3(1.35f,0.28f,-0.15f), new Vector3(-0.45f,0.14f,0.12f), new Vector3(0.45f,0.14f,0.12f) };
            m.triangles = new[] { 0,4,1, 4,2,1, 0,1,5, 5,1,3, 0,1,4, 4,1,2, 0,5,1, 5,3,1 };
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static GameObject AddPart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
