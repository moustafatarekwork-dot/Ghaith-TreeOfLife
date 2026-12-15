using System.Collections.Generic;
using System.IO;
using Ghaith.CameraRig;
using Ghaith.Collectibles;
using Ghaith.Dialogue;
using Ghaith.Interaction;
using Ghaith.Level;
using Ghaith.Missions;
using Ghaith.Plants;
using Ghaith.Player;
using Ghaith.UI;
using Ghaith.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using A = Ghaith.EditorTools.GhaithArt;

namespace Ghaith.EditorTools
{
    /// <summary>
    /// Builds Milestone 1 with the Kenney packs: Main Menu + Level 1 (The Forgotten City).
    /// Menu: Ghaith ▸ Build Milestone 1. Safe to re-run; it regenerates both scenes.
    /// </summary>
    public static class GhaithSceneBuilder
    {
        private const string SODir = A.Root + "/ScriptableObjects";
        private const string SceneDir = A.Root + "/Scenes";
        private const string UIRes = A.Root + "/Resources/UI";

        private const float Town = 2.6f;   // Kenney town kit scale (1 cell = 2.6 m)
        private const float Nature = 3.2f; // Kenney nature kit scale

        private static System.Random _rng;
        private static float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        [MenuItem("Ghaith/Build Milestone 1 (Main Menu + Forgotten City)")]
        public static void BuildAll()
        {
            foreach (var dir in new[] { SODir + "/Dialogues", SODir + "/Plants", SceneDir, UIRes, A.Root + "/Resources/Fonts" })
                A.EnsureFolder(dir);
            A.Reset();
            A.TuneRenderPipeline();
            A.RemapKenneyMaterials();
            CreatePanelSettings();
            BuildMainMenu();
            BuildForgottenCity();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SceneDir + "/00_MainMenu.unity", true),
                new EditorBuildSettingsScene(SceneDir + "/01_ForgottenCity.unity", true),
            };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(SceneDir + "/00_MainMenu.unity");
            Debug.Log("[Ghaith] Milestone 1 built. Open 00_MainMenu and press Play.");
        }

        /// <summary>Build, then render preview shots of both scenes into PreviewShots/ (used for review).</summary>
        public static void BuildAndPreview()
        {
            BuildAll();
            EditorSceneManager.OpenScene(SceneDir + "/01_ForgottenCity.unity");
            PreviewRender.Shot("PreviewShots/city_spawn.png", new Vector3(2, 3.2f, -44), new Vector3(0, 1.5f, -20), 55);
            PreviewRender.Shot("PreviewShots/city_overview.png", new Vector3(30, 26, -42), new Vector3(-2, 0, -2), 50);
            PreviewRender.Shot("PreviewShots/city_plaza.png", new Vector3(8, 4, -14), new Vector3(-2, 1, 2), 55);
            PreviewRender.Shot("PreviewShots/city_garden.png", new Vector3(-11, 4.5f, -4), new Vector3(-19, 0.5f, 1.5f), 55);
            PreviewRender.Shot("PreviewShots/ghaith_close.png", new Vector3(1.2f, 1.5f, -34.4f), new Vector3(0, 1.0f, -37), 40);
            var vol = GameObject.Find("Volume_Restored")?.GetComponent<Volume>();
            if (vol != null) vol.weight = 1f;
            EditorSceneManager.OpenScene(SceneDir + "/00_MainMenu.unity");
            PreviewRender.Shot("PreviewShots/menu.png", new Vector3(-12, 5, -9), new Vector3(-3, 3.5f, 0), 55);
        }

        private static void CreatePanelSettings()
        {
            string tssPath = UIRes + "/GhaithTheme.tss";
            if (!File.Exists(tssPath))
            {
                File.WriteAllText(tssPath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(tssPath);
            }
            string psPath = UIRes + "/GhaithPanelSettings.asset";
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(psPath);
            if (ps == null) { ps = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(ps, psPath); }
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tssPath);
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.match = 0.5f;
            EditorUtility.SetDirty(ps);
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        private static DialogueSequence Dialogue(string id, List<DialogueLine> lines)
        {
            var d = Asset<DialogueSequence>(SODir + "/Dialogues/" + id + ".asset");
            d.id = id;
            d.lines = lines;
            EditorUtility.SetDirty(d);
            return d;
        }

        // =================================================================== shared pieces

        private static Terrain BuildTerrain(string name, float size, float maxHeight, System.Func<float, float, float> flatMask,
            TerrainLayer[] layers, System.Func<float, float, float, float[]> paint, int seed)
        {
            var data = new TerrainData { heightmapResolution = 257, alphamapResolution = 256 };
            data.size = new Vector3(size, maxHeight, size);
            int res = data.heightmapResolution;
            var h = new float[res, res];
            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float wx = x / (float)(res - 1) * size - size / 2f;
                float wz = y / (float)(res - 1) * size - size / 2f;
                float m = flatMask(wx, wz); // 0 = flat play area, 1 = hills
                float n = Mathf.PerlinNoise(wx * 0.025f + seed, wz * 0.025f) * 0.7f + Mathf.PerlinNoise(wx * 0.08f, wz * 0.08f + seed) * 0.3f;
                h[y, x] = m * (0.25f + n * 0.75f);
            }
            data.SetHeights(0, 0, h);
            data.terrainLayers = layers;
            int ar = data.alphamapResolution;
            var alpha = new float[ar, ar, layers.Length];
            for (int y = 0; y < ar; y++)
            for (int x = 0; x < ar; x++)
            {
                float wx = x / (float)(ar - 1) * size - size / 2f;
                float wz = y / (float)(ar - 1) * size - size / 2f;
                float[] w = paint(wx, wz, flatMask(wx, wz));
                float sum = 0f; foreach (var v in w) sum += v;
                for (int l = 0; l < layers.Length; l++) alpha[y, x, l] = sum > 0 ? w[l] / sum : (l == 0 ? 1 : 0);
            }
            data.SetAlphamaps(0, 0, alpha);
            A.EnsureFolder(A.Root + "/Art/Terrain");
            AssetDatabase.CreateAsset(data, A.Root + "/Art/Terrain/TD_" + name + ".asset");
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.position = new Vector3(-size / 2f, 0, -size / 2f);
            var t = go.GetComponent<Terrain>();
            t.materialTemplate = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            t.drawInstanced = true;
            t.basemapDistance = 200f;
            return t;
        }

        private static float Smooth(float e0, float e1, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(e0, e1, x));

        /// <summary>Collect every leaf / grass material slot on an object so it can be recoloured.</summary>
        private static void NotStatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        private static void AddFoliageSlots(GameObject go, RestorableGroup group, Color dry, Color healthy, bool grassToo)
        {
            if (go == null) return;
            NotStatic(go); // recoloured at runtime, so keep these out of static batches
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    bool leaf = n.StartsWith("M_N_leafs");
                    bool grass = grassToo && n == "M_N_grass";
                    if (!leaf && !grass) continue;
                    group.slots.Add(new RestorableGroup.Slot { renderer = r, materialIndex = i, dry = dry, healthy = healthy });
                }
            }
        }

        // =================================================================== main menu

        private static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _rng = new System.Random(11);

            A.Sun(new Color(1f, 0.9f, 0.74f), 1.5f, new Vector3(28, 135, 0));
            A.Atmosphere(A.Sky("Meadow", new Color(0.45f, 0.62f, 0.85f), new Color(0.45f, 0.5f, 0.38f), 0.9f, 1.25f),
                new Color(0.72f, 0.84f, 0.86f), 0.012f, 1.1f);
            var lush = A.Profile("Lush", 0.2f, 12f, 25f, 4f, 0.9f, 0.22f, Color.white);
            A.AddVolume("Volume_Lush", lush, 1f, 0);

            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            var c = cam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.Skybox;
            c.fieldOfView = 50;
            c.farClipPlane = 300;
            A.SetupCamera(c);
            cam.AddComponent<AudioListener>();
            cam.AddComponent<MenuCameraOrbit>();
            cam.transform.position = new Vector3(-12, 5, -9);

            var grass1 = A.Layer("MeadowGrass", A.NoiseTexture("MeadowGrass", new Color(0.38f, 0.62f, 0.27f), new Color(0.5f, 0.72f, 0.32f), 1.5f, 0f, 3), 5f);
            var grass2 = A.Layer("MeadowDark", A.NoiseTexture("MeadowDark", new Color(0.28f, 0.5f, 0.24f), new Color(0.36f, 0.58f, 0.27f), 2.5f, 0f, 5), 7f);
            var dirt = A.Layer("Dirt", A.NoiseTexture("Dirt", new Color(0.55f, 0.42f, 0.28f), new Color(0.65f, 0.5f, 0.34f), 3f, 0f, 9), 4f);
            BuildTerrain("Meadow", 160, 30, (x, z) => Smooth(30, 70, Mathf.Sqrt(x * x + z * z)),
                new[] { grass1, grass2, dirt },
                (x, z, m) =>
                {
                    float n = Mathf.PerlinNoise(x * 0.06f + 3, z * 0.06f);
                    float nearTree = 1f - Smooth(3f, 7f, Mathf.Sqrt(x * x + z * z));
                    return new[] { 1f - n, n * 0.8f + m, nearTree * 1.5f };
                }, 4);

            var env = A.Group("Environment", null, Vector3.zero);
            // The Tree of Life: a giant glowing oak
            var tol = A.Group("TreeOfLife", env, Vector3.zero);
            A.Kenney("Nature", "tree_oak", tol, Vector3.zero, 20, 9f);
            A.Kenney("Nature", "tree_fat", tol, new Vector3(1.5f, 0, 1), 140, 6.5f);
            var glowP = A.Particles("LifeSparkles", tol, new Vector3(0, 6.5f, 0), "light_01", true, new Color(0.85f, 1f, 0.55f, 0.6f), 0.35f, 6f, 25f, 0.25f, new Vector3(8, 5, 8));
            var lightGo = new GameObject("LifeGlow");
            lightGo.transform.SetParent(tol, false);
            lightGo.transform.localPosition = new Vector3(0, 7, -2);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point; pl.color = new Color(0.8f, 1f, 0.6f); pl.range = 14; pl.intensity = 2.5f;

            string[] treeKinds = { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_plateau", "tree_default_dark", "tree_oak_dark", "tree_detailed_fall", "tree_cone", "tree_tall" };
            for (int i = 0; i < 70; i++)
            {
                float ang = R(0, 360) * Mathf.Deg2Rad, d = R(14, 60);
                var p = new Vector3(Mathf.Cos(ang) * d, 0, Mathf.Sin(ang) * d);
                if (p.x < -4 && p.x > -20 && p.z < -2 && p.z > -18) continue; // keep the camera view open
                A.Kenney("Nature", treeKinds[_rng.Next(treeKinds.Length)], env, p, R(0, 360), Nature * R(0.85f, 1.3f), false);
            }
            string[] small = { "flower_redA", "flower_yellowA", "flower_purpleA", "flower_redB", "flower_yellowB", "grass_large", "grass", "plant_bush", "mushroom_red" };
            for (int i = 0; i < 260; i++)
            {
                float ang = R(0, 360) * Mathf.Deg2Rad, d = R(3, 26);
                A.Kenney("Nature", small[_rng.Next(small.Length)], env, new Vector3(Mathf.Cos(ang) * d, 0, Mathf.Sin(ang) * d), R(0, 360), Nature * R(0.8f, 1.2f), false);
            }
            for (int i = 0; i < 10; i++)
            {
                float ang = R(0, 360) * Mathf.Deg2Rad, d = R(9, 25);
                A.Kenney("Nature", new[] { "rock_largeA", "rock_largeB", "stone_largeC", "rock_smallA" }[_rng.Next(4)], env,
                    new Vector3(Mathf.Cos(ang) * d, 0, Mathf.Sin(ang) * d), R(0, 360), Nature * R(0.8f, 1.6f), false);
            }
            A.Particles("Pollen", env, new Vector3(0, 3, 0), "light_01", true, new Color(1f, 0.95f, 0.7f, 0.35f), 0.18f, 9f, 30f, 0.2f, new Vector3(40, 5, 40));

            var ghaith = A.BuildGhaith(env, new Vector3(-3.2f, 0, -3.2f), 215);
            ghaith.wave = true;

            var ui = new GameObject("MainMenuUI");
            var doc = ui.AddComponent<UIDocument>();
            doc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(UIRes + "/GhaithPanelSettings.asset");
            ui.AddComponent<MainMenu>();

            EditorSceneManager.SaveScene(scene, SceneDir + "/00_MainMenu.unity");
        }

        // =================================================================== houses

        private static void House(Transform parent, Vector3 pos, float yaw, int lx, int floors, bool wood, int variant)
        {
            var root = A.Group("House", parent, pos);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            var body = A.Group("Pieces", root, Vector3.zero);
            body.localScale = Vector3.one * Town;
            string w = wood ? "wall-wood" : "wall";
            int doorCell = lx / 2;
            for (int f = 0; f < floors; f++)
            for (int i = 0; i < lx; i++)
            {
                float cx = i - (lx - 1) / 2f;
                var cell = new Vector3(cx, f, 0);
                // south (front)
                string front = f == 0 && i == doorCell ? w + "-door" : ((i + f + variant) % 2 == 0 ? w + "-window-shutters" : w + "-window-small");
                A.Kenney("Town", front, body, cell, -90, 1f);
                // north (back)
                A.Kenney("Town", (i + variant) % 3 == 0 ? w + "-window-small" : w, body, cell, 90, 1f);
                if (i == 0) A.Kenney("Town", f > 0 ? w + "-window-shutters" : w, body, cell, 0, 1f);
                if (i == lx - 1) A.Kenney("Town", f > 0 || variant % 2 == 1 ? w + "-window-shutters" : w, body, cell, 180, 1f);
            }
            if (lx == 1)
                A.Kenney("Town", "roof-point", body, new Vector3(0, floors, 0), 0, 1f);
            else
                for (int i = 0; i < lx; i++)
                    A.Kenney("Town", "roof-gable", body, new Vector3(i - (lx - 1) / 2f, floors, 0), 0, 1f);
            if (variant % 3 == 0)
                A.Kenney("Town", "chimney", body, new Vector3(-(lx - 1) / 2f + 0.15f, floors, 0.2f), 0, 1f);
            // closed floor so the interior isn't visible through the door
            A.Prim(PrimitiveType.Cube, "Interior", body, new Vector3(0, floors / 2f, 0), new Vector3(lx - 0.25f, floors - 0.05f, 0.75f),
                A.Lit("HouseInterior", new Color(0.18f, 0.15f, 0.13f), 0f), null, true);
        }

        // =================================================================== level 1

        private static void BuildForgottenCity()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _rng = new System.Random(7);

            A.Sun(new Color(1f, 0.84f, 0.64f), 1.65f, new Vector3(34, 120, 0));
            A.Atmosphere(A.Sky("Dusty", new Color(0.6f, 0.52f, 0.44f), new Color(0.56f, 0.46f, 0.36f), 1.35f, 1.25f),
                new Color(0.88f, 0.77f, 0.63f), 0.011f, 1.05f);
            A.AddVolume("Volume_Dry", A.Profile("Dry", 0.15f, 14f, 4f, 16f, 0.6f, 0.26f, new Color(1f, 0.97f, 0.92f)), 1f, 0);
            var restoredVol = A.AddVolume("Volume_Restored", A.Profile("Restored", 0.25f, 12f, 30f, -2f, 0.85f, 0.2f, Color.white), 0f, 1);

            // ---------------- terrain
            var sand = A.Layer("Sand", A.NoiseTexture("Sand", new Color(0.8f, 0.68f, 0.5f), new Color(0.88f, 0.77f, 0.58f), 2f, 0f, 1), 5f);
            var cracked = A.Layer("Cracked", A.NoiseTexture("Cracked", new Color(0.68f, 0.53f, 0.37f), new Color(0.75f, 0.6f, 0.42f), 3f, 0.9f, 2), 4f);
            var dryGrass = A.Layer("DryGrass", A.NoiseTexture("DryGrass", new Color(0.62f, 0.57f, 0.34f), new Color(0.72f, 0.66f, 0.4f), 4f, 0f, 3), 5f);
            System.Func<float, float, float> mask = (x, z) =>
            {
                float dx = Mathf.Max(0, Mathf.Abs(x) - 30f), dz = Mathf.Max(0, z > 0 ? z - 34f : -z - 52f);
                return Smooth(0f, 28f, Mathf.Sqrt(dx * dx + dz * dz));
            };
            BuildTerrain("ForgottenCity", 200, 32, mask, new[] { sand, cracked, dryGrass },
                (x, z, m) =>
                {
                    float n = Mathf.PerlinNoise(x * 0.05f + 7, z * 0.05f + 1);
                    float garden = 1f - Smooth(5f, 9f, Vector2.Distance(new Vector2(x, z), new Vector2(-19, 1)));
                    return new[] { 1f - n * 0.6f, n * 1.2f + garden * 2f, m * 2f + Smooth(0.6f, 0.8f, Mathf.PerlinNoise(x * 0.1f, z * 0.1f)) };
                }, 2);

            var env = A.Group("Environment", null, Vector3.zero);
            var restore = new GameObject("CityRestore").AddComponent<RestorableGroup>();
            Color dryLeaf = new Color(0.66f, 0.52f, 0.27f), greenLeaf = new Color(0.36f, 0.7f, 0.3f);

            // ---------------- streets and plaza (Kenney road tiles)
            var roads = A.Group("Streets", env, Vector3.zero);
            for (float z = -50f; z <= 34f; z += Town)
                for (int i = -1; i <= 1; i++)
                    if (Mathf.Abs(z) > 9.5f) A.Kenney("Town", "road", roads, new Vector3(i * Town, 0.005f, z), 0, Town, false);
            for (int x = -3; x <= 3; x++)
                for (int z = -3; z <= 3; z++)
                    A.Kenney("Town", "road", roads, new Vector3(x * Town, 0.005f, z * Town), 0, Town, false);
            // path from plaza to the garden
            for (float x = -10.4f; x >= -13f; x -= Town)
                A.Kenney("Town", "road", roads, new Vector3(x, 0.005f, 1.3f), 0, Town, false);

            // ---------------- dry fountain in the middle of the plaza
            var fountainRoot = A.Group("Fountain", env, Vector3.zero);
            A.Kenney("Town", "fountain-round-detail", fountainRoot, Vector3.zero, 0, 3.4f);
            A.Kenney("Nature", "statue_column", fountainRoot, new Vector3(0, 0.3f, 0), 0, 2.4f);
            A.Kenney("Nature", "pot_large", fountainRoot, new Vector3(0, 2.6f, 0), 0, 2.2f, false);
            var water = A.Prim(PrimitiveType.Cylinder, "Water", fountainRoot, new Vector3(0, 0.55f, 0), new Vector3(5.9f, 0.3f, 5.9f),
                A.Transparent("FountainWater", new Color(0.35f, 0.66f, 0.85f, 0.78f)));
            var spray = A.Particles("Spray", fountainRoot, new Vector3(0, 3.1f, 0), "circle_05", false, new Color(0.75f, 0.9f, 1f, 0.8f), 0.25f, 1.4f, 60f, 3.2f, new Vector3(0.3f, 0.1f, 0.3f), 1.2f);
            var sprayMain = spray.main; sprayMain.playOnAwake = false;
            var fountainTrigger = fountainRoot.gameObject.AddComponent<SphereCollider>();
            fountainTrigger.isTrigger = true; fountainTrigger.radius = 4.8f; fountainTrigger.center = new Vector3(0, 1, 0);
            var fountainInteract = fountainRoot.gameObject.AddComponent<SimpleInteractable>();
            var fountainBeacon = Beacon("FountainBeacon", fountainRoot, new Vector3(0, 4f, 0), new Color(0.55f, 0.85f, 1f));

            // ---------------- houses lining the street
            var houses = A.Group("Houses", env, Vector3.zero);
            float[] zs = { -44, -35, -26, -17, 15, 24, 33 };
            for (int k = 0; k < zs.Length; k++)
            {
                House(houses, new Vector3(-9.8f, 0, zs[k]), -90, k % 3 == 1 ? 1 : 2, k % 2 == 0 ? 2 : 1, k % 2 == 0, k);
                House(houses, new Vector3(9.8f, 0, zs[k] + 2f), 90, k % 3 == 2 ? 1 : 2, k % 2 == 1 ? 2 : 1, k % 2 == 1, k + 1);
            }
            // plaza buildings and back rows for depth
            House(houses, new Vector3(16f, 0, 0f), 90, 3, 2, false, 2);
            House(houses, new Vector3(0f, 0, 15.5f), 180, 3, 2, true, 4);
            House(houses, new Vector3(-12.5f, 0, -8.5f), 0, 2, 1, false, 5);
            for (int k = 0; k < 6; k++)
            {
                var lp = new Vector3(-18f - (k % 2) * 3, 0, -46 + k * 9.5f + (k > 2 ? 22 : 0));
                if (Mathf.Abs(lp.z - 1.3f) > 11f) House(houses, lp, -90, 2, 1 + (k % 2), k % 2 == 1, k + 3);
                House(houses, new Vector3(18f + (k % 2) * 3, 0, -44 + k * 9.5f + (k > 2 ? 20 : 0)), 90, k % 3 == 0 ? 1 : 2, 1 + ((k + 1) % 2), k % 2 == 0, k + 5);
            }

            // ---------------- dry trees (turn green at the end)
            var trees = A.Group("DryTrees", env, Vector3.zero);
            string[] treeKinds = { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_plateau", "tree_thin", "tree_simple" };
            void DryTree(Vector3 p, float scale)
            {
                var t = A.Kenney("Nature", treeKinds[_rng.Next(treeKinds.Length)], trees, p, R(0, 360), scale);
                AddFoliageSlots(t, restore, dryLeaf, greenLeaf, false);
            }
            for (float z = -48; z <= 32; z += 8.5f)
            {
                if (Mathf.Abs(z) < 11) continue;
                DryTree(new Vector3(-5.6f, 0, z + R(-1, 1)), Nature * R(1.1f, 1.4f));
                DryTree(new Vector3(5.6f, 0, z + 4 + R(-1, 1)), Nature * R(1.1f, 1.4f));
            }
            foreach (var p in new[] { new Vector3(-8, 0, -8), new Vector3(8, 0, -8), new Vector3(8, 0, 8), new Vector3(-8, 0, 9.5f) })
                DryTree(p, Nature * 1.5f);
            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3(R(-60, 60), 0, R(-65, 55));
                if (Mathf.Abs(p.x) < 26 && p.z > -54 && p.z < 38) continue;
                DryTree(p, Nature * R(1.2f, 1.8f));
            }

            // ---------------- dry grass + hidden flowers that bloom at the end
            var flora = A.Group("Flora", env, Vector3.zero);
            for (int i = 0; i < 160; i++)
            {
                var p = new Vector3(R(-26, 26), 0, R(-52, 36));
                if (Mathf.Abs(p.x) < 4.5f || p.magnitude < 9.5f) continue;
                var g = A.Kenney("Nature", i % 3 == 0 ? "grass_large" : "grass", flora, p, R(0, 360), Nature * R(0.8f, 1.2f), false);
                AddFoliageSlots(g, restore, new Color(0.74f, 0.66f, 0.38f), new Color(0.45f, 0.74f, 0.3f), true);
            }
            string[] flowers = { "flower_redA", "flower_yellowA", "flower_purpleA", "flower_redB", "flower_yellowB", "flower_purpleB", "plant_bush" };
            for (int i = 0; i < 140; i++)
            {
                var p = new Vector3(R(-24, 24), 0, R(-50, 34));
                if (Mathf.Abs(p.x) < 4.5f || (p.magnitude < 9.5f && p.magnitude > 3.5f) || p.magnitude < 3.5f) continue;
                var f = A.Kenney("Nature", flowers[_rng.Next(flowers.Length)], flora, p, R(0, 360), Nature * R(0.9f, 1.3f), false);
                if (f != null) { NotStatic(f); restore.growOnRestore.Add(f.transform); }
            }

            // ---------------- abandoned market and props
            var props = A.Group("Props", env, Vector3.zero);
            A.Kenney("Town", "stall-green", props, new Vector3(-6, 0, 7.5f), 180, Town);
            A.Kenney("Town", "stall-red", props, new Vector3(6.5f, 0, 7.5f), 180, Town);
            A.Kenney("Town", "stall", props, new Vector3(7.2f, 0, -6.5f), -90, Town);
            A.Kenney("Town", "cart", props, new Vector3(-6.8f, 0, -6f), 30, Town);
            A.Kenney("Town", "cart-high", props, new Vector3(4.2f, 0, -27f), -20, Town);
            for (float z = -46; z <= 30; z += 12)
            {
                A.Kenney("Town", "lantern", props, new Vector3(-4.3f, 0, z), 0, 2.2f);
                A.Kenney("Town", "lantern", props, new Vector3(4.3f, 0, z + 6), 0, 2.2f);
            }
            string[] clutter = { "barrel", "box", "box-large", "bucket" };
            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                var p = new Vector3(side * R(7f, 8.2f), 0, R(-48, 34));
                if (Mathf.Abs(p.z) < 11) continue;
                A.Kenney("Survival", clutter[_rng.Next(clutter.Length)], props, p, R(0, 360), 2.4f);
            }
            for (int i = 0; i < 12; i++)
                A.Kenney("Nature", i % 2 == 0 ? "pot_large" : "pot_small", props, new Vector3((i % 2 == 0 ? -1 : 1) * 7.4f, 0, -45 + i * 7), R(0, 360), 2.4f, false);
            A.Kenney("Survival", "signpost", props, new Vector3(3.4f, 0, -40f), -25, 3.4f);
            for (int i = 0; i < 18; i++)
            {
                var p = new Vector3(R(-70, 70), 0, R(-75, 65));
                if (Mathf.Abs(p.x) < 27 && p.z > -56 && p.z < 40) continue;
                A.Kenney("Nature", new[] { "rock_largeA", "rock_largeC", "rock_tallA", "rock_tallC", "stone_largeB", "stone_tallB" }[_rng.Next(6)],
                    props, p, R(0, 360), Nature * R(1.5f, 3f));
            }
            for (int i = 0; i < 10; i++)
                A.Kenney("Nature", new[] { "stump_old", "stump_round", "log", "log_large" }[i % 4], props,
                    new Vector3((i % 2 == 0 ? -1 : 1) * R(11, 24), 0, R(-40, 30)), R(0, 360), Nature);

            // ---------------- the garden with the three wilted seedlings
            var garden = A.Group("AbandonedGarden", env, new Vector3(-19f, 0, 1.3f));
            for (int i = -2; i <= 2; i++)
            {
                A.Kenney("Nature", "fence_planks", garden, new Vector3(i * 3.2f, 0, -5.6f), 0, 3.2f);
                A.Kenney("Nature", "fence_planks", garden, new Vector3(i * 3.2f, 0, 5.6f), 180, 3.2f);
            }
            for (int j = -1; j <= 1; j++)
            {
                A.Kenney("Nature", "fence_planks", garden, new Vector3(-8.2f, 0, j * 3.2f), 90, 3.2f);
                if (j != 0) A.Kenney("Nature", "fence_planks", garden, new Vector3(8.2f, 0, j * 3.2f), -90, 3.2f);
            }
            A.Kenney("Nature", "fence_gate", garden, new Vector3(8.2f, 0, 0), -90, 3.2f, false);
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                    A.Kenney("Nature", "crops_dirtRow", garden, new Vector3(-6.2f + c * 3.2f, 0.01f, 4.2f - r * 1.9f), 0, 3.2f, false);
            A.Kenney("Survival", "tool-shovel", garden, new Vector3(-6.5f, 0, -3.8f), 40, 3f);
            A.Kenney("Survival", "bucket", garden, new Vector3(-5.6f, 0, -4.2f), 0, 2.6f);
            A.Kenney("Survival", "signpost-single", garden, new Vector3(9.4f, 0, 2.4f), -90, 3.4f);
            var gardenBeacon = Beacon("GardenBeacon", garden, new Vector3(0, 3.5f, -1.5f), new Color(0.6f, 1f, 0.5f));

            var dryCase = Asset<PlantCase>(SODir + "/Plants/PlantCase_L1_Dry.asset");
            GhaithContent.FillDryPlant(dryCase); EditorUtility.SetDirty(dryCase);
            var wetCase = Asset<PlantCase>(SODir + "/Plants/PlantCase_L1_Waterlogged.asset");
            GhaithContent.FillWaterloggedPlant(wetCase); EditorUtility.SetDirty(wetCase);
            var rootCase = Asset<PlantCase>(SODir + "/Plants/PlantCase_L1_RootDamage.asset");
            GhaithContent.FillRootDamagePlant(rootCase); EditorUtility.SetDirty(rootCase);
            var plants = new[]
            {
                Seedling(garden, new Vector3(-4.2f, 0, -2.4f), dryCase, 0),
                Seedling(garden, new Vector3(0.2f, 0, -2.2f), wetCase, 1),
                Seedling(garden, new Vector3(4.4f, 0, -2.5f), rootCase, 2),
            };

            // ---------------- ambient dust
            A.Particles("DustMotes", env, new Vector3(0, 3, -8), "light_01", true, new Color(1f, 0.88f, 0.65f, 0.25f), 0.22f, 9f, 35f, 0.15f, new Vector3(50, 6, 80));

            // ---------------- player (Ghaith)
            var player = new GameObject("Player (Ghaith)");
            player.tag = "Player";
            player.transform.position = new Vector3(0, 0.05f, -37f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.7f; cc.radius = 0.38f; cc.center = new Vector3(0, 0.87f, 0);
            var pc = player.AddComponent<PlayerController>();
            player.AddComponent<PlayerInteractor>();
            var rig = A.BuildGhaith(player.transform, Vector3.zero, 0);
            // move the model under the player root (BuildGhaith makes its own root)
            var model = rig.transform.parent;
            rig.transform.SetParent(player.transform, false);
            Object.DestroyImmediate(model.gameObject);
            rig.player = pc;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 55;
            cam.farClipPlane = 300;
            A.SetupCamera(cam);
            camGo.AddComponent<AudioListener>();
            var tpc = camGo.AddComponent<ThirdPersonCamera>();
            tpc.SetTarget(player.transform);
            camGo.transform.position = player.transform.position + new Vector3(0, 3, -5.5f);
            camGo.transform.LookAt(player.transform.position + Vector3.up * 1.4f);
            pc.SetCamera(camGo.transform);

            // ---------------- seed reward
            var seedGo = A.Group("SeedOfKnowledge", null, new Vector3(0, -10, 0)).gameObject;
            var seedMat = A.Lit("SeedGold", new Color(1f, 0.82f, 0.32f), 0.7f, new Color(2.2f, 1.6f, 0.4f));
            A.Prim(PrimitiveType.Sphere, "Seed", seedGo.transform, Vector3.zero, new Vector3(0.42f, 0.6f, 0.42f), seedMat);
            A.Prim(PrimitiveType.Sphere, "LeafA", seedGo.transform, new Vector3(0.12f, 0.36f, 0), new Vector3(0.22f, 0.04f, 0.12f), A.Lit("Ghaith_Leaf", Color.green), new Vector3(0, 0, 30));
            var sc = seedGo.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.2f;
            var seedLight = new GameObject("Glow").AddComponent<Light>();
            seedLight.transform.SetParent(seedGo.transform, false);
            seedLight.type = LightType.Point; seedLight.color = new Color(1f, 0.85f, 0.4f); seedLight.range = 5; seedLight.intensity = 4;
            A.Particles("SeedSparkles", seedGo.transform, Vector3.zero, "star_06", true, new Color(1f, 0.9f, 0.5f, 0.9f), 0.25f, 1.5f, 14f, 0.4f, new Vector3(0.6f, 0.6f, 0.6f));
            var seed = seedGo.AddComponent<SeedCollectible>();
            seed.Configure("seed_knowledge", "بذرة المعرفة");

            // ---------------- systems
            var systems = new GameObject("Systems");
            var uiGo = new GameObject("GameUI");
            uiGo.transform.SetParent(systems.transform);
            var doc = uiGo.AddComponent<UIDocument>();
            doc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(UIRes + "/GhaithPanelSettings.asset");
            uiGo.AddComponent<GameUI>();
            new GameObject("MissionManager").AddComponent<MissionManager>().transform.SetParent(systems.transform);
            var level = new GameObject("Level_ForgottenCity").AddComponent<ForgottenCityLevel>();
            level.transform.SetParent(systems.transform);
            level.plants = plants;
            level.seed = seed;
            level.fountain = fountainInteract;
            level.fountainWater = water.transform;
            level.fountainSpray = spray;
            level.gardenBeacon = gardenBeacon;
            level.fountainBeacon = fountainBeacon;
            level.cityRestore = restore;
            level.restoredVolume = restoredVol;
            level.introDialogue = Dialogue("L1_Intro", GhaithContent.Intro());
            level.midDialogue = Dialogue("L1_Mid", GhaithContent.Mid());
            level.allPlantsDialogue = Dialogue("L1_AllPlants", GhaithContent.AllPlants());
            level.outroDialogue = Dialogue("L1_Outro", GhaithContent.Outro());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SceneDir + "/01_ForgottenCity.unity");
        }

        private static ObjectiveBeacon Beacon(string name, Transform parent, Vector3 pos, Color color)
        {
            var t = A.Group(name, parent, pos);
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = 9f; l.intensity = 0f;
            var ps = A.Particles("Sparkles", t, new Vector3(0, -2f, 0), "star_06", true, new Color(color.r, color.g, color.b, 0.9f), 0.3f, 2.2f, 18f, 1.2f, new Vector3(2.5f, 0.2f, 2.5f), -0.15f);
            var main = ps.main; main.playOnAwake = false;
            var b = t.gameObject.AddComponent<ObjectiveBeacon>();
            b.Configure(l, ps);
            return b;
        }

        private static DiagnosablePlant Seedling(Transform garden, Vector3 pos, PlantCase c, int kind)
        {
            var root = A.Group("Seedling_" + c.id, garden, pos);
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1f, 0); col.radius = 0.6f; col.height = 2f;

            Texture2D crackedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(A.Root + "/Art/Terrain/T_Cracked.png");
            if (kind == 0)
                A.Prim(PrimitiveType.Cylinder, "CrackedSoil", root, new Vector3(0, 0.02f, 0), new Vector3(2.4f, 0.02f, 2.4f),
                    A.Lit("SoilCracked", new Color(0.95f, 0.85f, 0.72f), 0.05f, null, crackedTex));
            else if (kind == 1)
            {
                A.Prim(PrimitiveType.Cylinder, "WetSoil", root, new Vector3(0, 0.02f, 0), new Vector3(2.4f, 0.02f, 2.4f), A.Lit("SoilWet", new Color(0.24f, 0.17f, 0.12f), 0.85f));
                A.Prim(PrimitiveType.Cylinder, "Puddle", root, new Vector3(0.35f, 0.045f, 0.3f), new Vector3(1.5f, 0.01f, 1.1f), A.Transparent("Puddle", new Color(0.4f, 0.55f, 0.62f, 0.7f)));
                A.Prim(PrimitiveType.Cylinder, "Puddle2", root, new Vector3(-0.6f, 0.045f, -0.4f), new Vector3(0.7f, 0.01f, 0.5f), A.Transparent("Puddle", Color.white));
            }
            else
            {
                A.Prim(PrimitiveType.Cylinder, "Soil", root, new Vector3(0, 0.02f, 0), new Vector3(2.4f, 0.02f, 2.4f), A.Lit("SoilNormal", new Color(0.46f, 0.34f, 0.23f), 0.1f));
                var rootMat = A.Lit("ExposedRoot", new Color(0.36f, 0.24f, 0.15f), 0.2f);
                var rotMat = A.Lit("RottenRoot", new Color(0.18f, 0.13f, 0.1f), 0.3f);
                for (int i = 0; i < 5; i++)
                    A.Prim(PrimitiveType.Capsule, "ExposedRoot" + i, root, Quaternion.Euler(0, i * 72 + 20, 0) * new Vector3(0.55f, 0.08f, 0),
                        new Vector3(0.09f, 0.32f, 0.09f), i % 2 == 0 ? rootMat : rotMat, new Vector3(0, i * 72 + 20, 82));
                A.Prim(PrimitiveType.Sphere, "DigHole", root, new Vector3(-0.75f, 0.03f, 0.6f), new Vector3(0.6f, 0.06f, 0.45f), A.Lit("DigHole", new Color(0.15f, 0.1f, 0.07f), 0f));
                A.Kenney("Nature", "rock_smallA", root, new Vector3(0.8f, 0, -0.7f), 30, 2f, false);
            }

            var tree = A.Kenney("Nature", kind == 1 ? "tree_fat" : "tree_small", root, new Vector3(0, 0.03f, 0), 30 + kind * 40, kind == 1 ? 1.8f : 2.2f, false);
            NotStatic(tree);
            var leaves = new List<Renderer>();
            var idx = new List<int>();
            foreach (var r in tree.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.StartsWith("M_N_leafs")) { leaves.Add(r); idx.Add(i); }
            }
            var burst = A.Particles("HealBurst", root, new Vector3(0, 1.2f, 0), "star_06", true, new Color(0.6f, 1f, 0.5f, 1f), 0.35f, 1.2f, 0f, 2.5f, new Vector3(0.8f, 0.8f, 0.8f), -0.2f, false, 40);
            var anchor = A.Group("PromptAnchor", root, new Vector3(0, 1f, 0));
            var plant = root.gameObject.AddComponent<DiagnosablePlant>();
            Color wilted = kind == 0 ? new Color(0.72f, 0.58f, 0.28f) : kind == 1 ? new Color(0.76f, 0.72f, 0.3f) : new Color(0.55f, 0.5f, 0.28f);
            plant.Configure(c, leaves.ToArray(), idx.ToArray(), tree.transform, burst, wilted);
            return plant;
        }
    }
}
