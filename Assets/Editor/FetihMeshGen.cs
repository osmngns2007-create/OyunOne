using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Fetih.Campaign;

namespace Fetih.EditorTools
{
    /// <summary>
    /// 1432 Balkanlar + Tam Anadolu + Akkoyunlu + Beylikler için yüksek detaylı 3D mimari:
    /// - 16 tarihî devlet sancağı (dalgalanan bez shader)
    /// - Beşik çatılı ortaçağ evleri, mazgallı surlar, 36 özel şehir silüeti
    ///   (Konstantiniyye/Ayasofya, Edirne, Bursa, Konya/Mevlana, Diyarbakır Kara Surlar,
    ///    Erzurum Çifte Minare, Trabzon, Van Kalesi, Halep Kalesi, Atina Parthenon, Rodos, Selanik Beyaz Kule...)
    /// - 32 kırsal köy, Selçuklu Kervansarayı, yel değirmeni ve dağ geçidi kalesi
    /// - 4 organik 3D ağaç + dağ kayaçları, kadırgalar, taş köprüler ve süvari birlikleri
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
            public Material leadDome;
            public Material marble;
            public Material gold;
            public Material hagiaBrick;
            public Material wood;
            public Material turquoise;
            public Material plaster;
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

        public static Material MakeMat(string name, Color color, float smoothness = 0.12f, float metallic = 0f, Texture2D mainTex = null, Vector2? tiling = null, Shader customShader = null)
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
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static ArchMaterials CreateMaterials()
        {
            var byzTex     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_byz_wall.jpg");
            var ashlarTex  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_ashlar.jpg");
            var roofTex    = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_roof.jpg");
            var foliageTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/tree_foliage.jpg");
            var rockTex    = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/rock_albedo.jpg");
            var bannerSh   = Shader.Find("Fetih/WavingBanner");

            var banners = new Dictionary<string, Material>();
            var bannerFiles = new (string fid, string file)[]
            {
                ("osmanli",     "banner_ottoman.png"),
                ("akkoyunlu",   "banner_akkoyunlu.png"),
                ("karaman",     "banner_karaman.png"),
                ("candar",      "banner_candar.png"),
                ("dulkadir",    "banner_dulkadir.png"),
                ("ramazan",     "banner_ramazan.png"),
                ("karakoyunlu", "banner_karakoyunlu.png"),
                ("memluk",      "banner_memluk.png"),
                ("trabzon",     "banner_trabzon.png"),
                ("bizans",      "banner_byzantine.png"),
                ("ceneviz",     "banner_genoa.png"),
                ("venedik",     "banner_venice.png"),
                ("rodos",       "banner_knights.png"),
                ("kibris",      "banner_kibris.png"),
                ("sirp",        "banner_serbia.png"),
                ("arnavut",     "banner_arnavut.png"),
            };
            foreach (var bf in bannerFiles)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Arch/{bf.file}");
                banners[bf.fid] = MakeMat($"BannerWave_{bf.fid}", Color.white, 0.08f, 0f, tex, null, bannerSh);
            }

