using System.Collections.Generic;
using System.IO;
using Ghaith.Dialogue;
using Ghaith.Missions;
using Ghaith.Plants;
using Ghaith.Side;
using Ghaith.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using A = Ghaith.EditorTools.GhaithArt;

namespace Ghaith.EditorTools
{
    /// <summary>
    /// Builds the 2.5D side-scrolling version (Master Concept look):
    /// 00_MainMenu (illustrated background) + 10_AncientForest.
    /// Menu: Ghaith ▸ Build 2.5D Ancient Forest. Safe to re-run.
    /// </summary>
    public static class ForestBuilder
    {
        private const string Art = A.Root + "/Art2D";
        private const string SODir = A.Root + "/ScriptableObjects";
        private const string SceneDir = A.Root + "/Scenes";
        private const string UIRes = A.Root + "/Resources/UI";
        public const string MenuScene = SceneDir + "/00_MainMenu.unity";
        public const string ForestScene = SceneDir + "/10_AncientForest.unity";
        public const string ValleyScene = SceneDir + "/11_ValleyOfPlants.unity";
        public const string CaveScene = SceneDir + "/12_RootCave.unity";
        public const string FarmScene = SceneDir + "/13_LittleFarmer.unity";
        public const string LifeScene = SceneDir + "/14_TreeOfLife.unity";
        public const string RestoredScene = SceneDir + "/15_RestoredWorld.unity";

        private const int IgnoreLayer = 2; // player, pickups and triggers live here so the ground check never sees them

        private static System.Random _rng;
        private static float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        private static Material _spriteMat;

        [System.Serializable] private class ImportItem { public string path; public float px, py, ppu; }
        [System.Serializable] private class ImportList { public List<ImportItem> items; }
        [System.Serializable] private class ClipInfo { public string name; public int frames; public float fps; }
        [System.Serializable] private class ClipList { public List<ClipInfo> clips; }

        [MenuItem("Ghaith/Build 2.5D Ancient Forest")]
        public static void BuildAll()
        {
            foreach (var dir in new[] { SODir + "/Dialogues", SODir + "/Plants", SceneDir, UIRes })
                A.EnsureFolder(dir);
            A.Reset();
            ImportSprites();
            _spriteMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            BuildMenu();
            BuildForest();
            BuildValley();
            BuildCave();
            BuildFarm();
            BuildLife();
            BuildRestored();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScene, true),
                new EditorBuildSettingsScene(ForestScene, true),
                new EditorBuildSettingsScene(ValleyScene, true),
                new EditorBuildSettingsScene(CaveScene, true),
                new EditorBuildSettingsScene(FarmScene, true),
                new EditorBuildSettingsScene(LifeScene, true),
                new EditorBuildSettingsScene(RestoredScene, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Ghaith] 2.5D build done.");
        }

        /// <summary>Build, then render preview shots into PreviewShots/ for review.</summary>
        public static void BuildAndPreview()
        {
            BuildAll();
            EditorSceneManager.OpenScene(ForestScene);
            Ortho("PreviewShots/forest_start.png", -2.3f);
            Ortho("PreviewShots/forest_tree1.png", 14f);
            Ortho("PreviewShots/forest_well.png", 24f);
            Ortho("PreviewShots/forest_ruins.png", 33f);
            Ortho("PreviewShots/forest_tree2.png", 42f);
            Ortho("PreviewShots/forest_plot.png", 51f);
            Ortho("PreviewShots/forest_portal.png", 56.3f);
            EditorSceneManager.OpenScene(ValleyScene);
            Ortho("PreviewShots/valley_start.png", -2.6f);
            Ortho("PreviewShots/valley_ladybugs.png", 12f);
            Ortho("PreviewShots/valley_pests.png", 22f);
            Ortho("PreviewShots/valley_meadow.png", 35f);
            Ortho("PreviewShots/valley_plot.png", 45.5f);
            Ortho("PreviewShots/valley_gate.png", 58.6f);
            EditorSceneManager.OpenScene(CaveScene);
            Ortho("PreviewShots/cave_start.png", -2.6f);
            Ortho("PreviewShots/cave_pit1.png", 12f);
            Ortho("PreviewShots/cave_roots.png", 25f);
            Ortho("PreviewShots/cave_crumble.png", 34f);
            Ortho("PreviewShots/cave_spiders.png", 43f);
            Ortho("PreviewShots/cave_soil.png", 51f);
            Ortho("PreviewShots/cave_gate.png", 68f);
            EditorSceneManager.OpenScene(FarmScene);
            Ortho("PreviewShots/farm_start.png", -2.6f);
            Ortho("PreviewShots/farm_platforms.png", 13f);
            Ortho("PreviewShots/farm_well.png", 30f);
            Ortho("PreviewShots/farm_bed.png", 41f);
            Ortho("PreviewShots/farm_gate.png", 60f);
            EditorSceneManager.OpenScene(LifeScene);
            Ortho("PreviewShots/life_start.png", -2.6f);
            Ortho("PreviewShots/life_saplings.png", 18f);
            Ortho("PreviewShots/life_boss.png", 46f);
            Ortho("PreviewShots/life_tree.png", 64f);
            EditorSceneManager.OpenScene(MenuScene);
            Ortho("PreviewShots/menu2d.png", 0f);
        }

        private static void Ortho(string file, float x)
        {
            var cam = Camera.main;
            var old = cam.transform.position;
            cam.transform.position = new Vector3(x, old.y, old.z);
            // parallax layers would normally follow the camera; emulate it for the still
            var layers = Object.FindObjectsByType<ParallaxLayer>(FindObjectsSortMode.None);
            var saved = new List<Vector3>();
            foreach (var l in layers) { saved.Add(l.transform.position); l.transform.position += Vector3.right * (x - old.x) * l.factor; }
            int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.ResetAspect();
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            for (int i = 0; i < layers.Length; i++) layers[i].transform.position = saved[i];
            cam.transform.position = old;
        }

        // =================================================================== import

        private static void ImportSprites()
        {
            var list = JsonUtility.FromJson<ImportList>(File.ReadAllText(Art + "/art2d_import.json"));
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var it in list.items)
                {
                    var ti = AssetImporter.GetAtPath(it.path) as TextureImporter;
                    if (ti == null) { Debug.LogWarning("[Ghaith] missing sprite " + it.path); continue; }
                    var s = new TextureImporterSettings();
                    ti.ReadTextureSettings(s);
                    bool changed = ti.textureType != TextureImporterType.Sprite || s.spriteAlignment != (int)SpriteAlignment.Custom
                        || Vector2.Distance(s.spritePivot, new Vector2(it.px, it.py)) > 0.0001f || Mathf.Abs(s.spritePixelsPerUnit - it.ppu) > 0.01f
                        || ti.maxTextureSize != 4096;
                    if (!changed) continue;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.ReadTextureSettings(s);
                    s.spriteAlignment = (int)SpriteAlignment.Custom;
                    s.spritePivot = new Vector2(it.px, it.py);
                    s.spritePixelsPerUnit = it.ppu;
                    s.spriteMeshType = SpriteMeshType.FullRect;
                    s.mipmapEnabled = false;
                    s.alphaIsTransparency = true;
                    s.wrapMode = TextureWrapMode.Clamp;
                    s.filterMode = FilterMode.Bilinear;
                    ti.SetTextureSettings(s);
                    ti.maxTextureSize = 4096;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
        }

