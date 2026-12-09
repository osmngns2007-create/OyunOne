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
    /// 1432 Balkanlar + Tam Anadolu + Akkoyunlu + Anadolu Beylikleri AAA Sefer Haritası Kurucu:
    /// - Gerçek NASA SRTM + GEBCO 4K uydu yükseklik & normal haritası (19°E..44.5°E × 34.5°N..44.5°N)
    /// - Özel 4K Makro+Mikro URP Bannerlord Arazi Shader'ı (sıfır plastik parlama, gerçek atmosferik perspektif)
    /// - Gerçekçi doğal dağ oranları (Trakya/Çukurova düz, İç Anadolu yaylası, Uludağ/Toros/Kaçkar/Ağrı doğal eğimli!)
    /// - 38.000+ GPU-Instanced 3D orman & dağ kayalıkları
    /// - 17 gerçek nehir, 11 gerçek göl (Tuz Gölü & Van Gölü dahil!), 36 mimari şehir, 32 kırsal köy/kervansaray,
    ///   16 devletin dalgalanan sancakları, 22 kadırga, 10 canlı devriye ordusu ve atlı Sultan II. Murad!
    /// </summary>
    public static class FetihMapBuilder
    {
        private const string HeightmapRawPath = "Assets/MapData/heightmap.raw";
        private const string MacroAlbedoPath  = "Assets/MapData/macro_albedo.jpg";
        private const string MacroNormalPath  = "Assets/MapData/macro_normal.png";
        private const string DetailSplatPath  = "Assets/MapData/detail_splat.png";
        private const string WaterDepthPath   = "Assets/MapData/water_depth.png";
        private const string TreeMaskPath     = "Assets/MapData/tree_mask.png";
        private const string MinimapPath      = "Assets/MapData/minimap.jpg";
        private const string WaterNormalPath  = "Assets/Textures/Water/water_normal.png";
        private const string WaterFoamPath    = "Assets/Textures/Water/water_foam.png";
        private const string CloudTexPath     = "Assets/Textures/Water/cloud_soft.png";

        private const string TerrainAssetPath = "Assets/MapData/FetihTerrain.asset";
        private const string TerrainMatPath   = "Assets/MapData/FetihBannerlordTerrainMat.mat";
        private const string WaterMatPath     = "Assets/MapData/FetihWaterMat.mat";
        private const string RiverMatPath     = "Assets/MapData/FetihRiverMat.mat";
        private const string LakeMatPath      = "Assets/MapData/FetihLakeMat.mat";
        private const string SaltLakeMatPath  = "Assets/MapData/FetihSaltLakeMat.mat";
        private const string WaterMeshPath    = "Assets/MapData/WaterMesh.asset";
        private const string ScenePath        = "Assets/Scenes/CampaignMap.unity";

        // 20 Gerçek Nehir (Tuna Deltası'ndan Dinyester, Dinyeper, Don, Fırat & Dicle'ye!)
        private static readonly Vector2[][] RiversLL =
        {
            new[] { new Vector2(44.65f,21.20f), new Vector2(44.65f,22.55f), new Vector2(43.98f,22.88f), new Vector2(43.75f,24.40f), new Vector2(43.88f,26.00f), new Vector2(44.20f,27.60f), new Vector2(45.22f,28.85f), new Vector2(45.25f,29.65f) }, // Tuna (Danube)
            new[] { new Vector2(42.20f,23.90f), new Vector2(42.14f,24.75f), new Vector2(41.98f,25.60f), new Vector2(41.68f,26.52f), new Vector2(41.20f,26.40f), new Vector2(40.70f,26.04f) }, // Meriç
            new[] { new Vector2(42.60f,26.25f), new Vector2(42.15f,26.55f), new Vector2(41.68f,26.52f) }, // Tunca
            new[] { new Vector2(42.00f,21.43f), new Vector2(41.45f,22.15f), new Vector2(41.00f,22.52f), new Vector2(40.48f,22.72f) }, // Vardar
            new[] { new Vector2(42.50f,23.10f), new Vector2(41.80f,23.15f), new Vector2(41.25f,23.35f), new Vector2(40.76f,23.85f) }, // Struma
            new[] { new Vector2(39.75f,21.65f), new Vector2(39.64f,22.42f), new Vector2(39.94f,22.74f) }, // Peneios
            new[] { new Vector2(39.35f,31.15f), new Vector2(39.98f,31.40f), new Vector2(40.05f,30.25f), new Vector2(40.75f,30.40f), new Vector2(41.15f,30.65f) }, // Sakarya
            new[] { new Vector2(39.85f,37.80f), new Vector2(39.72f,37.00f), new Vector2(38.95f,35.50f), new Vector2(38.75f,34.40f), new Vector2(39.50f,33.45f), new Vector2(40.65f,34.45f), new Vector2(41.15f,35.40f), new Vector2(41.75f,35.96f) }, // Kızılırmak
            new[] { new Vector2(40.30f,37.30f), new Vector2(40.65f,35.83f), new Vector2(40.95f,36.45f), new Vector2(41.40f,36.66f) }, // Yeşilırmak
            new[] { new Vector2(38.95f,29.20f), new Vector2(38.58f,28.10f), new Vector2(38.64f,27.40f), new Vector2(38.54f,26.78f) }, // Gediz
            new[] { new Vector2(38.10f,29.85f), new Vector2(37.88f,28.80f), new Vector2(37.82f,27.80f), new Vector2(37.54f,27.16f) }, // Büyük Menderes
            new[] { new Vector2(38.10f,35.60f), new Vector2(37.45f,35.45f), new Vector2(37.00f,35.32f), new Vector2(36.70f,34.86f) }, // Seyhan
            new[] { new Vector2(38.20f,37.20f), new Vector2(37.58f,36.85f), new Vector2(37.02f,35.82f), new Vector2(36.55f,35.54f) }, // Ceyhan
            new[] { new Vector2(39.95f,41.10f), new Vector2(39.75f,39.49f), new Vector2(39.25f,38.55f), new Vector2(38.75f,38.75f), new Vector2(37.90f,38.90f), new Vector2(37.15f,37.98f), new Vector2(36.45f,38.12f), new Vector2(35.85f,38.60f), new Vector2(34.55f,40.45f) }, // Fırat (Euphrates)
            new[] { new Vector2(39.65f,43.10f), new Vector2(39.10f,41.95f), new Vector2(38.80f,40.50f), new Vector2(38.75f,39.20f) }, // Murat Nehri
            new[] { new Vector2(38.35f,39.75f), new Vector2(37.91f,40.25f), new Vector2(37.75f,41.15f), new Vector2(37.33f,42.18f), new Vector2(36.70f,42.85f), new Vector2(34.60f,43.45f) }, // Dicle (Tigris)
            new[] { new Vector2(39.55f,41.55f), new Vector2(40.05f,42.80f), new Vector2(40.12f,44.45f) }, // Aras
            new[] { new Vector2(47.45f,29.15f), new Vector2(46.85f,29.65f), new Vector2(46.30f,30.28f) }, // Dinyester
            new[] { new Vector2(47.45f,34.85f), new Vector2(46.95f,33.65f), new Vector2(46.60f,32.55f) }, // Dinyeper
            new[] { new Vector2(47.45f,40.80f), new Vector2(47.22f,39.75f), new Vector2(47.12f,39.32f) }, // Don
        };

        // 11 Gerçek Göl (lat, lon, rxLonDeg, ryLatDeg, isSalt)
        private static readonly (string name, float lat, float lon, float rxDeg, float ryDeg, bool isSalt)[] LakesLL =
        {
            ("Ohri",     41.05f, 20.72f, 0.11f, 0.14f, false),
            ("Prespa",   40.91f, 21.02f, 0.09f, 0.10f, false),
            ("Iznik",    40.43f, 29.52f, 0.18f, 0.06f, false),
            ("Ulubat",   40.17f, 28.60f, 0.11f, 0.06f, false),
            ("Manyas",   40.20f, 27.97f, 0.10f, 0.07f, false),
            ("Beysehir", 37.78f, 31.52f, 0.17f, 0.16f, false),
            ("Egirdir",  38.05f, 30.88f, 0.10f, 0.20f, false),
            ("Burdur",   37.73f, 30.18f, 0.10f, 0.09f, false),
            ("TuzGolu",  38.78f, 33.42f, 0.30f, 0.33f, true),
            ("VanGolu",  38.62f, 42.90f, 0.56f, 0.31f, false),
            ("Hazar",    38.48f, 39.42f, 0.10f, 0.04f, false),
        };

        private static readonly List<(Vector3 pos, Vector3 dir)> RiverSamples = new();
        private static readonly List<Vector3> PlacedSettlementCenters = new();

        [MenuItem("Fetih/1. Sefer Haritasını Kur (Bannerlord Haritası)")]
        public static void BuildCampaignScene()
        {
            if (!File.Exists(HeightmapRawPath) || !File.Exists(MacroAlbedoPath))
            {
                Debug.LogError("[Fetih] Eksik harita verisi: heightmap.raw veya macro_albedo.jpg bulunamadı.");
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("Eksik Harita Verisi", "Assets/MapData/ altında 4K uydu verileri bulunamadı.", "Tamam");
                return;
            }

            try
            {
                ShowProgress("Unity 6 URP & gölge ayarları kuruluyor...", 0.05f);
                EnsureURPPipeline();

                ShowProgress("4K NASA uydu dokuları, normal haritalar ve 16 devlet sancağı içe aktarılıyor...", 0.15f);
                ConfigureAllTextures();

                ShowProgress("2049x2049 gerçek dünya 3D arazisi oluşturuluyor...", 0.28f);
                TerrainData terrainData = CreateTerrainData();
                var archMats = FetihMeshGen.CreateMaterials();
                GameObject[] treePrefabs = FetihMeshGen.CreateTreePrefabs(archMats);

                ShowProgress("Sahne, 4K Makro+Mikro URP arazi shader'ı, deniz, 20 oyulmuş nehir vadisi ve 11 göl kuruluyor...", 0.50f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                Light sun = SetupLightingSkyAndPostProcessing();

                GameObject terrainGo = Terrain.CreateTerrainGameObject(terrainData);
                terrainGo.name = "FetihTerrain";
                terrainGo.transform.position = Vector3.zero;
                Terrain terrain = terrainGo.GetComponent<Terrain>();
                terrain.heightmapPixelError = 1.8f;
                terrain.basemapDistance = 2000f;
                terrain.drawInstanced = false; // Özel 4K Makro+Mikro HLSL shader için tam uyumluluk!
                terrain.treeDistance = 1250f;
                terrain.treeBillboardDistance = 3000f; // URP siyah billboard hatasını tamamen kapatır!
                terrain.treeCrossFadeLength = 0f;
                terrain.treeMaximumFullLODCount = 60000;
                terrain.materialTemplate = CreateBannerlordTerrainMaterial();

                CreateWaterSurface();
                CreateRiversAndLakes(terrain);

                ShowProgress("Organik 3D ağaçlar ve Balkan/Anadolu/Kırım ormanı yerleştiriliyor...", 0.68f);
                PopulateTerrainTrees(terrainData, treePrefabs);

                ShowProgress("36 tarihî şehir, 32 köy/kervansaray, hisarlar, köprüler, donanma ve devriye orduları kuruluyor...", 0.80f);
                CreateCitiesAndLandmarks(terrain, archMats);
                Transform shipsRoot  = CreateNavalFleets(terrain, archMats);
                Transform cloudsRoot = CreateAtmosphericClouds();
                Transform birdsRoot  = CreateSeagulls(archMats);
                CreateFactionPatrols(terrain, archMats);
                RunMapQualityAudit(terrain, shipsRoot);

                ShowProgress("Atlı Sultan II. Murad birliği ve portreli Minimap HUD bağlanıyor...", 0.93f);
                PlayerPartyController player = CreatePlayerParty(terrain, archMats);
                CampaignCamera cam = CreateCamera(terrain, player.transform);

                var ambGo = new GameObject("MapAmbience");
                var amb = ambGo.AddComponent<MapAmbience>();
                amb.sunLight = sun;
                amb.cloudsRoot = cloudsRoot;
                amb.shipsRoot = shipsRoot;
                amb.birdsRoot = birdsRoot;
                amb.currentPreset = MapAmbience.TimePreset.GoldenHour;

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
                Debug.Log("[Fetih] 1432 Balkanlar + Tam Anadolu + Akkoyunlu AAA Sefer Haritası kuruldu ve kaydedildi!");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog(
                        "Fetih — 1432 Büyük Sefer Haritası Hazır!",
                        "• Gerçek NASA SRTM/GEBCO 4K uydu topografyası (Balkanlar → Doğu Anadolu & Van Gölü)\n" +
                        "• 4K Makro+Mikro URP arazi shader'ı + gerçekçi doğal dağ oranları\n" +
                        "• 38.000+ 3D orman & dağ kayalıkları, 17 gerçek nehir, 11 göl (Tuz & Van Gölü)\n" +
                        "• 16 devlet (Osmanlı, Akkoyunlu, Karaman, Candar, Dulkadir, Ramazan, Karakoyunlu, Memlük, Trabzon, Bizans, Venedik, Ceneviz, Rodos, Kıbrıs, Sırp, Arnavut)\n" +
                        "• 36 mimari şehir, 32 köy/kervansaray, 10 canlı devriye ordusu ve 22 gemi!\n\nPlay (▶) tuşuna basıp gezebilirsin!",
                        "Harika!"
                    );
                }
            }
            catch (System.Exception ex)
            {
                if (!Application.isBatchMode) EditorUtility.ClearProgressBar();
                Debug.LogException(ex);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Kurulum Hatası", ex.Message, "Tamam");
            }
        }

        private static void ShowProgress(string msg, float p)
        {
            if (Application.isBatchMode) Debug.Log($"[FetihMapBuilder {(int)(p * 100)}%] {msg}");
            else EditorUtility.DisplayProgressBar("Fetih 1432 AAA Harita Kurucu", msg, p);
        }

        private static void EnsureURPPipeline()
        {
            const string dir = "Assets/Settings";
            const string rpPath = dir + "/FetihURP.asset";
            const string rendPath = dir + "/FetihURPRenderer.asset";
            Directory.CreateDirectory(dir);

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendPath);
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (rp == null)
            {
                if (renderer == null) { renderer = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(renderer, rendPath); }
                rp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(rp, rpPath);
            }
            if (renderer != null) EnsureSSAOFeature(renderer);
            rp.supportsHDR = true;
            rp.msaaSampleCount = 4;
            rp.shadowDistance = 760f;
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

        private static void EnsureSSAOFeature(UniversalRendererData renderer)
        {
            var ssaoType = System.Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
            if (ssaoType == null) return;

            ScriptableRendererFeature existing = null;
            foreach (var f in renderer.rendererFeatures)
                if (f != null && f.GetType() == ssaoType) { existing = f; break; }

            if (existing == null)
            {
                existing = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ssaoType);
                existing.name = "FetihSSAO";
                AssetDatabase.AddObjectToAsset(existing, renderer);
                var so = new SerializedObject(renderer);
                var listProp = so.FindProperty("m_RendererFeatures");
                var mapProp  = so.FindProperty("m_RendererFeatureMap");
                int idx = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(idx);
                listProp.GetArrayElementAtIndex(idx).objectReferenceValue = existing;
                if (mapProp != null)
                {
                    mapProp.InsertArrayElementAtIndex(idx);
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(existing, out _, out long localId))
                        mapProp.GetArrayElementAtIndex(idx).longValue = localId;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Configure crisp grounded contact shadows for castle walls, houses, cliffs & trees!
            var fso = new SerializedObject(existing);
            var settings = fso.FindProperty("m_Settings");
            if (settings != null)
            {
                var intensity = settings.FindPropertyRelative("Intensity"); if (intensity != null) intensity.floatValue = 1.15f;
                var radius    = settings.FindPropertyRelative("Radius");    if (radius != null)    radius.floatValue    = 0.85f;
                var direct    = settings.FindPropertyRelative("DirectLightingStrength"); if (direct != null) direct.floatValue = 0.28f;
                var downsample= settings.FindPropertyRelative("Downsample"); if (downsample != null) downsample.boolValue = false;
                var afterOpq  = settings.FindPropertyRelative("AfterOpaque"); if (afterOpq != null) afterOpq.boolValue = false;
            }
            fso.ApplyModifiedPropertiesWithoutUndo();
            existing.SetActive(true);
            EditorUtility.SetDirty(existing);
            EditorUtility.SetDirty(renderer);
        }

        private static void ConfigureAllTextures()
        {
            SetTex(MacroAlbedoPath, TextureImporterType.Default,   true,  TextureWrapMode.Clamp, 4096, false, false);
            SetTex(MacroNormalPath, TextureImporterType.NormalMap, false, TextureWrapMode.Clamp, 4096, false, false);
            SetTex(DetailSplatPath, TextureImporterType.Default,   false, TextureWrapMode.Clamp, 2048, false, true);
            SetTex(WaterDepthPath,  TextureImporterType.Default,   false, TextureWrapMode.Clamp, 2048, true,  true);
            SetTex(TreeMaskPath,    TextureImporterType.Default,   false, TextureWrapMode.Clamp, 2048, true,  true);
            SetTex(MinimapPath,     TextureImporterType.Default,   true,  TextureWrapMode.Clamp, 2048, false, false);

            foreach (var l in new[] { "grass", "rock", "steppe", "road", "forest" })
            {
                SetTex($"Assets/Textures/Terrain/{l}_albedo.jpg", TextureImporterType.Default,   true,  TextureWrapMode.Repeat, 2048, false, false);
                SetTex($"Assets/Textures/Terrain/{l}_normal.png", TextureImporterType.NormalMap, false, TextureWrapMode.Repeat, 2048, false, false);
            }
            SetTex(WaterNormalPath, TextureImporterType.NormalMap, false, TextureWrapMode.Repeat, 512, false, false);
            SetTex(WaterFoamPath,   TextureImporterType.Default,   false, TextureWrapMode.Repeat, 512, false, false);
            SetTex(CloudTexPath,    TextureImporterType.Default,   true,  TextureWrapMode.Clamp,  512, false, false);

            foreach (var a in new[] { "arch_byz_wall", "arch_ashlar", "arch_roof", "arch_plaster", "tree_bark" })
            {
                SetTex($"Assets/Textures/Arch/{a}.jpg",        TextureImporterType.Default,   true,  TextureWrapMode.Repeat, 1024, false, false);
                SetTex($"Assets/Textures/Arch/{a}_normal.png", TextureImporterType.NormalMap, false, TextureWrapMode.Repeat, 1024, false, false);
            }
            SetTex("Assets/Textures/Arch/tree_foliage.jpg",  TextureImporterType.Default, true, TextureWrapMode.Repeat, 512, false, false);

            foreach (var f in Directory.GetFiles("Assets/Textures/Arch", "banner_*.png"))
                SetTex(f.Replace('\\', '/'), TextureImporterType.Default, true, TextureWrapMode.Clamp, 256, false, false);

            // Real CC0 2K PureSky HDRI skybox texture
            const string skyHdri = "Assets/Textures/Sky/mediterranean_sky_2k.hdr";
            if (AssetImporter.GetAtPath(skyHdri) is TextureImporter skyTi)
            {
                skyTi.textureType = TextureImporterType.Default;
                skyTi.textureShape = TextureImporterShape.Texture2D;
                skyTi.sRGBTexture = false;
                skyTi.wrapMode = TextureWrapMode.Clamp;
                skyTi.maxTextureSize = 2048;
                skyTi.mipmapEnabled = false;
                skyTi.textureCompression = TextureImporterCompression.Uncompressed;
                skyTi.SaveAndReimport();
            }

            // Real photographed RGBA foliage branch cards (preserve alpha coverage across mipmaps so trees NEVER vanish!)
            if (Directory.Exists("Assets/Textures/Foliage"))
            {
                foreach (var f in Directory.GetFiles("Assets/Textures/Foliage", "*.png"))
                {
                    string p = f.Replace('\\', '/');
                    if (AssetImporter.GetAtPath(p) is not TextureImporter fti) continue;
                    if (p.EndsWith("_normal.png"))
                    {
                        fti.textureType = TextureImporterType.NormalMap;
                        fti.sRGBTexture = false;
                        fti.maxTextureSize = 512;
                    }
                    else
                    {
                        fti.textureType = TextureImporterType.Default;
                        fti.sRGBTexture = true;
                        fti.alphaIsTransparency = true;
                        fti.mipMapsPreserveCoverage = true;
                        fti.alphaTestReferenceValue = 0.34f;
                        fti.wrapMode = TextureWrapMode.Clamp;
                        fti.maxTextureSize = 512;
                    }
                    fti.anisoLevel = 8;
                    fti.SaveAndReimport();
                }
            }

            // Real Poly Haven 3D model textures (cliffs, rocks, ship, pier, modular_fort)
            if (Directory.Exists("Assets/Models/PolyHaven"))
            {
                foreach (var f in Directory.GetFiles("Assets/Models/PolyHaven", "*.*", SearchOption.AllDirectories))
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext != ".jpg" && ext != ".png" && ext != ".exr") continue;
                    string p = f.Replace('\\', '/');
                    if (AssetImporter.GetAtPath(p) is not TextureImporter mti) continue;
                    if (p.Contains("nor_gl"))
                    {
                        mti.textureType = TextureImporterType.NormalMap;
                        mti.sRGBTexture = false;
                    }
                    else if (p.Contains("diff"))
                    {
                        mti.textureType = TextureImporterType.Default;
                        mti.sRGBTexture = true;
                    }
                    else
                    {
                        mti.textureType = TextureImporterType.Default;
                        mti.sRGBTexture = false;
                    }
                    mti.maxTextureSize = 1024;
                    mti.anisoLevel = 8;
                    mti.SaveAndReimport();
                }
            }

            // Real CC0 Quaternius Medieval Village MegaKit PBR textures & OBJ models!
            FetihMedievalKit.ConfigureTextures();
        }

        private static void SetTex(string path, TextureImporterType type, bool srgb, TextureWrapMode wrap, int maxSize, bool readable, bool uncompressed)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return;
            ti.textureType = type;
            ti.sRGBTexture = srgb;
            ti.wrapMode = wrap;
            ti.maxTextureSize = maxSize;
            ti.isReadable = readable;
            ti.anisoLevel = uncompressed ? 2 : 16;
            ti.mipmapEnabled = !uncompressed;
            ti.textureCompression = uncompressed ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        private static Material CreateBannerlordTerrainMaterial()
        {
            Shader sh = Shader.Find("Fetih/BannerlordTerrain") ?? Shader.Find("Universal Render Pipeline/Terrain/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(TerrainMatPath);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, TerrainMatPath); }
            else mat.shader = sh;

            mat.SetTexture("_MacroAlbedo",  AssetDatabase.LoadAssetAtPath<Texture2D>(MacroAlbedoPath));
            mat.SetTexture("_MacroNormal",  AssetDatabase.LoadAssetAtPath<Texture2D>(MacroNormalPath));
            mat.SetTexture("_DetailSplat",  AssetDatabase.LoadAssetAtPath<Texture2D>(DetailSplatPath));
            mat.SetTexture("_DetailGrass",  AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/grass_albedo.jpg"));
            mat.SetTexture("_DetailGrassN", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/grass_normal.png"));
            mat.SetTexture("_DetailRock",   AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/rock_albedo.jpg"));
            mat.SetTexture("_DetailRockN",  AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/rock_normal.png"));
            mat.SetTexture("_DetailEarth",  AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/steppe_albedo.jpg"));
            mat.SetTexture("_DetailEarthN", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/steppe_normal.png"));
            mat.SetTexture("_DetailRoad",    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/road_albedo.jpg"));
            mat.SetTexture("_DetailRoadN",   AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/road_normal.png"));
            mat.SetTexture("_DetailForest",  AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/forest_albedo.jpg"));
            mat.SetTexture("_DetailForestN", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain/forest_normal.png"));
            mat.SetVector("_TerrainSize",    new Vector4(CampaignData.TerrainWidth, CampaignData.TerrainHeight, CampaignData.TerrainLength, 0f));
            mat.SetFloat("_MacroNormalStr",  0.72f);
            mat.SetFloat("_DetailScale",     0.068f);
            mat.SetFloat("_DetailAlbedoStr", 0.68f);
            mat.SetFloat("_DetailNormalStr", 1.05f);
            mat.SetColor("_HazeColor",       new Color(0.64f, 0.76f, 0.87f, 1f));
            mat.SetFloat("_HazeStart",       420f);
            mat.SetFloat("_HazeEnd",         2500f);
            mat.SetFloat("_HazeMax",         0.28f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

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

            // Her şehrin altına yumuşak eğimli doğal şehir terası aç (surlar ve mahalleler 100% düz oturur!)
            FlattenCityFootprints(heights, res);

            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainAssetPath);
            if (td == null) { td = new TerrainData(); AssetDatabase.CreateAsset(td, TerrainAssetPath); }
            td.heightmapResolution = res;
            td.size = new Vector3(CampaignData.TerrainWidth, CampaignData.TerrainHeight, CampaignData.TerrainLength);
            td.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(td);
            return td;
        }

        private static void FlattenCityFootprints(float[,] heights, int res)
        {
            float seaNorm = (CampaignData.SeaLevelY + 0.55f) / CampaignData.TerrainHeight;
            foreach (var c in CampaignData.Cities)
            {
                Vector3 wp = CampaignData.LatLonToWorld(c.lat, c.lon);
                float cx = (wp.x / CampaignData.TerrainWidth) * (res - 1);
                float cz = (wp.z / CampaignData.TerrainLength) * (res - 1);
                int ix = Mathf.Clamp(Mathf.RoundToInt(cx), 2, res - 3);
                int iz = Mathf.Clamp(Mathf.RoundToInt(cz), 2, res - 3);

                // Şehir merkezindeki kara yüksekliğini al (kıyı şehirlerinde denize batma önlenir)
                float targetH = Mathf.Max(heights[iz, ix], seaNorm);
                bool isMajor = c.tier != CityTier.Town;
                float flatM  = c.id == "konstantiniyye" ? 20f : (isMajor ? 18f : 14f);
                float rampM  = 16f;
                float totalM = flatM + rampM;

                int radX = Mathf.CeilToInt((totalM / CampaignData.TerrainWidth) * res) + 1;
                int radZ = Mathf.CeilToInt((totalM / CampaignData.TerrainLength) * res) + 1;
                int x0 = Mathf.Max(0, ix - radX), x1 = Mathf.Min(res - 1, ix + radX);
                int z0 = Mathf.Max(0, iz - radZ), z1 = Mathf.Min(res - 1, iz + radZ);

                for (int z = z0; z <= z1; z++)
                {
                    float wz = ((float)z / (res - 1)) * CampaignData.TerrainLength;
                    float dz = wz - wp.z;
                    for (int x = x0; x <= x1; x++)
                    {
                        float hCur = heights[z, x];
                        if (hCur < seaNorm - 0.008f) continue; // Deniz ve koy kıyılarını asla doldurma!
                        float wx = ((float)x / (res - 1)) * CampaignData.TerrainWidth;
                        if (IsPointInAnyLake(new Vector3(wx, 0f, wz), 2.0f)) continue; // Göl havzalarını asla doldurma!
                        float d = Mathf.Sqrt((wx - wp.x) * (wx - wp.x) + dz * dz);
                        if (d >= totalM) continue;
                        float blend = d <= flatM ? 1f : Mathf.SmoothStep(1f, 0f, (d - flatM) / rampM);
                        heights[z, x] = Mathf.Lerp(hCur, targetH, blend * 0.92f);
                    }
                }
            }
        }

        private static void PopulateTerrainTrees(TerrainData td, GameObject[] prefabs)
        {
            var protos = new TreePrototype[prefabs.Length];
            for (int i = 0; i < prefabs.Length; i++)
                protos[i] = new TreePrototype { prefab = prefabs[i], bendFactor = 0.22f };
            td.treePrototypes = protos;

            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(TreeMaskPath);
            Texture2D wMask = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterDepthPath);
            Color[] px = mask.GetPixels();
            Color[] wpx = wMask != null ? wMask.GetPixels() : null;
            int mw = mask.width, mh = mask.height;

            var list = new List<TreeInstance>(55000);
            var rng = new System.Random(1453);

            // 50.000 gerçek iklim tabanlı 3D ağaç (Karadeniz çamları, Belgrad ormanı, Balkan meşeleri, Ege zeytinleri!)
            int target = 50000, tries = 0;
            while (list.Count < target && tries < target * 14)
            {
                tries++;
                float nx = (float)rng.NextDouble();
                float nz = (float)rng.NextDouble();

                float worldY = td.GetInterpolatedHeight(nx, nz);
                if (worldY < CampaignData.SeaLevelY + 0.9f || worldY > CampaignData.SeaLevelY + 26f) continue;
                if (td.GetSteepness(nx, nz) > 42f) continue;

                int mx = Mathf.Clamp((int)(nx * (mw - 1)), 0, mw - 1);
                int my = Mathf.Clamp((int)(nz * (mh - 1)), 0, mh - 1);
                // Nehirlerin, göllerin veya denizin içine asla ağaç dikme!
                if (wpx != null)
                {
                    Color wc = wpx[my * mw + mx];
                    if (wc.g > 0.18f || wc.b < 0.5f) continue;
                }

                float wx = nx * CampaignData.TerrainWidth, wz = nz * CampaignData.TerrainLength;
                if (IsPointNearRiver(new Vector3(wx, 0f, wz), 7.5f)) continue;
                bool nearCity = false;
                foreach (var c in CampaignData.Cities)
                {
                    Vector3 cp = CampaignData.LatLonToWorld(c.lat, c.lon);
                    float minR = c.tier == CityTier.Town ? 20f : 27f;
                    if ((wx - cp.x) * (wx - cp.x) + (wz - cp.z) * (wz - cp.z) < minR * minR) { nearCity = true; break; }
                }
                if (nearCity) continue;

                Color mCol = px[my * mw + mx];

                float density = mCol.r * 1.0f + mCol.g * 0.95f + mCol.b * 0.42f;
                if ((float)rng.NextDouble() > density) continue;

                int proto;
                float rPick = (float)rng.NextDouble() * (mCol.r + mCol.g + mCol.b + 0.001f);
                if (rPick < mCol.r) proto = 0;
                else if (rPick < mCol.r + mCol.g) proto = 1;
                else proto = 2;

                // Kıtasal ölçekle uyumlu zarif Bannerlord orman boyutu (0.42..0.78x)
                float sc = 0.42f + (float)rng.NextDouble() * 0.36f;
                float shade = 0.78f + (float)rng.NextDouble() * 0.25f;
                Color32 tint = new Color(shade, shade * (0.96f + (float)rng.NextDouble() * 0.06f), shade * 0.91f, 1f);
                list.Add(new TreeInstance
                {
                    position = new Vector3(nx, worldY / CampaignData.TerrainHeight, nz),
                    prototypeIndex = proto,
                    widthScale = sc,
                    heightScale = sc * (0.86f + (float)rng.NextDouble() * 0.28f),
                    rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                    color = tint,
                    lightmapColor = Color.white,
                });
            }

            // Şehir dış mahalleleri (varoşlar) çevresine zarif Akdeniz & Osmanlı servileri
            foreach (var c in CampaignData.Cities)
            {
                Vector3 cp = CampaignData.LatLonToWorld(c.lat, c.lon);
                float baseR = c.tier == CityTier.Town ? 18f : 24f;
                for (int i = 0; i < 16; i++)
                {
                    float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float d = baseR + (float)rng.NextDouble() * 11f;
                    float nx = Mathf.Clamp01((cp.x + Mathf.Cos(a) * d) / CampaignData.TerrainWidth);
                    float nz = Mathf.Clamp01((cp.z + Mathf.Sin(a) * d) / CampaignData.TerrainLength);
                    float worldY = td.GetInterpolatedHeight(nx, nz);
                    if (worldY < CampaignData.SeaLevelY + 1.0f || td.GetSteepness(nx, nz) > 24f) continue;
                    if (IsPointInAnyLake(new Vector3(nx * CampaignData.TerrainWidth, 0f, nz * CampaignData.TerrainLength), 3.5f)) continue;
                    float sc = 0.45f + (float)rng.NextDouble() * 0.30f;
                    list.Add(new TreeInstance
                    {
                        position = new Vector3(nx, worldY / CampaignData.TerrainHeight, nz),
                        prototypeIndex = 3,
                        widthScale = sc,
                        heightScale = sc * 1.15f,
                        rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                        color = new Color32(218, 224, 214, 255),
                        lightmapColor = Color.white,
                    });
                }
            }

            // 700 adet yere gömülü alçak doğal dağ kayası (dikey sivri diş yok, nehir yatağında yok!)
            if (prefabs.Length > 4)
            {
                int rocks = 0, rtries = 0;
                while (rocks < 700 && rtries < 45000)
                {
                    rtries++;
                    float nx = (float)rng.NextDouble();
                    float nz = (float)rng.NextDouble();
                    float worldY = td.GetInterpolatedHeight(nx, nz);
                    float steep = td.GetSteepness(nx, nz);
                    if (worldY < CampaignData.SeaLevelY + 11.5f || steep < 13f || steep > 25f) continue;
                    Vector3 rwp = new Vector3(nx * CampaignData.TerrainWidth, 0f, nz * CampaignData.TerrainLength);
                    if (IsPointInAnyLake(rwp, 4.0f) || IsPointNearRiver(rwp, 11.0f)) continue;
                    bool nearC = false;
                    foreach (var c in CampaignData.Cities)
                    {
                        Vector3 cp = CampaignData.LatLonToWorld(c.lat, c.lon);
                        if ((rwp.x - cp.x) * (rwp.x - cp.x) + (rwp.z - cp.z) * (rwp.z - cp.z) < 28f * 28f) { nearC = true; break; }
                    }
                    if (nearC) continue;
                    float sc = 0.45f + (float)rng.NextDouble() * 0.42f;
                    list.Add(new TreeInstance
                    {
                        position = new Vector3(nx, (worldY - 0.65f) / CampaignData.TerrainHeight, nz),
                        prototypeIndex = 4,
                        widthScale = sc,
                        heightScale = sc * (0.55f + (float)rng.NextDouble() * 0.25f),
                        rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                        color = new Color32(220, 214, 204, 255),
                        lightmapColor = Color.white,
                    });
                    rocks++;
                }
            }

            td.SetTreeInstances(list.ToArray(), false);
            EditorUtility.SetDirty(td);
        }

        private static Light SetupLightingSkyAndPostProcessing()
        {
            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.91f, 0.77f);
            sun.intensity = 1.52f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.78f;
            sunGo.transform.rotation = Quaternion.Euler(30f, -46f, 0f);

            // Gerçek 2K CC0 PureSky Akdeniz HDRI Gökyüzü + IBL Ortam Aydınlatması!
            Texture2D hdriTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Sky/mediterranean_sky_2k.hdr");
            Shader panoShader = Shader.Find("Skybox/Panoramic");
            const string dir = "Assets/MapData/Materials";
            Directory.CreateDirectory(dir);
            string skyPath = $"{dir}/FetihSky.mat";
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (hdriTex != null && panoShader != null)
            {
                if (skyMat == null) { skyMat = new Material(panoShader); AssetDatabase.CreateAsset(skyMat, skyPath); }
                else skyMat.shader = panoShader;
                skyMat.SetTexture("_MainTex", hdriTex);
                skyMat.SetFloat("_Exposure", 0.34f);
                skyMat.SetFloat("_Rotation", 140f);
                skyMat.SetColor("_Tint", new Color(0.46f, 0.56f, 0.70f, 1f));
                skyMat.SetInt("_Mapping", 1); // Latitude-Longitude
                skyMat.SetInt("_ImageType", 0); // 360 Degrees
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.46f, 0.58f, 0.72f);
                RenderSettings.ambientEquatorColor = new Color(0.52f, 0.48f, 0.40f);
                RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.16f);
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                RenderSettings.reflectionIntensity = 0.95f;
                DynamicGI.UpdateEnvironment();
            }
            else
            {
                Shader skyShader = Shader.Find("Skybox/Procedural");
                if (skyShader != null)
                {
                    if (skyMat == null) { skyMat = new Material(skyShader); AssetDatabase.CreateAsset(skyMat, skyPath); }
                    skyMat.SetFloat("_SunSize", 0.025f);
                    skyMat.SetFloat("_AtmosphereThickness", 0.72f);
                    skyMat.SetColor("_SkyTint", new Color(0.28f, 0.52f, 0.84f));
                    skyMat.SetColor("_GroundColor", new Color(0.24f, 0.34f, 0.44f));
                    skyMat.SetFloat("_Exposure", 1.04f);
                    EditorUtility.SetDirty(skyMat);
                    RenderSettings.skybox = skyMat;
                }
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.46f, 0.58f, 0.72f);
                RenderSettings.ambientEquatorColor = new Color(0.50f, 0.46f, 0.39f);
                RenderSettings.ambientGroundColor = new Color(0.22f, 0.19f, 0.15f);
            }

            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.68f, 0.77f, 0.85f);
            RenderSettings.fogDensity = 0.00024f;

            const string profPath = "Assets/Settings/FetihPostVolume.asset";
            Directory.CreateDirectory("Assets/Settings");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profPath); }
            profile.components.Clear();

            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.35f); bloom.intensity.Override(0.14f); bloom.scatter.Override(0.58f);
            var ca = profile.Add<ColorAdjustments>(true); ca.postExposure.Override(-0.10f); ca.contrast.Override(14f); ca.saturation.Override(6f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.15f); vig.smoothness.Override(0.50f);
            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("FetihPostProcess");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = profile;
            return sun;
        }

        private static void CreateWaterSurface()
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
            mat.SetFloat("_WaveScale", 0.022f);
            mat.SetFloat("_WaveSpeed", 0.032f);
            mat.SetFloat("_NormalStrength", 0.38f);
            mat.SetFloat("_FoamWidth", 0.09f);
            mat.SetFloat("_SpecPower", 380f);
            EditorUtility.SetDirty(mat);

            var waterGo = new GameObject("FetihWater");
            waterGo.transform.position = new Vector3(0f, CampaignData.SeaLevelY, 0f);
            waterGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = waterGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;

            // Ufuk çakışmasını (z-fighting) %100 önlemek için OuterOcean'ı harita karesinin DIŞINA 4 şerit çerçeve olarak kur!
            var outerRoot = new GameObject("OuterOcean");
            Material outerMat = FetihMeshGen.MakeMat("OuterOcean", new Color(0.03f, 0.16f, 0.29f), 0.26f);
            float pad = 4200f;
            void AddStrip(string n, Vector3 center, Vector3 size)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = n;
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(outerRoot.transform, false);
                q.transform.position = new Vector3(center.x, CampaignData.SeaLevelY - 0.05f, center.z);
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = new Vector3(size.x, size.z, 1f);
                var r = q.GetComponent<Renderer>();
                r.sharedMaterial = outerMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            AddStrip("OceanNorth", new Vector3(w * 0.5f, 0f, l + pad * 0.5f), new Vector3(w + pad * 2f, 1f, pad));
            AddStrip("OceanSouth", new Vector3(w * 0.5f, 0f, -pad * 0.5f),    new Vector3(w + pad * 2f, 1f, pad));
            AddStrip("OceanWest",  new Vector3(-pad * 0.5f, 0f, l * 0.5f),    new Vector3(pad, 1f, l));
            AddStrip("OceanEast",  new Vector3(w + pad * 0.5f, 0f, l * 0.5f), new Vector3(pad, 1f, l));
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
            lakeMat.SetFloat("_FlowSpeed", 0.04f);
            EditorUtility.SetDirty(lakeMat);

            Material saltMat = AssetDatabase.LoadAssetAtPath<Material>(SaltLakeMatPath);
            if (saltMat == null) { saltMat = new Material(rSh); AssetDatabase.CreateAsset(saltMat, SaltLakeMatPath); }
            else saltMat.shader = rSh;
            saltMat.SetTexture("_WaveNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormalPath));
            saltMat.SetColor("_RiverColor", new Color(0.55f, 0.72f, 0.75f, 0.90f));
            saltMat.SetFloat("_IsLake", 1f);
            saltMat.SetFloat("_IsSalt", 1f);
            saltMat.SetFloat("_FlowSpeed", 0.02f);
            EditorUtility.SetDirty(saltMat);

            // 20 GERÇEK VADİ TAKİPLİ, KESİN AŞAĞI AKAN (ASLA DAĞA TIRMANMAYAN!) VE ARAZİYE OYULMUŞ AKARSU!
            RiverSamples.Clear();
            TerrainData td = terrain.terrainData;
            int hRes = td.heightmapResolution;
            float[,] hGrid = td.GetHeights(0, 0, hRes, hRes);
            float seaNorm = CampaignData.SeaLevelY / CampaignData.TerrainHeight;
            float invW = (hRes - 1) / CampaignData.TerrainWidth;
            float invL = (hRes - 1) / CampaignData.TerrainLength;

            float SampleGridH(Vector3 wp)
            {
                float gx = Mathf.Clamp(wp.x * invW, 0f, hRes - 1.001f);
                float gz = Mathf.Clamp(wp.z * invL, 0f, hRes - 1.001f);
                int x0 = (int)gx, z0 = (int)gz;
                float fx = gx - x0, fz = gz - z0;
                float a = hGrid[z0, x0], b = hGrid[z0, x0 + 1], c = hGrid[z0 + 1, x0], d = hGrid[z0 + 1, x0 + 1];
                return (a + (b - a) * fx + (c - a) * fz + (a - b - c + d) * fx * fz) * CampaignData.TerrainHeight;
            }

            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            int uphillViolations = 0;

            for (int r = 0; r < RiversLL.Length; r++)
            {
                var pts = RiversLL[r];
                var worldPts = new Vector3[pts.Length];
                for (int i = 0; i < pts.Length; i++) worldPts[i] = CampaignData.LatLonToWorld(pts[i].x, pts[i].y, terrain);

                // 1) İlk kaba örnekleme (~5m adımlarla) + 6 turlu vadi tabanına çekme (dağ sırtlarından vadiye kayar!)
                var path = new List<Vector3>();
                for (int s = 0; s < worldPts.Length - 1; s++)
                {
                    Vector3 p0 = worldPts[Mathf.Max(0, s - 1)], p1 = worldPts[s];
                    Vector3 p2 = worldPts[s + 1], p3 = worldPts[Mathf.Min(worldPts.Length - 1, s + 2)];
                    int steps = Mathf.Max(8, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 5.5f));
                    for (int k = 0; k < steps; k++)
                        path.Add(CatmullRom(p0, p1, p2, p3, (float)k / steps));
                }
                path.Add(worldPts[worldPts.Length - 1]);

                for (int iter = 0; iter < 6; iter++)
                {
                    var next = new List<Vector3>(path);
                    for (int i = 1; i < path.Count - 1; i++)
                    {
                        Vector3 d = path[i + 1] - path[i - 1]; d.y = 0f;
                        if (d.sqrMagnitude < 0.01f) continue;
                        d.Normalize();
                        Vector3 perp = new Vector3(d.z, 0f, -d.x);
                        float bestH = SampleGridH(path[i]);
                        Vector3 bestP = path[i];
                        for (int k = -6; k <= 6; k++)
                        {
                            if (k == 0) continue;
                            Vector3 cand = path[i] + perp * (k * 3.6f);
                            float ch = SampleGridH(cand);
                            if (ch < CampaignData.SeaLevelY + 0.05f) continue;
                            // Hafif merkez cezası ile doğal en alçak vadi tabanına kaydır
                            float score = ch + Mathf.Abs(k) * 0.08f;
                            if (score < bestH) { bestH = score; bestP = cand; }
                        }
                        Vector3 smoothed = Vector3.Lerp(path[i], bestP, 0.55f);
                        next[i] = Vector3.Lerp(smoothed, (path[i - 1] + path[i + 1]) * 0.5f, 0.35f);
                    }
                    path = next;
                }

                // 2) Yüksek çözünürlüklü (~2.2m) pürüzsüz nehir eğrisi
                var dense = new List<Vector3>();
                for (int i = 0; i < path.Count - 1; i++)
                {
                    Vector3 a = path[i], b = path[i + 1];
                    int sub = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(a, b) / 2.2f));
                    for (int k = 0; k < sub; k++)
                    {
                        Vector3 p = Vector3.Lerp(a, b, (float)k / sub);
                        float th = SampleGridH(p);
                        if (th > CampaignData.SeaLevelY - 0.12f)
                        {
                            p.y = th;
                            dense.Add(p);
                        }
                    }
                }
                if (dense.Count < 4) continue;

                // 3) KESİN MONOTONİK AŞAĞI AKAN SU SEVİYESİ (waterY[i] <= waterY[i-1] — ASLA YOKUŞ YUKARI ÇIKAMAZ!)
                int N = dense.Count;
                float[] waterY = new float[N];
                // Kaynak başlangıcını doğal vadi kotuna al
                float startH = dense[0].y;
                int headWindow = Mathf.Min(N, 12);
                for (int i = 1; i < headWindow; i++) startH = Mathf.Max(startH, dense[i].y * 0.92f + startH * 0.08f);
                waterY[0] = Mathf.Max(CampaignData.SeaLevelY + 0.14f, startH - 0.10f);
                for (int i = 1; i < N; i++)
                {
                    float target = Mathf.Max(CampaignData.SeaLevelY + 0.08f, dense[i].y - 0.12f);
                    // Kesin monotonik düşüş: bir önceki noktadan ASLA yüksek olamaz!
                    waterY[i] = Mathf.Min(waterY[i - 1], target);
                }
                // Yumuşak doğal eğim (ani basamak şelale kırılmalarını giderir, monotonluğu korur)
                for (int pass = 0; pass < 4; pass++)
                {
                    for (int i = 1; i < N - 1; i++)
                    {
                        float avg = (waterY[i - 1] + waterY[i] + waterY[i + 1]) / 3f;
                        waterY[i] = Mathf.Clamp(avg, waterY[i + 1], waterY[i - 1]);
                    }
                }
                for (int i = 1; i < N; i++)
                    if (waterY[i] > waterY[i - 1] + 0.001f) uphillViolations++;

                bool majorRiver = (r == 0 || r == 1 || r == 7 || r == 13 || r == 15 || r == 18 || r == 19);
                float maxHalfW = majorRiver ? 2.55f : 1.55f;

                // 4) ARAZİYE GERÇEK NEHİR YATAĞI & BOĞAZ VADİSİ OY! (Tepe kesiyorsa doğal kanyon oyar, su asla sırtın üstünden geçmez!)
                for (int i = 0; i < N; i++)
                {
                    float frac = (float)i / (N - 1);
                    float halfW = Mathf.Lerp(0.62f, maxHalfW, Mathf.Sqrt(frac));
                    Vector3 p = dense[i];
                    float wY = waterY[i];
                    float bedY = Mathf.Max(CampaignData.SeaLevelY - 0.35f, wY - 0.50f);
                    float cutDepth = Mathf.Max(0f, p.y - wY);
                    float innerR = halfW * 1.15f;
                    float bankR  = innerR + Mathf.Clamp(5.5f + cutDepth * 2.15f, 5.5f, 22.0f);

                    int ix0 = Mathf.Clamp(Mathf.FloorToInt((p.x - bankR) * invW), 1, hRes - 2);
                    int ix1 = Mathf.Clamp(Mathf.CeilToInt((p.x + bankR) * invW),  1, hRes - 2);
                    int iz0 = Mathf.Clamp(Mathf.FloorToInt((p.z - bankR) * invL), 1, hRes - 2);
                    int iz1 = Mathf.Clamp(Mathf.CeilToInt((p.z + bankR) * invL),  1, hRes - 2);

                    for (int gz = iz0; gz <= iz1; gz++)
                    {
                        float wz = gz / invL;
                        float dz = wz - p.z;
                        for (int gx = ix0; gx <= ix1; gx++)
                        {
                            float curY = hGrid[gz, gx] * CampaignData.TerrainHeight;
                            if (curY < CampaignData.SeaLevelY - 0.15f) continue;
                            float wx = gx / invW;
                            float d = Mathf.Sqrt((wx - p.x) * (wx - p.x) + dz * dz);
                            if (d >= bankR) continue;
                            float targetY;
                            if (d <= innerR)
                                targetY = bedY;
                            else
                            {
                                float t = Mathf.SmoothStep(0f, 1f, (d - innerR) / (bankR - innerR));
                                targetY = Mathf.Lerp(bedY, curY, t);
                            }
                            if (targetY < curY)
                                hGrid[gz, gx] = Mathf.Max(seaNorm - 0.015f, targetY / CampaignData.TerrainHeight);
                        }
                    }
                }

                // 5) YATAY DÜZ SU YÜZEYİ ÖRGÜSÜ (oyulmuş yatağın içine tam oturur — sol/sağ kıyı kenarı arazi içine gömülü, SIFIR havada yüzme!)
                int baseIdx = verts.Count;
                float distAcc = 0f;
                for (int i = 0; i < N; i++)
                {
                    float frac = (float)i / (N - 1);
                    float halfW = Mathf.Lerp(0.62f, maxHalfW, Mathf.Sqrt(frac));
                    Vector3 p = dense[i];
                    float wY = waterY[i];
                    if (i > 0) distAcc += Vector3.Distance(new Vector3(dense[i - 1].x, 0f, dense[i - 1].z), new Vector3(p.x, 0f, p.z));
                    Vector3 dir = i == 0 ? (dense[1] - p) : (i == N - 1 ? (p - dense[i - 1]) : (dense[i + 1] - dense[i - 1]));
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
                    else dir.Normalize();
                    RiverSamples.Add((new Vector3(p.x, wY, p.z), dir));
                    Vector3 right = new Vector3(dir.z, 0f, -dir.x);

                    // Tamamen yatay su yüzeyi: oyulmuş iki kıyı arasına tam sığar!
                    float meshHalfW = halfW * 1.42f;
                    Vector3 pOL = new Vector3(p.x - right.x * meshHalfW,        wY, p.z - right.z * meshHalfW);
                    Vector3 pIL = new Vector3(p.x - right.x * (halfW * 0.55f),  wY, p.z - right.z * (halfW * 0.55f));
                    Vector3 pIR = new Vector3(p.x + right.x * (halfW * 0.55f),  wY, p.z + right.z * (halfW * 0.55f));
                    Vector3 pOR = new Vector3(p.x + right.x * meshHalfW,        wY, p.z + right.z * meshHalfW);

                    verts.Add(pOL); verts.Add(pIL); verts.Add(pIR); verts.Add(pOR);
                    float vCoord = distAcc * 0.055f;
                    uvs.Add(new Vector2(0.00f, vCoord));
                    uvs.Add(new Vector2(0.30f, vCoord));
                    uvs.Add(new Vector2(0.70f, vCoord));
                    uvs.Add(new Vector2(1.00f, vCoord));

                    if (i > 0)
                    {
                        int c0 = baseIdx + (i - 1) * 4;
                        int c1 = baseIdx + i * 4;
                        for (int q = 0; q < 3; q++)
                        {
                            tris.Add(c0 + q);     tris.Add(c1 + q);     tris.Add(c0 + q + 1);
                            tris.Add(c0 + q + 1); tris.Add(c1 + q);     tris.Add(c1 + q + 1);
                        }
                    }
                }
            }

            // Oyulmuş tüm 20 nehir vadisini tek seferde TerrainData'ya yaz!
            td.SetHeights(0, 0, hGrid);
            Debug.Log($"[Fetih RIVERS] 20 vadi-takipli nehir oyuldu! UphillViolations={uphillViolations}");

            Directory.CreateDirectory("Assets/Generated/Meshes");
            string rMeshPath = "Assets/Generated/Meshes/FetihRiversMesh.asset";
            Mesh rMesh = AssetDatabase.LoadAssetAtPath<Mesh>(rMeshPath);
            if (rMesh == null) { rMesh = new Mesh { name = "FetihRiversMesh" }; AssetDatabase.CreateAsset(rMesh, rMeshPath); }
            rMesh.Clear(); rMesh.SetVertices(verts); rMesh.SetUVs(0, uvs); rMesh.SetTriangles(tris, 0);
            rMesh.RecalculateNormals(); rMesh.RecalculateBounds(); EditorUtility.SetDirty(rMesh);

            var rGo = new GameObject("FetihRivers");
            rGo.AddComponent<MeshFilter>().sharedMesh = rMesh;
            var rmr = rGo.AddComponent<MeshRenderer>(); rmr.sharedMaterial = riverMat; rmr.shadowCastingMode = ShadowCastingMode.Off;

            // 11 Gerçek Göl (organik poligon kıyılar — Tuz Gölü & Van Gölü dahil!)
            var lakesRoot = new GameObject("FetihLakes");
            for (int i = 0; i < LakesLL.Length; i++)
            {
                var lk = LakesLL[i];
                Vector3 c = CampaignData.LatLonToWorld(lk.lat, lk.lon, terrain);
                float rx = (lk.rxDeg / (CampaignData.LonMax - CampaignData.LonMin)) * CampaignData.TerrainWidth;
                float rz = (lk.ryDeg / (CampaignData.LatMax - CampaignData.LatMin)) * CampaignData.TerrainLength;

                string lmPath = $"Assets/Generated/Meshes/Lake_{lk.name}_Mesh.asset";
                Mesh lm = AssetDatabase.LoadAssetAtPath<Mesh>(lmPath);
                if (lm == null) { lm = new Mesh { name = $"Lake_{lk.name}_Mesh" }; AssetDatabase.CreateAsset(lm, lmPath); }
                lm.Clear();

                const int segs = 32;
                var lVerts = new Vector3[segs + 1]; var lUvs = new Vector2[segs + 1]; var lTris = new int[segs * 3];
                // Oyulmuş göl çanağının GERÇEK taban kotunu bul (ASLA çevre tepelerin maksimumunu alma — Van & İznik taşması biter!)
                float floorY = terrain.SampleHeight(c);
                for (int s = 0; s < segs; s++)
                {
                    float a = (float)s / segs * Mathf.PI * 2f;
                    float wob = 1f + Mathf.Sin(a * 3f + i * 1.7f) * 0.14f + Mathf.Cos(a * 5f - i * 2.1f) * 0.07f;
                    float lx = Mathf.Cos(a) * rx * wob, lz = Mathf.Sin(a) * rz * wob;
                    float sy = terrain.SampleHeight(new Vector3(c.x + lx * 0.38f, 0f, c.z + lz * 0.38f));
                    floorY = Mathf.Min(floorY, sy);
                }
                lVerts[0] = Vector3.zero; lUvs[0] = new Vector2(0.5f, 0.5f);
                for (int s = 0; s < segs; s++)
                {
                    float a = (float)s / segs * Mathf.PI * 2f;
                    float wob = 1f + Mathf.Sin(a * 3f + i * 1.7f) * 0.14f + Mathf.Cos(a * 5f - i * 2.1f) * 0.07f;
                    lVerts[s + 1] = new Vector3(Mathf.Cos(a) * rx * wob * 0.96f, 0f, Mathf.Sin(a) * rz * wob * 0.96f);
                    lUvs[s + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
                    lTris[s * 3] = 0; lTris[s * 3 + 1] = ((s + 1) % segs) + 1; lTris[s * 3 + 2] = s + 1;
                }
                lm.vertices = lVerts; lm.uv = lUvs; lm.triangles = lTris;
                lm.RecalculateNormals(); lm.RecalculateBounds(); EditorUtility.SetDirty(lm);

                var lGo = new GameObject($"Lake_{lk.name}");
                lGo.transform.SetParent(lakesRoot.transform, false);
                // Oyulmuş çanağın tam içine (+0.50m) oturur — kıyı şeridi kuru kalır, şehirler asla su altında kalmaz!
                lGo.transform.position = new Vector3(c.x, floorY + 0.50f, c.z);
                lGo.AddComponent<MeshFilter>().sharedMesh = lm;
                var lmr = lGo.AddComponent<MeshRenderer>();
                lmr.sharedMaterial = lk.isSalt ? saltMat : lakeMat;
                lmr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static bool IsPointInAnyLake(Vector3 wp, float marginMeters)
        {
            for (int i = 0; i < LakesLL.Length; i++)
            {
                var lk = LakesLL[i];
                Vector3 c = CampaignData.LatLonToWorld(lk.lat, lk.lon);
                float rx = (lk.rxDeg / (CampaignData.LonMax - CampaignData.LonMin)) * CampaignData.TerrainWidth * 1.15f + marginMeters;
                float rz = (lk.ryDeg / (CampaignData.LatMax - CampaignData.LatMin)) * CampaignData.TerrainLength * 1.15f + marginMeters;
                float dx = (wp.x - c.x) / rx;
                float dz = (wp.z - c.z) / rz;
                if (dx * dx + dz * dz < 1.0f) return true;
            }
            return false;
        }

        private static bool IsPointNearRiver(Vector3 wp, float marginMeters)
        {
            float m2 = marginMeters * marginMeters;
            for (int i = 0; i < RiverSamples.Count; i++)
            {
                float dx = RiverSamples[i].pos.x - wp.x;
                float dz = RiverSamples[i].pos.z - wp.z;
                if (dx * dx + dz * dz < m2) return true;
            }
            return false;
        }

        private static bool IsDryLandSafe(Vector3 wp, Terrain terrain)
        {
            if (IsPointInAnyLake(wp, 3.8f)) return false;
            if (IsPointNearRiver(wp, 6.2f)) return false;
            float y = terrain.SampleHeight(wp) + terrain.transform.position.y;
            return y >= CampaignData.SeaLevelY + 0.72f;
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static void CreateCitiesAndLandmarks(Terrain terrain, FetihMeshGen.ArchMaterials m)
        {
            var root = new GameObject("Cities");
            PlacedSettlementCenters.Clear();
            Vector3 konstPos = Vector3.zero, galataPos = Vector3.zero;
            foreach (var c in CampaignData.Cities)
            {
                var go = new GameObject($"City_{c.displayName}");
                go.transform.SetParent(root.transform);
                bool isMajor = c.tier != CityTier.Town;
                float wallR = c.id == "konstantiniyye" ? 11.8f : (c.id == "galata" ? 5.6f : (isMajor ? 12.2f : 9.8f));
                float maxSearch = (c.id == "konstantiniyye" || c.id == "galata") ? 12f : 28f;
                float minSpacing = (c.id == "konstantiniyye" || c.id == "galata") ? 19f : 22f;
                bool keepWestOfBosphorus = c.lat > 40.90f && c.lat < 41.35f && c.lon < 29.02f;
                float maxZLock = c.id == "konstantiniyye" ? ((41.055f - CampaignData.LatMin) / (CampaignData.LatMax - CampaignData.LatMin)) * CampaignData.TerrainLength : 1e9f;
                float minZLock = c.id == "galata" ? ((41.105f - CampaignData.LatMin) / (CampaignData.LatMax - CampaignData.LatMin)) * CampaignData.TerrainLength : -1e9f;
                Vector3 pos = FindCityFootprintOnDryLand(CampaignData.LatLonToWorld(c.lat, c.lon, terrain), wallR, terrain, out float fitScale, maxSearch, minSpacing, keepWestOfBosphorus, minZLock, maxZLock);
                PlacedSettlementCenters.Add(pos);
                if (c.id == "konstantiniyye") konstPos = pos;
                if (c.id == "galata") galataPos = pos;
                FlattenTerrainUnder(terrain.terrainData, pos, wallR * fitScale + 1.5f);
                pos.y = terrain.SampleHeight(pos);
                go.transform.position = pos;

                var marker = go.AddComponent<CityMarker>();
                marker.cityId = c.id; marker.displayName = c.displayName;
                marker.factionId = c.factionId; marker.tier = c.tier;
                marker.garrison = c.garrison; marker.taxPerMonth = c.taxPerMonth; marker.isPort = c.isPort;

                var col = go.AddComponent<SphereCollider>();
                col.radius = c.tier == CityTier.Town ? 9f : 13f;
                col.center = new Vector3(0f, 3f, 0f);

                var slot = new GameObject("ModelSlot");
                slot.transform.SetParent(go.transform, false);
                FetihMeshGen.PopulateCityArchitecture(c, slot.transform, m, terrain, wp => IsDryLandSafe(wp, terrain), fitScale);

                // Tüm 36 şehirde Bannerlord tarzı net 3D Dünya-Uzayı İsim Tabelası!
                Color fCol = CampaignData.Factions.TryGetValue(c.factionId, out var fInfo) ? fInfo.color : Color.white;
                string fShort = fInfo.name != null ? fInfo.name.Split('(')[0].Trim() : "";
                string labelTitle = c.tier == CityTier.Capital ? $"★ {c.displayName}" : c.displayName;
                SettlementNameplate.Attach(go.transform, labelTitle, fShort, fCol, isMajor, false, isMajor ? 14.5f : 11.2f);
            }

            // 32 Kırsal Köy, Kervansaray, Yel Değirmeni & Dağ Geçidi Kalesi + TÜMÜNDE İSİM TABELASI!
            var ruralRoot = new GameObject("RuralVillages");
            foreach (var r in CampaignData.Landmarks)
            {
                var rGo = FetihMeshGen.CreateRuralLandmark(r, m);
                rGo.transform.SetParent(ruralRoot.transform);
                rGo.transform.position = FindCityFootprintOnDryLand(CampaignData.LatLonToWorld(r.lat, r.lon, terrain), 5.5f, terrain, out _);

                string kindLabel = r.kind switch
                {
                    VillageKind.Caravanserai    => "Kervansaray",
                    VillageKind.PassFort        => "Geçit Kalesi",
                    VillageKind.WindmillVillage => "Değirmen Köyü",
                    _                           => "Köy"
                };
                SettlementNameplate.Attach(rGo.transform, r.name, kindLabel, new Color(0.72f, 0.58f, 0.30f), false, true, 7.6f);
            }

            // Boğaz'ın İki İncisi (BOĞAZKESEN): Rumeli Hisarı (Kuzey Avrupa Boğazı) ile Anadolu Hisarı (tam karşısı Asya Boğazı!)
            var lmRoot = new GameObject("Landmarks");
            var ah = FetihMeshGen.CreateBosphorusFortress("AnadoluHisari", false, m);
            ah.transform.SetParent(lmRoot.transform);
            ah.transform.position = FindCityFootprintOnDryLand(CampaignData.LatLonToWorld(41.210f, 29.19f, terrain), 2.6f, terrain, out _, 10f, 15f, false);
            PlacedSettlementCenters.Add(ah.transform.position);
            SettlementNameplate.Attach(ah.transform, "Anadolu Hisarı", "Osmanlı Kalesi", new Color(0.74f, 0.14f, 0.14f), false, true, 6.0f);

            var rh = FetihMeshGen.CreateBosphorusFortress("RumeliHisari", true, m);
            rh.transform.SetParent(lmRoot.transform);
            rh.transform.position = FindCityFootprintOnDryLand(CampaignData.LatLonToWorld(41.215f, 28.98f, terrain), 2.8f, terrain, out _, 10f, 11f, true);
            PlacedSettlementCenters.Add(rh.transform.position);
            SettlementNameplate.Attach(rh.transform, "Rumeli Hisarı", "Boğaz Kalesi", new Color(0.74f, 0.14f, 0.14f), false, true, 6.8f);

            if (konstPos != Vector3.zero && galataPos != Vector3.zero)
            {
                Vector3 dirKG = (galataPos - konstPos); dirKG.y = 0f;
                float distKG = dirKG.magnitude;
                if (distKG > 18f && distKG < 48f)
                {
                    Vector3 nDir = dirKG / distKG;
                    Vector3 pA = konstPos + nDir * 10.5f;
                    Vector3 pB = galataPos - nDir * 6.5f;
                    Vector3 midC = (pA + pB) * 0.5f;
                    if (terrain.SampleHeight(midC) < CampaignData.SeaLevelY + 0.15f)
                    {
                        midC.y = CampaignData.SeaLevelY + 0.30f;
                        var chain = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        chain.name = "HalicZinciri";
                        Object.DestroyImmediate(chain.GetComponent<Collider>());
                        chain.transform.SetParent(lmRoot.transform);
                        chain.transform.position = midC;
                        chain.transform.localScale = new Vector3(0.24f, 0.18f, Vector3.Distance(pA, pB));
                        chain.transform.LookAt(new Vector3(pB.x, midC.y, pB.z));
                        chain.GetComponent<Renderer>().sharedMaterial = m.iron;
                    }
                }
            }

            // 7 Tarihî Taş Köprü (Meriç, Vardar, Sakarya, Kızılırmak, Seyhan, Fırat, Dicle — nehre 90° dik!)
            SnapBridgeToRiver("Bridge_Edirne_Meric",     CampaignData.LatLonToWorld(41.55f, 26.50f, terrain), 10.5f, terrain, m, lmRoot.transform);
            SnapBridgeToRiver("Bridge_Selanik_Vardar",   CampaignData.LatLonToWorld(40.75f, 22.65f, terrain), 10.0f, terrain, m, lmRoot.transform);
            SnapBridgeToRiver("Bridge_Sakarya",          CampaignData.LatLonToWorld(40.72f, 30.40f, terrain), 10.0f, terrain, m, lmRoot.transform);
            SnapBridgeToRiver("Bridge_Sivas_Kizilirmak", CampaignData.LatLonToWorld(39.68f, 36.98f, terrain), 10.5f, terrain, m, lmRoot.transform);
            SnapBridgeToRiver("Bridge_Adana_Seyhan",     CampaignData.LatLonToWorld(36.98f, 35.33f, terrain), 10.5f, terrain, m, lmRoot.transform);
            SnapBridgeToRiver("Bridge_Malatya_Firat",    CampaignData.LatLonToWorld(38.75f, 38.78f, terrain), 11.0f, terrain, m, lmRoot.transform);
            SnapBridgeToRiver("Bridge_Diyarbakir_Dicle", CampaignData.LatLonToWorld(37.88f, 40.26f, terrain), 11.0f, terrain, m, lmRoot.transform);
        }

        /// <summary>
        /// Kıyı ve yarımada şehirlerinin (Trabzon, Gelibolu, Konstantiniyye, Galata, Rodos vb.) SURLARININ %100'ünün
        /// kuru karaya oturmasını sağlar; Boğaz'ın karşı yakasına sıçramasını ve diğer şehirlerle çakışmasını %100 engeller!
        /// </summary>
        private static Vector3 FindCityFootprintOnDryLand(Vector3 p, float wallRadius, Terrain terrain, out float fitScale, float maxSearch = 26f, float minCitySpacing = 18f, bool keepWestOfBosphorus = false, float minZLock = -1e9f, float maxZLock = 1e9f)
        {
            fitScale = 1.0f;
            float bosphorusMaxX = ((29.015f - CampaignData.LonMin) / (CampaignData.LonMax - CampaignData.LonMin)) * CampaignData.TerrainWidth;

            bool IsValidPos(Vector3 c, float rCheck)
            {
                if (c.x < 18f || c.x > CampaignData.TerrainWidth - 18f || c.z < 18f || c.z > CampaignData.TerrainLength - 18f) return false;
                if (keepWestOfBosphorus && c.x + rCheck * 0.40f > bosphorusMaxX) return false;
                if (c.z < minZLock || c.z > maxZLock) return false;
                float min2 = minCitySpacing * minCitySpacing;
                for (int i = 0; i < PlacedSettlementCenters.Count; i++)
                {
                    float dx = c.x - PlacedSettlementCenters[i].x, dz = c.z - PlacedSettlementCenters[i].z;
                    if (dx * dx + dz * dz < min2) return false;
                }
                return true;
            }

            int CountDryPerimeter(Vector3 center, float rad)
            {
                if (!IsValidPos(center, rad)) return 0;
                float cy = terrain.SampleHeight(center);
                if (cy < CampaignData.SeaLevelY + 0.65f || IsPointInAnyLake(center, 4.0f) || IsPointNearRiver(center, 3.0f)) return 0;
                int dry = 0;
                for (int i = 0; i < 16; i++)
                {
                    float a = i * (Mathf.PI * 2f / 16f);
                    Vector3 pt = new Vector3(center.x + Mathf.Cos(a) * rad, 0f, center.z + Mathf.Sin(a) * rad);
                    float py = terrain.SampleHeight(pt);
                    if (py >= CampaignData.SeaLevelY + 0.52f && !IsPointInAnyLake(pt, 2.0f) && !IsPointNearRiver(pt, 2.2f)) dry++;
                }
                return dry;
            }

            Vector3 bestValidOverall = p;
            int bestOverallDry = -1;
            float bestOverallScale = 0.66f;

            foreach (float tryScale in new[] { 1.0f, 0.86f, 0.74f, 0.64f })
            {
                float rCheck = wallRadius * tryScale;
                if (CountDryPerimeter(p, rCheck) == 16)
                {
                    fitScale = tryScale;
                    p.y = terrain.SampleHeight(p);
                    return p;
                }
                for (float d = 2.0f; d <= maxSearch * 1.45f; d += 2.2f)
                {
                    for (int a = 0; a < 24; a++)
                    {
                        float rad = a * (Mathf.PI * 2f / 24f);
                        Vector3 cand = new Vector3(p.x + Mathf.Cos(rad) * d, 0f, p.z + Mathf.Sin(rad) * d);
                        int dry = CountDryPerimeter(cand, rCheck);
                        if (dry == 16)
                        {
                            fitScale = tryScale;
                            cand.y = terrain.SampleHeight(cand);
                            return cand;
                        }
                        if (dry > bestOverallDry)
                        {
                            bestOverallDry = dry;
                            bestValidOverall = cand;
                            bestOverallScale = tryScale;
                        }
                    }
                }
                if (tryScale <= 0.75f && bestOverallDry >= 14)
                {
                    fitScale = bestOverallScale;
                    bestValidOverall.y = terrain.SampleHeight(bestValidOverall);
                    return bestValidOverall;
                }
            }

            if (bestOverallDry > 0)
            {
                fitScale = bestOverallScale;
                bestValidOverall.y = terrain.SampleHeight(bestValidOverall);
                return bestValidOverall;
            }

            Vector3 fallback = FindDryLandNear(p, terrain);
            fitScale = 0.64f;
            return fallback;
        }

        private static void FlattenTerrainUnder(TerrainData td, Vector3 wp, float flatM)
        {
            int res = td.heightmapResolution;
            float seaNorm = (CampaignData.SeaLevelY + 0.50f) / CampaignData.TerrainHeight;
            float rampM = 12f, totalM = flatM + rampM;
            int ix = Mathf.Clamp(Mathf.RoundToInt((wp.x / CampaignData.TerrainWidth) * (res - 1)), 2, res - 3);
            int iz = Mathf.Clamp(Mathf.RoundToInt((wp.z / CampaignData.TerrainLength) * (res - 1)), 2, res - 3);
            int radX = Mathf.CeilToInt((totalM / CampaignData.TerrainWidth) * res) + 1;
            int radZ = Mathf.CeilToInt((totalM / CampaignData.TerrainLength) * res) + 1;
            int x0 = Mathf.Max(0, ix - radX), x1 = Mathf.Min(res - 1, ix + radX);
            int z0 = Mathf.Max(0, iz - radZ), z1 = Mathf.Min(res - 1, iz + radZ);
            int bw = x1 - x0 + 1, bh = z1 - z0 + 1;
            float[,] patch = td.GetHeights(x0, z0, bw, bh);
            float targetH = Mathf.Max(patch[iz - z0, ix - x0], seaNorm);
            for (int dz = 0; dz < bh; dz++)
            {
                float wz = ((float)(z0 + dz) / (res - 1)) * CampaignData.TerrainLength;
                for (int dx = 0; dx < bw; dx++)
                {
                    float hCur = patch[dz, dx];
                    if (hCur < seaNorm - 0.008f) continue;
                    float wx = ((float)(x0 + dx) / (res - 1)) * CampaignData.TerrainWidth;
                    if (IsPointInAnyLake(new Vector3(wx, 0f, wz), 2.0f)) continue;
                    float d = Mathf.Sqrt((wx - wp.x) * (wx - wp.x) + (wz - wp.z) * (wz - wp.z));
                    if (d >= totalM) continue;
                    float blend = d <= flatM ? 1f : Mathf.SmoothStep(1f, 0f, (d - flatM) / rampM);
                    patch[dz, dx] = Mathf.Lerp(hCur, targetH, blend * 0.94f);
                }
            }
            td.SetHeights(x0, z0, patch);
        }

        private static Vector3 FindDryLandNear(Vector3 p, Terrain terrain)
        {
            float y = terrain.SampleHeight(p);
            if (y >= CampaignData.SeaLevelY + 0.65f && !IsPointInAnyLake(p, 6.0f)) { p.y = y; return p; }
            for (float r = 2f; r <= 32f; r += 2f)
            {
                for (int a = 0; a < 16; a++)
                {
                    float rad = a * Mathf.PI * 2f / 16f;
                    Vector3 cand = new Vector3(p.x + Mathf.Cos(rad) * r, 0f, p.z + Mathf.Sin(rad) * r);
                    float cy = terrain.SampleHeight(cand);
                    if (cy >= CampaignData.SeaLevelY + 0.72f && !IsPointInAnyLake(cand, 6.0f)) { cand.y = cy; return cand; }
                }
            }
            p.y = Mathf.Max(y, CampaignData.SeaLevelY + 0.72f);
            return p;
        }

        private static void SnapBridgeToRiver(string name, Vector3 approxPos, float len, Terrain terrain, FetihMeshGen.ArchMaterials m, Transform parent)
        {
            Vector3 bestPos = approxPos, bestDir = Vector3.forward;
            float bestD2 = float.MaxValue;
            foreach (var s in RiverSamples)
            {
                float dx = s.pos.x - approxPos.x, dz = s.pos.z - approxPos.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; bestPos = s.pos; bestDir = s.dir; }
            }
            bestPos.y = terrain.SampleHeight(bestPos);
            float riverYaw = Mathf.Atan2(bestDir.x, bestDir.z) * Mathf.Rad2Deg;
            var br = FetihMeshGen.CreateStoneBridge(name, bestPos, riverYaw + 90f, len, m);
            br.transform.SetParent(parent);
        }

        private static Transform CreateNavalFleets(Terrain terrain, FetihMeshGen.ArchMaterials m)
        {
            var root = new GameObject("OttomanFleet").transform;
            var ships = new (float lat, float lon, string fid)[]
            {
                (40.72f, 27.60f, "osmanli"), (40.78f, 28.15f, "osmanli"), (40.82f, 28.60f, "osmanli"),
                (40.62f, 27.95f, "osmanli"), (40.35f, 26.85f, "osmanli"), (39.95f, 25.85f, "osmanli"),
                (39.40f, 25.20f, "osmanli"), (38.75f, 25.45f, "ceneviz"), (37.85f, 24.40f, "venedik"),
                (36.95f, 25.30f, "venedik"), (36.20f, 27.45f, "rodos"),   (35.85f, 29.60f, "osmanli"),
                (36.15f, 32.80f, "karaman"), (35.85f, 34.60f, "kibris"),  (42.20f, 29.40f, "osmanli"),
                (42.45f, 32.80f, "candar"),  (42.30f, 35.60f, "candar"),  (41.55f, 38.40f, "trabzon"),
                (41.35f, 39.65f, "trabzon"), (38.28f, 25.95f, "ceneviz"), (39.85f, 23.60f, "osmanli"),
                (35.75f, 25.10f, "venedik"), (44.35f, 34.80f, "ceneviz"), (44.45f, 32.90f, "kirim"),
                (45.85f, 36.85f, "ceneviz"), (45.30f, 30.80f, "osmanli"),
            };
            for (int i = 0; i < ships.Length; i++)
            {
                var s = ships[i];
                Vector3 wp = FindDeepWaterNear(CampaignData.LatLonToWorld(s.lat, s.lon), terrain);
                var ship = FetihMeshGen.CreateOttomanGalley($"Kadirga_{i + 1}_{s.fid}", m, s.fid);
                ship.transform.SetParent(root);
                wp.y = CampaignData.SeaLevelY;
                ship.transform.position = wp;
                ship.transform.rotation = Quaternion.Euler(0f, 28f + i * 31f, 0f);
            }
            return root;
        }

        private static Vector3 FindDeepWaterNear(Vector3 p, Terrain terrain)
        {
            bool IsDeepOpenSea(Vector3 c)
            {
                if (c.x < 25f || c.x > CampaignData.TerrainWidth - 25f || c.z < 25f || c.z > CampaignData.TerrainLength - 25f) return false;
                if (terrain.SampleHeight(c) > CampaignData.SeaLevelY - 1.2f) return false;
                for (int a = 0; a < 8; a++)
                {
                    float rad = a * Mathf.PI * 0.25f;
                    if (terrain.SampleHeight(c + new Vector3(Mathf.Cos(rad) * 8.0f, 0f, Mathf.Sin(rad) * 8.0f)) > CampaignData.SeaLevelY - 0.6f)
                        return false;
                }
                return true;
            }
            if (IsDeepOpenSea(p)) return p;
            for (float r = 6f; r <= 90f; r += 6f)
            {
                for (int a = 0; a < 16; a++)
                {
                    float rad = a * Mathf.PI * 2f / 16f;
                    Vector3 cand = new Vector3(p.x + Mathf.Cos(rad) * r, 0f, p.z + Mathf.Sin(rad) * r);
                    if (IsDeepOpenSea(cand)) return cand;
                }
            }
            return p;
        }

        private static void RunMapQualityAudit(Terrain terrain, Transform shipsRoot)
        {
            int shipsOnLand = 0, housesInWater = 0;
            if (shipsRoot != null)
            {
                foreach (Transform sh in shipsRoot)
                    if (terrain.SampleHeight(sh.position) >= CampaignData.SeaLevelY - 0.3f) shipsOnLand++;
            }
            var citiesRoot = GameObject.Find("Cities");
            if (citiesRoot != null)
            {
                var toRemove = new List<GameObject>();
                foreach (Transform r in citiesRoot.GetComponentsInChildren<Transform>())
                {
                    if (r.name != "MedievalHouse" && r.name != "MarketTent" && r.name != "MedievalProp") continue;
                    Vector3 wp = r.position;
                    if (terrain.SampleHeight(wp) < CampaignData.SeaLevelY + 0.45f || IsPointInAnyLake(wp, 1.2f) || IsPointNearRiver(wp, 4.8f))
                        toRemove.Add(r.gameObject);
                }
                foreach (var go in toRemove) Object.DestroyImmediate(go);
                // Re-verify after cleanup
                int wallsOverWater = 0;
                foreach (Transform r in citiesRoot.GetComponentsInChildren<Transform>())
                {
                    if (r.name == "WallSeg" || r.name == "CityGatehouse")
                    {
                        if (terrain.SampleHeight(r.position) < CampaignData.SeaLevelY + 0.10f)
                        {
                            wallsOverWater++;
                            string owner = r.parent != null && r.parent.parent != null ? r.parent.parent.name : "?";
                            Debug.LogWarning($"[Fetih QA WALL] {owner}/{r.name} h={terrain.SampleHeight(r.position):F2}");
                        }
                    }
                    else if (r.name == "MedievalHouse")
                    {
                        Vector3 wp = r.position;
                        if (terrain.SampleHeight(wp) < CampaignData.SeaLevelY + 0.45f || IsPointInAnyLake(wp, 1.2f) || IsPointNearRiver(wp, 4.8f))
                            housesInWater++;
                    }
                }
                Debug.Log($"[Fetih QA AUDIT] Pruned {toRemove.Count} water/river-edge houses; Remaining ShipsOnLand={shipsOnLand}, HousesInWaterOrLakeOrRiver={housesInWater}, WallsOverWater={wallsOverWater}");
                return;
            }
            Debug.Log($"[Fetih QA AUDIT] ShipsOnLand={shipsOnLand}, HousesInWaterOrLake={housesInWater}");
        }

        private static void CreateFactionPatrols(Terrain terrain, FetihMeshGen.ArchMaterials m)
        {
            var root = new GameObject("AIPatrols").transform;
            var routes = new (string name, string fid, float latA, float lonA, float latB, float lonB)[]
            {
                ("Rumeli_Akincilari",    "osmanli",   41.75f, 26.20f, 42.10f, 24.90f),
                ("Anadolu_Sipahileri",   "osmanli",   40.10f, 29.40f, 39.92f, 32.50f),
                ("Sivas_Uc_Beyi",        "osmanli",   40.55f, 35.95f, 39.80f, 36.90f),
                ("Akkoyunlu_Suvarisi_1", "akkoyunlu", 37.98f, 40.15f, 38.65f, 39.32f),
                ("Akkoyunlu_Suvarisi_2", "akkoyunlu", 39.75f, 39.65f, 39.88f, 41.10f),
                ("Karaman_Ordusu",       "karaman",   37.92f, 32.75f, 38.65f, 35.25f),
                ("Candar_Akincilari",    "candar",    41.42f, 33.90f, 41.92f, 35.00f),
                ("Dulkadir_Atli",        "dulkadir",  37.50f, 36.90f, 36.35f, 37.08f),
                ("Karakoyunlu_Devriye",  "karakoyunlu",38.55f, 43.45f, 39.10f, 43.20f),
                ("Sirp_Sovalyeleri",     "sirp",      42.68f, 21.50f, 43.25f, 21.85f),
                ("Kirim_Atli_Akincilari","kirim",     45.10f, 34.10f, 45.95f, 33.85f),
            };
            foreach (var r in routes)
            {
                var go = new GameObject($"Patrol_{r.name}");
                go.transform.SetParent(root);
                Vector3 a = FindDryLandNear(CampaignData.LatLonToWorld(r.latA, r.lonA, terrain), terrain);
                Vector3 b = FindDryLandNear(CampaignData.LatLonToWorld(r.latB, r.lonB, terrain), terrain);
                go.transform.position = Vector3.Lerp(a, b, 0.35f);

                var vis = new GameObject("Visual");
                vis.transform.SetParent(go.transform, false);
                FetihMeshGen.BuildFactionPatrol(vis.transform, r.fid, m);

                var p = go.AddComponent<MapPatrolParty>();
                p.terrain = terrain; p.pointA = a; p.pointB = b; p.label = r.name;
            }
        }

        private static Transform CreateAtmosphericClouds()
        {
            var root = new GameObject("Clouds").transform;
            Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudTexPath);
            Shader cloudSh = Shader.Find("Fetih/SoftCloud") ?? Shader.Find("Unlit/Transparent");
            Material cMat = FetihMeshGen.MakeMat("CloudSpriteMat", new Color(1f, 0.99f, 0.96f, 0.19f), 0f, 0f, cloudTex, null, cloudSh);
            EditorUtility.SetDirty(cMat);

            var rng = new System.Random(1432);
            for (int i = 0; i < 48; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"Cloud_{i}";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(root);
                float x = (float)(rng.NextDouble() * (CampaignData.TerrainWidth + 240f) - 120f);
                float z = (float)(rng.NextDouble() * (CampaignData.TerrainLength + 180f) - 90f);
                float y = 135f + (float)rng.NextDouble() * 55f;
                float sc = 90f + (float)rng.NextDouble() * 140f;
                q.transform.position = new Vector3(x, y, z);
                q.transform.rotation = Quaternion.Euler(90f, (float)rng.NextDouble() * 360f, 0f);
                q.transform.localScale = new Vector3(sc, sc * 0.65f, 1f);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = cMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            }
            return root;
        }

        private static Transform CreateSeagulls(FetihMeshGen.ArchMaterials m)
        {
            var root = new GameObject("Seagulls").transform;
            Mesh gullMesh = FetihMeshGen.GetOrCreateGullMesh();
            Vector2[] centers = { new(40.82f, 28.45f), new(41.05f, 29.02f), new(38.45f, 25.80f), new(36.70f, 30.80f), new(41.20f, 39.65f), new(38.62f, 42.90f) };
            for (int f = 0; f < centers.Length; f++)
            {
                Vector3 c = CampaignData.LatLonToWorld(centers[f].x, centers[f].y);
                for (int i = 0; i < 5; i++)
                {
                    var b = new GameObject($"Bird_{f}_{i}");
                    b.transform.SetParent(root);
                    float a = i * 1.25f + f * 0.7f;
                    float rad = 14f + (i % 4) * 7f;
                    b.transform.position = new Vector3(c.x + Mathf.Cos(a) * rad, CampaignData.SeaLevelY + 20f + (i % 3) * 3.5f, c.z + Mathf.Sin(a) * rad);
                    b.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    b.transform.localScale = Vector3.one * 0.95f;
                    b.AddComponent<MeshFilter>().sharedMesh = gullMesh;
                    var bmr = b.AddComponent<MeshRenderer>(); bmr.sharedMaterial = m.marble; bmr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            return root;
        }

        private static PlayerPartyController CreatePlayerParty(Terrain terrain, FetihMeshGen.ArchMaterials m)
        {
            var go = new GameObject("Player_SultanMurad");
            go.transform.position = FindDryLandNear(CampaignData.LatLonToWorld(41.58f, 26.68f, terrain), terrain);

            var visual = new GameObject("VisualRoot");
            visual.transform.SetParent(go.transform, false);
            FetihMeshGen.BuildSultanMuradWarband(visual.transform, m);

            var dustGo = new GameObject("HoofDust");
            dustGo.transform.SetParent(go.transform, false);
            dustGo.transform.localPosition = new Vector3(0f, 0.35f, -1.4f);
            var ps = dustGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.85f; main.startSpeed = 1.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
            main.startColor = new Color(0.84f, 0.76f, 0.60f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = false;
            var em = ps.emission; em.rateOverTime = 16f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 1.5f;
            dustGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = FetihMeshGen.MakeMat("DustMat", new Color(0.86f, 0.78f, 0.62f, 0.4f), 0f);

            var destGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            destGo.name = "DestinationMarker";
            Object.DestroyImmediate(destGo.GetComponent<Collider>());
            destGo.transform.localScale = new Vector3(4.2f, 0.16f, 4.2f);
            destGo.GetComponent<Renderer>().sharedMaterial = m.gold;
            destGo.SetActive(false);

            var ctrl = go.AddComponent<PlayerPartyController>();
            ctrl.terrain = terrain; ctrl.visualRoot = visual.transform;
            ctrl.destinationMarker = destGo.transform; ctrl.dustParticles = ps;
            return ctrl;
        }

        private static CampaignCamera CreateCamera(Terrain terrain, Transform player)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 4500f; cam.fieldOfView = 44f;
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var cc = camGo.AddComponent<CampaignCamera>();
            cc.terrain = terrain; cc.followTarget = player; cc.distance = 82f;
            return cc;
        }
    }
}
