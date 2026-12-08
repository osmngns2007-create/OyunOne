using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Fetih.Campaign;

namespace Fetih.EditorTools
{
    /// <summary>
    /// Tek tıkla Unity Sefer Haritası sahnesini (Terrain + 16-bit RAW + 2K Albedo/Normal +
    /// Gerçekçi Su Shader'ı + 18 Şehir + Murad Han Karakteri + Bannerlord Kamera) kurar.
    /// Menü: Fetih -> 1. Sefer Haritasını Kur
    /// </summary>
    public static class FetihMapBuilder
    {
        private const string HeightmapRawPath = "Assets/MapData/heightmap.raw";
        private const string AlbedoPath       = "Assets/MapData/albedo.jpg";
        private const string NormalPath       = "Assets/MapData/normal.jpg";
        private const string WaterDepthPath   = "Assets/MapData/water_depth.png";
        private const string TerrainAssetPath = "Assets/MapData/FetihTerrain.asset";
        private const string LayerAssetPath   = "Assets/MapData/FetihTerrainLayer.terrainlayer";
        private const string WaterMatPath     = "Assets/MapData/FetihWaterMat.mat";
        private const string WaterMeshPath    = "Assets/MapData/WaterMesh.asset";
        private const string ScenePath        = "Assets/Scenes/CampaignMap.unity";

        [MenuItem("Fetih/1. Sefer Haritasını Kur (Bannerlord Haritası)")]
        public static void BuildCampaignScene()
        {
            if (!File.Exists(HeightmapRawPath))
            {
                EditorUtility.DisplayDialog("Eksik Dosya",
                    $"Yükseklik haritası bulunamadı:\n{HeightmapRawPath}", "Tamam");
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("Fetih Harita Kurucu", "Render Pipeline (URP) ayarlanıyor...", 0.08f);
                EnsureRenderPipelineAssigned();

                EditorUtility.DisplayProgressBar("Fetih Harita Kurucu", "Harita dokuları ayarlanıyor...", 0.15f);
                ConfigureTextures();

                EditorUtility.DisplayProgressBar("Fetih Harita Kurucu", "16-bit 3D arazi oluşturuluyor...", 0.35f);
                TerrainData terrainData = CreateOrUpdateTerrainData();

                EditorUtility.DisplayProgressBar("Fetih Harita Kurucu", "Sahne, deniz ve ışıklandırma kuruluyor...", 0.60f);
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                SetupLightingAndSky();

                GameObject terrainGo = Terrain.CreateTerrainGameObject(terrainData);
                terrainGo.name = "FetihTerrain";
                terrainGo.transform.position = Vector3.zero;
                Terrain terrain = terrainGo.GetComponent<Terrain>();
                terrain.heightmapPixelError = 3f;
                terrain.drawInstanced = true;

                CreateWaterSurface();

                EditorUtility.DisplayProgressBar("Fetih Harita Kurucu", "18 tarihî şehir ve Murad Han yerleştiriliyor...", 0.82f);
                CreateCities(terrain);
                PlayerPartyController player = CreatePlayerParty(terrain);
                CampaignCamera cam = CreateCamera(terrain, player.transform);

                // HUD
                var hudGo = new GameObject("CampaignHUD");
                var hud = hudGo.AddComponent<CampaignHUD>();
                hud.player = player;
                hud.campaignCamera = cam;

                // Sahneyi kaydet ve Build Settings'e ekle
                Directory.CreateDirectory("Assets/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog(
                    "Fetih — Sefer Haritası Hazır!",
                    "16-bit gerçekçi Balkanlar–Marmara–Anadolu haritası, deniz shader'ı, 18 şehir ve Sultan II. Murad karakteri kuruldu.\n\n" +
                    "Şimdi üstten Play (▶) tuşuna basıp haritada gezebilirsin!\n" +
                    "• Sol Tık / WASD: Karakteri yürüt\n" +
                    "• Sağ Tık / Q-E: Kamerayı döndür\n" +
                    "• Tekerlek: Yakınlaş / Uzaklaş",
                    "Harika!"
                );
            }
            catch (System.Exception ex)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Kurulum Hatası", ex.Message, "Tamam");
            }
        }

