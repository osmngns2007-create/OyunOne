using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Fetih.Campaign;

namespace Fetih.EditorTools
{
    /// <summary>
    /// Gerçekçi 3D prosedürel ağaç prefabları, detaylı tarihî şehir mimarisi
    /// (Konstantiniyye/Ayasofya/Theodosius surları, Edirne/Üç Şerefeli, Galata Kulesi,
    /// Bursa/Ulu Cami, Atina/Akropolis, Rodos kalesi, Rumeli & Anadolu Hisarları),
    /// taş köprüler, Osmanlı kadırgaları ve atlı Sultan II. Murad birliği üretir.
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
            public Material roofTile;
            public Material leadDome;
            public Material marble;
            public Material gold;
            public Material hagiaBrick;
            public Material wood;
            public Material turquoise;
            public Material plaster;
            public Material ottomanBanner;
            public Material byzBanner;
            public Material genoaBanner;
            public Material knightsBanner;
            public Material veniceBanner;
            public Material karamanBanner;
            public Material serbiaBanner;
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
            public Material kaftanTeal;
            public Material turban;
            public Material iron;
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

        public static Material MakeMat(string name, Color color, float smoothness = 0.15f, float metallic = 0f, Texture2D mainTex = null, Vector2? tiling = null, Shader customShader = null)
        {
            Directory.CreateDirectory(MatDir);
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = customShader != null ? customShader : GetLitShader();
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }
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
            var byzTex      = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_byz_wall.jpg");
            var ashlarTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_ashlar.jpg");
            var roofTex     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/arch_roof.jpg");
            var foliageTex  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/tree_foliage.jpg");
            var rockTex     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/rock_albedo.jpg");
            var ottBanTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/banner_ottoman.png");
            var byzBanTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/banner_byzantine.png");
            var genBanTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/banner_genoa.png");
            var kntBanTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/banner_knights.png");
            var venBanTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/banner_venice.png");
            var karBanTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/banner_karaman.png");
            var srbBanTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Arch/banner_serbia.png");
            var bannerSh    = Shader.Find("Fetih/WavingBanner");