        private static Sprite Spr(string key)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + key + ".png");
            if (s == null) Debug.LogWarning("[Ghaith] sprite not found: " + key);
            return s;
        }

        private static Texture2D Tex(string key) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/" + key + ".png");

        // =================================================================== helpers

        /// <summary>Places a sprite whose pivot sits at <paramref name="pos"/>, scaled to a world height.</summary>
        private static SpriteRenderer Put(string key, Transform parent, Vector3 pos, float height, int order, bool flip = false, Color? tint = null)
        {
            var sp = Spr(key);
            var go = new GameObject(Path.GetFileName(key));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            if (_spriteMat != null) sr.sharedMaterial = _spriteMat;
            sr.sortingOrder = order;
            sr.flipX = flip;
            if (tint.HasValue) sr.color = tint.Value;
            if (sp != null && height > 0f)
            {
                float s = height / sp.bounds.size.y;
                go.transform.localScale = new Vector3(s, s, 1f);
            }
            return sr;
        }

        private static float WidthAt(string key, float height)
        {
            var sp = Spr(key);
            return sp == null ? height : sp.bounds.size.x * height / sp.bounds.size.y;
        }

        private static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static ParticleSystem Fx(string name, Transform parent, Vector3 pos, string tex, Color color, float size, float life, float rate,
            float speed, Vector2 box, int order, float gravity = 0f, bool loop = true, int burst = 0)
        {
            var ps = A.Particles(name, parent, pos, tex, true, color, size, life, rate, speed, new Vector3(box.x, box.y, 0.1f), gravity, loop, burst);
            ps.GetComponent<ParticleSystemRenderer>().sortingOrder = order;
            if (!loop) { var m = ps.main; m.playOnAwake = false; }
            return ps;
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
            d.id = id; d.lines = lines;
            EditorUtility.SetDirty(d);
            return d;
        }

        private static Camera MakeCamera(float size, float y, Color bg)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            go.transform.position = new Vector3(0, y, -10);
            A.SetupCamera(cam);
            go.AddComponent<AudioListener>();
            return cam;
        }

        /// <summary>A repeating background strip; copies alternate mirror-images so the seams match.</summary>
        private static ParallaxLayer Strip(string name, string key, Transform cam, float factor, float height, float bottomY, int order, Color tint, int copies = 4)
        {
            var root = Group(name);
            var layer = root.gameObject.AddComponent<ParallaxLayer>();
            layer.cam = cam; layer.factor = factor;
            float w = WidthAt(key, height) - 0.02f;
            layer.tileWidth = w;
            for (int i = 0; i < copies; i++)
                Put(key, root, new Vector3((i - copies / 2 + 0.5f) * w, bottomY, 0), height, order, i % 2 == 1, tint);
            return layer;
        }

        /// <summary>One wide painted panorama that slides slowly: its left edge starts at the level's left edge and its right edge arrives with the camera.</summary>
        private static ParallaxLayer Pano(string key, Transform cam, float minX, float height, float bottomY, Color tint)
        {
            var root = Group("BG_Pano");
            var layer = root.gameObject.AddComponent<ParallaxLayer>();
            layer.cam = cam; layer.factor = 0.75f; layer.tileWidth = 1000f;
            float w = WidthAt(key, height);
            Put(key, root, new Vector3(minX + w * 0.5f - 0.2f, bottomY, 0), height, -90, false, tint);
            return layer;
        }

        // =================================================================== menu

        private static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = MakeCamera(5f, 0f, new Color(0.45f, 0.7f, 0.95f));
            A.AddVolume("Volume", A.Profile("Forest", 0.05f, 6f, 8f, 3f, 0.6f, 0.2f, Color.white), 1f, 0);

            var bg = Put("BG/menu_bg", null, Vector3.zero, 10.4f, -100);
            bg.name = "Background";
            var env = Group("Ambient");
            Fx("Motes", env, new Vector3(0, 0, 0), "light_01", new Color(1f, 0.95f, 0.7f, 0.5f), 0.25f, 7f, 14f, 0.25f, new Vector2(18, 10), 5);

            var ui = new GameObject("MainMenuUI");
            var doc = ui.AddComponent<UIDocument>();
            doc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(UIRes + "/GhaithPanelSettings.asset");
            var menu = ui.AddComponent<MainMenu>();
            menu.Configure("10_AncientForest", null);
            EditorSceneManager.SaveScene(scene, MenuScene);
        }

        // =================================================================== forest

        private static void BuildForest()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _rng = new System.Random(21);
            const float minX = -8f, maxX = 62f;
            const float camSize = 3.0f, camY = 1.7f;

            var cam = MakeCamera(camSize, camY, new Color(0.5f, 0.75f, 0.98f));
            var follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.minX = minX; follow.maxX = maxX; follow.baseY = camY;
            A.AddVolume("Volume", A.Profile("Forest", 0.08f, 8f, 10f, 3f, 0.55f, 0.24f, Color.white), 1f, 0);

            // ---------------- parallax backdrop (back to front)
            float bottom = camY - camSize;
            Strip("BG_Sky", "BG/sky", cam.transform, 0.96f, 7.4f, bottom - 0.3f, -100, Color.white, 3);
            Strip("BG_Far", "BG/far", cam.transform, 0.82f, 5.6f, -0.9f, -95, new Color(0.92f, 0.97f, 1f), 4);
            Strip("BG_Mid", "BG/mid", cam.transform, 0.6f, 5.4f, -0.55f, -90, new Color(0.88f, 0.94f, 0.88f), 4);

            // big healthy trees between the backdrop and the play area (they frame the scene like the concept)
            var trees = Group("BG_Trees");
            var treeLayer = trees.gameObject.AddComponent<ParallaxLayer>();
            treeLayer.cam = cam.transform; treeLayer.factor = 0.3f; treeLayer.tileWidth = 1000f;
            for (float x = minX - 2; x < maxX + 14; x += R(6.5f, 9f))
            {
                int k = _rng.Next(6);
                float hgt = R(5.6f, 7.2f);
                float shade = R(0.78f, 0.9f);
                Put("Trees/healthy_" + k, trees, new Vector3(x, -0.25f, 0), hgt, -60 + _rng.Next(4), _rng.Next(2) == 0, new Color(shade, shade + 0.04f, shade));
            }

            var world = Group("World");

            BuildGround(world, minX, maxX, Color.white);

            // ---------------- floating stone platforms (one-way)
            Platform(world, "Ground/stone_float_a", new Vector2(9.6f, 1.45f), 2.6f);
            Platform(world, "Ground/stone_float_d", new Vector2(12.6f, 2.5f), 1.9f);
            Platform(world, "Ground/float_c", new Vector2(31.5f, 1.55f), 2.6f);
            Platform(world, "Ground/stone_float_b", new Vector2(35f, 2.45f), 2.4f);

            // ---------------- decoration
            var deco = Group("Decoration", world);
            // stone ruins in the middle section
            Put("Props/column", deco, new Vector3(30.8f, -0.05f, 0), 3.1f, -20);
            Put("Props/ruin_02", deco, new Vector3(27.2f, -0.05f, 0), 3.4f, -19);
            Put("Props/ruin_10", deco, new Vector3(37.6f, -0.05f, 0), 2.3f, -18);
            Put("Props/ruin_13", deco, new Vector3(-6.2f, -0.05f, 0), 1.6f, -18);
            Put("Props/ruin_07", deco, new Vector3(45.6f, -0.05f, 0), 2.6f, -21);
            Put("Props/ruin_14", deco, new Vector3(53.8f, -0.05f, 0), 1.3f, 3);
            Put("Props/ruin_05", deco, new Vector3(60.6f, -0.05f, 0), 2.0f, -18);
            Put("Props/sign_arrow", deco, new Vector3(-1.4f, -0.05f, 0), 1.5f, 3, true);
            Put("Props/notice_board", deco, new Vector3(47.4f, -0.05f, 0), 2.1f, -10);
            Put("Props/nature_22", deco, new Vector3(4.6f, -0.05f, 0), 1.1f, 3);
            Put("Props/nature_26", deco, new Vector3(39.5f, -0.05f, 0), 0.8f, 3);
            Put("Props/nature_00", deco, new Vector3(2.4f, -0.05f, 0), 1.2f, 2);
            Put("Props/nature_02", deco, new Vector3(19.6f, -0.05f, 0), 0.9f, 2);
            Put("Props/nature_01", deco, new Vector3(57.4f, -0.05f, 0), 1.4f, -12);
            string[] flowers = { "Props/nature_05", "Props/nature_06", "Props/nature_07", "Props/nature_10", "Props/nature_11", "Props/nature_13",
                "Props/nature_15", "Props/nature_16", "Props/nature_18", "Props/rock_flowers", "Props/grass_flowers", "Props/fern_a", "Props/fern_b" };
            float[] keepClear = { 16f, 23.6f, 42f, 50f, 58f };
            for (float x = minX + 0.5f; x < maxX; x += R(1.4f, 2.6f))
            {
                bool clear = false;
                foreach (var k in keepClear) if (Mathf.Abs(x - k) < 1.7f) clear = true;
                if (clear) continue;
                bool front = _rng.Next(5) == 0;
                Put(flowers[_rng.Next(flowers.Length)], deco, new Vector3(x, -0.08f, 0), front ? R(0.6f, 0.85f) : R(0.55f, 0.95f), front ? 20 : 2, _rng.Next(2) == 0);
            }

            // ---------------- player
            var player = BuildPlayer(new Vector3(-4f, 0.05f, 0));
            follow.target = player.transform;
            cam.transform.position = new Vector3(minX + camSize * 16f / 9f, camY, -10);

            // ---------------- pickups
            var pickups = Group("Pickups", world);
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(5.8f, 0.75f));
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(12.6f, 3.2f));
            Pickup(pickups, Pickup2D.Kind.Water, new Vector2(9.6f, 2.15f));
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(35f, 3.15f));
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(44.6f, 0.75f));

            // ---------------- quest objects
            var thirstyCase = Asset<PlantCase>(SODir + "/Plants/L2_tree_thirsty.asset");
            ForestContent.FillThirsty(thirstyCase); EditorUtility.SetDirty(thirstyCase);
            var wetCase = Asset<PlantCase>(SODir + "/Plants/L2_tree_overwatered.asset");
            ForestContent.FillOverwatered(wetCase); EditorUtility.SetDirty(wetCase);

            var treeA = QuestTreeAt(world, "Tree_Thirsty", new Vector2(16f, 0f), thirstyCase, QuestTree.Problem.Thirsty, "Growth/dehydrated");
            var treeB = QuestTreeAt(world, "Tree_Overwatered", new Vector2(42f, 0f), wetCase, QuestTree.Problem.Overwatered, "Growth/overwatered");

            var wellGo = Put("Props/well", world, new Vector3(23.6f, -0.08f, 0), 2.7f, -8);
            wellGo.name = "Well";
            wellGo.gameObject.layer = IgnoreLayer;
            var well = wellGo.gameObject.AddComponent<WaterWell>();
            well.splash = Fx("Splash", wellGo.transform, new Vector3(0, 1.2f / wellGo.transform.localScale.y, 0), "circle_05",
                new Color(0.55f, 0.85f, 1f, 0.9f), 0.25f, 0.8f, 0, 2.5f, new Vector2(0.6f, 0.2f), 15, 1f, false, 24);
            SetRadius(well, 2.0f, new Vector2(0, 3.1f));

            var plot = BuildPlot(world, new Vector2(50f, 0f));
            var portal = BuildPortal(world, new Vector2(58.3f, 0f));

            // ---------------- ambience
            var amb = Group("Ambience");
            var ambLayer = amb.gameObject.AddComponent<ParallaxLayer>();
            ambLayer.cam = cam.transform; ambLayer.factor = 1f; ambLayer.tileWidth = 1000f;
            Fx("Motes", amb, new Vector3(0, camY, 0), "light_01", new Color(1f, 0.95f, 0.65f, 0.55f), 0.16f, 6f, 12f, 0.2f, new Vector2(14, 7), 25);
            Fx("Leaves", amb, new Vector3(0, camY + 3.6f, 0), "light_02", new Color(0.65f, 0.95f, 0.4f, 0.5f), 0.12f, 6f, 3f, 0.4f, new Vector2(14, 0.5f), 25, 0.05f);
            // dark foreground ferns framing the bottom of the screen
            Strip("FG_Ferns", "BG/fore", cam.transform, 0f, 2.3f, bottom - 1.45f, 30, new Color(0.32f, 0.42f, 0.3f), 8)
                .tileWidth = WidthAt("BG/fore", 2.3f) - 0.02f;

            var systems = BuildSystems(player, false);
            var level = new GameObject("Level_AncientForest").AddComponent<ForestLevel>();
            level.transform.SetParent(systems.transform);
            level.player = player;
            level.thirstyTree = treeA;
            level.wetTree = treeB;
            level.plot = plot;
            level.portal = portal;
            level.intro = Dialogue("F_Intro", ForestContent.Intro());
            level.foundTree = Dialogue("F_FoundTree", ForestContent.FoundTree());
            level.thirstyHealed = Dialogue("F_ThirstyHealed", ForestContent.ThirstyHealed());
            level.foundWetTree = Dialogue("F_FoundWetTree", ForestContent.FoundWetTree());
            level.wetHealed = Dialogue("F_WetHealed", ForestContent.WetHealed());
            level.grown = Dialogue("F_Grown", ForestContent.Grown());
            level.ending = Dialogue("F_Ending", ForestContent.Ending());
            level.nextScene = "11_ValleyOfPlants";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ForestScene);
        }


        // =================================================================== valley (level 2)

        private static void BuildValley()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _rng = new System.Random(37);
            const float minX = -8f, maxX = 64f;
            const float camSize = 3.0f, camY = 1.7f;
            var warm = new Color(1f, 0.96f, 0.86f);

            var cam = MakeCamera(camSize, camY, new Color(0.55f, 0.78f, 0.98f));
            var follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.minX = minX; follow.maxX = maxX; follow.baseY = camY;
            A.AddVolume("Volume", A.Profile("Valley", 0.12f, 6f, 16f, 12f, 0.6f, 0.2f, new Color(1f, 0.98f, 0.93f)), 1f, 0);

            float bottom = camY - camSize;
            Strip("BG_Sky", "BG/sky", cam.transform, 0.96f, 7.4f, bottom - 0.3f, -100, new Color(1f, 0.97f, 0.92f), 3);
            Pano("Pano/restored", cam.transform, minX, 5.3f, -0.6f, Color.white);

            // an open valley: only a few trees, far apart
            var trees = Group("BG_Trees");
            var treeLayer = trees.gameObject.AddComponent<ParallaxLayer>();
            treeLayer.cam = cam.transform; treeLayer.factor = 0.3f; treeLayer.tileWidth = 1000f;
            for (float x = minX + 3; x < maxX + 14; x += R(22f, 30f))
            {
                float shade = R(0.86f, 0.95f);
                Put("Trees/healthy_" + _rng.Next(6), trees, new Vector3(x, -0.25f, 0), R(4.6f, 5.8f), -60 + _rng.Next(4), _rng.Next(2) == 0,
                    new Color(shade, shade * 0.97f, shade * 0.85f));
            }

            var world = Group("World");
            BuildGround(world, minX, maxX, warm);
            Platform(world, "Ground/float_a", new Vector2(10.5f, 1.5f), 2.4f);
            Platform(world, "Ground/float_b", new Vector2(13.6f, 2.6f), 1.8f);
            Platform(world, "Ground/float_d", new Vector2(30f, 1.6f), 2.2f);
            Platform(world, "Ground/stone_float_c", new Vector2(33.4f, 2.6f), 2.6f);

            var deco = Group("Decoration", world);
            Put("Props/sign_double", deco, new Vector3(-1.5f, -0.05f, 0), 1.6f, 3);
            Put("Props/ruin_03", deco, new Vector3(16.5f, -0.05f, 0), 2.2f, -20);
            Put("Props/ruin_11", deco, new Vector3(27.6f, -0.05f, 0), 1.9f, -18);
            Put("Props/ruin_04", deco, new Vector3(40f, -0.05f, 0), 2.0f, -19);
            Put("Props/notice_board", deco, new Vector3(45.3f, -0.05f, 0), 2.0f, -10);
            Put("Props/chest_green", deco, new Vector3(52.6f, -0.05f, 0), 1.0f, 3);
            Put("Props/ruin_12", deco, new Vector3(61.5f, -0.05f, 0), 2.2f, -18);
            Put("Props/nature_23", deco, new Vector3(-5.6f, -0.05f, 0), 1.2f, 3);
            Put("Props/nature_24", deco, new Vector3(20.8f, -0.05f, 0), 0.9f, 3);
            Put("Props/nature_25", deco, new Vector3(54.8f, -0.05f, 0), 1.1f, 3);
            string[] flowers = { "Props/nature_04", "Props/nature_05", "Props/nature_06", "Props/nature_07", "Props/nature_09", "Props/nature_10",
                "Props/nature_11", "Props/nature_12", "Props/nature_13", "Props/nature_14", "Props/grass_flowers", "Props/rock_flowers" };
            float[] keepClear = { 23f, 36.5f, 42.5f, 47.5f, 57.5f };
            for (float x = minX + 0.5f; x < maxX; x += R(0.9f, 1.8f))
            {
                bool clear = false;
                foreach (var k in keepClear) if (Mathf.Abs(x - k) < 1.8f) clear = true;
                if (clear) continue;
                bool front = _rng.Next(6) == 0;
                Put(flowers[_rng.Next(flowers.Length)], deco, new Vector3(x, -0.08f, 0), front ? R(0.6f, 0.8f) : R(0.55f, 0.95f), front ? 20 : 2, _rng.Next(2) == 0);
            }

            var player = BuildPlayer(new Vector3(-4f, 0.05f, 0));
            follow.target = player.transform;
            cam.transform.position = new Vector3(minX + camSize * 16f / 9f, camY, -10);

            var pickups = Group("Pickups", world);
            foreach (var p in new[] { new Vector2(6f, 0.75f), new Vector2(10.5f, 2.25f), new Vector2(13.6f, 3.35f), new Vector2(19.5f, 0.75f), new Vector2(33.4f, 3.35f) })
                Pickup(pickups, Pickup2D.Kind.Ladybug, p);
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(27f, 0.75f));
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(30f, 2.35f));

            var pestCase = Asset<PlantCase>(SODir + "/Plants/L3_tree_pests.asset");
            ValleyContent.FillPests(pestCase); EditorUtility.SetDirty(pestCase);
            var beeCase = Asset<PlantCase>(SODir + "/Plants/L3_meadow_bees.asset");
            ValleyContent.FillBees(beeCase); EditorUtility.SetDirty(beeCase);

            var tree = QuestTreeAt(world, "Tree_Pests", new Vector2(23f, 0f), pestCase, QuestTree.Problem.Pests, "Growth/pests");
            tree.helpersNeeded = 3;
            var bugs = Group("Bugs", tree.transform);
            foreach (var b in new[] { new Vector2(-0.7f, 2.1f), new Vector2(0.55f, 2.5f), new Vector2(0.1f, 1.6f), new Vector2(0.9f, 1.9f) })
            {
                var bug = Put("Icons/icon_beetle", bugs, new Vector3(b.x, b.y, 0), 0.26f, 7, b.x < 0, new Color(0.75f, 1f, 0.6f));
                bug.gameObject.AddComponent<Bob>().amplitude = 0.04f;
            }
            tree.bugs = bugs.gameObject;

            var meadow = BuildMeadow(world, new Vector2(36.5f, 0f), beeCase);

            var fountainSr = Put("Props/wall_fountain", world, new Vector3(42.5f, -0.08f, 0), 2.2f, -8);
            fountainSr.name = "Fountain";
            fountainSr.gameObject.layer = IgnoreLayer;
            var fountain = fountainSr.gameObject.AddComponent<WaterWell>();
            fountain.splash = Fx("Splash", fountainSr.transform, new Vector3(0, 0.9f / fountainSr.transform.localScale.y, 0), "circle_05",
                new Color(0.55f, 0.85f, 1f, 0.9f), 0.25f, 0.8f, 0, 2.5f, new Vector2(0.6f, 0.2f), 15, 1f, false, 24);
            SetRadius(fountain, 1.9f, new Vector2(0, 2.7f));

            var plot = BuildPlot(world, new Vector2(47.5f, 0f), new[] { "Growth/seed", "Growth/sprout", "Growth/sprout_tall", "Props/nature_06" });
            var portal = BuildPortal(world, new Vector2(57.5f, 0f), "Props/ruin_01", 3.4f);
            portal.promptText = "اضغط E لدخول البوابة الدايرية";

            var amb = Group("Ambience");
            var ambLayer = amb.gameObject.AddComponent<ParallaxLayer>();
            ambLayer.cam = cam.transform; ambLayer.factor = 1f; ambLayer.tileWidth = 1000f;
            Fx("Pollen", amb, new Vector3(0, camY, 0), "light_01", new Color(1f, 0.9f, 0.5f, 0.6f), 0.14f, 6f, 16f, 0.25f, new Vector2(14, 7), 25);
            Fx("Petals", amb, new Vector3(0, camY + 3.6f, 0), "light_02", new Color(1f, 0.7f, 0.8f, 0.5f), 0.12f, 6f, 3f, 0.4f, new Vector2(14, 0.5f), 25, 0.05f);
            Strip("FG_Ferns", "BG/fore", cam.transform, 0f, 2.3f, bottom - 1.45f, 30, new Color(0.38f, 0.42f, 0.28f), 8);

            var systems = BuildSystems(player, true);
            var level = new GameObject("Level_ValleyOfPlants").AddComponent<ValleyLevel>();
            level.transform.SetParent(systems.transform);
            level.player = player;
            level.pestTree = tree;
            level.meadow = meadow;
            level.plot = plot;
            level.portal = portal;
            level.intro = Dialogue("V_Intro", ValleyContent.Intro());
            level.foundPests = Dialogue("V_FoundPests", ValleyContent.FoundPests());
            level.pestsHealed = Dialogue("V_PestsHealed", ValleyContent.PestsHealed());
            level.foundBees = Dialogue("V_FoundBees", ValleyContent.FoundBees());
            level.pollinated = Dialogue("V_Pollinated", ValleyContent.Pollinated());
            level.grown = Dialogue("V_Grown", ValleyContent.Grown());
            level.ending = Dialogue("V_Ending", ValleyContent.Ending());
            level.nextScene = "12_RootCave";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ValleyScene);
        }


        // =================================================================== root cave (level 3)

        private const string C = "Cave/";

        private static void BuildCave()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _rng = new System.Random(53);
            const float minX = -8f, maxX = 76f;
            const float camSize = 3.0f, camY = 1.7f;
            var dim = new Color(0.82f, 0.84f, 0.95f);

            var cam = MakeCamera(camSize, camY, new Color(0.02f, 0.03f, 0.1f));
            var follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.minX = minX; follow.maxX = maxX; follow.baseY = camY;
            A.AddVolume("Volume", A.Profile("Cave", 0.0f, 14f, 12f, -6f, 1.1f, 0.38f, new Color(0.92f, 0.95f, 1f)), 1f, 0);

            float bottom = camY - camSize;
            Strip("BG_Back", C + "BG/mid", cam.transform, 0.9f, 7.8f, -2.7f, -100, new Color(0.85f, 0.88f, 1f), 5);
            Strip("BG_Far", C + "BG/far", cam.transform, 0.62f, 6.2f, -1.6f, -90, new Color(0.8f, 0.85f, 1f), 6);

            var world = Group("World");
            var gaps = new[] { new Vector2(10f, 12.4f), new Vector2(31f, 37.4f), new Vector2(61.2f, 63.6f) };
            BuildGround(world, minX, maxX, dim, new[] { C + "Ground/cave_long" }, 1.55f, new Color(0.1f, 0.08f, 0.18f), gaps);
            foreach (var g in gaps) Pit(world, g);

            // platforms
            Platform(world, C + "Ground/cave_float_b", new Vector2(14.6f, 1.55f), 2.1f);
            Platform(world, C + "Ground/cave_float_c", new Vector2(20.6f, 1.9f), 2.0f);
            Platform(world, C + "Ground/cave_float_wide", new Vector2(43f, 2.1f), 2.4f);
            Crumble(world, new Vector2(32.7f, 0.65f));
            Crumble(world, new Vector2(35.7f, 0.95f));
            Platform(world, C + "Ground/cave_float_d", new Vector2(34.2f, 2.5f), 1.6f);

            // decoration
            var deco = Group("Decoration", world);
            var lights = Group("Lights", world);
            void Crystal(float x, bool big, float y = -0.05f)
            {
                Put(big ? C + "Props/crystal_big" : C + "Props/crystal_small", deco, new Vector3(x, y, 0), big ? 1.1f : 0.7f, 3);
                Put("Props/glow", lights, new Vector3(x, y + 0.45f, 0), big ? 3.2f : 2.2f, 29, false, new Color(0.35f, 0.85f, 1f, 0.28f));
            }
            void Mush(float x, string k, Color glow)
            {
                Put(C + "Props/" + k, deco, new Vector3(x, -0.05f, 0), R(0.6f, 0.9f), 3, _rng.Next(2) == 0);
                Put("Props/glow", lights, new Vector3(x, 0.35f, 0), 2.0f, 29, false, glow);
            }
            var purple = new Color(0.75f, 0.45f, 1f, 0.25f);
            Crystal(-6.5f, true); Mush(-2.6f, "mush_pair", purple); Crystal(5.5f, false); Mush(8.4f, "mush_purple", purple);
            Crystal(17f, true); Mush(23.6f, "mush_orange", new Color(1f, 0.7f, 0.3f, 0.25f)); Crystal(39f, true); Mush(47.6f, "mush_pair", purple);
            Crystal(52f, false); Mush(57.6f, "mush_purple", purple); Crystal(66f, true); Mush(73.5f, "mush_pair", purple);
            Put(C + "Props/cave_lantern", deco, new Vector3(-0.8f, -0.05f, 0), 1.3f, 3);
            Put("Props/glow", lights, new Vector3(-0.8f, 1.05f, 0), 2.6f, 29, false, new Color(1f, 0.75f, 0.35f, 0.3f));
            Put(C + "Props/cave_lantern", deco, new Vector3(45.4f, -0.05f, 0), 1.3f, 3);
            Put("Props/glow", lights, new Vector3(45.4f, 1.05f, 0), 2.6f, 29, false, new Color(1f, 0.75f, 0.35f, 0.3f));
            Put(C + "Props/mine_cart", deco, new Vector3(2.2f, -0.05f, 0), 1.0f, -10, false, dim);
            Put(C + "Props/stalagmites", deco, new Vector3(7.4f, -0.05f, 0), 1.6f, -20, false, dim);
            Put(C + "Props/cave_rocks", deco, new Vector3(18.6f, -0.05f, 0), 0.8f, 2, false, dim);
            Put(C + "Props/root_log", deco, new Vector3(29f, -0.05f, 0), 0.7f, 2, false, dim);
            Put(C + "Props/glow_pond", deco, new Vector3(40.6f, -0.08f, 0), 0.5f, 2);
            Put("Props/glow", lights, new Vector3(40.6f, 0.2f, 0), 2.6f, 29, false, new Color(0.3f, 0.7f, 1f, 0.3f));
            Put(C + "Props/cave_boulder", deco, new Vector3(56.6f, -0.05f, 0), 1.0f, -10, false, dim);
            Put(C + "Props/stalagmites", deco, new Vector3(64.8f, -0.05f, 0), 1.9f, -20, false, dim);
            Put(C + "Props/dirt_pile", deco, new Vector3(53.8f, -0.05f, 0), 0.6f, 2, false, dim);
            for (float x = minX; x < maxX; x += R(4f, 7f))
            {
                if (_rng.Next(2) == 0) Put(C + "Props/stalactites", deco, new Vector3(x, 5.0f, 0), R(1.0f, 1.6f), -15, _rng.Next(2) == 0, dim);
                else Put(C + "Props/cave_vines", deco, new Vector3(x, 5.0f, 0), R(1.3f, 2.0f), -14, _rng.Next(2) == 0, dim);
            }

            // player, darkness and light
            var player = BuildPlayer(new Vector3(-4f, 0.05f, 0));
            follow.target = player.transform;
            cam.transform.position = new Vector3(minX + camSize * 16f / 9f, camY, -10);
            var dark = Put(C + "Props/darkness", null, Vector3.zero, 0f, 28);
            dark.name = "Darkness";
            dark.transform.localScale = Vector3.one * 3.6f;
            var df = dark.gameObject.AddComponent<FollowTarget>(); df.target = player.transform; df.offset = new Vector3(0, 0.9f, 0); df.pulse = 0.015f;
            var lamp = Put("Props/glow", null, Vector3.zero, 3.2f, 29, false, new Color(0.65f, 1f, 0.8f, 0.16f));
            lamp.name = "GhaithLight";
            var lf = lamp.gameObject.AddComponent<FollowTarget>(); lf.target = player.transform; lf.offset = new Vector3(0, 1.4f, 0);

            // checkpoints
            foreach (float x in new[] { 18.2f, 29.6f, 45.6f, 59.6f }) CheckpointAt(world, x);

            // pickups: earthworms (need 3) and seeds
            var pickups = Group("Pickups", world);
            foreach (var p in new[] { new Vector2(14.6f, 2.25f), new Vector2(20.6f, 2.6f), new Vector2(34.2f, 3.2f), new Vector2(39.8f, 0.75f), new Vector2(43f, 2.8f) })
                Pickup(pickups, Pickup2D.Kind.Worm, p);
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(6.8f, 0.75f));

            // hazards and enemies
            var enemies = Group("Enemies", world);
            Slime(enemies, 3f, 8.6f, 1.3f);
            var g1 = Slime(enemies, 22.4f, 24.8f, 1.1f);
            var g2 = Slime(enemies, 27.2f, 30.2f, 1.5f);
            Slime(enemies, 54.8f, 59.2f, 1.8f);
            Slime(enemies, 64.5f, 68f, 1.6f);
            foreach (float x in new[] { 15.6f, 17.4f, 53f, 55.6f }) Rock(enemies, x);
            Spider(enemies, 40.8f, 0f);
            Spider(enemies, 44.2f, 0.45f);
            Spider(enemies, 66.6f, 0.2f);

            // quests
            var rotCase = Asset<PlantCase>(SODir + "/Plants/L4_root_rot.asset");
            CaveContent.FillRootRot(rotCase); EditorUtility.SetDirty(rotCase);
            var soilCase = Asset<PlantCase>(SODir + "/Plants/L4_compacted_soil.asset");
            CaveContent.FillCompacted(soilCase); EditorUtility.SetDirty(soilCase);

            var roots = QuestTreeAt(world, "Roots_Rot", new Vector2(26f, 0f), rotCase, QuestTree.Problem.RootRot, C + "Growth/roots_sick", 3.4f);
            roots.recoveringSprite = Spr(C + "Growth/roots_recovering");
            roots.healthySprite = Spr(C + "Growth/roots_healthy");
            var puddle = Put("Props/glow", roots.transform, new Vector3(0, 0.02f, 0), 0.5f, 6, false, new Color(0.25f, 0.35f, 0.3f, 0.85f));
            puddle.name = "Puddle";
            puddle.transform.localScale = new Vector3(4f / 2.56f, 0.5f / 2.56f, 1f);
            roots.puddle = puddle;

            var soil = QuestTreeAt(world, "Soil_Compacted", new Vector2(50f, 0f), soilCase, QuestTree.Problem.Compacted, C + "Props/soil_hard", 1.25f);
            soil.recoveringSprite = Spr(C + "Props/soil_loose");
            soil.healthySprite = Spr(C + "Props/soil_alive");
            soil.helpersNeeded = 3;
            soil.body.transform.localPosition = new Vector3(0, -0.35f, 0);

            var portal = BuildPortal(world, new Vector2(70.5f, 0f), C + "Props/cave_arch", 3.0f);
            portal.promptText = "اضغط E لدخول بوابة الكريستال";
            Put(C + "Props/crystal_big", world, new Vector3(69f, -0.05f, 0), 0.9f, 3);
            Put(C + "Props/crystal_small", world, new Vector3(72.2f, -0.05f, 0), 0.7f, 3, true);
            portal.glow.sortingOrder = 29;

            // foreground silhouettes on top of the darkness
            Strip("FG_Roots", "BG/fore", cam.transform, 0f, 2.3f, bottom - 1.45f, 30, new Color(0.1f, 0.12f, 0.22f), 9);

            var systems = BuildSystems(player, true);
            systems.GetComponentInChildren<ForestHUD>().helpersIcon = Tex(C + "Props/worm");
            var level = new GameObject("Level_RootCave").AddComponent<CaveLevel>();
            level.transform.SetParent(systems.transform);
            level.player = player;
            level.rotRoots = roots;
            level.hardSoil = soil;
            level.guards = new List<RotSlime> { g1, g2 };
            level.portal = portal;
            level.intro = Dialogue("C_Intro", CaveContent.Intro());
            level.firstHurt = Dialogue("C_FirstHurt", CaveContent.FirstHurt());
            level.foundRoots = Dialogue("C_FoundRoots", CaveContent.FoundRoots());
            level.rootsHealed = Dialogue("C_RootsHealed", CaveContent.RootsHealed());
            level.foundSoil = Dialogue("C_FoundSoil", CaveContent.FoundSoil());
            level.soilHealed = Dialogue("C_SoilHealed", CaveContent.SoilHealed());
            level.ending = Dialogue("C_Ending", CaveContent.Ending());
            level.nextScene = "13_LittleFarmer";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, CaveScene);
        }

        private static void Pit(Transform world, Vector2 gap)
        {
            var root = Group("Pit", world);
            for (float x = gap.x + 0.35f; x < gap.y - 0.2f; x += 0.75f)
                Put(C + "Props/stalagmites", root, new Vector3(x, -1.75f, 0), 0.9f, -2, _rng.Next(2) == 0, new Color(0.6f, 0.6f, 0.8f));
            var hz = new GameObject("PitHazard") { layer = IgnoreLayer };
            hz.transform.SetParent(root, false);
            var col = hz.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.offset = new Vector2((gap.x + gap.y) / 2f, -1.4f);
            col.size = new Vector2(gap.y - gap.x + 0.6f, 0.8f);
            hz.AddComponent<Hazard2D>().pit = true;
        }

        private static void Crumble(Transform world, Vector2 top)
        {
            var key = C + "Ground/cave_float_d";
            var sp = Spr(key);
            float w = 1.5f, h = w * sp.bounds.size.y / sp.bounds.size.x;
            var sr = Put(key, world, new Vector3(top.x, top.y, 0), h, 4, false, new Color(1f, 0.85f, 0.75f));
            sr.name = "CrumbleLedge";
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            float sc = sr.transform.localScale.x;
            col.size = new Vector2(w * 0.85f / sc, 0.3f / sc);
            col.offset = new Vector2(0, -0.15f / sc);
            sr.gameObject.AddComponent<CrumblePlatform>();
        }

        private static void CheckpointAt(Transform world, float x)
        {
            var go = new GameObject("Checkpoint") { layer = IgnoreLayer };
            go.transform.SetParent(world, false);
            go.transform.localPosition = new Vector3(x, 0, 0);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1f, 3f); col.offset = new Vector2(0, 1.5f);
            var cp = go.AddComponent<Checkpoint2D>();
            Put(C + "Props/crystal_small", go.transform, new Vector3(0, -0.05f, 0), 0.75f, 3);
            cp.glow = Put("Props/glow", go.transform, new Vector3(0, 0.45f, 0), 2.0f, 29, false, new Color(0.4f, 0.5f, 0.8f, 0.25f));
            cp.burst = Fx("CheckpointBurst", go.transform, new Vector3(0, 0.6f, 0), "star_06", new Color(0.5f, 1f, 0.95f, 1f), 0.25f, 1f, 0, 2.5f, new Vector2(0.6f, 0.6f), 30, -0.1f, false, 25);
        }

        private static RotSlime Slime(Transform parent, float minX, float maxX, float speed, string key = C + "Enemies/slime", Color? tint = null, float height = 0.68f)
        {
            var go = new GameObject("RotSlime") { layer = IgnoreLayer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) / 2f, 0f, 0);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(0.95f, 0.6f); col.offset = new Vector2(0, 0.3f);
            var s = go.AddComponent<RotSlime>();
            s.minX = minX; s.maxX = maxX; s.speed = speed;
            s.visual = Put(key, go.transform, Vector3.zero, height, 11, false, tint).transform;
            s.pop = Fx("Spores", go.transform, new Vector3(0, 0.35f, 0), "light_01", new Color(0.7f, 1f, 0.5f, 1f), 0.25f, 1f, 0, 2f, new Vector2(0.6f, 0.4f), 30, -0.2f, false, 26);
            return s;
        }

        private static void Rock(Transform parent, float x)
        {
            var root = Group("FallingRock", parent);
            root.localPosition = new Vector3(x, 4.3f, 0);
            Put(C + "Props/stalactites", root, new Vector3(0, 0.9f, 0), 0.9f, -12, false, new Color(0.7f, 0.7f, 0.85f));
            var fr = root.gameObject.AddComponent<FallingRock>();
            fr.rock = Put(C + "Enemies/rock", root, Vector3.zero, 0.7f, 12).transform;
            fr.groundY = 0f;
            fr.dust = Fx("Dust", root, Vector3.zero, "smoke_04", new Color(0.6f, 0.6f, 0.7f, 0.7f), 0.5f, 0.8f, 0, 1.5f, new Vector2(0.8f, 0.2f), 30, -0.1f, false, 16);
        }

        private static void Spider(Transform parent, float x, float offset)
        {
            var root = Group("CaveSpider", parent);
            root.localPosition = new Vector3(x, 0, 0);
            var sp = root.gameObject.AddComponent<CaveSpider>();
            sp.offset = offset; sp.topY = 4.4f; sp.lowY = 0.25f; sp.period = 3.4f;
            var body = Put(C + "Enemies/spider", root, new Vector3(0, 4.4f, 0), 0.75f, 12);
            body.name = "Body";
            body.gameObject.layer = IgnoreLayer;
            var col = body.gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 0.32f / body.transform.localScale.x; col.offset = new Vector2(0, 0.38f / body.transform.localScale.x);
            body.gameObject.AddComponent<HurtOnTouch>();
            sp.body = body.transform;
            var lr = root.gameObject.AddComponent<LineRenderer>();
            lr.positionCount = 2; lr.startWidth = lr.endWidth = 0.025f;
            lr.sharedMaterial = _spriteMat;
            lr.startColor = lr.endColor = new Color(0.75f, 0.75f, 0.85f, 0.6f);
            lr.sortingOrder = 11;
            lr.useWorldSpace = true;
            sp.thread = lr;
        }


        // =================================================================== little farmer (level 4)

        private static void SolidProp(Transform parent, string key, float x, float height, float topInset = 0.15f)
        {
            var sr = Put(key, parent, new Vector3(x, -0.05f, 0), height, 4);
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            float sc = sr.transform.localScale.x;
            var b = sr.sprite.bounds;
            col.size = new Vector2(b.size.x * 0.8f, (height - topInset) / sc);
            col.offset = new Vector2(0, (height - topInset) / sc / 2f);
            col.usedByEffector = true;
            var eff = sr.gameObject.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true; eff.surfaceArc = 160f;
        }

        private static void BuildFarm()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _rng = new System.Random(71);
            const float minX = -8f, maxX = 70f;
            const float camSize = 3.0f, camY = 1.7f;
            const string F = "Farm/";

            var cam = MakeCamera(camSize, camY, new Color(0.55f, 0.8f, 1f));
            var follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.minX = minX; follow.maxX = maxX; follow.baseY = camY;
            A.AddVolume("Volume", A.Profile("Farm", 0.1f, 8f, 14f, 10f, 0.5f, 0.2f, new Color(1f, 0.97f, 0.9f)), 1f, 0);

            float bottom = camY - camSize;
            Pano("Pano/farm", cam.transform, minX, 5.3f, -0.6f, Color.white);

            var world = Group("World");
            BuildGround(world, minX, maxX, Color.white, new[] { F + "Ground/farm_a", F + "Ground/farm_c", F + "Ground/farm_e", F + "Ground/farm_b" }, 1.6f, new Color(0.36f, 0.24f, 0.14f));
            Platform(world, F + "Ground/farm_d", new Vector2(9.6f, 1.5f), 2.2f);
            Platform(world, F + "Ground/farm_b", new Vector2(12.8f, 2.5f), 1.9f);
            Platform(world, F + "Ground/farm_e", new Vector2(27f, 1.7f), 2.2f);
            SolidProp(world, F + "Props/hay", 18f, 1.05f);
            SolidProp(world, F + "Props/sacks_crate", 36.4f, 0.9f);

            var deco = Group("Decoration", world);
            Put(F + "Props/fence_b", deco, new Vector3(-6f, -0.05f, 0), 0.9f, 2);
            Put(F + "Props/fence_a", deco, new Vector3(-1.6f, -0.05f, 0), 0.9f, 2);
            Put("Props/sign_arrow", deco, new Vector3(0.6f, -0.05f, 0), 1.4f, 3, true);
            Put(F + "Props/carrots", deco, new Vector3(3.2f, -0.05f, 0), 0.8f, 3);
            Put(F + "Props/lettuce", deco, new Vector3(4.2f, -0.05f, 0), 0.6f, 3);
            Put(F + "Props/corn", deco, new Vector3(14.8f, -0.05f, 0), 1.3f, 3);
            Put(F + "Props/corn", deco, new Vector3(15.6f, -0.05f, 0), 1.2f, 3, true);
            Put(F + "Props/sack", deco, new Vector3(20.2f, -0.05f, 0), 0.5f, 3);
            Put(F + "Props/fence_b", deco, new Vector3(24f, -0.05f, 0), 0.9f, 2);
            Put(F + "Props/lettuce", deco, new Vector3(30.4f, -0.05f, 0), 0.55f, 3);
            Put(F + "Props/fence_a", deco, new Vector3(37.8f, -0.05f, 0), 0.85f, 2);
            Put(F + "Props/fence_a", deco, new Vector3(42.4f, -0.05f, 0), 0.85f, 2, true);
            Put("Props/notice_board", deco, new Vector3(44.6f, -0.05f, 0), 1.9f, -10);
            Put(F + "Props/waterwheel", deco, new Vector3(52.5f, -0.1f, 0), 2.6f, -20);
            Put(F + "Props/carrots", deco, new Vector3(56.6f, -0.05f, 0), 0.8f, 3);
            Put(F + "Props/corn", deco, new Vector3(58.2f, -0.05f, 0), 1.25f, 3);
            Put(F + "Props/hay", deco, new Vector3(67.4f, -0.05f, 0), 0.9f, -10);
            string[] flowers = { "Props/nature_05", "Props/nature_07", "Props/nature_10", "Props/grass_flowers", "Props/fern_a" };
            for (float x = minX + 0.5f; x < maxX; x += R(2.2f, 3.6f))
            {
                if (Mathf.Abs(x - 40f) < 2.5f || Mathf.Abs(x - 33f) < 1.6f || Mathf.Abs(x - 63f) < 2f) continue;
                Put(flowers[_rng.Next(flowers.Length)], deco, new Vector3(x, -0.08f, 0), R(0.5f, 0.75f), _rng.Next(5) == 0 ? 20 : 2, _rng.Next(2) == 0);
            }

            var player = BuildPlayer(new Vector3(-4f, 0.05f, 0));
            follow.target = player.transform;
            cam.transform.position = new Vector3(minX + camSize * 16f / 9f, camY, -10);

            var pickups = Group("Pickups", world);
            foreach (var p in new[] { new Vector2(12.8f, 3.2f), new Vector2(18f, 1.85f), new Vector2(27f, 2.45f) }) Pickup(pickups, Pickup2D.Kind.Compost, p);
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(5.2f, 0.75f));
            Pickup(pickups, Pickup2D.Kind.Seed, new Vector2(22.4f, 0.75f));

            var wellSr = Put(F + "Props/well", world, new Vector3(33f, -0.08f, 0), 2.2f, -8);
            wellSr.name = "Well";
            wellSr.gameObject.layer = IgnoreLayer;
            var well = wellSr.gameObject.AddComponent<WaterWell>();
            well.splash = Fx("Splash", wellSr.transform, new Vector3(0, 1.0f / wellSr.transform.localScale.y, 0), "circle_05",
                new Color(0.55f, 0.85f, 1f, 0.9f), 0.25f, 0.8f, 0, 2.5f, new Vector2(0.6f, 0.2f), 15, 1f, false, 24);
            SetRadius(well, 1.9f, new Vector2(0, 2.7f));

            var enemies = Group("Enemies", world);
            var beetleTint = new Color(1f, 1f, 1f);
            Slime(enemies, 5.8f, 11f, 1.4f, F + "Enemies/beetle", beetleTint, 0.6f);
            Slime(enemies, 28.6f, 31.6f, 1.6f, F + "Enemies/beetle", beetleTint, 0.6f);
            Slime(enemies, 46f, 50.5f, 1.8f, F + "Enemies/beetle", beetleTint, 0.6f);

            // the vegetable bed
            var bedCase = Asset<PlantCase>(SODir + "/Plants/L5_tired_soil.asset");
            FarmContent.FillBed(bedCase); EditorUtility.SetDirty(bedCase);
            var root = Group("TomatoBed", world);
            root.localPosition = new Vector3(40f, 0, 0);
            root.gameObject.layer = IgnoreLayer;
            var bed = root.gameObject.AddComponent<FarmBed>();
            bed.plantCase = bedCase;
            bed.soil = Put(F + "Props/soil_c", root, new Vector3(0, -0.25f, 0), 0.75f, 4, false, new Color(0.85f, 0.78f, 0.62f));
            var comp = Put(F + "Props/compost", root, new Vector3(0, 0.05f, 0), 0.4f, 5);
            comp.gameObject.SetActive(false);
            bed.compostLayer = comp.gameObject;
            bed.plant = Put(F + "Growth/tomato_0", root, new Vector3(0, 0.05f, 0), 0f, 6);
            bed.plant.transform.localScale = Vector3.one * 0.95f;
            bed.plant.gameObject.SetActive(false);
            bed.stages = new[] { Spr(F + "Growth/tomato_0"), Spr(F + "Growth/tomato_1"), Spr(F + "Growth/tomato_2"), Spr(F + "Growth/tomato_3"), Spr(F + "Growth/tomato_4"), Spr(F + "Growth/tomato_5") };
            var bub = Put("Props/bubble_alert", root, new Vector3(0, 1.6f, 0), 0.9f, 15);
            bub.gameObject.AddComponent<Bob>();
            bed.alertBubble = bub.gameObject;
            bed.growBurst = Fx("GrowBurst", root, new Vector3(0, 1f, 0), "star_06", new Color(1f, 0.85f, 0.4f, 1f), 0.3f, 1.2f, 0, 2.2f, new Vector2(1.6f, 1f), 16, -0.1f, false, 30);
            SetRadius(bed, 2.0f, new Vector2(0, 2.3f));
            foreach (float hx in new[] { 33.5f, 46.5f, 48.5f, 31.5f })
            {
                var hg = new GameObject("Grasshopper") { layer = IgnoreLayer };
                hg.transform.SetParent(enemies, false);
                hg.transform.localPosition = new Vector3(hx, 0, 0);
                var hc = hg.AddComponent<BoxCollider2D>();
                hc.isTrigger = true; hc.size = new Vector2(0.75f, 0.5f); hc.offset = new Vector2(0, 0.25f);
                var hb = hg.AddComponent<HopperBug>();
                hb.visual = Put(F + "Enemies/grasshopper", hg.transform, Vector3.zero, 0.55f, 11).transform;
                hb.groundY = 0f;
                hb.pop = Fx("Pop", hg.transform, new Vector3(0, 0.3f, 0), "star_06", new Color(0.7f, 1f, 0.5f, 1f), 0.2f, 0.8f, 0, 2f, new Vector2(0.4f, 0.3f), 30, 0f, false, 14);
                hg.SetActive(false);
                bed.hoppers.Add(hb);
            }

            var portal = BuildPortal(world, new Vector2(63.5f, 0f), "Props/ruin_00", 3.5f);
            portal.promptText = "اضغط E لدخول البوابة";
            Strip("FG_Grass", "BG/fore", cam.transform, 0f, 2.3f, bottom - 1.45f, 30, new Color(0.35f, 0.45f, 0.22f), 8);

            var systems = BuildSystems(player, true);
            systems.GetComponentInChildren<ForestHUD>().helpersIcon = Tex(F + "Props/compost_bag");
            var level = new GameObject("Level_LittleFarmer").AddComponent<FarmLevel>();
            level.transform.SetParent(systems.transform);
            level.player = player;
            level.bed = bed;
            level.portal = portal;
            level.intro = Dialogue("M_Intro", FarmContent.Intro());
            level.firstHurt = Dialogue("M_FirstHurt", FarmContent.FirstHurt());
            level.foundBed = Dialogue("M_FoundBed", FarmContent.FoundBed());
            level.composted = Dialogue("M_Composted", FarmContent.Composted());
            level.pestsArrive = Dialogue("M_PestsArrive", FarmContent.PestsArrive());
            level.harvest = Dialogue("M_Harvest", FarmContent.Harvest());
            level.ending = Dialogue("M_Ending", FarmContent.Ending());
            level.nextScene = "14_TreeOfLife";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, FarmScene);
        }

        // =================================================================== tree of life (level 5, finale)

        private static void BuildLife()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _rng = new System.Random(89);
            const float minX = -8f, maxX = 72f;
            const float camSize = 3.0f, camY = 1.7f;
            const string F = "Farm/", Lf = "Life/";
            var sick = new Color(0.52f, 0.44f, 0.66f);

            var cam = MakeCamera(camSize, camY, new Color(0.12f, 0.08f, 0.2f));
            var follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.minX = minX; follow.maxX = maxX; follow.baseY = camY;
            A.AddVolume("Volume", A.Profile("Life", 0.05f, 10f, 6f, -4f, 0.9f, 0.32f, Color.white), 1f, 0);

            float bottom = camY - camSize;
            var pano = Pano("Pano/life", cam.transform, minX, 5.3f, -0.6f, sick);

            var world = Group("World");
            BuildGround(world, minX, maxX, new Color(0.62f, 0.55f, 0.72f));
            Platform(world, "Ground/stone_float_a", new Vector2(8.8f, 1.5f), 2.4f);
            Platform(world, "Ground/stone_float_d", new Vector2(22.8f, 1.7f), 1.9f);

            var deco = Group("Decoration", world);
            Put("Props/ruin_02", deco, new Vector3(-5.6f, -0.05f, 0), 2.6f, -19, false, sick);
            Put("Props/ruin_10", deco, new Vector3(3.6f, -0.05f, 0), 1.9f, -18, false, sick);
            Put("Props/column", deco, new Vector3(33f, -0.05f, 0), 2.6f, -20, false, sick);
            Put("Props/ruin_07", deco, new Vector3(56f, -0.05f, 0), 2.4f, -21, false, sick);
            Put("Props/ruin_05", deco, new Vector3(69f, -0.05f, 0), 2.0f, -18, false, sick);
            string[] flowers = { "Props/nature_05", "Props/nature_07", "Props/fern_a", "Props/fern_b", "Props/grass_flowers", "Props/nature_13" };
            for (float x = minX + 0.5f; x < maxX; x += R(1.4f, 2.6f))
            {
                if (Mathf.Abs(x - 12f) < 1.6f || Mathf.Abs(x - 26f) < 1.6f || Mathf.Abs(x - 62f) < 3.5f) continue;
                Put(flowers[_rng.Next(flowers.Length)], deco, new Vector3(x, -0.08f, 0), R(0.5f, 0.85f), _rng.Next(5) == 0 ? 20 : 2, _rng.Next(2) == 0, sick);
            }

            var player = BuildPlayer(new Vector3(-4f, 0.05f, 0));
            follow.target = player.transform;
            cam.transform.position = new Vector3(minX + camSize * 16f / 9f, camY, -10);

            var pickups = Group("Pickups", world);
            foreach (var p in new[] { new Vector2(8.8f, 2.25f), new Vector2(20.5f, 0.75f), new Vector2(22.8f, 2.45f), new Vector2(30.4f, 0.75f) }) Pickup(pickups, Pickup2D.Kind.Ladybug, p);

            var wellGo = Put("Props/well", world, new Vector3(17.4f, -0.08f, 0), 2.5f, -8, false, sick);
            wellGo.name = "Well";
            wellGo.gameObject.layer = IgnoreLayer;
            var well = wellGo.gameObject.AddComponent<WaterWell>();
            well.splash = Fx("Splash", wellGo.transform, new Vector3(0, 1.1f / wellGo.transform.localScale.y, 0), "circle_05",
                new Color(0.55f, 0.85f, 1f, 0.9f), 0.25f, 0.8f, 0, 2.5f, new Vector2(0.6f, 0.2f), 15, 1f, false, 24);
            SetRadius(well, 2.0f, new Vector2(0, 2.9f));

            var enemies = Group("Enemies", world);
            var purple = new Color(0.85f, 0.65f, 1f);
            Slime(enemies, 3f, 7.6f, 1.5f, C + "Enemies/slime", purple);
            Slime(enemies, 29f, 34.5f, 1.8f, C + "Enemies/slime", purple);

            var c1 = Asset<PlantCase>(SODir + "/Plants/L6_sapling_thirsty.asset"); LifeContent.FillThirsty(c1); EditorUtility.SetDirty(c1);
            var c2 = Asset<PlantCase>(SODir + "/Plants/L6_sapling_pests.asset"); LifeContent.FillPests(c2); EditorUtility.SetDirty(c2);
            var c3 = Asset<PlantCase>(SODir + "/Plants/L6_tree_of_life.asset"); LifeContent.FillTree(c3); EditorUtility.SetDirty(c3);

            var s1 = QuestTreeAt(world, "Sapling_Thirsty", new Vector2(12f, 0f), c1, QuestTree.Problem.Thirsty, F + "Growth/tree_dead", 2.6f);
            s1.recoveringSprite = Spr(F + "Growth/tree_yellow"); s1.healthySprite = Spr(F + "Growth/tree_green");
            var s2 = QuestTreeAt(world, "Sapling_Pests", new Vector2(26f, 0f), c2, QuestTree.Problem.Pests, F + "Growth/tree_yellow", 2.6f);
            s2.recoveringSprite = Spr(F + "Growth/tree_green"); s2.healthySprite = Spr(F + "Growth/tree_blossom");
            s2.helpersNeeded = 3;
            var bugs = Group("Bugs", s2.transform);
            foreach (var b in new[] { new Vector2(-0.6f, 1.7f), new Vector2(0.5f, 2.0f), new Vector2(0.1f, 1.3f) })
                Put(F + "Enemies/beetle", bugs, new Vector3(b.x, b.y, 0), 0.25f, 7, b.x < 0).gameObject.AddComponent<Bob>().amplitude = 0.04f;
            s2.bugs = bugs.gameObject;

            // boss
            var bossGo = new GameObject("RotBeast") { layer = IgnoreLayer };
            bossGo.transform.SetParent(enemies, false);
            bossGo.transform.localPosition = new Vector3(51f, 0, 0);
            var bc = bossGo.AddComponent<BoxCollider2D>();
            bc.isTrigger = true; bc.size = new Vector2(2.2f, 1.35f); bc.offset = new Vector2(0, 0.68f);
            var boss = bossGo.AddComponent<RotBoss>();
            boss.minX = 38.5f; boss.maxX = 54.5f;
            boss.sr = Put(Lf + "Enemies/boss_a", bossGo.transform, Vector3.zero, 2.0f, 11);
            boss.idleSprite = Spr(Lf + "Enemies/boss_a");
            boss.angrySprite = Spr(Lf + "Enemies/boss_c");
            boss.hurtSprite = Spr(Lf + "Enemies/boss_b");
            boss.hitFx = Fx("Hit", bossGo.transform, new Vector3(0, 1.4f, 0), "star_06", new Color(1f, 0.9f, 0.5f, 1f), 0.4f, 0.8f, 0, 3f, new Vector2(1f, 0.6f), 30, 0f, false, 30);
            boss.deathFx = Fx("Purify", bossGo.transform, new Vector3(0, 1f, 0), "light_01", new Color(1f, 0.9f, 0.45f, 1f), 0.5f, 2f, 0, 2f, new Vector2(2.5f, 1.6f), 30, -0.2f, false, 80);
            boss.dizzyFx = Fx("Dizzy", bossGo.transform, new Vector3(0, 2.1f, 0), "star_06", new Color(1f, 1f, 0.6f, 1f), 0.25f, 0.8f, 10f, 0.8f, new Vector2(0.8f, 0.2f), 30);
            var dz = boss.dizzyFx.main; dz.playOnAwake = false;
            boss.minions.Add(Slime(enemies, 40f, 44f, 2f, C + "Enemies/slime_small", purple, 0.5f));
            boss.minions.Add(Slime(enemies, 48f, 53f, 2f, C + "Enemies/slime_small", purple, 0.5f));

            // the Tree of Life
            var troot = Group("TreeOfLife", world);
            troot.localPosition = new Vector3(62.5f, 0, 0);
            troot.gameObject.layer = IgnoreLayer;
            var tree = troot.gameObject.AddComponent<LifeTree>();
            tree.plantCase = c3;
            tree.body = Put(Lf + "Growth/life_dead", troot, new Vector3(0, -0.15f, 0), 4.4f, 5);
            tree.greenSprite = Spr(Lf + "Growth/life_green");
            tree.glowSprite = tree.greenSprite;
            tree.aura = Put("Props/glow", troot, new Vector3(0, 2.4f, 0), 7.5f, 4, false, new Color(1f, 0.85f, 0.4f, 0.55f));
            tree.aura.gameObject.SetActive(false);
            var orbs = new List<SpriteRenderer>();
            for (int i = 0; i < 5; i++)
            {
                var o = Put(Lf + "Props/orb", troot, Vector3.zero, 0.6f, 25);
                o.gameObject.SetActive(false);
                orbs.Add(o);
            }
            tree.seedOrbs = orbs.ToArray();
            tree.burst = Fx("TreeBurst", troot, new Vector3(0, 2.4f, 0), "star_06", new Color(1f, 0.9f, 0.5f, 1f), 0.4f, 1.4f, 0, 3f, new Vector2(3f, 2f), 30, -0.1f, false, 50);
            tree.leaves = Fx("TreeLeaves", troot, new Vector3(0, 4.5f, 0), "light_02", new Color(0.7f, 1f, 0.5f, 0.8f), 0.18f, 4f, 25f, 0.6f, new Vector2(6f, 1f), 30, 0.08f);
            var tl = tree.leaves.main; tl.playOnAwake = false;
            var tb = Put("Props/bubble_alert", troot, new Vector3(-0.4f, 4.6f, 0), 1.0f, 15);
            tb.gameObject.AddComponent<Bob>();
            tree.alertBubble = tb.gameObject;
            SetRadius(tree, 3.2f, new Vector2(0, 3.2f));

            var amb = Group("Ambience");
            var ambLayer = amb.gameObject.AddComponent<ParallaxLayer>();
            ambLayer.cam = cam.transform; ambLayer.factor = 1f; ambLayer.tileWidth = 1000f;
            Fx("RotSpores", amb, new Vector3(0, camY, 0), "light_01", new Color(0.75f, 0.45f, 1f, 0.5f), 0.16f, 6f, 14f, 0.25f, new Vector2(14, 7), 25);
            var fg = Strip("FG", "BG/fore", cam.transform, 0f, 2.3f, bottom - 1.45f, 30, new Color(0.22f, 0.18f, 0.3f), 8);

            var corruption = new GameObject("Corruption").AddComponent<Corruption>();
            corruption.roots = new[] { pano.transform, world.Find("Ground"), deco, fg.transform };

            var systems = BuildSystems(player, true);
            var level = new GameObject("Level_TreeOfLife").AddComponent<LifeLevel>();
            level.transform.SetParent(systems.transform);
            level.player = player;
            level.thirstySapling = s1;
            level.pestSapling = s2;
            level.boss = boss;
            level.tree = tree;
            level.corruption = corruption;
            level.intro = Dialogue("T_Intro", LifeContent.Intro());
            level.firstHurt = Dialogue("T_FirstHurt", LifeContent.FirstHurt());
            level.foundSapling1 = Dialogue("T_Sapling1", LifeContent.FoundSapling1());
            level.sapling1Healed = Dialogue("T_Sapling1Healed", LifeContent.Sapling1Healed());
            level.foundSapling2 = Dialogue("T_Sapling2", LifeContent.FoundSapling2());
            level.sapling2Healed = Dialogue("T_Sapling2Healed", LifeContent.Sapling2Healed());
            level.bossAppears = Dialogue("T_Boss", LifeContent.BossAppears());
            level.bossDefeated = Dialogue("T_BossDefeated", LifeContent.BossDefeated());
            level.treeAwake = Dialogue("T_TreeAwake", LifeContent.TreeAwake());
            level.ending = Dialogue("T_Ending", LifeContent.Ending());
            level.nextScene = "15_RestoredWorld";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, LifeScene);
        }

        private static void BuildRestored()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _rng = new System.Random(97);
            const float minX = -8f, maxX = 68f;
            const float camSize = 3.0f, camY = 1.7f;

            var cam = MakeCamera(camSize, camY, new Color(0.98f, 0.84f, 0.62f));
            var follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.minX = minX; follow.maxX = maxX; follow.baseY = camY;
            // golden-hour, a little warmer and brighter than every other level
            A.AddVolume("Volume", A.Profile("Restored", 0.18f, 8f, 22f, 16f, 0.9f, 0.16f, new Color(1f, 0.95f, 0.86f)), 1f, 0);

            float bottom = camY - camSize;
            Pano("Pano/life", cam.transform, minX, 5.3f, -0.6f, new Color(1f, 0.96f, 0.88f));

            var world = Group("World");
            BuildGround(world, minX, maxX, new Color(1f, 0.98f, 0.92f));

            var deco = Group("Decoration", world);
            string[] flowers = { "Props/nature_05", "Props/nature_07", "Props/fern_a", "Props/fern_b", "Props/grass_flowers", "Props/nature_13", "Props/rock_flowers" };
            float[] keep = { 6f, 8.5f, 18f, 20.5f, 30f, 32f, 42f, 44.5f, 58f };
            for (float x = minX + 0.4f; x < maxX; x += R(0.9f, 1.8f))
            {
                bool near = false;
                foreach (var k in keep) if (Mathf.Abs(x - k) < 1.3f) near = true;
                if (near) continue;
                Put(flowers[_rng.Next(flowers.Length)], deco, new Vector3(x, -0.08f, 0), R(0.55f, 0.95f), _rng.Next(5) == 0 ? 20 : 2, _rng.Next(2) == 0);
            }
            foreach (var x in new[] { -6f, 13f, 25f, 37f, 50f, 66f })
                Put("Trees/healthy_" + _rng.Next(6), deco, new Vector3(x, -0.1f, 0), R(3.6f, 4.6f), -22, _rng.Next(2) == 0, new Color(0.92f, 0.95f, 0.9f));
            Put("Props/sign_arrow", deco, new Vector3(-1.5f, -0.05f, 0), 1.3f, 3);

            var player = BuildPlayer(new Vector3(-4f, 0.05f, 0));
            follow.target = player.transform;
            cam.transform.position = new Vector3(minX + camSize * 16f / 9f, camY, -10);

            // four memory signs, each beside a healed plant from that level
            var mem = EndingContent.Memories();
            var stones = new List<MemoryStone>();
            var friends = Group("Friends", world);
            void Friend(string key, Vector2 p, float h) => Put(key, friends, new Vector3(p.x, p.y, 0), h, 12, _rng.Next(2) == 0).gameObject.AddComponent<Bob>().amplitude = 0.08f;

            MemoryStone Stone(int i, float x)
            {
                var root = Group("Memory_" + (i + 1), world);
                root.localPosition = new Vector3(x, 0, 0);
                root.gameObject.layer = IgnoreLayer;
                Put("Props/notice_board", root, new Vector3(0, -0.05f, 0), 1.7f, 6);
                var s = root.gameObject.AddComponent<MemoryStone>();
                s.title = mem[i].title; s.body = mem[i].body;
                var bub = Put("Props/bubble_alert", root, new Vector3(0, 2.25f, 0), 0.75f, 15);
                bub.gameObject.AddComponent<Bob>();
                s.alertBubble = bub.gameObject;
                s.sparkle = Fx("Sparkle", root, new Vector3(0, 1.2f, 0), "star_06", new Color(1f, 0.92f, 0.55f, 1f), 0.22f, 0.9f, 0, 1.6f, new Vector2(1f, 0.8f), 25, -0.1f, false, 18);
                SetRadius(s, 1.8f, new Vector2(0, 2.6f));
                stones.Add(s);
                return s;
            }

            Stone(0, 6f);
            Put("Trees/healthy_2", world, new Vector3(8.6f, -0.1f, 0), 3.8f, 4);
            Put("Growth/recovering", world, new Vector3(4.2f, -0.05f, 0), 1.2f, 4);

            Stone(1, 18f);
            Put("Growth/mature", world, new Vector3(20.5f, -0.05f, 0), 2.4f, 4);
            Friend("Icons/icon_bee", new Vector2(19.8f, 2.3f), 0.32f);
            Friend("Icons/icon_bee", new Vector2(21.4f, 1.9f), 0.28f);
            Friend("Icons/icon_ladybug", new Vector2(20.9f, 1.3f), 0.26f);

            Stone(2, 30f);
            Put("Cave/Growth/roots_healthy", world, new Vector3(32.3f, -0.05f, 0), 1.7f, 4);
            Put("Cave/Props/worm", world, new Vector3(33.6f, -0.02f, 0), 0.45f, 6);

            Stone(3, 42f);
            Put("Farm/Growth/tomato_5", world, new Vector3(44.3f, -0.05f, 0), 1.9f, 4);
            Put("Farm/Props/compost", world, new Vector3(45.8f, -0.05f, 0), 0.8f, 5);
            Put("Farm/Props/fence_a", world, new Vector3(47.2f, -0.05f, 0), 0.9f, 3);

            foreach (var p in new[] { new Vector2(2f, 2.6f), new Vector2(11f, 2.9f), new Vector2(24f, 2.5f), new Vector2(36f, 2.8f), new Vector2(50f, 2.6f), new Vector2(54f, 3.2f) })
                Friend("Icons/icon_butterfly_pair", p, 0.4f);

            // the Tree of Life, healed and glowing
            var troot = Group("TreeOfLife", world);
            troot.localPosition = new Vector3(58f, 0, 0);
            troot.gameObject.layer = IgnoreLayer;
            var tree = troot.gameObject.AddComponent<FinalTree>();
            Put("Props/glow", troot, new Vector3(0, 2.4f, 0), 7.5f, 3, false, new Color(1f, 0.85f, 0.4f, 0.55f)).gameObject.AddComponent<Bob>().amplitude = 0.03f;
            Put("Life/Growth/life_green", troot, new Vector3(0, -0.15f, 0), 4.6f, 5);
            Fx("TreeLeaves", troot, new Vector3(0, 4.5f, 0), "light_02", new Color(0.7f, 1f, 0.5f, 0.8f), 0.18f, 4f, 18f, 0.6f, new Vector2(6f, 1f), 30, 0.08f);
            var tb = Put("Props/bubble_alert", troot, new Vector3(-0.4f, 4.8f, 0), 1.0f, 15);
            tb.gameObject.AddComponent<Bob>();
            tree.alertBubble = tb.gameObject;
            SetRadius(tree, 3.4f, new Vector2(0, 3.4f));
            Friend("Icons/icon_ladybug", new Vector2(56.6f, 2.2f), 0.3f);
            Friend("Icons/icon_bee", new Vector2(59.6f, 3.0f), 0.32f);
            Friend("Icons/icon_bee", new Vector2(60.4f, 1.6f), 0.3f);

            var fwRoot = Group("Fireworks", world);
            var fireworks = new List<ParticleSystem>();
            Color[] cols = { new Color(1f, 0.85f, 0.35f, 1f), new Color(0.6f, 1f, 0.55f, 1f), new Color(1f, 0.6f, 0.75f, 1f), new Color(0.55f, 0.85f, 1f, 1f), new Color(1f, 0.95f, 0.7f, 1f) };
            Vector2[] spots = { new Vector2(55.2f, 3.4f), new Vector2(60.8f, 3.7f), new Vector2(58f, 4.1f), new Vector2(53.8f, 2.6f), new Vector2(62.2f, 2.8f) };
            for (int i = 0; i < spots.Length; i++)
                fireworks.Add(Fx("Firework_" + i, fwRoot, spots[i], i % 2 == 0 ? "star_06" : "light_01", cols[i], 0.5f, 1.6f, 0, 4.6f, new Vector2(0.3f, 0.3f), 31, 0.4f, false, 90));

            var amb = Group("Ambience");
            var ambLayer = amb.gameObject.AddComponent<ParallaxLayer>();
            ambLayer.cam = cam.transform; ambLayer.factor = 1f; ambLayer.tileWidth = 1000f;
            Fx("Fireflies", amb, new Vector3(0, camY, 0), "light_01", new Color(1f, 0.9f, 0.5f, 0.6f), 0.14f, 5f, 10f, 0.25f, new Vector2(14, 6), 25);
            Fx("Petals", amb, new Vector3(0, camY + 3f, 0), "light_02", new Color(0.75f, 1f, 0.6f, 0.7f), 0.12f, 6f, 8f, 0.4f, new Vector2(16, 1), 26, 0.05f);
            Strip("FG", "BG/fore", cam.transform, 0f, 2.3f, bottom - 1.45f, 30, new Color(0.45f, 0.55f, 0.35f), 8);

            var systems = BuildSystems(player, false);
            var level = new GameObject("Level_Ending").AddComponent<EndingLevel>();
            level.transform.SetParent(systems.transform);
            level.player = player;
            level.memories = stones.ToArray();
            level.tree = tree;
            level.fireworks = fireworks.ToArray();
            level.intro = Dialogue("E_Intro", EndingContent.Intro());
            level.allRead = Dialogue("E_AllRead", EndingContent.AllRead());
            level.finale = Dialogue("E_Finale", EndingContent.Finale());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, RestoredScene);
        }

        private static BeeMeadow BuildMeadow(Transform parent, Vector2 pos, PlantCase c)
        {
            var root = Group("BeeMeadow", parent);
            root.localPosition = pos;
            root.gameObject.layer = IgnoreLayer;
            var m = root.gameObject.AddComponent<BeeMeadow>();
            m.plantCase = c;
            var fl = new List<SpriteRenderer>();
            var bees = new List<Transform>();
            float[] xs = { -1.25f, 0f, 1.25f };
            string[] keys = { "Props/nature_07", "Props/nature_05", "Props/nature_07" };
            for (int i = 0; i < 3; i++)
            {
                var f = Put(keys[i], root, new Vector3(xs[i], -0.06f, 0), 1.15f, 5 + (i % 2), i == 2);
                f.name = "Flower" + i;
                fl.Add(f);
                var bee = Put("Icons/icon_bee", root, new Vector3(xs[i] + 0.2f, 1.45f + (i % 2) * 0.25f, 0), 0.36f, 14);
                bee.name = "Bee" + i;
                bees.Add(bee.transform);
            }
            m.flowers = fl.ToArray();
            m.bees = bees.ToArray();
            m.fruitSprite = Spr("Props/nature_08");
            var bubble = Put("Props/bubble_alert", root, new Vector3(0f, 2.5f, 0), 0.9f, 15);
            bubble.gameObject.AddComponent<Bob>();
            m.alertBubble = bubble.gameObject;
            m.pollen = Fx("PollenBurst", root, new Vector3(0, 1.1f, 0), "light_01", new Color(1f, 0.88f, 0.35f, 1f), 0.18f, 2.2f, 30f, 0.4f, new Vector2(3f, 0.8f), 16);
            var mm = m.pollen.main; mm.playOnAwake = false; mm.duration = 2.5f; mm.loop = false;
            SetRadius(m, 2.4f, new Vector2(0, 3.1f));
            return m;
        }

        private static void BuildGround(Transform world, float minX, float maxX, Color tint,
            string[] tiles = null, float tileH = 1.95f, Color? fillColor = null, Vector2[] gaps = null)
        {
            var ground = Group("Ground", world);
            tiles ??= new[] { "Ground/ground_long_a", "Ground/ground_long_b", "Ground/ground_long_c" };
            gaps ??= new Vector2[0];
            // solid segments between the gaps
            var segs = new List<Vector2>();
            float start = minX - 6f;
            foreach (var g in gaps) { segs.Add(new Vector2(start, g.x)); start = g.y; }
            segs.Add(new Vector2(start, maxX + 6f));
            int ti = 0;
            foreach (var seg in segs)
            {
                float gx = seg.x;
                while (gx < seg.y - 0.2f)
                {
                    string key = tiles[ti++ % tiles.Length];
                    float w = WidthAt(key, tileH);
                    // the last tile of a segment is pulled back so it ends at the gap edge
                    float cx = Mathf.Min(gx + w * 0.5f, seg.y - w * 0.5f + 0.15f);
                    Put(key, ground, new Vector3(cx, 0, 0), tileH, 0 + (ti % 2), false, tint);
                    gx += w * 0.9f;
                }
                float len = seg.y - seg.x;
                var fill = Put("Props/soil_fill", ground, new Vector3((seg.x + seg.y) / 2f, -5.5f, 0), 9.2f, -1, false, fillColor ?? new Color(0.38f, 0.26f, 0.17f));
                fill.transform.localScale = new Vector3((len - 0.3f) / 0.64f, 9.2f / 0.64f, 1f);
                var gcol = new GameObject("GroundCollider");
                gcol.transform.SetParent(ground, false);
                var box = gcol.AddComponent<BoxCollider2D>();
                box.offset = new Vector2((seg.x + seg.y) / 2f, -2f);
                box.size = new Vector2(len, 4f);
            }
            foreach (float wx in new[] { minX, maxX })
            {
                var wall = new GameObject("Wall");
                wall.transform.SetParent(ground, false);
                var wc = wall.AddComponent<BoxCollider2D>();
                wc.offset = new Vector2(wx + (wx < 0 ? -0.5f : 0.5f), 5f);
                wc.size = new Vector2(1f, 14f);
            }
        }

        private static GameObject BuildSystems(SidePlayer player, bool helpers)
        {
        var systems = new GameObject("Systems");
        var uiGo = new GameObject("GameUI");
        uiGo.transform.SetParent(systems.transform);
        var doc = uiGo.AddComponent<UIDocument>();
        doc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(UIRes + "/GhaithPanelSettings.asset");
        doc.sortingOrder = 10;
        var gameUI = uiGo.AddComponent<GameUI>();
        gameUI.ConfigureLayout(false, 118f, 170f);

        var hudGo = new GameObject("ForestHUD");
        hudGo.transform.SetParent(systems.transform);
        var hdoc = hudGo.AddComponent<UIDocument>();
        hdoc.panelSettings = doc.panelSettings;
        hdoc.sortingOrder = 0;
        var hud = hudGo.AddComponent<ForestHUD>();
        hud.portrait = Tex("Icons/portrait");
        hud.leafIcon = Tex("Icons/icon_leaf");
        hud.seedIcon = Tex("Icons/icon_seed");
        hud.waterIcon = Tex("Icons/icon_water");
        hud.canIcon = Tex("Icons/icon_watering_can");
        hud.shovelIcon = Tex("Icons/icon_shovel");
        hud.magnifierIcon = Tex("Icons/icon_magnifier");
        hud.seedBagIcon = Tex("Icons/icon_seed_bag");
        hud.player = player;
            hud.helpersIcon = Tex("Icons/icon_ladybug");
            hud.showHelpers = helpers;
            new GameObject("MissionManager").AddComponent<MissionManager>().transform.SetParent(systems.transform);
            return systems;
        }

        private static void SetRadius(Interactable2D it, float radius, Vector2 promptOffset)
        {
            var so = new SerializedObject(it);
            so.FindProperty("radius").floatValue = radius;
            so.FindProperty("promptOffset").vector2Value = promptOffset;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Platform(Transform parent, string key, Vector2 topCenter, float width)
        {
            var sp = Spr(key);
            float h = width * sp.bounds.size.y / sp.bounds.size.x;
            var sr = Put(key, parent, new Vector3(topCenter.x, topCenter.y, 0), h, 4);
            sr.name = "Platform";
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            float sc = sr.transform.localScale.x;
            col.size = new Vector2(width * 0.82f / sc, 0.3f / sc);
            col.offset = new Vector2(0, -0.15f / sc);
            col.usedByEffector = true;
            var eff = sr.gameObject.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
        }

        private static void Pickup(Transform parent, Pickup2D.Kind kind, Vector2 pos)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.layer = IgnoreLayer;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 0.4f;
            var p = go.AddComponent<Pickup2D>();
            p.kind = kind;
            var vis = Group("Visual", go.transform);
            vis.gameObject.AddComponent<Bob>();
            Color gc = kind == Pickup2D.Kind.Seed ? new Color(1f, 0.85f, 0.35f, 0.6f)
                : kind == Pickup2D.Kind.Water ? new Color(0.4f, 0.8f, 1f, 0.6f) : new Color(1f, 0.45f, 0.35f, 0.55f);
            string icon = kind == Pickup2D.Kind.Seed ? "Icons/icon_seed" : kind == Pickup2D.Kind.Water ? "Icons/icon_water"
                : kind == Pickup2D.Kind.Worm ? "Cave/Props/worm" : kind == Pickup2D.Kind.Compost ? "Farm/Props/compost_bag" : "Icons/icon_ladybug";
            Put("Props/glow", vis, Vector3.zero, 1.1f, 11, false, gc);
            Put(icon, vis, new Vector3(0, -0.25f, 0), 0.55f, 12);
            p.sparkle = Fx("Sparkle", go.transform, Vector3.zero, "star_06",
                new Color(gc.r, gc.g, gc.b, 1f), 0.3f, 0.9f, 0, 2.2f, new Vector2(0.3f, 0.3f), 26, 0f, false, 18);
        }

        private static QuestTree QuestTreeAt(Transform parent, string name, Vector2 pos, PlantCase c, QuestTree.Problem problem, string sickKey, float height = 3.3f)
        {
            var root = Group(name, parent);
            root.localPosition = pos;
            root.gameObject.layer = IgnoreLayer;
            var tree = root.gameObject.AddComponent<QuestTree>();
            tree.plantCase = c;
            tree.problem = problem;
            tree.body = Put(sickKey, root, new Vector3(0, -0.12f, 0), height, 5);
            tree.body.name = "Body";
            tree.sickSprite = Spr(sickKey);
            tree.recoveringSprite = Spr("Growth/recovering");
            tree.healthySprite = Spr(problem == QuestTree.Problem.Overwatered ? "Growth/mature_b" : "Growth/mature");
            var bubble = Put("Props/bubble_alert", root, new Vector3(-0.2f, height + 0.25f, 0), 0.95f, 15);
            bubble.name = "AlertBubble";
            bubble.gameObject.AddComponent<Bob>();
            tree.alertBubble = bubble.gameObject;
            if (problem == QuestTree.Problem.Overwatered)
            {
                var puddle = Put("Props/glow", root, new Vector3(0, 0.02f, 0), 0.5f, 6, false, new Color(0.35f, 0.62f, 0.95f, 0.85f));
                puddle.name = "Puddle";
                puddle.transform.localScale = new Vector3(3.6f / 2.56f, 0.5f / 2.56f, 1f);
                tree.puddle = puddle;
            }
            tree.healBurst = Fx("HealBurst", root, new Vector3(0, 1.6f, 0), "star_06", new Color(0.75f, 1f, 0.5f, 1f), 0.35f, 1.4f, 0, 2.5f, new Vector2(2.2f, 2.2f), 16, -0.1f, false, 40);
            SetRadius(tree, 2.6f, new Vector2(0, height + 0.6f));
            return tree;
        }

        private static PlantingPlot BuildPlot(Transform parent, Vector2 pos, string[] stages = null)
        {
            var root = Group("PlantingPlot", parent);
            root.localPosition = pos;
            root.gameObject.layer = IgnoreLayer;
            var plot = root.gameObject.AddComponent<PlantingPlot>();
            Put("Props/soil_mound", root, new Vector3(0, -0.22f, 0), 0.62f, 3);
            var hole = Put("Props/hole", root, new Vector3(0, 0.0f, 0), 0.3f, 4);
            hole.name = "Hole"; hole.gameObject.SetActive(false);
            plot.hole = hole;
            var plant = Put("Growth/seed", root, new Vector3(0, 0.02f, 0), 0.4f, 6);
            plant.name = "Plant";
            plant.gameObject.SetActive(false);
            // growth stage sprites are drawn at a fixed scale so the tree visibly grows
            plant.transform.localScale = Vector3.one * 1.15f;
            plot.plant = plant;
            stages ??= new[] { "Growth/seed", "Growth/sprout", "Growth/seedling", "Growth/young", "Growth/mature" };
            plot.growthStages = System.Array.ConvertAll(stages, Spr);
            plot.growBurst = Fx("GrowBurst", root, new Vector3(0, 0.8f, 0), "star_06", new Color(0.8f, 1f, 0.5f, 1f), 0.3f, 1.2f, 0, 2.2f, new Vector2(1.4f, 1f), 16, -0.1f, false, 30);
            SetRadius(plot, 1.9f, new Vector2(0, 2.4f));
            return plot;
        }

        private static ForestPortal BuildPortal(Transform parent, Vector2 pos, string key = "Props/ruin_00", float height = 3.8f)
        {
            var root = Group("AncientGate", parent);
            root.localPosition = pos;
            root.gameObject.layer = IgnoreLayer;
            var portal = root.gameObject.AddComponent<ForestPortal>();
            var glow = Put("Props/glow", root, new Vector3(0, 1.6f, 0), 4.2f, -16, false, new Color(1, 1, 1, 0));
            glow.name = "Glow";
            portal.glow = glow;
            Put(key, root, new Vector3(0, -0.12f, 0), height, -15);
            portal.sparkles = Fx("GateSparkles", root, new Vector3(0, 1.4f, 0), "star_06", new Color(0.55f, 0.95f, 1f, 1f), 0.22f, 2f, 18f, 0.5f, new Vector2(1.4f, 2.2f), 16);
            var m = portal.sparkles.main; m.playOnAwake = false;
            SetRadius(portal, 2.2f, new Vector2(0, 4.1f));
            return portal;
        }

        private static SidePlayer BuildPlayer(Vector3 pos)
        {
            var go = new GameObject("Ghaith") { tag = "Player", layer = IgnoreLayer };
            go.transform.position = pos;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.2f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.8f, 2.0f);
            col.offset = new Vector2(0, 1.02f);
            var mat = new PhysicsMaterial2D("GhaithNoFriction") { friction = 0f, bounciness = 0f };
            string matPath = A.Root + "/Settings/GhaithNoFriction.physicsMaterial2D";
            A.EnsureFolder(A.Root + "/Settings");
            AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(mat, matPath);
            col.sharedMaterial = mat;

            var visual = Group("Visual", go.transform);
            visual.localScale = Vector3.one * 1.25f;
            var sr = visual.gameObject.AddComponent<SpriteRenderer>();
            if (_spriteMat != null) sr.sharedMaterial = _spriteMat;
            sr.sortingOrder = 10;
            var anim = visual.gameObject.AddComponent<SpriteAnim>();
            var clips = JsonUtility.FromJson<ClipList>(File.ReadAllText(Art + "/ghaith_clips.json"));
            foreach (var c in clips.clips)
            {
                var frames = new Sprite[c.frames];
                for (int i = 0; i < c.frames; i++) frames[i] = Spr($"Ghaith/{c.name}/{c.name}_{i:00}");
                bool loop = c.name == "idle" || c.name == "walk" || c.name == "run";
                anim.clips.Add(new SpriteAnim.Clip { name = c.name, fps = c.fps, loop = loop, frames = frames });
            }
            sr.sprite = anim.clips.Find(c => c.name == "idle").frames[0];
            // soft contact shadow
            Put("Props/glow", go.transform, new Vector3(0, 0.02f, 0), 0.25f, 9, false, new Color(0f, 0.05f, 0f, 0.45f))
                .transform.localScale = new Vector3(1.25f / 2.56f, 0.26f / 2.56f, 1f);

            var player = go.AddComponent<SidePlayer>();
            player.Configure(anim, visual, ~(1 << IgnoreLayer));
            return player;
        }
    }
}