        private static void ConfigureTextures()
        {
            if (AssetImporter.GetAtPath(AlbedoPath) is TextureImporter alb)
            {
                alb.textureType = TextureImporterType.Default;
                alb.sRGBTexture = true;
                alb.maxTextureSize = 2048;
                alb.wrapMode = TextureWrapMode.Clamp;
                alb.anisoLevel = 8;
                alb.textureCompression = TextureImporterCompression.CompressedHQ;
                alb.SaveAndReimport();
            }

            if (AssetImporter.GetAtPath(NormalPath) is TextureImporter nrm)
            {
                nrm.textureType = TextureImporterType.NormalMap;
                nrm.maxTextureSize = 2048;
                nrm.wrapMode = TextureWrapMode.Clamp;
                nrm.anisoLevel = 8;
                nrm.SaveAndReimport();
            }

            if (AssetImporter.GetAtPath(WaterDepthPath) is TextureImporter dep)
            {
                dep.textureType = TextureImporterType.Default;
                dep.sRGBTexture = false;
                dep.maxTextureSize = 1024;
                dep.wrapMode = TextureWrapMode.Clamp;
                dep.mipmapEnabled = false;
                dep.textureCompression = TextureImporterCompression.Uncompressed;
                dep.SaveAndReimport();
            }
        }

        private static TerrainData CreateOrUpdateTerrainData()
        {
            const int res = 1025;
            byte[] raw = File.ReadAllBytes(HeightmapRawPath);
            float[,] heights = new float[res, res];

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    int o = (y * res + x) * 2;
                    ushort val = (ushort)(raw[o] | (raw[o + 1] << 8));
                    heights[y, x] = val / 65535f;
                }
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

