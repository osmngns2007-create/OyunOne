using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Fetih.Campaign;

namespace Fetih.EditorTools
{
    /// <summary>
    /// Tek tıkla AAA kalitede Unity 6 URP Sefer Haritası (Bannerlord tarzı) kurar:
    /// - Gerçek URP Pipeline (HDR, MSAA 4x, 4-Cascade Soft Shadow) + ACES/Bloom Post-Processing
    /// - Hidrolik erozyonlu 2049x2049 16-bit RAW arazi + 8 katmanlı PBR zemin + 1024x1024 splatmap
    /// - 20.000+ GPU-Instanced 3D ağaç (Çam, Meşe, Zeytin, Servi)
    /// - Normal haritalı gerçekçi Akdeniz/Marmara/Karadeniz su shader'ı + 12 akan 3D nehir + 5 göl
    /// - 18 detaylı mimari şehir, Boğaz hisarları, Haliç zinciri, taş köprüler, 12 Osmanlı kadırgası
    /// - Atlı Sultan II. Murad + 2 Sipahi muhafız + dalgalanan sancak + nal tozu + portreli Minimap HUD
    /// </summary>
    public static class FetihMapBuilder
    {
        private const string HeightmapRawPath = "Assets/MapData/heightmap.raw";
        private const string Splat0Path       = "Assets/MapData/splat0.png";
        private const string Splat1Path       = "Assets/MapData/splat1.png";
        private const string WaterDepthPath   = "Assets/MapData/water_depth.png";
        private const string TreeMaskPath     = "Assets/MapData/tree_mask.png";
        private const string MinimapPath      = "Assets/MapData/minimap.jpg";
        private const string WaterNormalPath  = "Assets/Textures/Water/water_normal.png";
        private const string WaterFoamPath    = "Assets/Textures/Water/water_foam.png";
        private const string CloudTexPath     = "Assets/Textures/Water/cloud_soft.png";

        private const string TerrainAssetPath = "Assets/MapData/FetihTerrain.asset";
        private const string WaterMatPath     = "Assets/MapData/FetihWaterMat.mat";
        private const string RiverMatPath     = "Assets/MapData/FetihRiverMat.mat";
        private const string LakeMatPath      = "Assets/MapData/FetihLakeMat.mat";
        private const string WaterMeshPath    = "Assets/MapData/WaterMesh.asset";
        private const string ScenePath        = "Assets/Scenes/CampaignMap.unity";

        // 12 gerçek nehir (1024x904 piksel koordinatları — hepsi denize/göle organik kıvrılarak kavuşur)
        private static readonly Vector2[][] RiversPx =
        {
            new[] { new Vector2(430,86), new Vector2(495,102), new Vector2(565,106), new Vector2(618,116), new Vector2(656,132), new Vector2(662,176), new Vector2(648,218), new Vector2(624,258), new Vector2(612,282) }, // Meriç -> Ege
            new[] { new Vector2(622,62), new Vector2(644,96), new Vector2(656,132) }, // Tunca -> Edirne
            new[] { new Vector2(528,166), new Vector2(594,152), new Vector2(656,132) }, // Arda -> Edirne
            new[] { new Vector2(370,82), new Vector2(392,148), new Vector2(404,212), new Vector2(422,262) }, // Struma -> Ege
            new[] { new Vector2(432,166), new Vector2(476,202), new Vector2(526,252) }, // Mesta -> Ege
            new[] { new Vector2(238,132), new Vector2(282,178), new Vector2(316,224), new Vector2(342,280) }, // Vardar -> Selanik
            new[] { new Vector2(258,372), new Vector2(298,394), new Vector2(334,382), new Vector2(370,346) }, // Peneios -> Ege
            new[] { new Vector2(894,458), new Vector2(816,476), new Vector2(748,486), new Vector2(674,488) }, // Gediz -> İzmir Körfezi
            new[] { new Vector2(922,580), new Vector2(834,584), new Vector2(756,590), new Vector2(680,598) }, // Büyük Menderes -> Ege
            new[] { new Vector2(796,418), new Vector2(806,354), new Vector2(816,306), new Vector2(818,268) }, // Susurluk -> Marmara
            new[] { new Vector2(992,296), new Vector2(966,264), new Vector2(968,218), new Vector2(968,180) }, // Sakarya -> Karadeniz
            new[] { new Vector2(182,184), new Vector2(150,124), new Vector2(108,102), new Vector2(64,112) },   // Drin -> Adriyatik
        };

        // 5 gerçek göl (cx, cy, rx, ry — 1024x904 piksel)
        private static readonly Vector4[] LakesPx =
        {
            new Vector4(184, 214, 8, 13),  // Ohri
            new Vector4(203, 224, 7, 9),   // Prespa
            new Vector4(908, 278, 13, 5),  // İznik
            new Vector4(830, 304, 9, 5),   // Ulubat
            new Vector4(774, 304, 9, 6),   // Manyas
        };

        // Köprülerin nehir merkezine tam dik oturması için akarsu örnekleri
        private static readonly List<(Vector3 pos, Vector3 dir)> RiverSamples = new();

