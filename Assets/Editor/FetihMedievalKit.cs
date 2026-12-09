using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fetih.EditorTools
{
    /// <summary>
    /// 100% Free CC0 Studio 3D Medieval Architecture Kit (Quaternius Medieval Village MegaKit PBR + Poly Haven modular_fort_01):
    /// - Assembles 24 real studio-modeled PBR OBJ pieces (stone/plaster/half-timber walls, arched doors & windows,
    ///   balconies, dormers, 3D round-tile pitched roofs, conical tower spire, chimneys, wagons, crates, fences)
    ///   into 5 single-mesh GPU-instanced medieval building prefabs with full PBR BaseColor + Normal maps!
    /// </summary>
    public static class FetihMedievalKit
    {
        private const string KitDir    = "Assets/Models/MedievalKit";
        private const string TexDir    = "Assets/Models/MedievalKit/Textures";
        private const string PrefabDir = "Assets/Generated/Prefabs/MedievalKit";
        private const string MeshDir   = "Assets/Generated/Meshes/MedievalKit";

        private static bool _ready;
        private static Dictionary<string, Material> _mats;
        private static Material[] _roofVariants;
        private static GameObject _prefabCottage;
        private static GameObject _prefabTownhouse;
        private static GameObject _prefabManor;
        private static GameObject _prefabInn;
        private static GameObject _prefabWatchtower;
        private static GameObject _prefabTowerRoof;
        private static GameObject _prefabWagon;
        private static GameObject _prefabCrate;
        private static GameObject _prefabFence;

        public static void ConfigureTextures()
        {
            if (Directory.Exists(TexDir))
            {
                foreach (var f in Directory.GetFiles(TexDir, "*.png"))
                {
                    string p = f.Replace('\\', '/');
                    if (AssetImporter.GetAtPath(p) is not TextureImporter ti) continue;
                    bool isNorm = p.Contains("Normal");
                    ti.textureType = isNorm ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    ti.sRGBTexture = !isNorm;
                    ti.maxTextureSize = 1024;
                    ti.anisoLevel = 16;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
            }
            if (Directory.Exists(KitDir))
            {
                foreach (var f in Directory.GetFiles(KitDir, "*.obj"))
                {
                    string p = f.Replace('\\', '/');
                    if (AssetImporter.GetAtPath(p) is not ModelImporter mi) continue;
                    mi.isReadable = true;
                    mi.importNormals = ModelImporterNormals.Import;
                    mi.importTangents = ModelImporterTangents.CalculateMikk;
                    mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    mi.SaveAndReimport();
                }
            }
        }

        public static void EnsureReady()
        {
            if (_ready && _prefabTownhouse != null) return;
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(MeshDir);

            // Build full PBR URP Lit materials using Quaternius CC0 BaseColor + Normal maps (weathered historical Mediterranean tones!)
            Texture2D LoadT(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{n}");

            Material MakeKitMat(string name, Color tint, float smooth, float metal, string diff, string norm, float bump = 1.15f)
            {
                var d = diff != null ? LoadT(diff) : null;
                var n = norm != null ? LoadT(norm) : null;
                return FetihMeshGen.MakeMat($"MK_{name}", tint, smooth, metal, d, null, null, n, bump);
            }

            var mPlaster     = MakeKitMat("Plaster",     new Color(0.86f, 0.82f, 0.74f), 0.06f, 0f, "T_Plaster_BaseColor.png",      "T_Plaster_Normal.png",      0.95f);
            var mUnevenBrick = MakeKitMat("UnevenBrick", new Color(0.84f, 0.80f, 0.73f), 0.08f, 0f, "T_UnevenBrick_BaseColor.png",  "T_UnevenBrick_Normal.png",  1.25f);
            var mBrick       = MakeKitMat("Brick",       new Color(0.80f, 0.68f, 0.58f), 0.08f, 0f, "T_Brick_BaseColor.png",        "T_Brick_Normal.png",        1.20f);
            var mWood        = MakeKitMat("WoodTrim",    new Color(0.76f, 0.68f, 0.58f), 0.10f, 0f, "T_WoodTrim_BaseColor.png",     "T_WoodTrim_Normal.png",     1.10f);
            var mRock        = MakeKitMat("RockTrim",    new Color(0.82f, 0.79f, 0.74f), 0.08f, 0f, "T_RockTrim_BaseColor.png",     "T_RockTrim_Normal.png",     1.20f);
            var mMetal       = MakeKitMat("Metal",       new Color(0.42f, 0.44f, 0.46f), 0.48f, 0.75f, "T_MetalOrnaments_BaseColor.png", null, 1.0f);
            var mGlass       = FetihMeshGen.MakeMat("MK_WindowGlass", new Color(0.32f, 0.25f, 0.16f), 0.72f, 0.22f);

            // 3 natural weathered medieval roof variants (aged terracotta, dark weathered clay, Anatolian stone-slate)
            var mRoofTerra   = MakeKitMat("RoofTerra",   new Color(0.74f, 0.56f, 0.46f), 0.09f, 0f, "T_RoundTiles_BaseColor.png",   "T_RoundTiles_Normal.png",   1.30f);
            var mRoofDark    = MakeKitMat("RoofDark",    new Color(0.54f, 0.43f, 0.37f), 0.08f, 0f, "T_RoundTiles_BaseColor.png",   "T_RoundTiles_Normal.png",   1.30f);
            var mRoofSlate   = MakeKitMat("RoofSlate",   new Color(0.58f, 0.57f, 0.53f), 0.10f, 0f, "T_RoundTiles_BaseColor.png",   "T_RoundTiles_Normal.png",   1.20f);
            _roofVariants = new[] { mRoofTerra, mRoofDark, mRoofSlate };

            _mats = new Dictionary<string, Material>
            {
                ["MI_Plaster"]       = mPlaster,
                ["MI_UnevenBrick"]   = mUnevenBrick,
                ["MI_Brick"]         = mBrick,
                ["MI_WoodTrim"]      = mWood,
                ["MI_WoodTrim_Wear"] = mWood,
                ["MI_RockTrim"]      = mRock,
                ["MI_MetalOrnaments"]= mMetal,
                ["MI_WindowGlass"]   = mGlass,
                ["MI_RoundTiles"]    = mRoofTerra,
            };

            // Bake all 5 studio 3D medieval building prefabs + tower roof cap + street props!
            _prefabCottage    = BuildCottagePrefab();
            _prefabTownhouse  = BuildTownhousePrefab();
            _prefabManor      = BuildManorPrefab();
            _prefabInn        = BuildInnPrefab();
            _prefabWatchtower = BuildWatchtowerPrefab();
            _prefabTowerRoof  = BuildSingleObjPrefab("MedievalKit_TowerRoof", "Roof_Tower_RoundTiles");
            _prefabWagon      = BuildSingleObjPrefab("MedievalKit_Wagon",     "Prop_Wagon");
            _prefabCrate      = BuildSingleObjPrefab("MedievalKit_Crate",     "Prop_Crate");
            _prefabFence      = BuildSingleObjPrefab("MedievalKit_Fence",     "Prop_WoodenFence_Single");
            _ready = true;
        }

        private struct PiecePlacement
        {
            public string objName;
            public Vector3 pos;
            public Vector3 euler;
            public Vector3 scale;
            public PiecePlacement(string n, Vector3 p, Vector3 e, Vector3? s = null)
            { objName = n; pos = p; euler = e; scale = s ?? Vector3.one; }
        }

        // ---- 1) 1-Story Stone & Plaster Cottage (4x4m) ----
        private static GameObject BuildCottagePrefab()
        {
            var list = new List<PiecePlacement>
            {
                // North (+Z=2) facade: round arched door + wide arched window
                new("Wall_UnevenBrick_Door_Round",       new(-1, 0,  2), new(0,   0, 0)),
                new("Door_1_Round",                      new(-1.5f,0,2), new(0,   0, 0)),
                new("Wall_UnevenBrick_Window_Wide_Round",new( 1, 0,  2), new(0,   0, 0)),
                new("Window_Wide_Round1",                new( 1, 0,  2), new(0,   0, 0)),
                // South (-Z=-2)
                new("Wall_UnevenBrick_Straight",         new(-1, 0, -2), new(0, 180, 0)),
                new("Wall_UnevenBrick_Window_Thin_Round",new( 1, 0, -2), new(0, 180, 0)),
                new("Window_Thin_Round1",                new( 1, 0, -2), new(0, 180, 0)),
                // East (+X=2) & West (-X=-2)
                new("Wall_UnevenBrick_Window_Wide_Round",new( 2, 0, -1), new(0,  90, 0)),
                new("Window_Wide_Round1",                new( 2, 0, -1), new(0,  90, 0)),
                new("Wall_UnevenBrick_Straight",         new( 2, 0,  1), new(0,  90, 0)),
                new("Wall_UnevenBrick_Straight",         new(-2, 0, -1), new(0, -90, 0)),
                new("Wall_UnevenBrick_Window_Thin_Round",new(-2, 0,  1), new(0, -90, 0)),
                new("Window_Thin_Round1",                new(-2, 0,  1), new(0, -90, 0)),
                // Corner stone quoins
                new("Corner_Exterior_Brick", new( 2, 0,  2), new(0,   0, 0)),
                new("Corner_Exterior_Brick", new(-2, 0,  2), new(0, -90, 0)),
                new("Corner_Exterior_Brick", new( 2, 0, -2), new(0,  90, 0)),
                new("Corner_Exterior_Brick", new(-2, 0, -2), new(0, 180, 0)),
                // Gables + 3D Round-Tile Roof + Chimney!
                new("Roof_Front_Brick4",     new(0, 3.05f,  2), new(0,   0, 0)),
                new("Roof_Front_Brick4",     new(0, 3.05f, -2), new(0, 180, 0)),
                new("Roof_RoundTiles_4x4",   new(0, 3.05f,  0), new(0,   0, 0)),
                new("Prop_Chimney",          new(1.1f, 4.15f, -0.7f), new(0, 0, 0)),
            };
            return BakeCombinedPrefab("MedievalKit_Cottage", list, 4.15f, 4.15f);
        }

        // ---- 2) 2-Story Half-Timbered Ottoman/Medieval Cumba Townhouse (4x4m) ----
        private static GameObject BuildTownhousePrefab()
        {
            var list = new List<PiecePlacement>
            {
                // Ground Floor (Stone UnevenBrick)
                new("Wall_UnevenBrick_Door_Round",       new(-1, 0,  2), new(0,   0, 0)),
                new("Door_1_Round",                      new(-1.5f,0,2), new(0,   0, 0)),
                new("Wall_UnevenBrick_Window_Thin_Round",new( 1, 0,  2), new(0,   0, 0)),
                new("Window_Thin_Round1",                new( 1, 0,  2), new(0,   0, 0)),
                new("Wall_UnevenBrick_Straight",         new(-1, 0, -2), new(0, 180, 0)),
                new("Wall_UnevenBrick_Straight",         new( 1, 0, -2), new(0, 180, 0)),
                new("Wall_UnevenBrick_Straight",         new( 2, 0, -1), new(0,  90, 0)),
                new("Wall_UnevenBrick_Window_Thin_Round",new( 2, 0,  1), new(0,  90, 0)),
                new("Window_Thin_Round1",                new( 2, 0,  1), new(0,  90, 0)),
                new("Wall_UnevenBrick_Straight",         new(-2, 0, -1), new(0, -90, 0)),
                new("Wall_UnevenBrick_Straight",         new(-2, 0,  1), new(0, -90, 0)),
                // Upper Floor (Half-Timbered Plaster Cumba + Wooden Balcony!)
                new("Wall_Plaster_Window_Wide_Round",    new(-1, 3.0f,  2.10f), new(0,   0, 0)),
                new("Window_Wide_Round1",                new(-1, 3.0f,  2.10f), new(0,   0, 0)),
                new("Wall_Plaster_WoodGrid",             new( 1, 3.0f,  2.10f), new(0,   0, 0)),
                new("Balcony_Simple_Straight",           new(-1, 3.0f,  2.05f), new(0,   0, 0)),
                new("Wall_Plaster_WoodGrid",             new(-1, 3.0f, -2.10f), new(0, 180, 0)),
                new("Wall_Plaster_Window_Thin_Round",    new( 1, 3.0f, -2.10f), new(0, 180, 0)),
                new("Window_Thin_Round1",                new( 1, 3.0f, -2.10f), new(0, 180, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new( 2.10f, 3.0f, -1), new(0,  90, 0)),
                new("Window_Wide_Round1",                new( 2.10f, 3.0f, -1), new(0,  90, 0)),
                new("Wall_Plaster_WoodGrid",             new( 2.10f, 3.0f,  1), new(0,  90, 0)),
                new("Wall_Plaster_WoodGrid",             new(-2.10f, 3.0f, -1), new(0, -90, 0)),
                new("Wall_Plaster_Window_Thin_Round",    new(-2.10f, 3.0f,  1), new(0, -90, 0)),
                new("Window_Thin_Round1",                new(-2.10f, 3.0f,  1), new(0, -90, 0)),
                // Timber corner posts
                new("Corner_Exterior_Wood", new( 2.1f, 3.0f,  2.1f), new(0, 0, 0)),
                new("Corner_Exterior_Wood", new(-2.1f, 3.0f,  2.1f), new(0, 0, 0)),
                new("Corner_Exterior_Wood", new( 2.1f, 3.0f, -2.1f), new(0, 0, 0)),
                new("Corner_Exterior_Wood", new(-2.1f, 3.0f, -2.1f), new(0, 0, 0)),
                // Gables + 3D Round-Tile Roof + Chimney
                new("Roof_Front_Brick4",    new(0, 6.02f,  2.05f), new(0,   0, 0)),
                new("Roof_Front_Brick4",    new(0, 6.02f, -2.05f), new(0, 180, 0)),
                new("Roof_RoundTiles_4x4",  new(0, 6.02f,  0),     new(0,   0, 0), new Vector3(1.06f, 1.0f, 1.06f)),
                new("Prop_Chimney",         new(-1.15f, 7.10f, 0.55f), new(0, 90, 0)),
            };
            return BakeCombinedPrefab("MedievalKit_Townhouse", list, 4.15f, 4.15f);
        }

        // ---- 3) 2-Story Grand Merchant Manor / Konak (4x6m with Dormer & Balcony!) ----
        private static GameObject BuildManorPrefab()
        {
            var list = new List<PiecePlacement>
            {
                // Ground Floor (4x6m: N/S at z=±3, E/W at x=±2 with z=-2,0,+2)
                new("Wall_UnevenBrick_Door_Round",       new(-1, 0,  3), new(0,   0, 0)),
                new("Door_1_Round",                      new(-1.5f,0,3), new(0,   0, 0)),
                new("Wall_UnevenBrick_Window_Wide_Round",new( 1, 0,  3), new(0,   0, 0)),
                new("Window_Wide_Round1",                new( 1, 0,  3), new(0,   0, 0)),
                new("Wall_UnevenBrick_Straight",         new(-1, 0, -3), new(0, 180, 0)),
                new("Wall_UnevenBrick_Window_Thin_Round",new( 1, 0, -3), new(0, 180, 0)),
                new("Window_Thin_Round1",                new( 1, 0, -3), new(0, 180, 0)),
                new("Wall_UnevenBrick_Straight",         new( 2, 0, -2), new(0,  90, 0)),
                new("Wall_UnevenBrick_Window_Wide_Round",new( 2, 0,  0), new(0,  90, 0)),
                new("Window_Wide_Round1",                new( 2, 0,  0), new(0,  90, 0)),
                new("Wall_UnevenBrick_Straight",         new( 2, 0,  2), new(0,  90, 0)),
                new("Wall_UnevenBrick_Straight",         new(-2, 0, -2), new(0, -90, 0)),
                new("Wall_UnevenBrick_Window_Wide_Round",new(-2, 0,  0), new(0, -90, 0)),
                new("Window_Wide_Round1",                new(-2, 0,  0), new(0, -90, 0)),
                new("Wall_UnevenBrick_Straight",         new(-2, 0,  2), new(0, -90, 0)),
                // Upper Floor (Half-Timbered Plaster)
                new("Wall_Plaster_Window_Wide_Round",    new(-1, 3.0f,  3), new(0,   0, 0)),
                new("Window_Wide_Round1",                new(-1, 3.0f,  3), new(0,   0, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new( 1, 3.0f,  3), new(0,   0, 0)),
                new("Window_Wide_Round1",                new( 1, 3.0f,  3), new(0,   0, 0)),
                new("Balcony_Simple_Straight",           new( 1, 3.0f,  3), new(0,   0, 0)),
                new("Wall_Plaster_WoodGrid",             new(-1, 3.0f, -3), new(0, 180, 0)),
                new("Wall_Plaster_Window_Thin_Round",    new( 1, 3.0f, -3), new(0, 180, 0)),
                new("Window_Thin_Round1",                new( 1, 3.0f, -3), new(0, 180, 0)),
                new("Wall_Plaster_WoodGrid",             new( 2, 3.0f, -2), new(0,  90, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new( 2, 3.0f,  0), new(0,  90, 0)),
                new("Window_Wide_Round1",                new( 2, 3.0f,  0), new(0,  90, 0)),
                new("Wall_Plaster_WoodGrid",             new( 2, 3.0f,  2), new(0,  90, 0)),
                new("Wall_Plaster_WoodGrid",             new(-2, 3.0f, -2), new(0, -90, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new(-2, 3.0f,  0), new(0, -90, 0)),
                new("Window_Wide_Round1",                new(-2, 3.0f,  0), new(0, -90, 0)),
                new("Wall_Plaster_WoodGrid",             new(-2, 3.0f,  2), new(0, -90, 0)),
                // Gables + Long 4x6 Round-Tile Roof + Dormer Window + Chimney!
                new("Roof_Front_Brick4",     new(0, 6.02f,  3), new(0,   0, 0)),
                new("Roof_Front_Brick4",     new(0, 6.02f, -3), new(0, 180, 0)),
                new("Roof_RoundTiles_4x6",   new(0, 6.02f,  0), new(0,   0, 0)),
                new("Roof_Dormer_RoundTile", new(0.55f, 6.35f,  0), new(0, 0, 0)),
                new("Prop_Chimney",          new(-1.1f, 7.15f, -1.6f), new(0, 0, 0)),
            };
            return BakeCombinedPrefab("MedievalKit_Manor", list, 4.15f, 6.15f);
        }

        // ---- 4) 2-Story Timber-Framed Inn / Han / Bazaar Hall (4x6m with Twin Balconies & Dormers!) ----
        private static GameObject BuildInnPrefab()
        {
            var list = new List<PiecePlacement>
            {
                // Ground Floor
                new("Wall_Plaster_Door_Round",           new(-1, 0,  3), new(0,   0, 0)),
                new("Door_1_Round",                      new(-1.5f,0,3), new(0,   0, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new( 1, 0,  3), new(0,   0, 0)),
                new("Window_Wide_Round1",                new( 1, 0,  3), new(0,   0, 0)),
                new("Wall_Plaster_WoodGrid",             new(-1, 0, -3), new(0, 180, 0)),
                new("Wall_Plaster_WoodGrid",             new( 1, 0, -3), new(0, 180, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new( 2, 0, -2), new(0,  90, 0)),
                new("Window_Wide_Round1",                new( 2, 0, -2), new(0,  90, 0)),
                new("Wall_Plaster_Door_Round",           new( 2, 0,  0), new(0,  90, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new( 2, 0,  2), new(0,  90, 0)),
                new("Window_Wide_Round1",                new( 2, 0,  2), new(0,  90, 0)),
                new("Wall_Plaster_WoodGrid",             new(-2, 0, -2), new(0, -90, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new(-2, 0,  0), new(0, -90, 0)),
                new("Window_Wide_Round1",                new(-2, 0,  0), new(0, -90, 0)),
                new("Wall_Plaster_WoodGrid",             new(-2, 0,  2), new(0, -90, 0)),
                // Upper Floor
                new("Wall_Plaster_WoodGrid",             new(-1, 3.0f,  3), new(0,   0, 0)),
                new("Wall_Plaster_WoodGrid",             new( 1, 3.0f,  3), new(0,   0, 0)),
                new("Balcony_Simple_Straight",           new(-1, 3.0f,  3), new(0,   0, 0)),
                new("Balcony_Simple_Straight",           new( 1, 3.0f,  3), new(0,   0, 0)),
                new("Wall_Plaster_WoodGrid",             new(-1, 3.0f, -3), new(0, 180, 0)),
                new("Wall_Plaster_WoodGrid",             new( 1, 3.0f, -3), new(0, 180, 0)),
                new("Wall_Plaster_Window_Thin_Round",    new( 2, 3.0f, -2), new(0,  90, 0)),
                new("Window_Thin_Round1",                new( 2, 3.0f, -2), new(0,  90, 0)),
                new("Wall_Plaster_Window_Wide_Round",    new( 2, 3.0f,  0), new(0,  90, 0)),
                new("Window_Wide_Round1",                new( 2, 3.0f,  0), new(0,  90, 0)),
                new("Wall_Plaster_Window_Thin_Round",    new( 2, 3.0f,  2), new(0,  90, 0)),
                new("Window_Thin_Round1",                new( 2, 3.0f,  2), new(0,  90, 0)),
                new("Wall_Plaster_WoodGrid",             new(-2, 3.0f, -2), new(0, -90, 0)),
                new("Wall_Plaster_WoodGrid",             new(-2, 3.0f,  0), new(0, -90, 0)),
                new("Wall_Plaster_WoodGrid",             new(-2, 3.0f,  2), new(0, -90, 0)),
                // Roof + Twin Dormers + Chimney
                new("Roof_Front_Brick4",     new(0, 6.02f,  3), new(0,   0, 0)),
                new("Roof_Front_Brick4",     new(0, 6.02f, -3), new(0, 180, 0)),
                new("Roof_RoundTiles_4x6",   new(0, 6.02f,  0), new(0,   0, 0)),
                new("Roof_Dormer_RoundTile", new( 0.55f, 6.35f,  1.2f), new(0,   0, 0)),
                new("Roof_Dormer_RoundTile", new(-0.55f, 6.35f, -1.2f), new(0, 180, 0)),
                new("Prop_Chimney",          new(1.1f, 7.15f, -1.8f), new(0, 0, 0)),
            };
            return BakeCombinedPrefab("MedievalKit_Inn", list, 4.15f, 6.15f);
        }

        // ---- 5) Tall Stone Medieval Watchtower with Conical 3D Round-Tile Roof ----
        private static GameObject BuildWatchtowerPrefab()
        {
            var list = new List<PiecePlacement>();
            for (int story = 0; story < 3; story++)
            {
                float y = story * 3.0f;
                string w = story == 2 ? "Wall_UnevenBrick_Window_Thin_Round" : "Wall_UnevenBrick_Straight";
                list.Add(new(story == 0 ? "Wall_UnevenBrick_Door_Round" : w, new(-1, y,  2), new(0,   0, 0)));
                list.Add(new(w, new( 1, y,  2), new(0,   0, 0)));
                list.Add(new(w, new(-1, y, -2), new(0, 180, 0)));
                list.Add(new(w, new( 1, y, -2), new(0, 180, 0)));
                list.Add(new(w, new( 2, y, -1), new(0,  90, 0)));
                list.Add(new(w, new( 2, y,  1), new(0,  90, 0)));
                list.Add(new(w, new(-2, y, -1), new(0, -90, 0)));
                list.Add(new(w, new(-2, y,  1), new(0, -90, 0)));
                list.Add(new("Corner_Exterior_Brick", new( 2, y,  2), new(0,   0, 0)));
                list.Add(new("Corner_Exterior_Brick", new(-2, y,  2), new(0, -90, 0)));
                list.Add(new("Corner_Exterior_Brick", new( 2, y, -2), new(0,  90, 0)));
                list.Add(new("Corner_Exterior_Brick", new(-2, y, -2), new(0, 180, 0)));
            }
            list.Add(new("Roof_Tower_RoundTiles", new(0, 9.0f, 0), new(0, 0, 0), new Vector3(1.05f, 1.0f, 1.05f)));
            return BakeCombinedPrefab("MedievalKit_Watchtower", list, 4.15f, 4.15f);
        }

        private static GameObject BuildSingleObjPrefab(string prefabName, string objName)
        {
            var list = new List<PiecePlacement> { new(objName, Vector3.zero, Vector3.zero) };
            return BakeCombinedPrefab(prefabName, list, 0f, 0f);
        }

        private static GameObject BakeCombinedPrefab(string prefabName, List<PiecePlacement> pieces, float plinthW, float plinthD)
        {
            string prefabPath = $"{PrefabDir}/{prefabName}.prefab";
            string meshPath   = $"{MeshDir}/{prefabName}_Mesh.asset";

            // Bucket CombineInstances by canonical material key so each building becomes 1 single GPU-instanced Mesh!
            var buckets = new Dictionary<string, List<CombineInstance>>();

            void AddBucket(string matKey, Mesh src, int subIdx, Matrix4x4 mtx)
            {
                if (!_mats.ContainsKey(matKey)) matKey = "MI_UnevenBrick";
                if (!buckets.TryGetValue(matKey, out var lst)) { lst = new List<CombineInstance>(); buckets[matKey] = lst; }
                lst.Add(new CombineInstance { mesh = src, subMeshIndex = subIdx, transform = mtx });
            }

            // Deep stone plinth so houses NEVER float even on sloped hillside terrain!
            Mesh cubeMesh = null;
            if (plinthW > 0.1f && plinthD > 0.1f)
            {
                var tmpCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubeMesh = Object.Instantiate(tmpCube.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(tmpCube);
                AddBucket("MI_UnevenBrick", cubeMesh, 0, Matrix4x4.TRS(new Vector3(0f, -1.25f, 0f), Quaternion.identity, new Vector3(plinthW, 2.65f, plinthD)));
            }

            foreach (var pl in pieces)
            {
                GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitDir}/{pl.objName}.obj");
                if (obj == null) { Debug.LogWarning($"[MedievalKit] Missing OBJ: {pl.objName}"); continue; }
                Matrix4x4 parentMtx = Matrix4x4.TRS(pl.pos, Quaternion.Euler(pl.euler), pl.scale);
                foreach (var mf in obj.GetComponentsInChildren<MeshFilter>())
                {
                    Mesh sm = mf.sharedMesh;
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (sm == null || mr == null) continue;
                    Matrix4x4 mtx = parentMtx * mf.transform.localToWorldMatrix;
                    var smMats = mr.sharedMaterials;
                    for (int s = 0; s < sm.subMeshCount; s++)
                    {
                        string rawName = (s < smMats.Length && smMats[s] != null) ? smMats[s].name : "MI_UnevenBrick";
                        string key = ResolveMatKey(rawName);
                        AddBucket(key, sm, s, mtx);
                    }
                }
            }

            var finalSubMeshes = new List<CombineInstance>();
            var finalMats      = new List<Material>();
            var tempMeshes     = new List<Mesh>();

            // Always put MI_RoundTiles last or deterministic order so roof variant swapping is trivial!
            var orderedKeys = new List<string>(buckets.Keys);
            orderedKeys.Sort();
            foreach (var key in orderedKeys)
            {
                var subM = new Mesh { indexFormat = IndexFormat.UInt32 };
                subM.CombineMeshes(buckets[key].ToArray(), true, true);
                tempMeshes.Add(subM);
                finalSubMeshes.Add(new CombineInstance { mesh = subM, transform = Matrix4x4.identity });
                finalMats.Add(_mats[key]);
            }

            Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (combined == null) { combined = new Mesh { name = prefabName + "_Mesh" }; AssetDatabase.CreateAsset(combined, meshPath); }
            combined.Clear();
            combined.indexFormat = IndexFormat.UInt32;
            combined.CombineMeshes(finalSubMeshes.ToArray(), false, false);
            combined.RecalculateBounds();
            EditorUtility.SetDirty(combined);

            foreach (var tm in tempMeshes) Object.DestroyImmediate(tm);
            if (cubeMesh != null) Object.DestroyImmediate(cubeMesh);

            var root = new GameObject(prefabName);
            root.AddComponent<MeshFilter>().sharedMesh = combined;
            root.AddComponent<MeshRenderer>().sharedMaterials = finalMats.ToArray();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static string ResolveMatKey(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "MI_UnevenBrick";
            if (raw.Contains("RoundTiles")) return "MI_RoundTiles";
            if (raw.Contains("WindowGlass")) return "MI_WindowGlass";
            if (raw.Contains("WoodTrim")) return "MI_WoodTrim";
            if (raw.Contains("UnevenBrick")) return "MI_UnevenBrick";
            if (raw.Contains("RockTrim")) return "MI_RockTrim";
            if (raw.Contains("Metal")) return "MI_MetalOrnaments";
            if (raw.Contains("Brick")) return "MI_Brick";
            if (raw.Contains("Plaster")) return "MI_Plaster";
            return "MI_UnevenBrick";
        }

        // ============================================================
        //  PUBLIC SPAWNERS FOR CITIES, SUBURBS, VILLAGES & CASTLES!
        // ============================================================
        public static GameObject SpawnStudioHouse(Transform parent, Vector3 localPos, float yaw, bool isSuburb, int roofVariant, System.Random rng)
        {
            EnsureReady();
            GameObject prefab;
            float baseScale;
            double pick = rng.NextDouble();
            if (isSuburb)
            {
                prefab = pick < 0.58 ? _prefabCottage : (pick < 0.88 ? _prefabTownhouse : _prefabManor);
                baseScale = prefab == _prefabCottage ? 0.34f : 0.31f;
            }
            else
            {
                prefab = pick < 0.45 ? _prefabTownhouse : (pick < 0.78 ? _prefabManor : (pick < 0.92 ? _prefabInn : _prefabCottage));
                baseScale = prefab == _prefabCottage ? 0.35f : 0.33f;
            }
            if (prefab == null) return null;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = "MedievalHouse";
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float sc = baseScale * (0.88f + (float)rng.NextDouble() * 0.28f);
            inst.transform.localScale = new Vector3(sc, sc * (0.92f + (float)rng.NextDouble() * 0.16f), sc);

            // Apply 3-tone weathered medieval roof palette (aged terracotta, dark weathered tile, stone slate)
            var mr = inst.GetComponent<MeshRenderer>();
            if (mr != null && _roofVariants != null && _roofVariants.Length > 0)
            {
                Material roofMat = _roofVariants[Mathf.Abs(roofVariant) % _roofVariants.Length];
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name.Contains("Roof")) { mats[i] = roofMat; changed = true; }
                }
                if (changed) mr.sharedMaterials = mats;
            }
            return inst;
        }

        public static GameObject SpawnInnBuilding(Transform parent, Vector3 localPos, float yaw, float scale = 0.42f)
        {
            EnsureReady();
            if (_prefabInn == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(_prefabInn);
            inst.name = "MedievalInn";
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        public static GameObject SpawnWatchtower(Transform parent, Vector3 localPos, float yaw, float scale = 0.42f)
        {
            EnsureReady();
            if (_prefabWatchtower == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(_prefabWatchtower);
            inst.name = "MedievalWatchtower";
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        public static GameObject SpawnTowerRoofCap(Transform parent, Vector3 localPos, float radius)
        {
            EnsureReady();
            if (_prefabTowerRoof == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(_prefabTowerRoof);
            inst.name = "BastionTileRoof3D";
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            float sc = radius / 2.25f;
            inst.transform.localScale = new Vector3(sc, sc * 0.85f, sc);
            return inst;
        }

        public static void SpawnStreetProps(Transform parent, Vector3 localPos, float yaw, System.Random rng)
        {
            EnsureReady();
            GameObject p = rng.NextDouble() < 0.40 ? _prefabWagon : (rng.NextDouble() < 0.70 ? _prefabCrate : _prefabFence);
            if (p == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(p);
            inst.name = "MedievalProp";
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * 0.45f;
        }

        public static GameObject SpawnModularFortKeep(Transform parent, Vector3 localPos, float yaw, float scale = 0.48f)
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