            return new ArchMaterials
            {
                byzWall        = MakeMat("Arch_ByzWall",    new Color(0.86f, 0.83f, 0.78f), 0.06f, 0f, byzTex, new Vector2(2f, 1.2f)),
                ashlar         = MakeMat("Arch_Ashlar",     new Color(0.86f, 0.83f, 0.76f), 0.08f, 0f, ashlarTex, new Vector2(1.5f, 1.5f)),
                stoneDark      = MakeMat("Arch_StoneDark",  new Color(0.56f, 0.52f, 0.46f), 0.06f, 0f, ashlarTex),
                basaltDark     = MakeMat("Arch_BasaltDark", new Color(0.26f, 0.25f, 0.25f), 0.08f, 0f, ashlarTex, new Vector2(2f, 1.5f)),
                seljukStone    = MakeMat("Arch_Seljuk",     new Color(0.76f, 0.66f, 0.51f), 0.08f, 0f, ashlarTex, new Vector2(1.6f, 1.4f)),
                roofTile       = MakeMat("Arch_RoofTile",   new Color(0.84f, 0.78f, 0.72f), 0.12f, 0f, roofTex, new Vector2(1.5f, 1.5f)),
                leadDome       = MakeMat("Arch_LeadDome",   new Color(0.40f, 0.45f, 0.50f), 0.46f, 0.40f),
                marble         = MakeMat("Arch_Marble",     new Color(0.82f, 0.79f, 0.73f), 0.30f, 0f),
                gold           = MakeMat("Arch_Gold",       new Color(0.84f, 0.66f, 0.22f), 0.76f, 0.88f),
                hagiaBrick     = MakeMat("Arch_Hagia",      new Color(0.72f, 0.48f, 0.36f), 0.08f, 0f, ashlarTex),
                wood           = MakeMat("Arch_Wood",       new Color(0.32f, 0.21f, 0.13f), 0.08f, 0f),
                turquoise      = MakeMat("Arch_Turquoise",  new Color(0.12f, 0.52f, 0.46f), 0.55f, 0.14f),
                plaster        = MakeMat("Arch_Plaster",    new Color(0.77f, 0.72f, 0.63f), 0.05f, 0f, ashlarTex, new Vector2(2f, 2f)),
                rockOutcrop    = MakeMat("Env_RockOutcrop", new Color(0.86f, 0.83f, 0.78f), 0.02f, 0f, rockTex, new Vector2(1.4f, 1.4f)),
                bark           = MakeMat("Tree_Bark",       new Color(0.24f, 0.17f, 0.11f), 0.04f, 0f),
                pineLeaf       = MakeMat("Tree_Pine",       new Color(0.20f, 0.31f, 0.16f), 0.03f, 0f, foliageTex, new Vector2(2f, 2f)),
                oakLeaf        = MakeMat("Tree_Oak",        new Color(0.29f, 0.39f, 0.19f), 0.03f, 0f, foliageTex, new Vector2(2f, 2f)),
                oliveLeaf      = MakeMat("Tree_Olive",      new Color(0.37f, 0.42f, 0.27f), 0.04f, 0f, foliageTex, new Vector2(2f, 2f)),
                cypressLeaf    = MakeMat("Tree_Cypress",    new Color(0.15f, 0.26f, 0.14f), 0.04f, 0f, foliageTex, new Vector2(1.5f, 2.5f)),
                sail           = MakeMat("Ship_Sail",       new Color(0.85f, 0.80f, 0.70f), 0.06f, 0f),
                horseWhite     = MakeMat("Horse_White",     new Color(0.84f, 0.81f, 0.76f), 0.22f, 0f),
                horseBrown     = MakeMat("Horse_Brown",     new Color(0.35f, 0.20f, 0.12f), 0.20f, 0f),
                kaftanRed      = MakeMat("Kaftan_Red",      new Color(0.58f, 0.09f, 0.10f), 0.16f, 0f),
                kaftanBlue     = MakeMat("Kaftan_Blue",     new Color(0.14f, 0.32f, 0.56f), 0.16f, 0f),
                kaftanTeal     = MakeMat("Kaftan_Teal",     new Color(0.10f, 0.34f, 0.34f), 0.16f, 0f),
                turban         = MakeMat("Turban_White",    new Color(0.88f, 0.85f, 0.80f), 0.08f, 0f),
                iron           = MakeMat("Metal_Iron",      new Color(0.32f, 0.34f, 0.37f), 0.58f, 0.76f),
                factionBanners = banners,
            };
        }

        // ============================================================
        //  1) 4 ORGANİK 3D AĞAÇ + 1 KAYAÇ PREFABI (Terrain GPU Instanced!)
        // ============================================================
        public static GameObject[] CreateTreePrefabs(ArchMaterials m)
        {
            Directory.CreateDirectory(PrefabDir);
            return new[]
            {
                BuildTreePrefab("Tree_Pine",    m.bark, m.pineLeaf,    0),
                BuildTreePrefab("Tree_Oak",     m.bark, m.oakLeaf,     1),
                BuildTreePrefab("Tree_Olive",   m.bark, m.oliveLeaf,   2),
                BuildTreePrefab("Tree_Cypress", m.bark, m.cypressLeaf, 3),
                BuildRockPrefab("Rock_Outcrop", m.rockOutcrop),
            };
        }

        private static GameObject BuildRockPrefab(string name, Material rockMat)
        {
            string prefabPath = $"{PrefabDir}/{name}.prefab";
            string meshDir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(meshDir);
            string meshPath = $"{meshDir}/{name}_Mesh.asset";

            var temp = new GameObject(name + "_Tmp");
            var filters = new List<MeshFilter>
            {
                AddOrganicLump(temp.transform, "CragMain",  new Vector3(0f, 0.45f, 0f),    new Vector3(1.8f, 1.35f, 1.5f), rockMat, 71, 0.34f),
                AddOrganicLump(temp.transform, "CragSide1", new Vector3(0.85f, 0.2f, 0.4f), new Vector3(1.1f, 0.9f, 1.0f),  rockMat, 97, 0.32f),
            };
            Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (combined == null) { combined = new Mesh { name = name + "_Mesh" }; AssetDatabase.CreateAsset(combined, meshPath); }
            combined.Clear();
            Mesh tmpM = CombineGroup(filters);
            combined.vertices = tmpM.vertices; combined.normals = tmpM.normals; combined.uv = tmpM.uv; combined.triangles = tmpM.triangles;
            combined.RecalculateNormals(); combined.RecalculateBounds();
            EditorUtility.SetDirty(combined);
            Object.DestroyImmediate(tmpM); Object.DestroyImmediate(temp);

            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = combined;
            root.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildTreePrefab(string name, Material barkMat, Material leafMat, int kind)
        {
            string prefabPath = $"{PrefabDir}/{name}.prefab";
            string meshDir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(meshDir);
            string meshPath = $"{meshDir}/{name}_Mesh.asset";

            var tempRoot = new GameObject(name + "_Tmp");
            var barkObjs = new List<MeshFilter>();
            var leafObjs = new List<MeshFilter>();

            if (kind == 0) // Karadeniz / Toros Sedir & Çam (5 kademeli doğal ibreli)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.12f, 0.22f, 1.7f, 5, new Vector3(0, 0.65f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "T1", leafMat, 0.22f, 1.38f, 1.6f, 7, new Vector3( 0.04f, 1.7f,  0.03f)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "T2", leafMat, 0.16f, 1.15f, 1.5f, 7, new Vector3(-0.04f, 2.6f, -0.02f)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "T3", leafMat, 0.10f, 0.88f, 1.4f, 7, new Vector3( 0.03f, 3.45f, 0.02f)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "T4", leafMat, 0.05f, 0.60f, 1.2f, 6, new Vector3(-0.02f, 4.25f, 0f)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "T5", leafMat, 0.01f, 0.34f, 0.9f, 6, new Vector3( 0f,    4.95f, 0f)).GetComponent<MeshFilter>());
            }
            else if (kind == 1) // Balkan & Anadolu Meşesi (5 organik yaprak kümesi)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.14f, 0.26f, 1.8f, 5, new Vector3(0, 0.8f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "C1", new Vector3( 0f,    2.45f,  0f),    new Vector3(1.22f, 0.90f, 1.18f), leafMat, 11, 0.28f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "C2", new Vector3( 0.72f, 2.25f,  0.42f), new Vector3(0.84f, 0.72f, 0.82f), leafMat, 29, 0.30f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "C3", new Vector3(-0.66f, 2.18f, -0.48f), new Vector3(0.82f, 0.68f, 0.80f), leafMat, 47, 0.28f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "C4", new Vector3(-0.22f, 2.88f,  0.38f), new Vector3(0.76f, 0.62f, 0.74f), leafMat, 63, 0.26f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "C5", new Vector3( 0.28f, 2.05f, -0.55f), new Vector3(0.72f, 0.58f, 0.70f), leafMat, 79, 0.27f));
            }
            else if (kind == 2) // Ege & Akdeniz Zeytini (yayvan gümüşî taç)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.14f, 0.24f, 1.15f, 5, new Vector3(0, 0.52f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "C1", new Vector3( 0f,    1.58f,  0f),    new Vector3(1.16f, 0.62f, 1.10f), leafMat, 83, 0.28f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "C2", new Vector3( 0.52f, 1.68f, -0.30f), new Vector3(0.76f, 0.48f, 0.72f), leafMat, 101, 0.28f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "C3", new Vector3(-0.46f, 1.48f,  0.34f), new Vector3(0.70f, 0.46f, 0.68f), leafMat, 119, 0.26f));
            }
            else // Osmanlı Servisi (ince koyu sütun servi)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.07f, 0.11f, 0.75f, 5, new Vector3(0, 0.35f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "F1", leafMat, 0.38f, 0.20f, 1.55f, 7, new Vector3(0, 1.3f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "F2", leafMat, 0.03f, 0.38f, 2.85f, 7, new Vector3(0, 3.45f, 0)).GetComponent<MeshFilter>());
            }

            Mesh barkMesh = CombineGroup(barkObjs);
            Mesh leafMesh = CombineGroup(leafObjs);
            Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (combined == null) { combined = new Mesh { name = name + "_Mesh" }; AssetDatabase.CreateAsset(combined, meshPath); }
            combined.Clear();
            combined.CombineMeshes(new[]
            {
                new CombineInstance { mesh = barkMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = leafMesh, transform = Matrix4x4.identity },
            }, false, false);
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

        // ---- Gerçek Beşik Çatılı Ortaçağ Evi Mesh'i (2-Submesh: Duvar + Kiremit Çatı) ----
        private static Mesh GetOrCreateGabledHouseMesh()
        {
            string dir = $"{GenDir}/Meshes";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/GabledHouse_Mesh.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var wallTris = new List<int>();
            var roofTris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<int> list)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                list.Add(i); list.Add(i + 2); list.Add(i + 1);
                list.Add(i); list.Add(i + 3); list.Add(i + 2);
            }
            void AddTri(Vector3 a, Vector3 b, Vector3 c, List<int> list)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(0.5f, 1));
                list.Add(i); list.Add(i + 2); list.Add(i + 1);
            }

            // Duvar gövdesi (eğimli arazide gömülmesi için y=-0.9..+1.0)
            float hw = 0.50f, hd = 0.65f, y0 = -0.95f, y1 = 1.0f, yPeak = 1.58f;
            Vector3 b0 = new(-hw, y0, -hd), b1 = new(hw, y0, -hd), b2 = new(hw, y0, hd), b3 = new(-hw, y0, hd);
            Vector3 t0 = new(-hw, y1, -hd), t1 = new(hw, y1, -hd), t2 = new(hw, y1, hd), t3 = new(-hw, y1, hd);
            Vector3 pS = new(0f, yPeak, -hd), pN = new(0f, yPeak, hd);

            AddQuad(b0, b1, t1, t0, wallTris); // South
            AddQuad(b2, b3, t3, t2, wallTris); // North
            AddQuad(b1, b2, t2, t1, wallTris); // East
            AddQuad(b3, b0, t0, t3, wallTris); // West
            AddTri(t0, t1, pS, wallTris);      // South gable
            AddTri(t2, t3, pN, wallTris);      // North gable

            // Taşkın saçaklı gerçek beşik kiremit çatı!
            float ovX = 0.14f, ovZ = 0.12f, yEave = y1 - 0.10f;
            Vector3 rL0 = new(-hw - ovX, yEave, -hd - ovZ), rL1 = new(-hw - ovX, yEave, hd + ovZ);
            Vector3 rR0 = new( hw + ovX, yEave, -hd - ovZ), rR1 = new( hw + ovX, yEave, hd + ovZ);
            Vector3 rP0 = new(0f, yPeak + 0.04f, -hd - ovZ), rP1 = new(0f, yPeak + 0.04f, hd + ovZ);
            AddQuad(rL0, rL1, rP1, rP0, roofTris);
            AddQuad(rR1, rR0, rP0, rP1, roofTris);

            m = new Mesh { name = "GabledHouse_Mesh" };
            m.subMeshCount = 2;
            m.SetVertices(verts); m.SetUVs(0, uvs);
            m.SetTriangles(wallTris, 0);
            m.SetTriangles(roofTris, 1);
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
                verts[i] = new Vector3(u * 3.4f, (v - 0.5f) * 2.0f, 0f);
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
            AddPart(PrimitiveType.Cylinder, "FlagPole", parent, pos + Vector3.up * (poleH * 0.5f),
                new Vector3(0.14f * scale, poleH * 0.5f, 0.14f * scale), goldMat);
            AddPart(PrimitiveType.Sphere, "FlagFinial", parent, pos + Vector3.up * (poleH + 0.14f * scale),
                Vector3.one * (0.30f * scale), goldMat);
            var cloth = new GameObject("FlagCloth");
            cloth.transform.SetParent(parent, false);
            cloth.transform.localPosition = pos + Vector3.up * (poleH - 1.05f * scale);
            cloth.transform.localScale = Vector3.one * scale;
            cloth.AddComponent<MeshFilter>().sharedMesh = GetOrCreateBannerMesh();
            var mr = cloth.AddComponent<MeshRenderer>();
            mr.sharedMaterial = bannerMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ============================================================
        //  2) 36 TARİHÎ ŞEHİR & KALE MİMARİSİ (Ölçekli, Kayaya Gömülü!)
        // ============================================================
        public static void PopulateCityArchitecture(CityDefinition c, Transform slot, ArchMaterials m)
        {
            Material bannerMat = m.factionBanners.TryGetValue(c.factionId, out var bm) ? bm : m.factionBanners["osmanli"];
            var rng = new System.Random(c.id.GetHashCode() ^ 1453);

            // Kıtasal 2600m haritada dengeli, zarif ve gerçeğe uygun şehir ölçeği!
            float cityScale = c.tier == CityTier.GreatCity ? 0.82f : (c.tier == CityTier.Capital ? 0.80f : 0.66f);
            if (c.id == "konstantiniyye") cityScale = 0.86f;
            slot.localScale = Vector3.one * cityScale;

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
            else if (c.archStyle == "seljuk")  BuildSeljukTown(slot, m, bannerMat, c.tier != CityTier.Town, rng);
            else if (c.archStyle == "ottoman") BuildOttomanTown(slot, m, bannerMat, c.tier != CityTier.Town, rng);
            else                               BuildFortressTown(slot, m, bannerMat, c.archStyle == "byzantine", rng);

            if (c.isPort) AddPortPier(slot, 8.8f, m);
        }

        private static void AddPortPier(Transform p, float dist, ArchMaterials m)
        {
            var pier = new GameObject("HarborPier").transform;
            pier.SetParent(p, false);
            pier.localPosition = new Vector3(0f, -0.35f, -dist);
            AddPart(PrimitiveType.Cube, "Deck", pier, new Vector3(0, 0.35f, -2.2f), new Vector3(1.9f, 0.22f, 4.6f), m.wood);
            for (int i = 0; i < 4; i++)
            {
                AddPart(PrimitiveType.Cylinder, "PostL", pier, new Vector3(-0.78f, -0.4f, -0.5f - i * 1.2f), new Vector3(0.18f, 0.9f, 0.18f), m.wood);
                AddPart(PrimitiveType.Cylinder, "PostR", pier, new Vector3( 0.78f, -0.4f, -0.5f - i * 1.2f), new Vector3(0.18f, 0.9f, 0.18f), m.wood);
            }
        }

        private static void BuildKonstantiniyye(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            AddCone(p.gameObject, "InnerCourtyard", m.stoneDark, 9.6f, 9.9f, 2.8f, 16, new Vector3(0f, -1.35f, 0f));
            BuildWallRing(p, 10.2f, 2.7f, 16, m.byzWall, m.stoneDark, true);
            BuildWallRing(p,  8.4f, 3.8f, 14, m.byzWall, m.byzWall, false);
            AddPart(PrimitiveType.Cube, "GoldenGate", p, new Vector3(-9.4f, 2.2f, -2.2f), new Vector3(1.9f, 4.6f, 2.5f), m.marble);
            AddPart(PrimitiveType.Cube, "GoldenGateTrim", p, new Vector3(-9.4f, 4.65f, -2.2f), new Vector3(2.1f, 0.30f, 2.7f), m.gold);

            var hs = new GameObject("HagiaSophia").transform;
            hs.SetParent(p, false); hs.localPosition = new Vector3(2.8f, 0f, 1.0f);
            AddPart(PrimitiveType.Cube, "Nave", hs, new Vector3(0, 1.8f, 0), new Vector3(5.6f, 4.6f, 4.8f), m.hagiaBrick);
            AddPart(PrimitiveType.Cylinder, "Drum", hs, new Vector3(0, 4.3f, 0), new Vector3(3.8f, 0.8f, 3.8f), m.hagiaBrick);
            AddPart(PrimitiveType.Sphere, "GreatDome", hs, new Vector3(0, 4.95f, 0), new Vector3(3.9f, 2.4f, 3.9f), m.leadDome);
            AddPart(PrimitiveType.Sphere, "HalfDomeE", hs, new Vector3(2.1f, 3.65f, 0), new Vector3(2.8f, 2.0f, 3.2f), m.leadDome);
            AddPart(PrimitiveType.Sphere, "HalfDomeW", hs, new Vector3(-2.1f, 3.65f, 0), new Vector3(2.8f, 2.0f, 3.2f), m.leadDome);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                AddPart(PrimitiveType.Cube, "Buttress", hs, new Vector3(sx * 1.85f, 2.3f, sz * 2.3f), new Vector3(1.05f, 4.8f, 0.85f), m.hagiaBrick);
            AddPart(PrimitiveType.Cube, "CrossV", hs, new Vector3(0, 6.6f, 0), new Vector3(0.15f, 0.95f, 0.15f), m.gold);
            AddPart(PrimitiveType.Cube, "CrossH", hs, new Vector3(0, 6.85f, 0), new Vector3(0.55f, 0.15f, 0.15f), m.gold);

            AddPart(PrimitiveType.Cube, "Hippodrome", p, new Vector3(1.0f, 0.4f, -3.7f), new Vector3(5.8f, 0.9f, 2.0f), m.stoneDark);
            AddCone(p.gameObject, "Obelisk", m.marble, 0.06f, 0.30f, 2.8f, 4, new Vector3(1.0f, 2.1f, -3.7f));
            for (int i = 0; i < 6; i++)
                AddPart(PrimitiveType.Cube, "AqueductPier", p, new Vector3(-6.0f + i * 1.1f, 1.2f, 2.1f), new Vector3(0.36f, 2.8f, 0.58f), m.byzWall);
            AddPart(PrimitiveType.Cube, "AqueductTop", p, new Vector3(-3.2f, 2.65f, 2.1f), new Vector3(6.5f, 0.48f, 0.62f), m.byzWall);

            ScatterGabledHouses(p, 30, 7.5f, m.plaster, m.roofTile, rng, new[] { new Vector3(2.8f, 0, 1.0f), new Vector3(1.0f, 0, -3.7f) }, 3.6f);
            AddWavingBanner(p, new Vector3(-8.4f, 4.0f, 0f), 6.0f, 1.15f, banner, m.gold);
            AddWavingBanner(p, new Vector3(2.8f, 5.8f, 1.0f), 4.8f, 1.0f, banner, m.gold);
        }

        private static void BuildDiyarbakir(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Akkoyunlu Başkenti Amid (Diyarbakır): Ünlü SİYAH BAZALT KARA SURLAR + Ulu Cami!
            AddCone(p.gameObject, "InnerCourtyard", m.basaltDark, 8.6f, 8.9f, 2.8f, 14, new Vector3(0f, -1.35f, 0f));
            BuildWallRing(p, 9.2f, 3.2f, 14, m.basaltDark, m.basaltDark, false);
            BuildMosque(p, new Vector3(0f, 0f, 0.5f), 1.15f, 2, m, m.basaltDark);
            AddPart(PrimitiveType.Cube, "CitadelPalace", p, new Vector3(-4.2f, 1.4f, -2.8f), new Vector3(3.6f, 3.4f, 3.2f), m.basaltDark);
            ScatterGabledHouses(p, 24, 7.6f, m.seljukStone, m.stoneDark, rng, new[] { Vector3.zero, new Vector3(-4.2f, 0, -2.8f) }, 3.2f);
            AddWavingBanner(p, new Vector3(-4.2f, 3.2f, -2.8f), 6.8f, 1.30f, banner, m.gold);
        }

        private static void BuildKonya(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Karamanoğulları Başkenti Konya: Mevlana Yeşil Kubbe (turkuaz yivli külah) + Alâeddin Camii + Kervansaray!
            BuildWallRing(p, 8.8f, 2.6f, 12, m.seljukStone, m.stoneDark, false);
            BuildMosque(p, new Vector3(-2.4f, 0f, 1.2f), 1.05f, 2, m, m.seljukStone);
            // Mevlana Dergâhı & Yeşil Kubbe
            AddCone(p.gameObject, "MevlanaBase", m.seljukStone, 1.35f, 1.45f, 2.8f, 12, new Vector3(3.4f, 1.2f, -1.2f));
            AddCone(p.gameObject, "YesilKubbe",  m.turquoise,   0.12f, 1.45f, 3.4f, 12, new Vector3(3.4f, 4.3f, -1.2f));
            AddPart(PrimitiveType.Sphere, "MevlanaAlem", p, new Vector3(3.4f, 6.2f, -1.2f), Vector3.one * 0.4f, m.gold);
            ScatterGabledHouses(p, 24, 7.5f, m.seljukStone, m.roofTile, rng, new[] { new Vector3(-2.4f, 0, 1.2f), new Vector3(3.4f, 0, -1.2f) }, 3.2f);
            AddWavingBanner(p, new Vector3(0f, 3.2f, 2.8f), 6.5f, 1.25f, banner, m.gold);
        }

        private static void BuildErzurum(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Erzurum Kalesi & İkonik Çifte Minareli Medrese!
            BuildWallRing(p, 8.2f, 2.8f, 12, m.seljukStone, m.stoneDark, false);
            AddPart(PrimitiveType.Cube, "MedresePortal", p, new Vector3(0f, 1.8f, 0f), new Vector3(4.2f, 3.6f, 4.6f), m.seljukStone);
            AddMinaret(p, new Vector3(-1.6f, 1.5f, 2.1f), 6.8f, m, m.turquoise);
            AddMinaret(p, new Vector3( 1.6f, 1.5f, 2.1f), 6.8f, m, m.turquoise);
            ScatterGabledHouses(p, 18, 6.8f, m.seljukStone, m.stoneDark, rng, new[] { Vector3.zero }, 3.3f);
            AddWavingBanner(p, new Vector3(0f, 3.6f, 0f), 6.2f, 1.20f, banner, m.gold);
        }

        private static void BuildTrabzon(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildWallRing(p, 7.6f, 3.0f, 10, m.byzWall, m.stoneDark, true);
            AddPart(PrimitiveType.Cube, "KomnenosPalace", p, new Vector3(-1.2f, 2.0f, 0.8f), new Vector3(3.4f, 4.2f, 2.8f), m.byzWall);
            AddPart(PrimitiveType.Cube, "TrabzonHagia", p, new Vector3(2.2f, 1.2f, -1.2f), new Vector3(2.8f, 2.6f, 3.4f), m.ashlar);
            AddPart(PrimitiveType.Sphere, "TrabzonDome", p, new Vector3(2.2f, 2.8f, -1.2f), new Vector3(2.0f, 1.7f, 2.0f), m.roofTile);
            ScatterGabledHouses(p, 16, 6.4f, m.plaster, m.roofTile, rng, new[] { new Vector3(-1.2f, 0, 0.8f), new Vector3(2.2f, 0, -1.2f) }, 2.6f);
            AddWavingBanner(p, new Vector3(-1.2f, 4.1f, 0.8f), 5.8f, 1.15f, banner, m.gold);
        }

        private static void BuildVanCastle(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Van Gölü kıyısında yüksek sarp kaya üstü Van Kalesi!
            AddCone(p.gameObject, "VanRock", m.stoneDark, 4.8f, 7.0f, 4.0f, 10, new Vector3(0, 1.2f, 0));
            BuildWallRing(p, 5.2f, 2.4f, 8, m.seljukStone, m.stoneDark, false);
            AddPart(PrimitiveType.Cube, "VanKeep", p, new Vector3(0f, 4.2f, 0f), new Vector3(3.2f, 3.4f, 4.6f), m.seljukStone);
            ScatterGabledHouses(p, 16, 8.8f, m.seljukStone, m.stoneDark, rng, new[] { Vector3.zero }, 5.8f);
            AddWavingBanner(p, new Vector3(0f, 5.9f, 0f), 5.8f, 1.20f, banner, m.gold);
        }

        private static void BuildAleppo(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Memlükler'in meşhur Halep Kalesi (dev taş glacis tepe + kale + büyük cami)
            AddCone(p.gameObject, "AleppoGlacis", m.seljukStone, 5.5f, 8.6f, 4.2f, 14, new Vector3(0, 1.3f, 0));
            AddPart(PrimitiveType.Cube, "AleppoCitadel", p, new Vector3(0, 4.4f, 0), new Vector3(4.6f, 2.8f, 4.6f), m.seljukStone);
            BuildMosque(p, new Vector3(6.8f, 0f, 3.2f), 0.95f, 1, m, m.seljukStone);
            ScatterGabledHouses(p, 26, 10.5f, m.seljukStone, m.stoneDark, rng, new[] { Vector3.zero, new Vector3(6.8f, 0, 3.2f) }, 6.2f);
            AddWavingBanner(p, new Vector3(0, 5.8f, 0), 6.2f, 1.25f, banner, m.gold);
        }

        private static void BuildSelanik(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildWallRing(p, 8.4f, 2.6f, 12, m.byzWall, m.stoneDark, false);
            BuildMosque(p, new Vector3(-1.2f, 0f, 1.0f), 1.0f, 2, m, m.ashlar);
            // Beyaz Kule (kıyı yuvarlak büyük kule)
            AddCone(p.gameObject, "WhiteTower", m.marble, 1.55f, 1.65f, 6.8f, 14, new Vector3(6.8f, 2.8f, -4.8f));
            ScatterGabledHouses(p, 20, 7.0f, m.plaster, m.roofTile, rng, new[] { new Vector3(-1.2f, 0, 1.0f) }, 3.0f);
            AddWavingBanner(p, new Vector3(6.8f, 6.2f, -4.8f), 5.2f, 1.10f, banner, m.gold);
        }

        private static void BuildEdirne(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildMosque(p, new Vector3(0.4f, 0f, 0.4f), 1.35f, 4, m, m.ashlar);
            for (int ix = -1; ix <= 1; ix++) for (int iz = -1; iz <= 1; iz++)
                AddPart(PrimitiveType.Sphere, "OldDome", p, new Vector3(-5.8f + ix * 1.25f, 2.2f, -2.2f + iz * 1.25f), new Vector3(1.2f, 1.0f, 1.2f), m.leadDome);
            AddPart(PrimitiveType.Cube, "OldMosqueBase", p, new Vector3(-5.8f, 0.8f, -2.2f), new Vector3(4.1f, 2.8f, 4.1f), m.ashlar);
            AddPart(PrimitiveType.Cube, "Palace", p, new Vector3(6.2f, 1.0f, 3.8f), new Vector3(4.4f, 3.0f, 3.0f), m.plaster);
            AddCone(p.gameObject, "AdaletTower", m.ashlar, 0.65f, 0.85f, 5.8f, 8, new Vector3(7.8f, 2.7f, 4.8f));
            AddCone(p.gameObject, "AdaletSpire", m.leadDome, 0.04f, 0.80f, 2.0f, 8, new Vector3(7.8f, 6.6f, 4.8f));
            ScatterGabledHouses(p, 28, 10.6f, m.plaster, m.roofTile, rng, new[] { new Vector3(0.4f, 0, 0.4f), new Vector3(-5.8f, 0, -2.2f), new Vector3(6.2f, 0, 3.8f) }, 3.5f);
            AddWavingBanner(p, new Vector3(6.2f, 2.6f, 3.8f), 7.6f, 1.35f, banner, m.gold);
        }

        private static void BuildGalata(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            AddCone(p.gameObject, "InnerCourtyard", m.stoneDark, 6.2f, 6.5f, 2.8f, 12, new Vector3(0f, -1.35f, 0f));
            BuildWallRing(p, 6.8f, 2.5f, 10, m.stoneDark, m.stoneDark, false);
            AddCone(p.gameObject, "GalataTower", m.stoneDark, 1.15f, 1.45f, 8.6f, 14, new Vector3(0, 4.0f, 0));
            AddCone(p.gameObject, "GalataRoof",  m.leadDome,  0.05f, 1.38f, 3.0f, 14, new Vector3(0, 9.8f, 0));
            ScatterGabledHouses(p, 14, 5.4f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 2.2f);
            AddWavingBanner(p, new Vector3(0, 11.2f, 0), 4.2f, 0.95f, banner, m.gold);
        }

        private static void BuildBursa(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            AddPart(PrimitiveType.Cube, "UluCamiBase", p, new Vector3(-1.4f, 1.0f, 0f), new Vector3(6.0f, 3.0f, 4.4f), m.ashlar);
            for (int ix = 0; ix < 4; ix++) for (int iz = 0; iz < 3; iz++)
                AddPart(PrimitiveType.Sphere, "UluDome", p, new Vector3(-3.4f + ix * 1.35f, 2.5f, -1.35f + iz * 1.35f), new Vector3(1.25f, 0.95f, 1.25f), m.leadDome);
            AddMinaret(p, new Vector3(1.8f, 0f, 2.0f), 7.2f, m);
            AddMinaret(p, new Vector3(-4.6f, 0f, 2.0f), 7.2f, m);
            AddCone(p.gameObject, "YesilTurbe", m.turquoise, 1.40f, 1.50f, 2.8f, 8, new Vector3(4.6f, 1.1f, 2.2f));
            AddPart(PrimitiveType.Sphere, "YesilDome", p, new Vector3(4.6f, 2.55f, 2.2f), new Vector3(2.7f, 2.1f, 2.7f), m.turquoise);
            ScatterGabledHouses(p, 22, 9.0f, m.plaster, m.roofTile, rng, new[] { new Vector3(-1.4f, 0, 0), new Vector3(4.6f, 0, 2.2f) }, 3.2f);
            AddWavingBanner(p, new Vector3(0f, 2.8f, 0f), 6.2f, 1.15f, banner, m.gold);
        }

        private static void BuildAthens(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            AddCone(p.gameObject, "AcropolisRock", m.stoneDark, 4.6f, 6.2f, 3.6f, 10, new Vector3(0, 1.0f, 0));
            AddPart(PrimitiveType.Cube, "ParthenonBase", p, new Vector3(0, 2.95f, 0), new Vector3(5.4f, 0.45f, 3.0f), m.marble);
            for (int i = 0; i < 6; i++)
            {
                AddPart(PrimitiveType.Cylinder, "ColN", p, new Vector3(-2.2f + i * 0.88f, 4.25f, 1.2f), new Vector3(0.22f, 1.05f, 0.22f), m.marble);
                AddPart(PrimitiveType.Cylinder, "ColS", p, new Vector3(-2.2f + i * 0.88f, 4.25f, -1.2f), new Vector3(0.22f, 1.05f, 0.22f), m.marble);
            }
            AddPart(PrimitiveType.Cube, "ParthenonRoof", p, new Vector3(0, 5.45f, 0), new Vector3(5.6f, 0.42f, 3.1f), m.marble);
            ScatterGabledHouses(p, 16, 9.2f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 5.8f);
            AddWavingBanner(p, new Vector3(0, 5.65f, 0), 5.2f, 1.05f, banner, m.gold);
        }

        private static void BuildRhodes(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            AddCone(p.gameObject, "InnerCourtyard", m.stoneDark, 8.0f, 8.3f, 2.8f, 12, new Vector3(0f, -1.35f, 0f));
            BuildWallRing(p, 8.5f, 3.4f, 12, m.stoneDark, m.stoneDark, true);
            AddPart(PrimitiveType.Cube, "GrandMasterPalace", p, new Vector3(0, 2.3f, 0), new Vector3(4.4f, 5.0f, 4.0f), m.stoneDark);
            ScatterGabledHouses(p, 16, 7.0f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 2.9f);
            AddWavingBanner(p, new Vector3(0, 4.9f, 0), 5.8f, 1.15f, banner, m.gold);
        }

        private static void BuildSeljukTown(Transform p, ArchMaterials m, Material banner, bool large, System.Random rng)
        {
            BuildWallRing(p, large ? 7.8f : 6.4f, 2.4f, 10, m.seljukStone, m.stoneDark, false);
            BuildMosque(p, Vector3.zero, large ? 1.05f : 0.85f, large ? 2 : 1, m, m.seljukStone);
            ScatterGabledHouses(p, large ? 18 : 12, large ? 6.6f : 5.4f, m.seljukStone, m.roofTile, rng, new[] { Vector3.zero }, 2.8f);
            AddWavingBanner(p, new Vector3(2.2f, 2.2f, -2.0f), 6.2f, 1.10f, banner, m.gold);
        }

        private static void BuildOttomanTown(Transform p, ArchMaterials m, Material banner, bool large, System.Random rng)
        {
            BuildMosque(p, Vector3.zero, large ? 1.08f : 0.85f, large ? 2 : 1, m, m.ashlar);
            ScatterGabledHouses(p, large ? 18 : 13, large ? 8.2f : 6.8f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 2.8f);
            AddWavingBanner(p, new Vector3(2.6f, 0f, -2.4f), 6.8f, 1.05f, banner, m.gold);
        }

        private static void BuildFortressTown(Transform p, ArchMaterials m, Material banner, bool orthodox, System.Random rng)
        {
            AddCone(p.gameObject, "InnerCourtyard", m.stoneDark, 6.8f, 7.1f, 2.8f, 10, new Vector3(0f, -1.35f, 0f));
            BuildWallRing(p, 7.3f, 2.7f, 10, orthodox ? m.byzWall : m.stoneDark, m.stoneDark, !orthodox);
            AddPart(PrimitiveType.Cube, "Keep", p, new Vector3(-1.3f, 2.1f, -0.9f), new Vector3(2.9f, 4.8f, 2.9f), m.stoneDark);
            AddPart(PrimitiveType.Cube, "Church", p, new Vector3(1.7f, 1.2f, 0.9f), new Vector3(2.5f, 2.8f, 3.4f), orthodox ? m.byzWall : m.ashlar);
            if (orthodox)
                AddPart(PrimitiveType.Sphere, "ChurchDome", p, new Vector3(1.7f, 2.8f, 0.9f), new Vector3(2.0f, 1.7f, 2.0f), m.roofTile);
            else
                AddCone(p.gameObject, "BellSpire", m.roofTile, 0.05f, 0.85f, 2.8f, 4, new Vector3(1.7f, 4.0f, 2.2f));
            ScatterGabledHouses(p, 14, 5.9f, m.plaster, m.roofTile, rng, new[] { new Vector3(-1.3f, 0, -0.9f), new Vector3(1.7f, 0, 0.9f) }, 2.3f);
            AddWavingBanner(p, new Vector3(-1.3f, 4.6f, -0.9f), 5.4f, 1.05f, banner, m.gold);
        }

        // ---- 32 KIRSAL KÖY, KERVANSARAY, YEL DEĞİRMENİ & GEÇİT KALESİ ----
        public static GameObject CreateRuralLandmark(RuralLandmark lm, ArchMaterials m)
        {
            var go = new GameObject($"Rural_{lm.name}");
            var rng = new System.Random(lm.name.GetHashCode() ^ 1432);
            float sc = 0.58f;
            go.transform.localScale = Vector3.one * sc;

            if (lm.kind == VillageKind.Caravanserai)
            {
                // Anadolu Selçuklu / Osmanlı Kervansarayı (dörtgen taş kale + taçkapı + köşe kuleleri)
                AddPart(PrimitiveType.Cube, "WallN", go.transform, new Vector3(0, 0.7f,  3.2f), new Vector3(6.8f, 2.6f, 0.7f), m.seljukStone);
                AddPart(PrimitiveType.Cube, "WallS", go.transform, new Vector3(0, 0.7f, -3.2f), new Vector3(6.8f, 2.6f, 0.7f), m.seljukStone);
                AddPart(PrimitiveType.Cube, "WallE", go.transform, new Vector3( 3.2f, 0.7f, 0), new Vector3(0.7f, 2.6f, 6.4f), m.seljukStone);
                AddPart(PrimitiveType.Cube, "WallW", go.transform, new Vector3(-3.2f, 0.7f, 0), new Vector3(0.7f, 2.6f, 6.4f), m.seljukStone);
                AddPart(PrimitiveType.Cube, "TacKapi", go.transform, new Vector3(0, 1.5f, -3.5f), new Vector3(1.8f, 3.8f, 1.1f), m.ashlar);
                for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                    AddCone(go, "CornerButtress", m.stoneDark, 0.65f, 0.75f, 3.2f, 8, new Vector3(sx * 3.3f, 0.9f, sz * 3.3f));
            }
            else if (lm.kind == VillageKind.PassFort)
            {
                // Dağ geçidi karakol kalesi (Gülek Boğazı, Zigana, Bolu, Bitlis)
                BuildWallRing(go.transform, 3.6f, 2.2f, 6, m.stoneDark, m.seljukStone, true);
                AddCone(go, "WatchKeep", m.seljukStone, 1.1f, 1.25f, 5.2f, 8, new Vector3(0, 2.0f, 0));
                AddCone(go, "KeepCap",   m.leadDome,    0.05f, 1.25f, 1.6f, 8, new Vector3(0, 5.4f, 0));
            }
            else
            {
                // Kırsal tarım köyü (+ Ege/Trakya yel değirmeni!)
                ScatterGabledHouses(go.transform, 7, 4.8f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 1.2f);
                if (lm.kind == VillageKind.WindmillVillage)
                {
                    AddCone(go, "MillTower", m.marble, 0.85f, 1.15f, 4.4f, 10, new Vector3(0, 1.6f, 0));
                    AddCone(go, "MillCap",   m.wood,   0.04f, 0.95f, 1.2f, 10, new Vector3(0, 4.3f, 0));
                    var blade1 = AddPart(PrimitiveType.Cube, "Sail1", go.transform, new Vector3(0, 3.2f, 1.05f), new Vector3(4.2f, 0.35f, 0.08f), m.sail);
                    var blade2 = AddPart(PrimitiveType.Cube, "Sail2", go.transform, new Vector3(0, 3.2f, 1.05f), new Vector3(0.35f, 4.2f, 0.08f), m.sail);
                    blade1.transform.localRotation = Quaternion.Euler(0, 0, 24f);
                    blade2.transform.localRotation = Quaternion.Euler(0, 0, 24f);
                }
            }
            return go;
        }

        private static void BuildMosque(Transform p, Vector3 pos, float s, int minarets, ArchMaterials m, Material wallMat)
        {
            var g = new GameObject("Mosque").transform;
            g.SetParent(p, false); g.localPosition = pos;
            AddPart(PrimitiveType.Cube, "Hall", g, new Vector3(0, 1.1f * s, 0), new Vector3(4.1f * s, 3.2f * s, 4.1f * s), wallMat);
            AddPart(PrimitiveType.Sphere, "MainDome", g, new Vector3(0, 2.75f * s, 0), new Vector3(3.5f * s, 2.4f * s, 3.5f * s), m.leadDome);
            AddPart(PrimitiveType.Sphere, "Alem", g, new Vector3(0, 4.1f * s, 0), Vector3.one * (0.34f * s), m.gold);
            Vector3[] mpos = {
                new Vector3(2.3f * s, 0, 2.3f * s), new Vector3(-2.3f * s, 0, 2.3f * s),
                new Vector3(2.3f * s, 0, -2.3f * s), new Vector3(-2.3f * s, 0, -2.3f * s),
            };
            for (int i = 0; i < Mathf.Min(minarets, 4); i++)
                AddMinaret(g, mpos[i], (i < 2 ? 7.2f : 6.2f) * s, m);
        }

        private static void AddMinaret(Transform p, Vector3 pos, float h, ArchMaterials m, Material capOverride = null)
        {
            AddCone(p.gameObject, "MinaretShaft", m.ashlar, 0.22f, 0.32f, h * 0.78f, 8, pos + Vector3.up * (h * 0.39f));
            AddCone(p.gameObject, "Serefe", m.marble, 0.45f, 0.30f, 0.24f, 8, pos + Vector3.up * (h * 0.65f));
            AddCone(p.gameObject, "MinaretCap", capOverride != null ? capOverride : m.leadDome, 0.03f, 0.26f, h * 0.24f, 8, pos + Vector3.up * (h * 0.90f));
        }

        private static void BuildWallRing(Transform p, float radius, float h, int segs, Material wallMat, Material towerMat, bool pointedRoofs)
        {
            for (int i = 0; i < segs; i++)
            {
                float a0 = (float)i / segs * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segs * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 mid = (p0 + p1) * 0.5f;
                float len = Vector3.Distance(p0, p1);
                var seg = AddPart(PrimitiveType.Cube, "WallSeg", p, mid + Vector3.up * (h * 0.5f - 1.5f), new Vector3(len + 0.55f, h + 3.0f, 0.90f), wallMat);
                seg.transform.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(p1.z - p0.z, p1.x - p0.x) * Mathf.Rad2Deg, 0f);

                // Mazgallar (crenellations)
                for (int k = -1; k <= 1; k++)
                {
                    var merl = AddPart(PrimitiveType.Cube, "Merlon", seg.transform, new Vector3(k * 0.28f, 0.54f, 0f), new Vector3(0.16f, 0.10f, 1.05f), wallMat);
                    merl.transform.localRotation = Quaternion.identity;
                }

                AddCone(p.gameObject, "WallTower", towerMat, 0.82f, 1.02f, h * 1.45f + 3.0f, 8, p0 + Vector3.up * (h * 0.72f - 1.5f));
                if (pointedRoofs)
                    AddCone(p.gameObject, "TowerRoof", wallMat, 0.05f, 0.98f, h * 0.55f, 8, p0 + Vector3.up * (h * 1.68f));
            }
        }

        private static void ScatterGabledHouses(Transform p, int count, float maxR, Material wallMat, Material roofMat, System.Random rng, Vector3[] avoid, float avoidR)
        {
            Mesh houseMesh = GetOrCreateGabledHouseMesh();
            for (int i = 0; i < count; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 1.6f + Mathf.Sqrt((float)rng.NextDouble()) * (maxR - 1.6f);
                Vector3 pos = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                bool bad = false;
                foreach (var av in avoid) if (Vector3.Distance(pos, av) < avoidR) { bad = true; break; }
                if (bad) continue;

                var hGo = new GameObject("GabledHouse");
                hGo.transform.SetParent(p, false);
                hGo.transform.localPosition = pos;
                hGo.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                float sx = 0.95f + (float)rng.NextDouble() * 0.75f;
                float sy = 0.85f + (float)rng.NextDouble() * 0.70f;
                float sz = 0.95f + (float)rng.NextDouble() * 0.75f;
                hGo.transform.localScale = new Vector3(sx, sy, sz);
                hGo.AddComponent<MeshFilter>().sharedMesh = houseMesh;
                hGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { wallMat, roofMat };
            }
        }

        // ============================================================
        //  3) BOĞAZ HİSARLARI, KÖPRÜ, KADIRGA, MARTI & SÜVARİ BİRLİKLERİ
        // ============================================================
        public static GameObject CreateBosphorusFortress(string name, bool isRumeli, ArchMaterials m)
        {
            var go = new GameObject(name);
            go.transform.localScale = Vector3.one * 0.72f;
            BuildWallRing(go.transform, isRumeli ? 4.8f : 3.2f, isRumeli ? 2.5f : 2.0f, 6, m.stoneDark, m.ashlar, true);
            if (isRumeli)
            {
                AddCone(go, "Tower1", m.ashlar, 1.15f, 1.30f, 6.0f, 12, new Vector3(0, 2.8f, 4.2f));
                AddCone(go, "Cap1", m.leadDome, 0.05f, 1.30f, 2.0f, 12, new Vector3(0, 6.8f, 4.2f));
                AddCone(go, "Tower2", m.ashlar, 1.20f, 1.35f, 6.4f, 12, new Vector3(3.9f, 3.0f, -2.2f));
                AddCone(go, "Cap2", m.leadDome, 0.05f, 1.35f, 2.2f, 12, new Vector3(3.9f, 7.3f, -2.2f));
                AddCone(go, "Tower3", m.ashlar, 1.05f, 1.20f, 5.6f, 12, new Vector3(-3.8f, 2.6f, -2.2f));
                AddCone(go, "Cap3", m.leadDome, 0.05f, 1.20f, 1.9f, 12, new Vector3(-3.8f, 6.3f, -2.2f));
            }
            else
            {
                AddPart(PrimitiveType.Cube, "AnadoluKeep", go.transform, new Vector3(0, 2.2f, 0), new Vector3(2.6f, 5.0f, 2.6f), m.ashlar);
            }
            AddWavingBanner(go.transform, new Vector3(0, isRumeli ? 7.0f : 4.8f, 0), 4.2f, 0.85f, m.factionBanners["osmanli"], m.gold);
            return go;
        }

        public static GameObject CreateOttomanGalley(string name, ArchMaterials m, string factionId = "osmanli")
        {
            var go = new GameObject(name);
            go.transform.localScale = Vector3.one * 0.78f;
            AddPart(PrimitiveType.Cube, "Hull", go.transform, new Vector3(0, 0.50f, 0), new Vector3(1.7f, 0.85f, 6.2f), m.wood);
            var prow = AddCone(go, "Prow", m.wood, 0.05f, 0.90f, 2.3f, 4, new Vector3(0, 0.60f, 4.0f));
            prow.transform.localRotation = Quaternion.Euler(90f, 45f, 0f);
            AddPart(PrimitiveType.Cylinder, "Mast", go.transform, new Vector3(0, 3.1f, 0.2f), new Vector3(0.15f, 2.9f, 0.15f), m.wood);
            var sail = AddPart(PrimitiveType.Cube, "Sail", go.transform, new Vector3(0, 3.5f, 0.5f), new Vector3(3.2f, 2.5f, 0.08f), m.sail);
            sail.transform.localRotation = Quaternion.Euler(8f, 18f, 6f);
            Material bMat = m.factionBanners.TryGetValue(factionId, out var bm) ? bm : m.factionBanners["osmanli"];
            AddWavingBanner(go.transform, new Vector3(0, 5.9f, 0.2f), 1.3f, 0.44f, bMat, m.gold);
            return go;
        }

        public static GameObject CreateStoneBridge(string name, Vector3 pos, float yaw, float length, ArchMaterials m)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            AddPart(PrimitiveType.Cube, "Deck", go.transform, new Vector3(0, 1.1f, 0), new Vector3(2.3f, 0.38f, length), m.ashlar);
            AddPart(PrimitiveType.Cube, "ParapetL", go.transform, new Vector3(-1.05f, 1.5f, 0), new Vector3(0.20f, 0.52f, length), m.stoneDark);
            AddPart(PrimitiveType.Cube, "ParapetR", go.transform, new Vector3( 1.05f, 1.5f, 0), new Vector3(0.20f, 0.52f, length), m.stoneDark);
            for (int i = -2; i <= 2; i++)
                AddPart(PrimitiveType.Cube, "Pier", go.transform, new Vector3(0, 0.35f, i * (length * 0.22f)), new Vector3(2.5f, 1.6f, 0.78f), m.stoneDark);
            return go;
        }

        public static void BuildSultanMuradWarband(Transform visualRoot, ArchMaterials m)
        {
            visualRoot.localScale = Vector3.one * 0.78f;
            BuildMountedRider(visualRoot, Vector3.zero, 1.15f, m.horseWhite, m.kaftanRed, m.turban, m.gold, m.iron, true, m.factionBanners["osmanli"]);
            BuildMountedRider(visualRoot, new Vector3(-3.0f, 0f, -3.1f), 0.90f, m.horseBrown, m.kaftanTeal, m.turban, m.gold, m.iron, false, null);
            BuildMountedRider(visualRoot, new Vector3( 3.0f, 0f, -3.1f), 0.90f, m.horseBrown, m.kaftanRed,  m.turban, m.gold, m.iron, false, null);
        }

        public static void BuildFactionPatrol(Transform visualRoot, string factionId, ArchMaterials m)
        {
            visualRoot.localScale = Vector3.one * 0.66f;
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