        [MenuItem("Fetih/1. Sefer Haritasını Kur (Bannerlord Haritası)")]
        public static void BuildCampaignScene()
        {
            if (!File.Exists(HeightmapRawPath) || !File.Exists(Splat0Path))
            {
                Debug.LogError("[Fetih] Eksik harita verisi: heightmap.raw veya splat0.png bulunamadı.");
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("Eksik Harita Verisi",
                        "Assets/MapData/ altında heightmap.raw veya splat0.png bulunamadı.", "Tamam");
                return;
            }

            try
            {
                ShowProgress("Unity 6 URP & gölge ayarları kuruluyor...", 0.06f);
                EnsureURPPipeline();

                ShowProgress("8 PBR arazi dokusu ve su haritaları içe aktarılıyor...", 0.16f);
                ConfigureAllTextures();

                ShowProgress("2049x2049 erozyonlu 3D arazi ve 8 PBR katman oluşturuluyor...", 0.30f);
                TerrainData terrainData = CreateTerrainData();

                ShowProgress("3D ağaç prefabları ve 20.000+ orman yerleştiriliyor...", 0.48f);
                var archMats = FetihMeshGen.CreateMaterials();
                GameObject[] treePrefabs = FetihMeshGen.CreateTreePrefabs(archMats);
                PopulateTerrainTrees(terrainData, treePrefabs);

                ShowProgress("Sahne, URP post-processing, deniz, nehirler ve göller kuruluyor...", 0.64f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                Light sun = SetupLightingSkyAndPostProcessing();

                GameObject terrainGo = Terrain.CreateTerrainGameObject(terrainData);
                terrainGo.name = "FetihTerrain";
                terrainGo.transform.position = Vector3.zero;
                Terrain terrain = terrainGo.GetComponent<Terrain>();
                terrain.heightmapPixelError = 2.0f;
                terrain.basemapDistance = 1100f;
                terrain.drawInstanced = true;
                terrain.treeDistance = 960f;
                terrain.treeBillboardDistance = 2000f; // URP siyah billboard hatasını tamamen önler!
                terrain.treeCrossFadeLength = 0f;
                terrain.treeMaximumFullLODCount = 32000;
                Shader terrainSh = Shader.Find("Universal Render Pipeline/Terrain/Lit") ?? Shader.Find("Nature/Terrain/Standard");
                if (terrainSh != null)
                {
                    const string tMatPath = "Assets/MapData/FetihTerrainMat.mat";
                    Material tMat = AssetDatabase.LoadAssetAtPath<Material>(tMatPath);
                    if (tMat == null) { tMat = new Material(terrainSh); AssetDatabase.CreateAsset(tMat, tMatPath); }
                    else tMat.shader = terrainSh;
                    // Arazi yüzeyinde plastik parlaklığı tamamen kapat (mat doğal toprak, çimen ve kaya!)
                    if (tMat.HasProperty("_Smoothness")) tMat.SetFloat("_Smoothness", 0f);
                    if (tMat.HasProperty("_SpecularHighlights")) tMat.SetFloat("_SpecularHighlights", 0f);
                    tMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    EditorUtility.SetDirty(tMat);
                    terrain.materialTemplate = tMat;
                }

                CreateWaterSurface(archMats);
                CreateRiversAndLakes(terrain);

                ShowProgress("18 mimari şehir, Boğaz hisarları, köprüler ve donanma kuruluyor...", 0.80f);
                CreateCitiesAndLandmarks(terrain, archMats);
                Transform shipsRoot  = CreateOttomanFleet(archMats);
                Transform cloudsRoot = CreateAtmosphericClouds();
                Transform birdsRoot  = CreateSeagulls(archMats);

                ShowProgress("Atlı Sultan II. Murad birliği ve HUD bağlanıyor...", 0.92f);
                PlayerPartyController player = CreatePlayerParty(terrain, archMats);
                CampaignCamera cam = CreateCamera(terrain, player.transform);

                // Atmosfer yöneticisi
                var ambGo = new GameObject("MapAmbience");
                var amb = ambGo.AddComponent<MapAmbience>();
                amb.sunLight = sun;
                amb.cloudsRoot = cloudsRoot;
                amb.shipsRoot = shipsRoot;
                amb.birdsRoot = birdsRoot;
                amb.currentPreset = MapAmbience.TimePreset.GoldenHour;

                // Bannerlord portreli + Minimap'li HUD
                var hudGo = new GameObject("CampaignHUD");
                var hud = hudGo.AddComponent<CampaignHUD>();
                hud.player = player;
                hud.campaignCamera = cam;
                hud.ambience = amb;
                hud.terrain = terrain;
                hud.muradPortrait  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrations/portrait_murad.jpg");
                hud.mehmedPortrait = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrations/portrait_mehmed_child.jpg");
                hud.minimapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MinimapPath);

                Directory.CreateDirectory("Assets/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                if (!Application.isBatchMode) EditorUtility.ClearProgressBar();
                Debug.Log("[Fetih] AAA Sefer Haritası başarıyla kuruldu ve Assets/Scenes/CampaignMap.unity olarak kaydedildi!");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog(
                        "Fetih — AAA Sefer Haritası Hazır!",
                        "Kurulan sistemler:\n" +
                        "• Unity 6 URP (HDR + MSAA 4x + ACES Bloom Post-Processing)\n" +
                        "• Erozyonlu 2049x2049 arazi + 8 katmanlı PBR zemin\n" +
                        "• 20.000+ GPU-Instanced 3D ağaç (Çam, Meşe, Zeytin, Servi)\n" +
                        "• Normal haritalı deniz, 12 akan nehir, 5 göl, 12 Osmanlı kadırgası\n" +
                        "• 18 detaylı mimari şehir (Ayasofya, Theodosius surları, Edirne, Galata, Bursa, Atina, Rodos), Boğaz hisarları, taş köprüler\n" +
                        "• Atlı Sultan II. Murad birliği, portreli HUD ve etkileşimli Minimap!\n\n" +
                        "Üstten Play (▶) tuşuna basıp hemen gezebilirsin!",
                        "Harika!"
                    );
                }
            }
            catch (System.Exception ex)
            {
                if (!Application.isBatchMode) EditorUtility.ClearProgressBar();
                Debug.LogException(ex);
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("Kurulum Hatası", ex.Message, "Tamam");
            }
        }

        private static void ShowProgress(string msg, float p)
        {
            if (Application.isBatchMode) Debug.Log($"[FetihMapBuilder {(int)(p * 100)}%] {msg}");
            else EditorUtility.DisplayProgressBar("Fetih AAA Harita Kurucu", msg, p);
        }

        // ============================================================
        //  1) GERÇEK UNITY 6 URP PIPELINE KURULUMU
        // ============================================================
        private static void EnsureURPPipeline()
        {
            const string dir = "Assets/Settings";
            const string rpPath = dir + "/FetihURP.asset";
            const string rendPath = dir + "/FetihURPRenderer.asset";
            Directory.CreateDirectory(dir);

            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (rp == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendPath);
                }
                rp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(rp, rpPath);
            }

            rp.supportsHDR = true;
            rp.msaaSampleCount = 4;
            rp.shadowDistance = 520f;
            rp.shadowCascadeCount = 4;
            rp.supportsCameraDepthTexture = true;
            rp.supportsCameraOpaqueTexture = true;
            EditorUtility.SetDirty(rp);