            // 2K uydu-atlas dokusu ve normal haritası (1:1 haritaya oturur)
            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(LayerAssetPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, LayerAssetPath);
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath);
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
            layer.normalScale = 1.35f;
            layer.tileSize = new Vector2(CampaignData.TerrainWidth, CampaignData.TerrainLength);
            layer.tileOffset = Vector2.zero;
            layer.smoothness = 0.06f;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);

            td.terrainLayers = new[] { layer };
            EditorUtility.SetDirty(td);
            return td;
        }

        private static void EnsureRenderPipelineAssigned()
        {
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            // Unity'nin Assets içine oluşturduğu URP Asset'i otomatik bağla
            string[] guids = AssetDatabase.FindAssets("t:RenderPipelineAsset");
            if (guids.Length > 0)
            {
                var rp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
                if (rp != null)
                {
                    GraphicsSettings.defaultRenderPipeline = rp;
                    QualitySettings.renderPipeline = rp;
                }
            }
        }

        private static void SetupLightingAndSky()
        {
            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.93f, 0.80f);
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);

            // Gerçekçi Akdeniz gökyüzü (pembe gökyüzünü tamamen önler)
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                const string dir = "Assets/MapData/Materials";
                Directory.CreateDirectory(dir);
                string skyPath = $"{dir}/FetihSky.mat";
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null)
                {
                    skyMat = new Material(skyShader);
                    AssetDatabase.CreateAsset(skyMat, skyPath);
                }
                skyMat.SetFloat("_SunSize", 0.03f);
                skyMat.SetFloat("_AtmosphereThickness", 1.15f);
                skyMat.SetColor("_SkyTint", new Color(0.38f, 0.56f, 0.78f));
                skyMat.SetColor("_GroundColor", new Color(0.32f, 0.34f, 0.36f));
                skyMat.SetFloat("_Exposure", 1.15f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.70f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.66f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.19f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.83f, 0.87f);
            RenderSettings.fogDensity = 0.00045f;
        }

        private static void CreateWaterSurface()
        {
            // Birebir (0,0)-(W,L) UV eşleşmeli özel deniz düzlemi
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(WaterMeshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "FetihWaterMesh" };
                AssetDatabase.CreateAsset(mesh, WaterMeshPath);
            }
            float w = CampaignData.TerrainWidth;
            float l = CampaignData.TerrainLength;
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(w,  0f, 0f),
                new Vector3(0f, 0f, l),
                new Vector3(w,  0f, l),
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            Shader waterShader = Shader.Find("Fetih/RealisticWater");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
            if (mat == null)
            {
                mat = new Material(waterShader != null ? waterShader : GetLitShader());
                AssetDatabase.CreateAsset(mat, WaterMatPath);
            }
            else if (waterShader != null)
            {
                mat.shader = waterShader;
            }
            mat.SetTexture("_DepthTex", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterDepthPath));
            mat.SetFloat("_WaveScale", 0.09f);
            mat.SetFloat("_WaveSpeed", 0.35f);
            mat.SetFloat("_FoamWidth", 0.09f);
            mat.SetFloat("_SpecPower", 320f);
            EditorUtility.SetDirty(mat);

            var waterGo = new GameObject("FetihWater");
            waterGo.transform.position = new Vector3(0f, CampaignData.SeaLevelY, 0f);
            waterGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = waterGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Harita dışına uzanan derin okyanus eteği
            var outerGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            outerGo.name = "OuterOcean";
            Object.DestroyImmediate(outerGo.GetComponent<Collider>());
            outerGo.transform.position = new Vector3(w * 0.5f, CampaignData.SeaLevelY - 0.35f, l * 0.5f);
            outerGo.transform.localScale = new Vector3(600f, 1f, 600f);
            outerGo.GetComponent<Renderer>().sharedMaterial = GetOrCreateSolidMat("OuterOcean", new Color(0.04f, 0.19f, 0.31f), 0.25f);
        }

        private static void CreateCities(Terrain terrain)
        {
            var root = new GameObject("Cities");
            Material stoneMat = GetOrCreateSolidMat("CityStone", new Color(0.84f, 0.79f, 0.68f), 0.12f);
            Material domeMat  = GetOrCreateSolidMat("CityDome",  new Color(0.56f, 0.61f, 0.65f), 0.55f);
            Material roofMat  = GetOrCreateSolidMat("CityRoof",  new Color(0.68f, 0.31f, 0.19f), 0.15f);
            Material goldMat  = GetOrCreateSolidMat("GoldTrim",  new Color(0.88f, 0.72f, 0.25f), 0.75f);

            foreach (var c in CampaignData.Cities)
            {
                var go = new GameObject($"City_{c.displayName}");
                go.transform.SetParent(root.transform);
                Vector3 pos = CampaignData.PxToWorld(c.px, c.py, terrain);
                pos.y = Mathf.Max(pos.y, CampaignData.SeaLevelY + 0.8f);
                go.transform.position = pos;

                var marker = go.AddComponent<CityMarker>();
                marker.cityId = c.id;
                marker.displayName = c.displayName;
                marker.factionId = c.factionId;
                marker.tier = c.tier;
                marker.garrison = c.garrison;
                marker.taxPerMonth = c.taxPerMonth;
                marker.isPort = c.isPort;

                // Tıklama algılayıcısı
                var col = go.AddComponent<SphereCollider>();
                col.radius = c.tier == CityTier.GreatCity ? 14f : 9f;
                col.center = new Vector3(0f, 4f, 0f);

                // İleride kullanıcının .fbx / .glb şehir modeli buraya konacak
                var slot = new GameObject("ModelSlot");
                slot.transform.SetParent(go.transform, false);

                Color fCol = CampaignData.Factions.TryGetValue(c.factionId, out var f) ? f.color : Color.gray;
                Material bannerMat = GetOrCreateSolidMat($"Banner_{c.factionId}", fCol, 0.1f);

                float s = c.tier == CityTier.GreatCity ? 1.55f : (c.tier == CityTier.Capital ? 1.25f : 0.9f);
                // Geçici şık kale / kubbeli merkez
                CreatePart(PrimitiveType.Cylinder, "Keep", slot.transform,
                    new Vector3(0f, 2.2f * s, 0f), new Vector3(5.5f * s, 2.2f * s, 5.5f * s), stoneMat);
                CreatePart(PrimitiveType.Sphere, "MainDome", slot.transform,
                    new Vector3(0f, 4.4f * s, 0f), new Vector3(4.2f * s, 2.8f * s, 4.2f * s),
                    c.factionId == "osmanli" || c.id == "konstantiniyye" ? domeMat : roofMat);

                // Köşe kuleleri / minareler
                for (int i = 0; i < 4; i++)
                {
                    float ang = i * Mathf.PI * 0.5f + 0.4f;
                    float rad = 4.6f * s;
                    float tx = Mathf.Cos(ang) * rad, tz = Mathf.Sin(ang) * rad;
                    bool isMinaret = c.factionId == "osmanli";
                    CreatePart(PrimitiveType.Cylinder, $"Tower_{i}", slot.transform,
                        new Vector3(tx, (isMinaret ? 4.2f : 2.8f) * s, tz),
                        new Vector3((isMinaret ? 0.7f : 1.4f) * s, (isMinaret ? 4.2f : 2.8f) * s, (isMinaret ? 0.7f : 1.4f) * s),
                        stoneMat);
                }

                // Devlet sancağı
                CreatePart(PrimitiveType.Cylinder, "FlagPole", slot.transform,
                    new Vector3(0f, 6.5f * s, 0f), new Vector3(0.22f, 6.5f * s, 0.22f), goldMat);
                CreatePart(PrimitiveType.Cube, "FlagCloth", slot.transform,
                    new Vector3(1.6f, 11.5f * s, 0f), new Vector3(3.2f, 1.8f, 0.12f), bannerMat);
            }
        }

        private static PlayerPartyController CreatePlayerParty(Terrain terrain)
        {
            var go = new GameObject("Player_SultanMurad");
            // Edirne'nin hemen güneydoğusunda başlar
            go.transform.position = CampaignData.PxToWorld(666, 144, terrain);

            var visual = new GameObject("VisualRoot");
            visual.transform.SetParent(go.transform, false);

            Material horseMat  = GetOrCreateSolidMat("HorseWhite",   new Color(0.92f, 0.90f, 0.85f), 0.2f);
            Material kaftanMat = GetOrCreateSolidMat("SultanKaftan", new Color(0.70f, 0.11f, 0.11f), 0.15f);
            Material turbanMat = GetOrCreateSolidMat("SultanKavuk",  new Color(0.97f, 0.95f, 0.90f), 0.1f);
            Material goldMat   = GetOrCreateSolidMat("GoldTrim",     new Color(0.88f, 0.72f, 0.24f), 0.75f);

            // Geçici atlı Sultan II. Murad figürü (ileride gerçek .fbx atlı karakter modeliyle değişecek)
            CreatePart(PrimitiveType.Capsule, "HorseBody", visual.transform,
                new Vector3(0f, 2.2f, 0f), new Vector3(1.5f, 2.0f, 1.5f), horseMat)
                .transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePart(PrimitiveType.Capsule, "SultanBody", visual.transform,
                new Vector3(0f, 4.3f, -0.2f), new Vector3(1.3f, 1.6f, 1.3f), kaftanMat);
            CreatePart(PrimitiveType.Sphere, "KavukTurban", visual.transform,
                new Vector3(0f, 6.3f, -0.2f), new Vector3(1.1f, 1.0f, 1.1f), turbanMat);
            // Tuğ / Sancak
            CreatePart(PrimitiveType.Cylinder, "BannerPole", visual.transform,
                new Vector3(1.2f, 5.5f, -0.8f), new Vector3(0.18f, 5.5f, 0.18f), goldMat);
            CreatePart(PrimitiveType.Cube, "OttomanBanner", visual.transform,
                new Vector3(1.2f, 9.8f, -2.5f), new Vector3(0.12f, 2.0f, 3.4f), kaftanMat);

            // Hedef halkası
            var destGo = CreatePart(PrimitiveType.Cylinder, "DestinationMarker", null,
                Vector3.zero, new Vector3(4.5f, 0.18f, 4.5f), goldMat);
            destGo.SetActive(false);

            var ctrl = go.AddComponent<PlayerPartyController>();
            ctrl.terrain = terrain;
            ctrl.visualRoot = visual.transform;
            ctrl.destinationMarker = destGo.transform;
            return ctrl;
        }

        private static CampaignCamera CreateCamera(Terrain terrain, Transform player)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 3500f;
            cam.fieldOfView = 45f;
            camGo.AddComponent<AudioListener>();

            var cc = camGo.AddComponent<CampaignCamera>();
            cc.terrain = terrain;
            cc.followTarget = player;
            cc.distance = 105f;
            return cc;
        }

        private static GameObject CreatePart(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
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

        private static Material GetOrCreateSolidMat(string name, Color color, float smoothness)
        {
            const string dir = "Assets/MapData/Materials";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(GetLitShader());
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = GetLitShader();
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