            return new ArchMaterials
            {
                byzWall       = MakeMat("Arch_ByzWall",   new Color(0.88f, 0.85f, 0.80f), 0.08f, 0f, byzTex, new Vector2(2f, 1.2f)),
                ashlar        = MakeMat("Arch_Ashlar",    new Color(0.88f, 0.85f, 0.79f), 0.12f, 0f, ashlarTex, new Vector2(1.5f, 1.5f)),
                stoneDark     = MakeMat("Arch_StoneDark", new Color(0.56f, 0.52f, 0.45f), 0.08f, 0f, ashlarTex),
                roofTile      = MakeMat("Arch_RoofTile",  new Color(0.86f, 0.80f, 0.76f), 0.14f, 0f, roofTex, new Vector2(1.5f, 1.5f)),
                leadDome      = MakeMat("Arch_LeadDome",  new Color(0.42f, 0.47f, 0.51f), 0.48f, 0.42f),
                marble        = MakeMat("Arch_Marble",    new Color(0.80f, 0.77f, 0.71f), 0.35f, 0f),
                gold          = MakeMat("Arch_Gold",      new Color(0.84f, 0.66f, 0.22f), 0.78f, 0.88f),
                hagiaBrick    = MakeMat("Arch_Hagia",     new Color(0.74f, 0.50f, 0.38f), 0.10f, 0f, ashlarTex),
                wood          = MakeMat("Arch_Wood",      new Color(0.32f, 0.21f, 0.13f), 0.10f, 0f),
                turquoise     = MakeMat("Arch_Turquoise", new Color(0.14f, 0.48f, 0.42f), 0.58f, 0.12f),
                plaster       = MakeMat("Arch_Plaster",   new Color(0.76f, 0.70f, 0.61f), 0.06f, 0f, ashlarTex, new Vector2(2f, 2f)),
                ottomanBanner = MakeMat("Banner_OttomanWave", Color.white, 0.1f, 0f, ottBanTex, null, bannerSh),
                byzBanner     = MakeMat("Banner_ByzWave",     Color.white, 0.1f, 0f, byzBanTex, null, bannerSh),
                genoaBanner   = MakeMat("Banner_GenoaWave",   Color.white, 0.1f, 0f, genBanTex, null, bannerSh),
                knightsBanner = MakeMat("Banner_KnightsWave", Color.white, 0.1f, 0f, kntBanTex, null, bannerSh),
                veniceBanner  = MakeMat("Banner_VeniceWave",  Color.white, 0.1f, 0f, venBanTex, null, bannerSh),
                karamanBanner = MakeMat("Banner_KaramanWave", Color.white, 0.1f, 0f, karBanTex, null, bannerSh),
                serbiaBanner  = MakeMat("Banner_SerbiaWave",  Color.white, 0.1f, 0f, srbBanTex, null, bannerSh),
                rockOutcrop   = MakeMat("Env_RockOutcrop",    new Color(0.95f, 0.93f, 0.89f), 0.02f, 0f, rockTex, new Vector2(1.4f, 1.4f)),
                bark          = MakeMat("Tree_Bark",      new Color(0.24f, 0.17f, 0.11f), 0.04f, 0f),
                pineLeaf      = MakeMat("Tree_Pine",      new Color(0.22f, 0.33f, 0.18f), 0.04f, 0f, foliageTex, new Vector2(2f, 2f)),
                oakLeaf       = MakeMat("Tree_Oak",       new Color(0.30f, 0.40f, 0.20f), 0.04f, 0f, foliageTex, new Vector2(2f, 2f)),
                oliveLeaf     = MakeMat("Tree_Olive",     new Color(0.38f, 0.43f, 0.28f), 0.06f, 0f, foliageTex, new Vector2(2f, 2f)),
                cypressLeaf   = MakeMat("Tree_Cypress",   new Color(0.16f, 0.27f, 0.15f), 0.05f, 0f, foliageTex, new Vector2(1.5f, 2.5f)),
                sail          = MakeMat("Ship_Sail",      new Color(0.84f, 0.79f, 0.68f), 0.08f, 0f),
                horseWhite    = MakeMat("Horse_White",    new Color(0.84f, 0.81f, 0.76f), 0.22f, 0f),
                horseBrown    = MakeMat("Horse_Brown",    new Color(0.36f, 0.21f, 0.12f), 0.20f, 0f),
                kaftanRed     = MakeMat("Kaftan_Red",     new Color(0.58f, 0.09f, 0.10f), 0.16f, 0f),
                kaftanTeal    = MakeMat("Kaftan_Teal",    new Color(0.10f, 0.32f, 0.34f), 0.16f, 0f),
                turban        = MakeMat("Turban_White",   new Color(0.88f, 0.85f, 0.80f), 0.10f, 0f),
                iron          = MakeMat("Metal_Iron",     new Color(0.32f, 0.34f, 0.37f), 0.60f, 0.78f),
            };
        }

        // ============================================================
        //  1) 4 ORGANİK 3D AĞAÇ + 1 DAĞ KAYASI PREFABI (Terrain GPU Instanced!)
        // ============================================================
        public static GameObject[] CreateTreePrefabs(ArchMaterials m)
        {
            Directory.CreateDirectory(PrefabDir);
            return new[]
            {
                BuildTreePrefab("Tree_Pine",     m.bark, m.pineLeaf,    0),
                BuildTreePrefab("Tree_Oak",      m.bark, m.oakLeaf,     1),
                BuildTreePrefab("Tree_Olive",    m.bark, m.oliveLeaf,   2),
                BuildTreePrefab("Tree_Cypress",  m.bark, m.cypressLeaf, 3),
                BuildRockPrefab("Rock_Outcrop",  m.rockOutcrop),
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
                AddOrganicLump(temp.transform, "CragMain",  new Vector3(0f, 0.65f, 0f),    new Vector3(2.2f, 1.35f, 1.75f), rockMat, 71, 0.34f),
                AddOrganicLump(temp.transform, "CragSide1", new Vector3(1.1f, 0.35f, 0.5f), new Vector3(1.3f, 0.85f, 1.2f),  rockMat, 97, 0.32f),
                AddOrganicLump(temp.transform, "CragSide2", new Vector3(-0.9f, 0.3f,-0.5f), new Vector3(1.2f, 0.72f, 1.05f), rockMat, 131, 0.30f),
            };
            Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (combined == null) { combined = new Mesh { name = name + "_Mesh" }; AssetDatabase.CreateAsset(combined, meshPath); }
            combined.Clear();
            Mesh tmpM = CombineGroup(filters);
            combined.vertices = tmpM.vertices;
            combined.normals = tmpM.normals;
            combined.uv = tmpM.uv;
            combined.triangles = tmpM.triangles;
            combined.RecalculateNormals();
            combined.RecalculateBounds();
            EditorUtility.SetDirty(combined);
            Object.DestroyImmediate(tmpM);
            Object.DestroyImmediate(temp);

            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = combined;
            root.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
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
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return mf;
        }

        private static Mesh BuildSculptedLumpMesh(int seed, float jagged)
        {
            // Subdivided icosahedron displaced organically (ZERO smooth cartoon spheres!)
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

            // 1 subdivision pass (80 triangles — light, GPU-instancing friendly, organic faceted canopy!)
            var midCache = new Dictionary<long, int>();
            int GetMid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (midCache.TryGetValue(key, out int idx)) return idx;
                Vector3 v = (baseV[a] + baseV[b]).normalized;
                idx = baseV.Count;
                baseV.Add(v);
                midCache[key] = idx;
                return idx;
            }
            var subTris = new List<int>(tris.Count * 4);
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                int ab = GetMid(a, b), bc = GetMid(b, c), ca = GetMid(c, a);
                subTris.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }

            // Deterministic organic displacement
            var verts = new Vector3[baseV.Count];
            var uvs = new Vector2[baseV.Count];
            for (int i = 0; i < baseV.Count; i++)
            {
                Vector3 d = baseV[i];
                float h1 = Mathf.Sin(d.x * 4.3f + seed * 1.7f) * Mathf.Cos(d.z * 3.9f - seed * 0.9f);
                float h2 = Mathf.Sin(d.y * 5.7f + d.x * 2.8f + seed * 2.3f);
                float r = 1f + (h1 * 0.55f + h2 * 0.45f) * jagged;
                if (d.y < -0.35f) r *= 0.88f; // Flatten underside slightly
                verts[i] = d * r;
                uvs[i] = new Vector2(Mathf.Atan2(d.z, d.x) / (Mathf.PI * 2f) + 0.5f, d.y * 0.5f + 0.5f);
            }

            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = subTris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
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

            if (kind == 0) // Akdeniz Çamı (4 doğal kademeli iğne yaprak)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.14f, 0.24f, 1.8f, 5, new Vector3(0, 0.7f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "Tier1", leafMat, 0.20f, 1.45f, 1.8f, 7, new Vector3(0.05f, 1.8f, 0.04f)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "Tier2", leafMat, 0.14f, 1.18f, 1.7f, 7, new Vector3(-0.04f, 2.85f, -0.03f)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "Tier3", leafMat, 0.08f, 0.88f, 1.5f, 7, new Vector3(0.02f, 3.85f, 0.02f)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "Tier4", leafMat, 0.02f, 0.52f, 1.2f, 6, new Vector3(0f, 4.75f, 0f)).GetComponent<MeshFilter>());
            }
            else if (kind == 1) // Balkan Meşesi (organik oyulmuş 4 yaprak kümesi, ZERO pürüzsüz top!)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.16f, 0.28f, 1.9f, 5, new Vector3(0, 0.85f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "Crown1", new Vector3(0f, 2.55f, 0f),     new Vector3(1.25f, 0.95f, 1.20f), leafMat, 11, 0.26f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "Crown2", new Vector3(0.75f, 2.35f, 0.45f), new Vector3(0.88f, 0.75f, 0.85f), leafMat, 29, 0.28f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "Crown3", new Vector3(-0.68f, 2.25f,-0.52f), new Vector3(0.85f, 0.72f, 0.82f), leafMat, 47, 0.26f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "Crown4", new Vector3(-0.25f, 2.95f, 0.42f), new Vector3(0.78f, 0.65f, 0.76f), leafMat, 63, 0.25f));
            }
            else if (kind == 2) // Ege Zeytin Ağacı (geniş yayvan organik gümüşî taç)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.15f, 0.26f, 1.2f, 5, new Vector3(0, 0.55f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "Crown1", new Vector3(0f, 1.65f, 0f),     new Vector3(1.18f, 0.66f, 1.12f), leafMat, 83, 0.28f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "Crown2", new Vector3(0.55f, 1.75f,-0.32f), new Vector3(0.78f, 0.52f, 0.74f), leafMat, 101, 0.28f));
                leafObjs.Add(AddOrganicLump(tempRoot.transform, "Crown3", new Vector3(-0.48f, 1.55f, 0.36f), new Vector3(0.72f, 0.48f, 0.70f), leafMat, 119, 0.26f));
            }
            else // Osmanlı Servisi (ince zarif koyu servi)
            {
                barkObjs.Add(AddCone(tempRoot, "Trunk", barkMat, 0.08f, 0.12f, 0.8f, 5, new Vector3(0, 0.35f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "Foliage1", leafMat, 0.42f, 0.22f, 1.6f, 7, new Vector3(0, 1.35f, 0)).GetComponent<MeshFilter>());
                leafObjs.Add(AddCone(tempRoot, "Foliage2", leafMat, 0.03f, 0.42f, 2.9f, 7, new Vector3(0, 3.55f, 0)).GetComponent<MeshFilter>());
            }

            // Unity Terrain GPU Tree Instancer için tek 2-submesh (gövde + yaprak) kök mesh birleştirme!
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
            Object.DestroyImmediate(barkMesh);
            Object.DestroyImmediate(leafMesh);
            Object.DestroyImmediate(tempRoot);

            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = combined;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { barkMat, leafMat };

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Mesh CombineGroup(List<MeshFilter> filters)
        {
            var cis = new CombineInstance[filters.Count];
            for (int i = 0; i < filters.Count; i++)
            {
                cis[i] = new CombineInstance
                {
                    mesh = filters[i].sharedMesh,
                    transform = filters[i].transform.localToWorldMatrix,
                };
            }
            var m = new Mesh();
            m.CombineMeshes(cis, true, true);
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
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hh = h * 0.5f;

            for (int i = 0; i <= segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                verts.Add(new Vector3(cs * rBot, -hh, sn * rBot));
                verts.Add(new Vector3(cs * rTop,  hh, sn * rTop));
                uvs.Add(new Vector2((float)i / segs, 0f));
                uvs.Add(new Vector2((float)i / segs, 1f));
            }
            for (int i = 0; i < segs; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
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

        // ---- Dalgalanan Sancak Mesh'i ----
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
            {
                for (int x = 0; x <= nx; x++)
                {
                    int i = y * (nx + 1) + x;
                    float u = (float)x / nx, v = (float)y / ny;
                    verts[i] = new Vector3(u * 3.6f, (v - 0.5f) * 2.1f, 0f);
                    uvs[i] = new Vector2(u, v);
                }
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
                new Vector3(0.18f * scale, poleH * 0.5f, 0.18f * scale), goldMat);
            AddPart(PrimitiveType.Sphere, "FlagFinial", parent, pos + Vector3.up * (poleH + 0.15f * scale),
                Vector3.one * (0.36f * scale), goldMat);
            var cloth = new GameObject("FlagCloth");
            cloth.transform.SetParent(parent, false);
            cloth.transform.localPosition = pos + Vector3.up * (poleH - 1.1f * scale);
            cloth.transform.localScale = Vector3.one * scale;
            cloth.AddComponent<MeshFilter>().sharedMesh = GetOrCreateBannerMesh();
            var mr = cloth.AddComponent<MeshRenderer>();
            mr.sharedMaterial = bannerMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ============================================================
        //  2) DETAYLI ŞEHİR MİMARİSİ
        // ============================================================
        public static void PopulateCityArchitecture(CityDefinition c, Transform slot, ArchMaterials m)
        {
            Color fCol = CampaignData.Factions.TryGetValue(c.factionId, out var f) ? f.color : Color.gray;
            Material bannerMat = c.factionId switch
            {
                "osmanli" => m.ottomanBanner,
                "bizans"  => m.byzBanner,
                "ceneviz" => m.genoaBanner,
                "rodos"   => m.knightsBanner,
                "venedik" => m.veniceBanner,
                "karaman" => m.karamanBanner,
                "sirp"    => m.serbiaBanner,
                _         => MakeMat($"BannerWave_{c.factionId}", fCol, 0.1f, 0f, null, null, Shader.Find("Fetih/WavingBanner"))
            };

            // Sadece surlu şehirlerin İÇ avlu zemini (surların dışına taşmaz — düğün pastası görünümü YOK!)
            bool hasOuterWall = (c.id == "konstantiniyye" || c.id == "galata" || c.id == "rodos" ||
                                (c.factionId != "osmanli" && c.factionId != "karaman" && c.id != "atina"));
            float wallR = c.id == "konstantiniyye" ? 10.6f : (c.id == "galata" ? 7.2f : (c.id == "rodos" ? 8.8f : 7.6f));
            if (hasOuterWall)
                AddCone(slot.gameObject, "InnerCourtyard", m.stoneDark, wallR - 0.45f, wallR - 0.15f, 2.8f, 14, new Vector3(0f, -1.35f, 0f));

            var rng = new System.Random(c.id.GetHashCode() ^ 1453);

            if (c.id == "konstantiniyye")
            {
                BuildKonstantiniyye(slot, m, bannerMat, rng);
            }
            else if (c.id == "edirne")
            {
                BuildEdirne(slot, m, bannerMat, rng);
            }
            else if (c.id == "galata")
            {
                BuildGalata(slot, m, bannerMat, rng);
            }
            else if (c.id == "bursa")
            {
                BuildBursa(slot, m, bannerMat, rng);
            }
            else if (c.id == "atina")
            {
                BuildAthens(slot, m, bannerMat, rng);
            }
            else if (c.id == "rodos")
            {
                BuildRhodes(slot, m, bannerMat, rng);
            }
            else if (c.factionId == "osmanli" || c.factionId == "karaman")
            {
                BuildOttomanTown(slot, m, bannerMat, c.tier != CityTier.Town, rng);
            }
            else
            {
                BuildFortressTown(slot, m, bannerMat, c.factionId == "bizans" || c.factionId == "sirp", rng);
            }

            if (c.isPort)
            {
                AddPortPier(slot, hasOuterWall ? wallR : 7.5f, m);
            }
        }

        private static void AddPortPier(Transform p, float dist, ArchMaterials m)
        {
            var pier = new GameObject("HarborPier").transform;
            pier.SetParent(p, false);
            pier.localPosition = new Vector3(0f, -0.35f, -dist);
            AddPart(PrimitiveType.Cube, "Deck", pier, new Vector3(0, 0.35f, -2.5f), new Vector3(2.2f, 0.25f, 5.2f), m.wood);
            for (int i = 0; i < 4; i++)
            {
                AddPart(PrimitiveType.Cylinder, "PostL", pier, new Vector3(-0.9f, -0.4f, -0.6f - i * 1.4f), new Vector3(0.22f, 0.9f, 0.22f), m.wood);
                AddPart(PrimitiveType.Cylinder, "PostR", pier, new Vector3( 0.9f, -0.4f, -0.6f - i * 1.4f), new Vector3(0.22f, 0.9f, 0.22f), m.wood);
            }
        }

        private static void BuildKonstantiniyye(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Üç katlı Theodosius surları (Tarihi Yarımada'ya birebir oturan ölçek!)
            BuildWallRing(p, 10.6f, 2.7f, 16, m.byzWall, m.stoneDark, true);
            BuildWallRing(p, 8.8f,  3.8f, 14, m.byzWall, m.byzWall, false);
            // Altın Kapı (mermer)
            AddPart(PrimitiveType.Cube, "GoldenGate", p, new Vector3(-9.8f, 2.3f, -2.4f), new Vector3(2.0f, 4.6f, 2.6f), m.marble);
            AddPart(PrimitiveType.Cube, "GoldenGateTrim", p, new Vector3(-9.8f, 4.75f, -2.4f), new Vector3(2.2f, 0.32f, 2.8f), m.gold);

            // AYASOFYA (Büyük merkezi kubbe, yarım kubbeler, payandalar, altın haç)
            var hs = new GameObject("HagiaSophia").transform;
            hs.SetParent(p, false);
            hs.localPosition = new Vector3(3.1f, 0f, 1.0f);
            AddPart(PrimitiveType.Cube, "Nave", hs, new Vector3(0, 1.9f, 0), new Vector3(5.8f, 4.2f, 5.0f), m.hagiaBrick);
            AddPart(PrimitiveType.Cylinder, "Drum", hs, new Vector3(0, 4.35f, 0), new Vector3(3.9f, 0.8f, 3.9f), m.hagiaBrick);
            AddPart(PrimitiveType.Sphere, "GreatDome", hs, new Vector3(0, 5.0f, 0), new Vector3(4.0f, 2.5f, 4.0f), m.leadDome);
            AddPart(PrimitiveType.Sphere, "HalfDomeE", hs, new Vector3(2.2f, 3.7f, 0), new Vector3(2.9f, 2.1f, 3.3f), m.leadDome);
            AddPart(PrimitiveType.Sphere, "HalfDomeW", hs, new Vector3(-2.2f, 3.7f, 0), new Vector3(2.9f, 2.1f, 3.3f), m.leadDome);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                AddPart(PrimitiveType.Cube, "Buttress", hs, new Vector3(sx * 1.9f, 2.4f, sz * 2.4f), new Vector3(1.1f, 4.8f, 0.9f), m.hagiaBrick);
            AddPart(PrimitiveType.Cube, "CrossV", hs, new Vector3(0, 6.75f, 0), new Vector3(0.16f, 1.0f, 0.16f), m.gold);
            AddPart(PrimitiveType.Cube, "CrossH", hs, new Vector3(0, 7.0f, 0), new Vector3(0.6f, 0.16f, 0.16f), m.gold);

            // Hipodrom ve Dikilitaş
            AddPart(PrimitiveType.Cube, "Hippodrome", p, new Vector3(1.1f, 0.45f, -3.9f), new Vector3(6.2f, 0.9f, 2.1f), m.stoneDark);
            AddCone(p.gameObject, "Obelisk", m.marble, 0.07f, 0.32f, 2.9f, 4, new Vector3(1.1f, 2.2f, -3.9f));

            // Valens Su Kemeri
            for (int i = 0; i < 6; i++)
                AddPart(PrimitiveType.Cube, "AqueductPier", p, new Vector3(-6.2f + i * 1.15f, 1.3f, 2.2f), new Vector3(0.38f, 2.8f, 0.6f), m.byzWall);
            AddPart(PrimitiveType.Cube, "AqueductTop", p, new Vector3(-3.3f, 2.75f, 2.2f), new Vector3(6.8f, 0.5f, 0.65f), m.byzWall);

            ScatterHouses(p, 32, 7.8f, m.plaster, m.roofTile, rng, new[] { new Vector3(3.1f, 0, 1.0f), new Vector3(1.1f, 0, -3.9f) }, 3.8f);
            AddWavingBanner(p, new Vector3(-8.8f, 4.0f, 0f), 6.2f, 1.15f, banner, m.gold);
            AddWavingBanner(p, new Vector3(3.1f, 5.8f, 1.0f), 5.0f, 1.0f, banner, m.gold);
        }

        private static void BuildEdirne(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Üç Şerefeli Cami (büyük kubbe + 4 uzun minare + avlu)
            BuildMosque(p, new Vector3(0.5f, 0f, 0.5f), 1.45f, 4, m);
            // Eski Cami (çok kubbeli)
            for (int ix = -1; ix <= 1; ix++) for (int iz = -1; iz <= 1; iz++)
                AddPart(PrimitiveType.Sphere, "OldDome", p, new Vector3(-6.2f + ix * 1.35f, 2.3f, -2.5f + iz * 1.35f), new Vector3(1.3f, 1.1f, 1.3f), m.leadDome);
            AddPart(PrimitiveType.Cube, "OldMosqueBase", p, new Vector3(-6.2f, 1.15f, -2.5f), new Vector3(4.4f, 2.3f, 4.4f), m.ashlar);
            // Edirne Sarayı + Adalet Kasrı
            AddPart(PrimitiveType.Cube, "Palace", p, new Vector3(6.8f, 1.3f, 4.2f), new Vector3(4.6f, 2.6f, 3.2f), m.plaster);
            AddCone(p.gameObject, "AdaletTower", m.ashlar, 0.7f, 0.9f, 5.8f, 8, new Vector3(8.5f, 2.9f, 5.2f));
            AddCone(p.gameObject, "AdaletSpire", m.leadDome, 0.04f, 0.85f, 2.2f, 8, new Vector3(8.5f, 6.9f, 5.2f));

            ScatterHouses(p, 30, 11.2f, m.plaster, m.roofTile, rng, new[] { new Vector3(0.5f, 0, 0.5f), new Vector3(-6.2f, 0, -2.5f), new Vector3(6.8f, 0, 4.2f) }, 3.8f);
            AddWavingBanner(p, new Vector3(6.8f, 2.8f, 4.2f), 8.0f, 1.45f, banner, m.gold);
        }

        private static void BuildGalata(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildWallRing(p, 7.2f, 2.6f, 10, m.stoneDark, m.stoneDark, false);
            // İkonik Galata Kulesi
            AddCone(p.gameObject, "GalataTower", m.stoneDark, 1.25f, 1.55f, 8.8f, 14, new Vector3(0, 4.4f, 0));
            AddCone(p.gameObject, "GalataRoof", m.leadDome, 0.06f, 1.48f, 3.2f, 14, new Vector3(0, 10.4f, 0));
            ScatterHouses(p, 16, 5.8f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 2.4f);
            AddWavingBanner(p, new Vector3(0, 11.8f, 0), 4.5f, 0.95f, banner, m.gold);
        }

        private static void BuildBursa(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Ulu Cami (12 kubbeli)
            AddPart(PrimitiveType.Cube, "UluCamiBase", p, new Vector3(-1.5f, 1.3f, 0f), new Vector3(6.2f, 2.6f, 4.6f), m.ashlar);
            for (int ix = 0; ix < 4; ix++) for (int iz = 0; iz < 3; iz++)
                AddPart(PrimitiveType.Sphere, "UluDome", p, new Vector3(-3.6f + ix * 1.4f, 2.6f, -1.4f + iz * 1.4f), new Vector3(1.3f, 1.0f, 1.3f), m.leadDome);
            AddMinaret(p, new Vector3(1.9f, 0f, 2.1f), 7.5f, m);
            AddMinaret(p, new Vector3(-4.9f, 0f, 2.1f), 7.5f, m);
            // Yeşil Türbe (turkuaz sekizgen kubbe!)
            AddCone(p.gameObject, "YesilTurbe", m.turquoise, 1.45f, 1.55f, 2.6f, 8, new Vector3(4.8f, 1.3f, 2.4f));
            AddPart(PrimitiveType.Sphere, "YesilDome", p, new Vector3(4.8f, 2.7f, 2.4f), new Vector3(2.8f, 2.2f, 2.8f), m.turquoise);

            ScatterHouses(p, 22, 9.5f, m.plaster, m.roofTile, rng, new[] { new Vector3(-1.5f, 0, 0), new Vector3(4.8f, 0, 2.4f) }, 3.4f);
            AddWavingBanner(p, new Vector3(0f, 3.0f, 0f), 6.5f, 1.15f, banner, m.gold);
        }

        private static void BuildAthens(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            // Akropolis kayalığı + Parthenon tapınak silüeti
            AddCone(p.gameObject, "AcropolisRock", m.stoneDark, 4.8f, 6.4f, 3.0f, 10, new Vector3(0, 1.5f, 0));
            AddPart(PrimitiveType.Cube, "ParthenonBase", p, new Vector3(0, 3.25f, 0), new Vector3(5.6f, 0.5f, 3.2f), m.marble);
            for (int i = 0; i < 6; i++)
            {
                AddPart(PrimitiveType.Cylinder, "ColN", p, new Vector3(-2.3f + i * 0.92f, 4.6f, 1.3f), new Vector3(0.24f, 1.1f, 0.24f), m.marble);
                AddPart(PrimitiveType.Cylinder, "ColS", p, new Vector3(-2.3f + i * 0.92f, 4.6f, -1.3f), new Vector3(0.24f, 1.1f, 0.24f), m.marble);
            }
            AddPart(PrimitiveType.Cube, "ParthenonRoof", p, new Vector3(0, 5.85f, 0), new Vector3(5.8f, 0.45f, 3.3f), m.marble);
            ScatterHouses(p, 18, 9.8f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 6.2f);
            AddWavingBanner(p, new Vector3(0, 6.0f, 0), 5.5f, 1.05f, banner, m.gold);
        }

        private static void BuildRhodes(Transform p, ArchMaterials m, Material banner, System.Random rng)
        {
            BuildWallRing(p, 8.8f, 3.6f, 12, m.stoneDark, m.stoneDark, true);
            AddPart(PrimitiveType.Cube, "GrandMasterPalace", p, new Vector3(0, 2.6f, 0), new Vector3(4.6f, 5.2f, 4.2f), m.stoneDark);
            ScatterHouses(p, 16, 7.2f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 3.0f);
            AddWavingBanner(p, new Vector3(0, 5.2f, 0), 6.0f, 1.15f, banner, m.gold);
        }

        private static void BuildOttomanTown(Transform p, ArchMaterials m, Material banner, bool large, System.Random rng)
        {
            BuildMosque(p, Vector3.zero, large ? 1.1f : 0.85f, large ? 2 : 1, m);
            ScatterHouses(p, large ? 20 : 14, large ? 8.6f : 7.0f, m.plaster, m.roofTile, rng, new[] { Vector3.zero }, 3.0f);
            AddWavingBanner(p, new Vector3(2.8f, 0f, -2.5f), 7.5f, 1.05f, banner, m.gold);
        }

        private static void BuildFortressTown(Transform p, ArchMaterials m, Material banner, bool orthodox, System.Random rng)
        {
            BuildWallRing(p, 7.6f, 2.8f, 10, orthodox ? m.byzWall : m.stoneDark, m.stoneDark, !orthodox);
            AddPart(PrimitiveType.Cube, "Keep", p, new Vector3(-1.4f, 2.4f, -1.0f), new Vector3(3.0f, 4.8f, 3.0f), m.stoneDark);
            AddPart(PrimitiveType.Cube, "Church", p, new Vector3(1.8f, 1.4f, 1.0f), new Vector3(2.6f, 2.8f, 3.6f), orthodox ? m.byzWall : m.ashlar);
            if (orthodox)
                AddPart(PrimitiveType.Sphere, "ChurchDome", p, new Vector3(1.8f, 3.0f, 1.0f), new Vector3(2.1f, 1.8f, 2.1f), m.roofTile);
            else
                AddCone(p.gameObject, "BellSpire", m.roofTile, 0.05f, 0.9f, 3.0f, 4, new Vector3(1.8f, 4.3f, 2.4f));
            ScatterHouses(p, 14, 6.2f, m.plaster, m.roofTile, rng, new[] { new Vector3(-1.4f, 0, -1f), new Vector3(1.8f, 0, 1f) }, 2.4f);
            AddWavingBanner(p, new Vector3(-1.4f, 4.8f, -1.0f), 5.5f, 1.05f, banner, m.gold);
        }

        private static void BuildMosque(Transform p, Vector3 pos, float s, int minarets, ArchMaterials m)
        {
            var g = new GameObject("Mosque").transform;
            g.SetParent(p, false);
            g.localPosition = pos;
            AddPart(PrimitiveType.Cube, "Hall", g, new Vector3(0, 1.4f * s, 0), new Vector3(4.2f * s, 2.8f * s, 4.2f * s), m.ashlar);
            AddPart(PrimitiveType.Sphere, "MainDome", g, new Vector3(0, 2.9f * s, 0), new Vector3(3.6f * s, 2.5f * s, 3.6f * s), m.leadDome);
            AddPart(PrimitiveType.Sphere, "Alem", g, new Vector3(0, 4.3f * s, 0), Vector3.one * (0.35f * s), m.gold);
            Vector3[] mpos = {
                new Vector3(2.4f * s, 0, 2.4f * s), new Vector3(-2.4f * s, 0, 2.4f * s),
                new Vector3(2.4f * s, 0, -2.4f * s), new Vector3(-2.4f * s, 0, -2.4f * s),
            };
            for (int i = 0; i < Mathf.Min(minarets, 4); i++)
                AddMinaret(g, mpos[i], (i < 2 ? 7.6f : 6.5f) * s, m);
        }

        private static void AddMinaret(Transform p, Vector3 pos, float h, ArchMaterials m)
        {
            AddCone(p.gameObject, "MinaretShaft", m.ashlar, 0.24f, 0.34f, h * 0.78f, 8, pos + Vector3.up * (h * 0.39f));
            AddCone(p.gameObject, "Serefe", m.marble, 0.48f, 0.32f, 0.25f, 8, pos + Vector3.up * (h * 0.65f));
            AddCone(p.gameObject, "MinaretCap", m.leadDome, 0.03f, 0.28f, h * 0.24f, 8, pos + Vector3.up * (h * 0.90f));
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
                var seg = AddPart(PrimitiveType.Cube, "WallSeg", p, mid + Vector3.up * (h * 0.5f - 1.5f), new Vector3(len + 0.55f, h + 3.0f, 0.95f), wallMat);
                seg.transform.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(p1.z - p0.z, p1.x - p0.x) * Mathf.Rad2Deg, 0f);

                AddCone(p.gameObject, "WallTower", towerMat, 0.85f, 1.05f, h * 1.45f + 3.0f, 8, p0 + Vector3.up * (h * 0.72f - 1.5f));
                if (pointedRoofs)
                    AddCone(p.gameObject, "TowerRoof", wallMat, 0.05f, 1.0f, h * 0.55f, 8, p0 + Vector3.up * (h * 1.72f));
            }
        }

        private static void ScatterHouses(Transform p, int count, float maxR, Material wallMat, Material roofMat, System.Random rng, Vector3[] avoid, float avoidR)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 1.8f + Mathf.Sqrt((float)rng.NextDouble()) * (maxR - 1.8f);
                Vector3 pos = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                bool bad = false;
                foreach (var av in avoid) if (Vector3.Distance(pos, av) < avoidR) { bad = true; break; }
                if (bad) continue;

                float w = 1.0f + (float)rng.NextDouble() * 0.9f;
                float d = 0.9f + (float)rng.NextDouble() * 0.8f;
                float hh = 0.9f + (float)rng.NextDouble() * 0.9f;
                float ry = (float)(rng.NextDouble() * 180.0);
                var box = AddPart(PrimitiveType.Cube, "House", p, pos + Vector3.up * (hh * 0.5f - 0.45f), new Vector3(w, hh + 0.9f, d), wallMat);
                box.transform.localRotation = Quaternion.Euler(0f, ry, 0f);
                var roof = AddCone(p.gameObject, "Roof", roofMat, 0.05f, Mathf.Max(w, d) * 0.78f, 0.75f, 4, pos + Vector3.up * (hh + 0.36f));
                roof.transform.localRotation = Quaternion.Euler(0f, ry + 45f, 0f);
            }
        }

        // ============================================================
        //  3) BOĞAZ HİSARLARI, KÖPRÜ, KADIRGA & ATLI SULTAN MURAD
        // ============================================================
        public static GameObject CreateBosphorusFortress(string name, bool isRumeli, ArchMaterials m)
        {
            var go = new GameObject(name);
            BuildWallRing(go.transform, isRumeli ? 5.2f : 3.4f, isRumeli ? 2.6f : 2.0f, 6, m.stoneDark, m.ashlar, true);
            if (isRumeli)
            {
                // 3 büyük kule (Saruca, Halil, Zağanos Paşa Kuleleri)
                AddCone(go, "Tower1", m.ashlar, 1.2f, 1.35f, 6.2f, 12, new Vector3(0, 3.1f, 4.5f));
                AddCone(go, "Cap1", m.leadDome, 0.05f, 1.35f, 2.2f, 12, new Vector3(0, 7.3f, 4.5f));
                AddCone(go, "Tower2", m.ashlar, 1.25f, 1.4f, 6.8f, 12, new Vector3(4.2f, 3.4f, -2.4f));
                AddCone(go, "Cap2", m.leadDome, 0.05f, 1.4f, 2.4f, 12, new Vector3(4.2f, 8.0f, -2.4f));
                AddCone(go, "Tower3", m.ashlar, 1.1f, 1.25f, 5.8f, 12, new Vector3(-4.0f, 2.9f, -2.4f));
                AddCone(go, "Cap3", m.leadDome, 0.05f, 1.25f, 2.0f, 12, new Vector3(-4.0f, 6.8f, -2.4f));
            }
            else
            {
                AddPart(PrimitiveType.Cube, "AnadoluKeep", go.transform, new Vector3(0, 2.6f, 0), new Vector3(2.8f, 5.2f, 2.8f), m.ashlar);
            }
            AddWavingBanner(go.transform, new Vector3(0, isRumeli ? 7.5f : 5.2f, 0), 4.5f, 0.9f, m.ottomanBanner, m.gold);
            return go;
        }

        public static GameObject CreateOttomanGalley(string name, ArchMaterials m)
        {
            var go = new GameObject(name);
            AddPart(PrimitiveType.Cube, "Hull", go.transform, new Vector3(0, 0.55f, 0), new Vector3(1.8f, 0.9f, 6.4f), m.wood);
            var prow = AddCone(go, "Prow", m.wood, 0.05f, 0.95f, 2.4f, 4, new Vector3(0, 0.65f, 4.2f));
            prow.transform.localRotation = Quaternion.Euler(90f, 45f, 0f);
            AddPart(PrimitiveType.Cylinder, "Mast", go.transform, new Vector3(0, 3.2f, 0.2f), new Vector3(0.16f, 3.0f, 0.16f), m.wood);
            // Üçgen Latin yelkeni
            var sail = AddPart(PrimitiveType.Cube, "Sail", go.transform, new Vector3(0, 3.6f, 0.5f), new Vector3(3.4f, 2.6f, 0.08f), m.sail);
            sail.transform.localRotation = Quaternion.Euler(8f, 18f, 6f);
            AddWavingBanner(go.transform, new Vector3(0, 6.1f, 0.2f), 1.4f, 0.45f, m.ottomanBanner, m.gold);
            return go;
        }

        public static GameObject CreateStoneBridge(string name, Vector3 pos, float yaw, float length, ArchMaterials m)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            AddPart(PrimitiveType.Cube, "Deck", go.transform, new Vector3(0, 1.4f, 0), new Vector3(2.8f, 0.45f, length), m.ashlar);
            AddPart(PrimitiveType.Cube, "ParapetL", go.transform, new Vector3(-1.3f, 1.9f, 0), new Vector3(0.24f, 0.65f, length), m.stoneDark);
            AddPart(PrimitiveType.Cube, "ParapetR", go.transform, new Vector3(1.3f, 1.9f, 0), new Vector3(0.24f, 0.65f, length), m.stoneDark);
            for (int i = -2; i <= 2; i++)
                AddPart(PrimitiveType.Cube, "Pier", go.transform, new Vector3(0, 0.6f, i * (length * 0.22f)), new Vector3(3.0f, 1.6f, 0.9f), m.stoneDark);
            return go;
        }

        public static void BuildSultanMuradWarband(Transform visualRoot, ArchMaterials m)
        {
            // Sultan II. Murad (beyaz küheylan üzerinde, kırmızı-altın kaftan, beyaz kavuk, sorguç, dalgalanan hilalli sancak!)
            BuildMountedRider(visualRoot, Vector3.zero, 1.18f, m.horseWhite, m.kaftanRed, m.turban, m.gold, m.iron, true, m.ottomanBanner);
            // 2 Sipahi / Yeniçeri atlı muhafız
            BuildMountedRider(visualRoot, new Vector3(-3.2f, 0f, -3.4f), 0.92f, m.horseBrown, m.kaftanTeal, m.turban, m.gold, m.iron, false, null);
            BuildMountedRider(visualRoot, new Vector3( 3.2f, 0f, -3.4f), 0.92f, m.horseBrown, m.kaftanRed,  m.turban, m.gold, m.iron, false, null);
        }

        private static void BuildMountedRider(Transform parent, Vector3 offset, float s, Material horseMat, Material kaftanMat, Material turbanMat, Material goldMat, Material ironMat, bool hasBanner, Material bannerMat)
        {
            var g = new GameObject("Rider").transform;
            g.SetParent(parent, false);
            g.localPosition = offset;
            g.localScale = Vector3.one * s;

            // At gövdesi, boynu, başı, 4 bacağı, kuyruğu ve kırmızı eyer örtüsü
            var body = AddPart(PrimitiveType.Capsule, "HorseBody", g, new Vector3(0, 1.85f, 0), new Vector3(1.05f, 1.55f, 1.05f), horseMat);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart(PrimitiveType.Cube, "Caparison", g, new Vector3(0, 1.75f, -0.1f), new Vector3(1.18f, 0.9f, 1.6f), kaftanMat);
            var neck = AddPart(PrimitiveType.Capsule, "HorseNeck", g, new Vector3(0, 2.7f, 1.15f), new Vector3(0.55f, 0.95f, 0.55f), horseMat);
            neck.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            var head = AddPart(PrimitiveType.Cube, "HorseHead", g, new Vector3(0, 3.25f, 1.75f), new Vector3(0.42f, 0.48f, 0.95f), horseMat);
            head.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            foreach (var lp in new[] { new Vector3(-0.36f, 0.85f, 0.85f), new Vector3(0.36f, 0.85f, 0.85f), new Vector3(-0.36f, 0.85f, -0.95f), new Vector3(0.36f, 0.85f, -0.95f) })
                AddPart(PrimitiveType.Cylinder, "Leg", g, lp, new Vector3(0.22f, 0.85f, 0.22f), horseMat);

            // Süvari (kaftan, baş, kavuk, altın sorguç, kılıç)
            AddPart(PrimitiveType.Capsule, "Torso", g, new Vector3(0, 3.35f, -0.1f), new Vector3(0.95f, 1.05f, 0.95f), kaftanMat);
            AddPart(PrimitiveType.Sphere, "Kavuk", g, new Vector3(0, 4.75f, -0.1f), new Vector3(0.92f, 0.86f, 0.92f), turbanMat);
            AddPart(PrimitiveType.Sphere, "Sorguc", g, new Vector3(0, 5.25f, 0.28f), new Vector3(0.22f, 0.38f, 0.16f), goldMat);
            var sword = AddPart(PrimitiveType.Cube, "Kilic", g, new Vector3(-0.65f, 2.95f, 0.3f), new Vector3(0.10f, 0.14f, 1.75f), ironMat);
            sword.transform.localRotation = Quaternion.Euler(18f, -10f, 0f);

            if (hasBanner && bannerMat != null)
            {
                AddWavingBanner(g, new Vector3(0.95f, 2.2f, -0.6f), 6.2f, 0.95f, bannerMat, goldMat);
            }
            else
            {
                // Mızrak
                var lance = AddPart(PrimitiveType.Cylinder, "Lance", g, new Vector3(0.65f, 4.0f, 0.4f), new Vector3(0.08f, 2.4f, 0.08f), ironMat);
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
            m.vertices = new[]
            {
                new Vector3(0f, 0f,  0.55f),  // 0 beak
                new Vector3(0f, 0f, -0.50f),  // 1 tail
                new Vector3(-1.35f, 0.28f, -0.15f), // 2 left wingtip
                new Vector3( 1.35f, 0.28f, -0.15f), // 3 right wingtip
                new Vector3(-0.45f, 0.14f,  0.12f), // 4 left mid
                new Vector3( 0.45f, 0.14f,  0.12f), // 5 right mid
            };
            m.triangles = new[] { 0,4,1, 4,2,1, 0,1,5, 5,1,3, 0,1,4, 4,1,2, 0,5,1, 5,3,1 };
            m.RecalculateNormals();
            m.RecalculateBounds();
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