            GraphicsSettings.defaultRenderPipeline = rp;
            int prevQ = QualitySettings.GetQualityLevel();
            for (int q = 0; q < QualitySettings.names.Length; q++)
            {
                QualitySettings.SetQualityLevel(q, false);
                QualitySettings.renderPipeline = rp;
            }
            QualitySettings.SetQualityLevel(prevQ, true);
            AssetDatabase.SaveAssets();
        }

        // ============================================================
        //  2) TÜM DOKULARI DOĞRU AYARLARLA İÇE AKTAR
        // ============================================================
        private static void ConfigureAllTextures()
        {
            string[] layers = { "grass", "farm", "forest", "steppe", "rock", "snow", "sand", "road" };
            foreach (var l in layers)
            {
                SetTex($"Assets/Textures/Terrain/{l}_albedo.jpg", TextureImporterType.Default, true, TextureWrapMode.Repeat, 512, false, false);
                SetTex($"Assets/Textures/Terrain/{l}_normal.png", TextureImporterType.NormalMap, false, TextureWrapMode.Repeat, 512, false, false);
            }
            SetTex(WaterNormalPath, TextureImporterType.NormalMap, false, TextureWrapMode.Repeat, 512, false, false);
            SetTex(WaterFoamPath,   TextureImporterType.Default,   false, TextureWrapMode.Repeat, 512, false, false);
            SetTex(CloudTexPath,    TextureImporterType.Default,   true,  TextureWrapMode.Clamp,  512, false, false);

            SetTex(Splat0Path,     TextureImporterType.Default, false, TextureWrapMode.Clamp, 1024, true, true);
            SetTex(Splat1Path,     TextureImporterType.Default, false, TextureWrapMode.Clamp, 1024, true, true);
            SetTex(WaterDepthPath, TextureImporterType.Default, false, TextureWrapMode.Clamp, 1024, true, true);
            SetTex(TreeMaskPath,   TextureImporterType.Default, false, TextureWrapMode.Clamp, 1024, true, true);
            SetTex(MinimapPath,    TextureImporterType.Default, true,  TextureWrapMode.Clamp, 1024, false, false);

            SetTex("Assets/Textures/Arch/arch_byz_wall.jpg",   TextureImporterType.Default, true, TextureWrapMode.Repeat, 256, false, false);
            SetTex("Assets/Textures/Arch/arch_ashlar.jpg",     TextureImporterType.Default, true, TextureWrapMode.Repeat, 256, false, false);
            SetTex("Assets/Textures/Arch/arch_roof.jpg",       TextureImporterType.Default, true, TextureWrapMode.Repeat, 256, false, false);
            SetTex("Assets/Textures/Arch/tree_foliage.jpg",    TextureImporterType.Default, true, TextureWrapMode.Repeat, 256, false, false);
            SetTex("Assets/Textures/Arch/banner_ottoman.png",  TextureImporterType.Default, true, TextureWrapMode.Clamp,  256, false, false);
            SetTex("Assets/Textures/Arch/banner_byzantine.png",TextureImporterType.Default, true, TextureWrapMode.Clamp,  256, false, false);
            SetTex("Assets/Textures/Arch/banner_genoa.png",    TextureImporterType.Default, true, TextureWrapMode.Clamp,  256, false, false);
            SetTex("Assets/Textures/Arch/banner_knights.png",  TextureImporterType.Default, true, TextureWrapMode.Clamp,  256, false, false);
            SetTex("Assets/Textures/Arch/banner_venice.png",   TextureImporterType.Default, true, TextureWrapMode.Clamp,  256, false, false);
            SetTex("Assets/Textures/Arch/banner_karaman.png",  TextureImporterType.Default, true, TextureWrapMode.Clamp,  256, false, false);
            SetTex("Assets/Textures/Arch/banner_serbia.png",   TextureImporterType.Default, true, TextureWrapMode.Clamp,  256, false, false);
        }

        private static void SetTex(string path, TextureImporterType type, bool srgb, TextureWrapMode wrap, int maxSize, bool readable, bool uncompressed)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return;
            ti.textureType = type;
            ti.sRGBTexture = srgb;
            ti.wrapMode = wrap;
            ti.maxTextureSize = maxSize;
            ti.isReadable = readable;
            ti.anisoLevel = uncompressed ? 1 : 8;
            ti.mipmapEnabled = !uncompressed;
            ti.textureCompression = uncompressed ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        // ============================================================
        //  3) 2049x2049 16-BIT ARAZİ + 8 PBR KATMAN + 1024 SPLATMAP
        // ============================================================
        private static TerrainData CreateTerrainData()
        {
            const int res = 2049;
            byte[] raw = File.ReadAllBytes(HeightmapRawPath);
            float[,] heights = new float[res, res];
            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                int o = (y * res + x) * 2;
                heights[y, x] = (ushort)(raw[o] | (raw[o + 1] << 8)) / 65535f;
            }

            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainAssetPath);
            if (td == null)
            {
                td = new TerrainData();
                AssetDatabase.CreateAsset(td, TerrainAssetPath);
            }
            td.heightmapResolution = res;
            td.size = new Vector3(CampaignData.TerrainWidth, CampaignData.TerrainHeight, CampaignData.TerrainLength);
            td.SetHeights(0, 0, heights);

            // URP TerrainLit: JPG albedo'nun alpha=1 kanalı yüzünden oluşan ıslak plastik parlamayı
            // tamamen önlemek için gerçek doğrusal MaskMap (R=0 Metalik, G=1 AO, B=0.5 Yükseklik, A=Mat Pürüzlülük) üret!
            Texture2D matteMask = CreateOrLoadMaskMap("Assets/Textures/Terrain/terrain_mask_matte.png", 10);
            Texture2D snowMask  = CreateOrLoadMaskMap("Assets/Textures/Terrain/terrain_mask_snow.png",  55);

            // 8 PBR TerrainLayer (tamamen mat doğal toprak/çimen/kaya — plastik parlaklık SIFIR!)
            var layerSpecs = new (string id, float tile, float normalScale, float smooth, bool isSnow)[]
            {
                ("grass",  26f, 0.85f, 0.00f, false),
                ("farm",   38f, 0.85f, 0.00f, false),
                ("forest", 22f, 1.00f, 0.00f, false),
                ("steppe", 30f, 0.90f, 0.00f, false),
                ("rock",   28f, 1.45f, 0.02f, false),
                ("snow",   24f, 0.65f, 0.14f, true),
                ("sand",   18f, 0.70f, 0.00f, false),
                ("road",   14f, 1.10f, 0.00f, false),
            };

            const string layerDir = "Assets/MapData/Layers";
            Directory.CreateDirectory(layerDir);
            var layers = new TerrainLayer[layerSpecs.Length];
            for (int i = 0; i < layerSpecs.Length; i++)
            {
                var sp = layerSpecs[i];
                string lp = $"{layerDir}/Layer_{i}_{sp.id}.terrainlayer";
                var tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(lp);
                if (tl == null) { tl = new TerrainLayer(); AssetDatabase.CreateAsset(tl, lp); }
                tl.diffuseTexture   = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Terrain/{sp.id}_albedo.jpg");
                tl.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Terrain/{sp.id}_normal.png");
                tl.maskMapTexture   = sp.isSnow ? snowMask : matteMask;
                tl.maskMapRemapMin  = Vector4.zero;
                tl.maskMapRemapMax  = Vector4.one;
                tl.normalScale = sp.normalScale;
                tl.tileSize = new Vector2(sp.tile, sp.tile);
                tl.smoothness = sp.smooth;
                tl.metallic = 0f;
                EditorUtility.SetDirty(tl);
                layers[i] = tl;
            }
            td.terrainLayers = layers;

            // 1024x1024 8-kanal alphamap (splat0 + splat1)
            Texture2D s0 = AssetDatabase.LoadAssetAtPath<Texture2D>(Splat0Path);
            Texture2D s1 = AssetDatabase.LoadAssetAtPath<Texture2D>(Splat1Path);
            int sRes = s0.width;
            td.alphamapResolution = sRes;
            Color[] p0 = s0.GetPixels();
            Color[] p1 = s1.GetPixels();
            float[,,] alphas = new float[sRes, sRes, 8];

            for (int y = 0; y < sRes; y++)
            {
                // Texture2D.GetPixels() y=0 alt (Güney) -> Unity alphamap y=0 Güney! Birebir uyumlu!
                int row = y * sRes;
                for (int x = 0; x < sRes; x++)
                {
                    Color c0 = p0[row + x], c1 = p1[row + x];
                    float sum = c0.r + c0.g + c0.b + c0.a + c1.r + c1.g + c1.b + c1.a;
                    if (sum < 0.0001f) { alphas[y, x, 0] = 1f; continue; }
                    float inv = 1f / sum;
                    alphas[y, x, 0] = c0.r * inv;
                    alphas[y, x, 1] = c0.g * inv;
                    alphas[y, x, 2] = c0.b * inv;
                    alphas[y, x, 3] = c0.a * inv;
                    alphas[y, x, 4] = c1.r * inv;
                    alphas[y, x, 5] = c1.g * inv;
                    alphas[y, x, 6] = c1.b * inv;
                    alphas[y, x, 7] = c1.a * inv;
                }
            }
            td.SetAlphamaps(0, 0, alphas);
            EditorUtility.SetDirty(td);
            return td;
        }

        private static Texture2D CreateOrLoadMaskMap(string path, byte smoothnessByte)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false, true);
            var cols = new Color32[16];
            for (int i = 0; i < 16; i++) cols[i] = new Color32(0, 255, 128, smoothnessByte);
            tex.SetPixels32(cols);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            SetTex(path, TextureImporterType.Default, false, TextureWrapMode.Repeat, 32, false, true);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ============================================================
        //  4) 20.000+ GPU-INSTANCED 3D ORMAN AĞAÇLARI
        // ============================================================
        private static void PopulateTerrainTrees(TerrainData td, GameObject[] prefabs)
        {
            var protos = new TreePrototype[prefabs.Length];
            for (int i = 0; i < prefabs.Length; i++)
                protos[i] = new TreePrototype { prefab = prefabs[i], bendFactor = 0.25f };
            td.treePrototypes = protos;

            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(TreeMaskPath);
            Color[] px = mask.GetPixels();
            int mw = mask.width, mh = mask.height;

            var list = new List<TreeInstance>(29000);
            var rng = new System.Random(1453);

            // Doğal Akdeniz/Balkan orman dağılımı (Bannerlord ölçeğinde sık ama zarif ağaç kümeleri!)
            int target = 25000, tries = 0;
            while (list.Count < target && tries < target * 14)
            {
                tries++;
                float nx = (float)rng.NextDouble();
                float nz = (float)rng.NextDouble();

                float hNorm = td.GetInterpolatedHeight(nx, nz) / CampaignData.TerrainHeight;
                float worldY = hNorm * CampaignData.TerrainHeight;
                if (worldY < CampaignData.SeaLevelY + 2.8f || worldY > CampaignData.SeaLevelY + 52f) continue;
                if (td.GetSteepness(nx, nz) > 35f) continue;

                // Şehirlerin içine ağaç dikme
                float wx = nx * CampaignData.TerrainWidth, wz = nz * CampaignData.TerrainLength;
                bool nearCity = false;
                foreach (var c in CampaignData.Cities)
                {
                    Vector3 cp = CampaignData.PxToWorld(c.px, c.py);
                    float minR = c.tier == CityTier.GreatCity ? 20f : 15f;
                    if ((wx - cp.x) * (wx - cp.x) + (wz - cp.z) * (wz - cp.z) < minR * minR) { nearCity = true; break; }
                }
                if (nearCity) continue;

                int mx = Mathf.Clamp((int)(nx * (mw - 1)), 0, mw - 1);
                int my = Mathf.Clamp((int)(nz * (mh - 1)), 0, mh - 1);
                Color mCol = px[my * mw + mx];

                float density = mCol.r * 0.98f + mCol.g * 0.98f + mCol.b * 0.36f;
                if ((float)rng.NextDouble() > density) continue;

                int proto;
                float rPick = (float)rng.NextDouble() * (mCol.r + mCol.g + mCol.b + 0.001f);
                if (rPick < mCol.r) proto = 0;          // Çam
                else if (rPick < mCol.r + mCol.g) proto = 1; // Meşe
                else proto = 2;                          // Zeytin

                float sc = 0.56f + (float)rng.NextDouble() * 0.48f;
                float shade = 0.78f + (float)rng.NextDouble() * 0.26f;
                Color32 tint = new Color(shade, shade * (0.96f + (float)rng.NextDouble() * 0.06f), shade * 0.92f, 1f);
                list.Add(new TreeInstance
                {
                    position = new Vector3(nx, hNorm, nz),
                    prototypeIndex = proto,
                    widthScale = sc,
                    heightScale = sc * (0.88f + (float)rng.NextDouble() * 0.28f),
                    rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                    color = tint,
                    lightmapColor = Color.white,
                });
            }

            // Her şehrin çevresinde Akdeniz servi kümeleri
            foreach (var c in CampaignData.Cities)
            {
                Vector3 cp = CampaignData.PxToWorld(c.px, c.py);
                float baseR = c.tier == CityTier.GreatCity ? 16f : 12f;
                for (int i = 0; i < 18; i++)
                {
                    float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float d = baseR + (float)rng.NextDouble() * 11f;
                    float nx = Mathf.Clamp01((cp.x + Mathf.Cos(a) * d) / CampaignData.TerrainWidth);
                    float nz = Mathf.Clamp01((cp.z + Mathf.Sin(a) * d) / CampaignData.TerrainLength);
                    float worldY = td.GetInterpolatedHeight(nx, nz);
                    if (worldY < CampaignData.SeaLevelY + 2.5f || td.GetSteepness(nx, nz) > 28f) continue;
                    float sc = 0.62f + (float)rng.NextDouble() * 0.42f;
                    list.Add(new TreeInstance
                    {
                        position = new Vector3(nx, worldY / CampaignData.TerrainHeight, nz),
                        prototypeIndex = 3, // Servi
                        widthScale = sc,
                        heightScale = sc * 1.15f,
                        rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                        color = new Color32(218, 224, 214, 255),
                        lightmapColor = Color.white,
                    });
                }
            }

            // Dağ sırtlarına gömülü 850 adet doğal kireçtaşı kaya çıkıntısı (havada durmayan!)
            if (prefabs.Length > 4)
            {
                int rocks = 0, rtries = 0;
                while (rocks < 850 && rtries < 35000)
                {
                    rtries++;
                    float nx = (float)rng.NextDouble();
                    float nz = (float)rng.NextDouble();
                    float worldY = td.GetInterpolatedHeight(nx, nz);
                    float steep = td.GetSteepness(nx, nz);
                    if (worldY < CampaignData.SeaLevelY + 18f || steep < 14f || steep > 28f) continue;

                    float sc = 0.36f + (float)rng.NextDouble() * 0.36f;
                    list.Add(new TreeInstance
                    {
                        position = new Vector3(nx, (worldY - 0.85f) / CampaignData.TerrainHeight, nz),
                        prototypeIndex = 4, // Rock_Outcrop
                        widthScale = sc,
                        heightScale = sc * (0.85f + (float)rng.NextDouble() * 0.45f),
                        rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                        color = new Color32(228, 224, 218, 255),
                        lightmapColor = Color.white,
                    });
                    rocks++;
                }
            }

            td.SetTreeInstances(list.ToArray(), false);
            EditorUtility.SetDirty(td);
        }

        // ============================================================
        //  5) IŞIKLANDIRMA, AKDENİZ GÖKYÜZÜ & URP POST-PROCESSING
        // ============================================================
        private static Light SetupLightingSkyAndPostProcessing()
        {
            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.90f, 0.75f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.80f;
            sunGo.transform.rotation = Quaternion.Euler(31f, -48f, 0f);

            // Gökyüzü (Procedural Skybox)
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                const string dir = "Assets/MapData/Materials";
                Directory.CreateDirectory(dir);
                string skyPath = $"{dir}/FetihSky.mat";
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null) { skyMat = new Material(skyShader); AssetDatabase.CreateAsset(skyMat, skyPath); }
                skyMat.SetFloat("_SunSize", 0.030f);
                skyMat.SetFloat("_AtmosphereThickness", 1.15f);
                skyMat.SetColor("_SkyTint", new Color(0.32f, 0.52f, 0.76f));
                skyMat.SetColor("_GroundColor", new Color(0.28f, 0.28f, 0.26f));
                skyMat.SetFloat("_Exposure", 1.0f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.54f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.44f, 0.37f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.17f, 0.13f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.77f, 0.80f);
            RenderSettings.fogDensity = 0.00032f;

            // URP Sinematik Global Volume (Bannerlord doğal renk derecelendirmesi, sıfır beyaz patlama!)
            const string profPath = "Assets/Settings/FetihPostVolume.asset";
            Directory.CreateDirectory("Assets/Settings");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profPath);
            }
            profile.components.Clear();

            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.35f);
            bloom.intensity.Override(0.16f);
            bloom.scatter.Override(0.60f);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(-0.18f);
            ca.contrast.Override(14f);
            ca.saturation.Override(4f);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.16f);
            vig.smoothness.Override(0.48f);
            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("FetihPostProcess");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;

            return sun;
        }

        // ============================================================
        //  6) DENİZ, 12 AKAN 3D NEHİR & 5 YAYLA GÖLÜ
        // ============================================================
        private static void CreateWaterSurface(FetihMeshGen.ArchMaterials archMats)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(WaterMeshPath);
            if (mesh == null) { mesh = new Mesh { name = "FetihWaterMesh" }; AssetDatabase.CreateAsset(mesh, WaterMeshPath); }
            float w = CampaignData.TerrainWidth, l = CampaignData.TerrainLength;
            mesh.vertices = new[] { new Vector3(0, 0, 0), new Vector3(w, 0, 0), new Vector3(0, 0, l), new Vector3(w, 0, l) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            Shader waterSh = Shader.Find("Fetih/RealisticWater");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
            if (mat == null) { mat = new Material(waterSh); AssetDatabase.CreateAsset(mat, WaterMatPath); }
            else mat.shader = waterSh;

            mat.SetTexture("_DepthTex",   AssetDatabase.LoadAssetAtPath<Texture2D>(WaterDepthPath));
            mat.SetTexture("_WaveNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormalPath));
            mat.SetTexture("_FoamTex",    AssetDatabase.LoadAssetAtPath<Texture2D>(WaterFoamPath));
            mat.SetFloat("_WaveScale", 0.018f);
            mat.SetFloat("_WaveSpeed", 0.035f);
            mat.SetFloat("_NormalStrength", 0.42f);
            mat.SetFloat("_FoamWidth", 0.11f);
            mat.SetFloat("_SpecPower", 360f);
            EditorUtility.SetDirty(mat);

            var waterGo = new GameObject("FetihWater");
            waterGo.transform.position = new Vector3(0f, CampaignData.SeaLevelY, 0f);
            waterGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = waterGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            var outerGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            outerGo.name = "OuterOcean";
            Object.DestroyImmediate(outerGo.GetComponent<Collider>());
            outerGo.transform.position = new Vector3(w * 0.5f, CampaignData.SeaLevelY - 0.45f, l * 0.5f);
            outerGo.transform.localScale = new Vector3(650f, 1f, 650f);
            outerGo.GetComponent<Renderer>().sharedMaterial = FetihMeshGen.MakeMat("OuterOcean", new Color(0.03f, 0.16f, 0.29f), 0.35f);
        }

        private static void CreateRiversAndLakes(Terrain terrain)
        {
            Shader rSh = Shader.Find("Fetih/RiverWater");
            Material riverMat = AssetDatabase.LoadAssetAtPath<Material>(RiverMatPath);
            if (riverMat == null) { riverMat = new Material(rSh); AssetDatabase.CreateAsset(riverMat, RiverMatPath); }
            else riverMat.shader = rSh;
            riverMat.SetTexture("_WaveNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormalPath));
            riverMat.SetFloat("_IsLake", 0f);
            EditorUtility.SetDirty(riverMat);

            Material lakeMat = AssetDatabase.LoadAssetAtPath<Material>(LakeMatPath);
            if (lakeMat == null) { lakeMat = new Material(rSh); AssetDatabase.CreateAsset(lakeMat, LakeMatPath); }
            else lakeMat.shader = rSh;
            lakeMat.SetTexture("_WaveNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormalPath));
            lakeMat.SetFloat("_IsLake", 1f);
            lakeMat.SetFloat("_FlowSpeed", 0.05f);
            EditorUtility.SetDirty(lakeMat);

            // 12 organik kıvrımlı Catmull-Rom 3D nehir şeridi (kaynakta ince, deniz ağzında geniş!)
            RiverSamples.Clear();
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r < RiversPx.Length; r++)
            {
                var pts = RiversPx[r];
                var worldPts = new Vector3[pts.Length];
                for (int i = 0; i < pts.Length; i++) worldPts[i] = CampaignData.PxToWorld(pts[i].x, pts[i].y, terrain);

                var dense = new List<Vector3>();
                for (int s = 0; s < worldPts.Length - 1; s++)
                {
                    Vector3 p0 = worldPts[Mathf.Max(0, s - 1)];
                    Vector3 p1 = worldPts[s];
                    Vector3 p2 = worldPts[s + 1];
                    Vector3 p3 = worldPts[Mathf.Min(worldPts.Length - 1, s + 2)];
                    int steps = Mathf.Max(8, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 5f));
                    for (int k = 0; k < steps; k++)
                    {
                        float t = (float)k / steps;
                        Vector3 p = CatmullRom(p0, p1, p2, p3, t);
                        // Doğal menderes kıvrımı (nehir uçlarında sıfıra iner)
                        float endFade = Mathf.Sin(((s + t) / (worldPts.Length - 1)) * Mathf.PI);
                        Vector3 tang = (p2 - p1); tang.y = 0f;
                        if (tang.sqrMagnitude > 0.001f)
                        {
                            tang.Normalize();
                            Vector3 perp = new Vector3(tang.z, 0f, -tang.x);
                            float meand = (Mathf.Sin((s + t) * 5.2f + r * 2.1f) * 3.4f + Mathf.Cos((s + t) * 11.4f + r * 3.7f) * 1.3f) * endFade;
                            p += perp * meand;
                        }
                        p.y = terrain.SampleHeight(p) + 0.36f;
                        if (p.y > CampaignData.SeaLevelY - 0.15f) dense.Add(p);
                    }
                }
                if (dense.Count < 2) continue;

                int baseIdx = verts.Count;
                float distAcc = 0f;
                float maxHalfW = (r == 0 || r == 5 || r == 7 || r == 8) ? 2.6f : 1.85f;
                for (int i = 0; i < dense.Count; i++)
                {
                    float frac = (float)i / (dense.Count - 1);
                    float halfW = Mathf.Lerp(0.85f, maxHalfW, Mathf.Sqrt(frac));
                    Vector3 p = dense[i];
                    if (i > 0) distAcc += Vector3.Distance(dense[i - 1], p);
                    Vector3 dir = i == 0 ? (dense[1] - p) : (i == dense.Count - 1 ? (p - dense[i - 1]) : (dense[i + 1] - dense[i - 1]));
                    dir.y = 0f; dir.Normalize();
                    RiverSamples.Add((p, dir));
                    Vector3 right = new Vector3(dir.z, 0f, -dir.x);
                    Vector3 pL = p - right * halfW;
                    Vector3 pR = p + right * halfW;
                    float baseY = Mathf.Max(p.y, Mathf.Max(terrain.SampleHeight(pL), terrain.SampleHeight(pR)) + 0.36f);
                    pL.y = baseY;
                    pR.y = baseY;
                    verts.Add(pL); verts.Add(pR);
                    uvs.Add(new Vector2(0f, distAcc * 0.05f));
                    uvs.Add(new Vector2(1f, distAcc * 0.05f));
                    if (i > 0)
                    {
                        int c0 = baseIdx + (i - 1) * 2;
                        tris.Add(c0); tris.Add(c0 + 2); tris.Add(c0 + 1);
                        tris.Add(c0 + 1); tris.Add(c0 + 2); tris.Add(c0 + 3);
                    }
                }
            }

            Directory.CreateDirectory("Assets/Generated/Meshes");
            string rMeshPath = "Assets/Generated/Meshes/FetihRiversMesh.asset";
            Mesh rMesh = AssetDatabase.LoadAssetAtPath<Mesh>(rMeshPath);
            if (rMesh == null) { rMesh = new Mesh { name = "FetihRiversMesh" }; AssetDatabase.CreateAsset(rMesh, rMeshPath); }
            rMesh.Clear();
            rMesh.SetVertices(verts); rMesh.SetUVs(0, uvs); rMesh.SetTriangles(tris, 0);
            rMesh.RecalculateNormals(); rMesh.RecalculateBounds();
            EditorUtility.SetDirty(rMesh);

            var rGo = new GameObject("FetihRivers");
            rGo.AddComponent<MeshFilter>().sharedMesh = rMesh;
            var rmr = rGo.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = riverMat;
            rmr.shadowCastingMode = ShadowCastingMode.Off;

            // 5 yüksek yayla gölü — doğal girintili çıkıntılı poligon kıyılar (ZERO yapay yuvarlak daire!)
            var lakesRoot = new GameObject("FetihLakes");
            for (int i = 0; i < LakesPx.Length; i++)
            {
                Vector4 lk = LakesPx[i];
                Vector3 c = CampaignData.PxToWorld(lk.x, lk.y, terrain);
                float rx = (lk.z / CampaignData.RefImageWidth) * CampaignData.TerrainWidth * 1.15f;
                float rz = (lk.w / CampaignData.RefImageHeight) * CampaignData.TerrainLength * 1.15f;

                string lmPath = $"Assets/Generated/Meshes/Lake_{i}_Mesh.asset";
                Mesh lm = AssetDatabase.LoadAssetAtPath<Mesh>(lmPath);
                if (lm == null) { lm = new Mesh { name = $"Lake_{i}_Mesh" }; AssetDatabase.CreateAsset(lm, lmPath); }
                lm.Clear();

                const int segs = 28;
                var lVerts = new Vector3[segs + 1];
                var lUvs = new Vector2[segs + 1];
                var lTris = new int[segs * 3];
                float basinY = terrain.SampleHeight(c);
                for (int s = 0; s < segs; s++)
                {
                    float a = (float)s / segs * Mathf.PI * 2f;
                    float wob = 1f + Mathf.Sin(a * 3f + i * 1.7f) * 0.16f + Mathf.Cos(a * 5f - i * 2.3f) * 0.09f;
                    float lx = Mathf.Cos(a) * rx * wob;
                    float lz = Mathf.Sin(a) * rz * wob;
                    float sampleY = terrain.SampleHeight(new Vector3(c.x + lx * 0.7f, 0f, c.z + lz * 0.7f));
                    basinY = Mathf.Max(basinY, sampleY);
                }
                lVerts[0] = Vector3.zero;
                lUvs[0] = new Vector2(0.5f, 0.5f);
                for (int s = 0; s < segs; s++)
                {
                    float a = (float)s / segs * Mathf.PI * 2f;
                    float wob = 1f + Mathf.Sin(a * 3f + i * 1.7f) * 0.16f + Mathf.Cos(a * 5f - i * 2.3f) * 0.09f;
                    lVerts[s + 1] = new Vector3(Mathf.Cos(a) * rx * wob, 0f, Mathf.Sin(a) * rz * wob);
                    lUvs[s + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
                    lTris[s * 3] = 0;
                    lTris[s * 3 + 1] = ((s + 1) % segs) + 1;
                    lTris[s * 3 + 2] = s + 1;
                }
                lm.vertices = lVerts; lm.uv = lUvs; lm.triangles = lTris;
                lm.RecalculateNormals(); lm.RecalculateBounds();
                EditorUtility.SetDirty(lm);

                var lGo = new GameObject($"Lake_{i}");
                lGo.transform.SetParent(lakesRoot.transform, false);
                lGo.transform.position = new Vector3(c.x, basinY + 0.42f, c.z);
                lGo.AddComponent<MeshFilter>().sharedMesh = lm;
                var lmr = lGo.AddComponent<MeshRenderer>();
                lmr.sharedMaterial = lakeMat;
                lmr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        // ============================================================
        //  7) 18 MİMARİ ŞEHİR, BOĞAZ HİSARLARI, KÖPRÜLER, GEMİLER, BULUTLAR
        // ============================================================
        private static void CreateCitiesAndLandmarks(Terrain terrain, FetihMeshGen.ArchMaterials m)
        {
            var root = new GameObject("Cities");
            foreach (var c in CampaignData.Cities)
            {
                var go = new GameObject($"City_{c.displayName}");
                go.transform.SetParent(root.transform);
                Vector3 pos = CampaignData.PxToWorld(c.px, c.py, terrain);
                pos.y = Mathf.Max(pos.y, CampaignData.SeaLevelY + 0.7f);
                go.transform.position = pos;

                var marker = go.AddComponent<CityMarker>();
                marker.cityId = c.id;
                marker.displayName = c.displayName;
                marker.factionId = c.factionId;
                marker.tier = c.tier;
                marker.garrison = c.garrison;
                marker.taxPerMonth = c.taxPerMonth;
                marker.isPort = c.isPort;

                var col = go.AddComponent<SphereCollider>();
                col.radius = c.tier == CityTier.GreatCity ? 16f : 11f;
                col.center = new Vector3(0f, 4f, 0f);

                var slot = new GameObject("ModelSlot");
                slot.transform.SetParent(go.transform, false);
                FetihMeshGen.PopulateCityArchitecture(c, slot.transform, m);
            }

            // Boğaz'ın İki İncisi: Anadolu Hisarı & Rumeli Hisarı (doğrulanmış kıyı konumları!)
            var lmRoot = new GameObject("Landmarks");
            var ah = FetihMeshGen.CreateBosphorusFortress("AnadoluHisari", false, m);
            ah.transform.SetParent(lmRoot.transform);
            ah.transform.position = CampaignData.PxToWorld(876, 186, terrain);

            var rh = FetihMeshGen.CreateBosphorusFortress("RumeliHisari", true, m);
            rh.transform.SetParent(lmRoot.transform);
            rh.transform.position = CampaignData.PxToWorld(864, 185, terrain);

            // Haliç Zinciri (Konstantiniyye ↔ Galata arasında tarihi demir zincir hattı!)
            Vector3 kPos = CampaignData.PxToWorld(854, 198, terrain);
            Vector3 gPos = CampaignData.PxToWorld(858, 193, terrain);
            Vector3 midC = (kPos + gPos) * 0.5f; midC.y = CampaignData.SeaLevelY + 0.55f;
            var chain = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chain.name = "HalicZinciri";
            Object.DestroyImmediate(chain.GetComponent<Collider>());
            chain.transform.SetParent(lmRoot.transform);
            chain.transform.position = midC;
            chain.transform.localScale = new Vector3(0.45f, 0.30f, Vector3.Distance(kPos, gPos));
            chain.transform.LookAt(new Vector3(gPos.x, midC.y, gPos.z));
            chain.GetComponent<Renderer>().sharedMaterial = m.iron;

            // Taş Kemer Köprüler (gerçek kıvrımlı nehir eksenine 90° dik otomatik hizalanır!)
            SnapBridgeToRiver("Bridge_Edirne_Meric", CampaignData.PxToWorld(659, 148, terrain), 11.5f, terrain, m, lmRoot.transform);
            SnapBridgeToRiver("Bridge_Selanik_Vardar", CampaignData.PxToWorld(334, 258, terrain), 11.0f, terrain, m, lmRoot.transform);
            SnapBridgeToRiver("Bridge_Sakarya", CampaignData.PxToWorld(967, 248, terrain), 11.0f, terrain, m, lmRoot.transform);
        }

        private static void SnapBridgeToRiver(string name, Vector3 approxPos, float len, Terrain terrain, FetihMeshGen.ArchMaterials m, Transform parent)
        {
            Vector3 bestPos = approxPos;
            Vector3 bestDir = Vector3.forward;
            float bestD2 = float.MaxValue;
            foreach (var s in RiverSamples)
            {
                float dx = s.pos.x - approxPos.x, dz = s.pos.z - approxPos.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; bestPos = s.pos; bestDir = s.dir; }
            }
            bestPos.y = terrain.SampleHeight(bestPos);
            // Köprü akıntıya tam dik (90°) geçsin
            float riverYaw = Mathf.Atan2(bestDir.x, bestDir.z) * Mathf.Rad2Deg;
            var br = FetihMeshGen.CreateStoneBridge(name, bestPos, riverYaw + 90f, len, m);
            br.transform.SetParent(parent);
        }

        private static Transform CreateOttomanFleet(FetihMeshGen.ArchMaterials m)
        {
            var root = new GameObject("OttomanFleet").transform;
            Vector2[] shipCoords =
            {
                new(742, 260), new(758, 254), new(774, 264), new(792, 252),
                new(812, 242), new(720, 268), new(688, 274), new(668, 290),
                new(580, 325), new(495, 360), new(410, 310), new(610, 415),
            };
            for (int i = 0; i < shipCoords.Length; i++)
            {
                var ship = FetihMeshGen.CreateOttomanGalley($"Kadirga_{i + 1}", m);
                ship.transform.SetParent(root);
                Vector3 wp = CampaignData.PxToWorld(shipCoords[i].x, shipCoords[i].y);
                wp.y = CampaignData.SeaLevelY;
                ship.transform.position = wp;
                ship.transform.rotation = Quaternion.Euler(0f, 35f + i * 27f, 0f);
            }
            return root;
        }

        private static Transform CreateAtmosphericClouds()
        {
            var root = new GameObject("Clouds").transform;
            Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudTexPath);
            Shader cloudSh = Shader.Find("Fetih/SoftCloud") ?? Shader.Find("Unlit/Transparent");
            Material cMat = FetihMeshGen.MakeMat("CloudSpriteMat", new Color(1f, 0.99f, 0.96f, 0.36f), 0f, 0f, cloudTex, null, cloudSh);
            EditorUtility.SetDirty(cMat);

            var rng = new System.Random(1432);
            for (int i = 0; i < 34; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"Cloud_{i}";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(root);
                float x = (float)(rng.NextDouble() * (CampaignData.TerrainWidth + 240f) - 120f);
                float z = (float)(rng.NextDouble() * (CampaignData.TerrainLength + 200f) - 100f);
                float y = 175f + (float)rng.NextDouble() * 65f;
                float sc = 95f + (float)rng.NextDouble() * 130f;
                q.transform.position = new Vector3(x, y, z);
                q.transform.rotation = Quaternion.Euler(90f, (float)rng.NextDouble() * 360f, 0f);
                q.transform.localScale = new Vector3(sc, sc * 0.65f, 1f);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = cMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            return root;
        }

        private static Transform CreateSeagulls(FetihMeshGen.ArchMaterials m)
        {
            var root = new GameObject("Seagulls").transform;
            Mesh gullMesh = FetihMeshGen.GetOrCreateGullMesh();
            Vector2[] centers = { new(765, 258), new(858, 212), new(518, 455), new(385, 315) };
            for (int f = 0; f < centers.Length; f++)
            {
                Vector3 c = CampaignData.PxToWorld(centers[f].x, centers[f].y);
                for (int i = 0; i < 6; i++)
                {
                    var b = new GameObject($"Bird_{f}_{i}");
                    b.transform.SetParent(root);
                    float a = i * 1.1f + f * 0.7f;
                    float rad = 16f + (i % 4) * 8f;
                    b.transform.position = new Vector3(c.x + Mathf.Cos(a) * rad, CampaignData.SeaLevelY + 24f + (i % 3) * 4f, c.z + Mathf.Sin(a) * rad);
                    b.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    b.transform.localScale = Vector3.one * 1.15f;
                    b.AddComponent<MeshFilter>().sharedMesh = gullMesh;
                    var bmr = b.AddComponent<MeshRenderer>();
                    bmr.sharedMaterial = m.marble;
                    bmr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            return root;
        }

        private static PlayerPartyController CreatePlayerParty(Terrain terrain, FetihMeshGen.ArchMaterials m)
        {
            var go = new GameObject("Player_SultanMurad");
            go.transform.position = CampaignData.PxToWorld(668, 144, terrain);

            var visual = new GameObject("VisualRoot");
            visual.transform.SetParent(go.transform, false);
            FetihMeshGen.BuildSultanMuradWarband(visual.transform, m);

            // At nallarından yükselen yumuşak toz parçacık efekti
            var dustGo = new GameObject("HoofDust");
            dustGo.transform.SetParent(go.transform, false);
            dustGo.transform.localPosition = new Vector3(0f, 0.4f, -1.6f);
            var ps = dustGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.85f;
            main.startSpeed = 1.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.startColor = new Color(0.84f, 0.76f, 0.60f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var em = ps.emission;
            em.rateOverTime = 16f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.8f;
            var psr = dustGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = FetihMeshGen.MakeMat("DustMat", new Color(0.86f, 0.78f, 0.62f, 0.4f), 0f);

            // Altın hedef halkası
            var destGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            destGo.name = "DestinationMarker";
            Object.DestroyImmediate(destGo.GetComponent<Collider>());
            destGo.transform.localScale = new Vector3(5.2f, 0.18f, 5.2f);
            destGo.GetComponent<Renderer>().sharedMaterial = m.gold;
            destGo.SetActive(false);

            var ctrl = go.AddComponent<PlayerPartyController>();
            ctrl.terrain = terrain;
            ctrl.visualRoot = visual.transform;
            ctrl.destinationMarker = destGo.transform;
            ctrl.dustParticles = ps;
            return ctrl;
        }

        private static CampaignCamera CreateCamera(Terrain terrain, Transform player)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 3800f;
            cam.fieldOfView = 44f;
            camGo.AddComponent<AudioListener>();

            // URP Post-Processing kamerada açık olsun!
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var cc = camGo.AddComponent<CampaignCamera>();
            cc.terrain = terrain;
            cc.followTarget = player;
            cc.distance = 98f;
            return cc;
        }
    }
}
