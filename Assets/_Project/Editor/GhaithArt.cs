using System.Collections.Generic;
using System.IO;
using Ghaith.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ghaith.EditorTools
{
    /// <summary>
    /// Art helpers for the scene builder: URP materials, Kenney material remapping, the Ghaith model
    /// (built from his reference design until the Meshy model arrives), particles, sky and post-processing.
    /// </summary>
    public static class GhaithArt
    {
        public const string Root = "Assets/_Project";
        public const string MatDir = Root + "/Art/Materials";
        public const string MeshDir = Root + "/Art/Meshes";
        public const string KenneyDir = Root + "/Art/Kenney";
        public const string FxDir = Root + "/Art/FX";

        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static void Reset() => Cache.Clear();

        public static void EnsureFolder(string dir)
        {
            if (AssetDatabase.IsValidFolder(dir)) return;
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ materials

        public static Material Lit(string name, Color color, float smooth = 0.2f, Color? emission = null, Texture tex = null)
        {
            if (Cache.TryGetValue(name, out var m)) return m;
            EnsureFolder(MatDir);
            string path = MatDir + "/M_" + name + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            Cache[name] = m;
            return m;
        }

        public static Material Unlit(string name, Color color)
        {
            if (Cache.TryGetValue(name, out var m)) return m;
            EnsureFolder(MatDir);
            string path = MatDir + "/M_" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Cull", 0f); // two-sided
            EditorUtility.SetDirty(m);
            Cache[name] = m;
            return m;
        }

        public static Material Transparent(string name, Color color, float smooth = 0.9f)
        {
            var m = Lit(name, color, smooth);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material ParticleMat(string name, string texName, bool additive)
        {
            string key = "P_" + name;
            if (Cache.TryGetValue(key, out var m)) return m;
            EnsureFolder(MatDir);
            string path = MatDir + "/M_" + key + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(KenneyDir + "/Particles/" + texName + ".png");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive) m.EnableKeyword("_BLENDMODE_ADD"); else m.DisableKeyword("_BLENDMODE_ADD");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            Cache[key] = m;
            return m;
        }

        // Kenney nature kit colours, tuned for a warm, painterly look.
        public static readonly Dictionary<string, Color> NatureColors = new Dictionary<string, Color>
        {
            { "grass", new Color(0.47f, 0.73f, 0.30f) },
            { "leafsGreen", new Color(0.38f, 0.70f, 0.30f) },
            { "leafsDark", new Color(0.22f, 0.52f, 0.27f) },
            { "leafsFall", new Color(0.96f, 0.62f, 0.26f) },
            { "woodBark", new Color(0.50f, 0.33f, 0.20f) },
            { "woodBarkDark", new Color(0.36f, 0.24f, 0.16f) },
            { "woodBirch", new Color(0.88f, 0.83f, 0.72f) },
            { "wood", new Color(0.66f, 0.46f, 0.28f) },
            { "woodDark", new Color(0.45f, 0.31f, 0.2f) },
            { "woodInner", new Color(0.88f, 0.72f, 0.47f) },
            { "stone", new Color(0.74f, 0.71f, 0.66f) },
            { "stoneDark", new Color(0.52f, 0.5f, 0.48f) },
            { "dirt", new Color(0.62f, 0.44f, 0.29f) },
            { "dirtDark", new Color(0.45f, 0.31f, 0.21f) },
            { "colorRed", new Color(0.92f, 0.32f, 0.3f) },
            { "colorYellow", new Color(0.98f, 0.82f, 0.3f) },
            { "colorWhite", new Color(0.97f, 0.96f, 0.92f) },
            { "colorTan", new Color(0.86f, 0.72f, 0.52f) },
            { "colorPurple", new Color(0.62f, 0.45f, 0.86f) },
            { "corn", new Color(0.95f, 0.8f, 0.3f) },
            { "_defaultMat", new Color(0.8f, 0.8f, 0.8f) },
        };

        public static Material NatureMat(string name) =>
            name == "Water" ? Transparent("N_Water", new Color(0.32f, 0.62f, 0.82f, 0.75f))
            : Lit("N_" + name, NatureColors.TryGetValue(name, out var c) ? c : Color.gray, name.StartsWith("stone") ? 0.15f : 0.1f);

        /// <summary>Point every Kenney model at our URP materials (run once; idempotent).</summary>
        public static void RemapKenneyMaterials()
        {
            var colormap = AssetDatabase.LoadAssetAtPath<Texture2D>(KenneyDir + "/Town/Models/Textures/colormap.png");
            var town = Lit("K_Colormap", Color.white, 0.15f, null, colormap);
            var surv = Lit("K_SurvivalColormap", Color.white, 0.15f, null,
                AssetDatabase.LoadAssetAtPath<Texture2D>(KenneyDir + "/Survival/Models/Textures/colormap.png"));
            var water = Transparent("N_Water", new Color(0.32f, 0.62f, 0.82f, 0.75f));

            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { KenneyDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                if (imp == null) continue;
                bool changed = false;
                var mats = new HashSet<string>();
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is Material mm) mats.Add(mm.name);
                // embedded materials are not listed once remapped; read the source names from the importer too
                foreach (var kv in imp.GetExternalObjectMap())
                    if (kv.Key.type == typeof(Material)) mats.Add(kv.Key.name);

                foreach (string n in mats)
                {
                    Material target = n == "colormap" ? (path.Contains("/Survival/") ? surv : town)
                        : n == "Water" ? water : NatureMat(n);
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), n);
                    imp.GetExternalObjectMap().TryGetValue(id, out var existing);
                    if (existing == target) continue;
                    imp.AddRemap(id, target);
                    changed = true;
                }
                if (imp.globalScale != 1f) { imp.globalScale = 1f; changed = true; }
                if (changed) imp.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ prefabs & primitives

        public static GameObject Kenney(string kit, string name, Transform parent, Vector3 pos, float yaw, float scale, bool collider = true)
        {
            string path = kit == "Nature" ? KenneyDir + "/Nature/" + name + ".fbx" : KenneyDir + "/" + kit + "/Models/" + name + ".fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { Debug.LogWarning("[Ghaith] Missing Kenney model " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
            if (collider)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            foreach (Transform t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            return go;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
            Material mat, Vector3? euler = null, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static Transform Group(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        // ------------------------------------------------------------------ meshes

        private static Mesh SaveMesh(Mesh m, string name)
        {
            EnsureFolder(MeshDir);
            string path = MeshDir + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(m, existing); return existing; }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Flat arc ribbon in the XY plane, visible from both sides (for Ghaith's glowing face).</summary>
        public static Mesh Arc(string name, float radius, float thickness, float fromDeg, float toDeg, int seg = 20)
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (float)seg) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                v.Add(dir * (radius - thickness * 0.5f));
                v.Add(dir * (radius + thickness * 0.5f));
            }
            // round caps
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return SaveMesh(m, name);
        }

        /// <summary>Filled half-disc (Ghaith's smile).</summary>
        public static Mesh HalfDisc(string name, float radius, int seg = 20)
        {
            var v = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(180f, 360f, i / (float)seg) * Mathf.Deg2Rad;
                v.Add(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * 0.8f, 0));
            }
            for (int i = 1; i <= seg; i++) tris.AddRange(new[] { 0, i + 1, i });
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            return SaveMesh(m, name);
        }

        private static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // ------------------------------------------------------------------ Ghaith

        /// <summary>
        /// Ghaith built to match his design: cream robot head with a dark screen face and glowing smile,
        /// green headphone ears, a two-leaf sprout, olive overalls with a leaf pocket, cream sleeves,
        /// green gloves, and two legs with cream boots. About 1.8 m to the tip of the sprout.
        /// </summary>
        public static GhaithRig BuildGhaith(Transform parent, Vector3 pos, float yaw)
        {
            var cream = Lit("Ghaith_Cream", new Color(0.95f, 0.92f, 0.83f), 0.55f);
            var olive = Lit("Ghaith_Olive", new Color(0.30f, 0.43f, 0.17f), 0.25f);
            var oliveDark = Lit("Ghaith_OliveDark", new Color(0.22f, 0.33f, 0.13f), 0.3f);
            var screen = Lit("Ghaith_Screen", new Color(0.09f, 0.21f, 0.11f), 0.9f);
            var glow = Unlit("Ghaith_FaceGlow", new Color(1.15f, 1.5f, 1.0f));
            var pale = Lit("Ghaith_PaleLeaf", new Color(0.82f, 0.9f, 0.7f), 0.3f);
            var leaf = Lit("Ghaith_Leaf", new Color(0.36f, 0.55f, 0.2f), 0.35f);

            var root = Group("Ghaith", parent, pos);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            var visual = Group("Visual (Ghaith model)", root, Vector3.zero);
            var rig = visual.gameObject.AddComponent<GhaithRig>();

            // legs (pivot at the hip so they can swing)
            for (int s = -1; s <= 1; s += 2)
            {
                var hip = Group(s < 0 ? "LegL" : "LegR", visual, new Vector3(0.14f * s, 0.46f, 0));
                Prim(PrimitiveType.Capsule, "Trouser", hip, new Vector3(0, -0.16f, 0), new Vector3(0.21f, 0.17f, 0.21f), olive);
                Prim(PrimitiveType.Cylinder, "Cuff", hip, new Vector3(0, -0.29f, 0), new Vector3(0.23f, 0.025f, 0.23f), oliveDark);
                Prim(PrimitiveType.Sphere, "Boot", hip, new Vector3(0, -0.38f, 0.04f), new Vector3(0.26f, 0.17f, 0.33f), cream);
                Prim(PrimitiveType.Cylinder, "Sole", hip, new Vector3(0, -0.455f, 0.04f), new Vector3(0.25f, 0.018f, 0.31f), olive);
                if (s < 0) rig.legL = hip; else rig.legR = hip;
            }

            var body = Group("Body", visual, new Vector3(0, 0.46f, 0));
            rig.body = body;
            Prim(PrimitiveType.Capsule, "Pants", body, new Vector3(0, 0.1f, 0), new Vector3(0.48f, 0.2f, 0.4f), olive);
            Prim(PrimitiveType.Capsule, "Shirt", body, new Vector3(0, 0.3f, 0), new Vector3(0.44f, 0.24f, 0.36f), cream);
            Prim(PrimitiveType.Sphere, "Bib", body, new Vector3(0, 0.27f, 0.1f), new Vector3(0.38f, 0.36f, 0.2f), olive);
            Prim(PrimitiveType.Cube, "Pocket", body, new Vector3(0, 0.24f, 0.198f), new Vector3(0.17f, 0.13f, 0.01f), oliveDark);
            Prim(PrimitiveType.Sphere, "PocketLeaf", body, new Vector3(0, 0.245f, 0.205f), new Vector3(0.06f, 0.1f, 0.012f), pale, new Vector3(0, 0, -30));
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Cube, "Strap", body, new Vector3(0.11f * s, 0.43f, 0.08f), new Vector3(0.06f, 0.18f, 0.06f), olive, new Vector3(-15, 0, 0));
                Prim(PrimitiveType.Sphere, "Button", body, new Vector3(0.11f * s, 0.37f, 0.165f), new Vector3(0.05f, 0.05f, 0.025f), pale);
            }
            Prim(PrimitiveType.Cylinder, "Neck", body, new Vector3(0, 0.52f, 0), new Vector3(0.15f, 0.04f, 0.15f), oliveDark);

            for (int s = -1; s <= 1; s += 2)
            {
                var shoulder = Group(s < 0 ? "ArmL" : "ArmR", body, new Vector3(0.25f * s, 0.42f, 0));
                Prim(PrimitiveType.Capsule, "Sleeve", shoulder, new Vector3(0.03f * s, -0.12f, 0), new Vector3(0.15f, 0.14f, 0.15f), cream);
                Prim(PrimitiveType.Sphere, "Glove", shoulder, new Vector3(0.04f * s, -0.28f, 0.01f), new Vector3(0.14f, 0.15f, 0.12f), olive);
                Prim(PrimitiveType.Sphere, "Thumb", shoulder, new Vector3(-0.0f * s, -0.26f, 0.06f), new Vector3(0.06f, 0.07f, 0.06f), olive);
                if (s < 0) rig.armL = shoulder; else rig.armR = shoulder;
            }

            var head = Group("Head", body, new Vector3(0, 0.56f, 0));
            rig.head = head;
            Prim(PrimitiveType.Sphere, "Helmet", head, new Vector3(0, 0.3f, 0), new Vector3(0.8f, 0.64f, 0.66f), cream);
            Prim(PrimitiveType.Sphere, "Screen", head, new Vector3(0, 0.29f, 0.165f), new Vector3(0.62f, 0.46f, 0.37f), screen);
            var face = Group("Face", head, new Vector3(0, 0.29f, 0.352f));
            var eyes = Group("Eyes", face, new Vector3(0, 0.035f, 0));
            rig.eyes = eyes;
            var eyeMesh = Arc("GhaithEye", 0.052f, 0.022f, 15f, 165f);
            MeshObj("EyeL", eyes, eyeMesh, glow, new Vector3(-0.1f, 0, -0.008f)).transform.localRotation = Quaternion.Euler(0, -12, 0);
            MeshObj("EyeR", eyes, eyeMesh, glow, new Vector3(0.1f, 0, -0.008f)).transform.localRotation = Quaternion.Euler(0, 12, 0);
            MeshObj("Smile", face, HalfDisc("GhaithSmile", 0.035f), glow, new Vector3(0, -0.055f, 0.003f));
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Cylinder, "Ear", head, new Vector3(0.39f * s, 0.29f, 0), new Vector3(0.22f, 0.05f, 0.22f), olive, new Vector3(0, 0, 90));
                Prim(PrimitiveType.Cylinder, "EarRing", head, new Vector3(0.42f * s, 0.29f, 0), new Vector3(0.16f, 0.03f, 0.16f), cream, new Vector3(0, 0, 90));
                Prim(PrimitiveType.Cylinder, "EarCap", head, new Vector3(0.44f * s, 0.29f, 0), new Vector3(0.1f, 0.02f, 0.1f), olive, new Vector3(0, 0, 90));
            }
            var sprout = Group("Sprout", head, new Vector3(0, 0.6f, 0));
            rig.sprout = sprout;
            Prim(PrimitiveType.Sphere, "Base", sprout, new Vector3(0, 0, 0), new Vector3(0.2f, 0.07f, 0.2f), olive);
            Prim(PrimitiveType.Cylinder, "Stem", sprout, new Vector3(0, 0.08f, 0), new Vector3(0.03f, 0.08f, 0.03f), leaf);
            Prim(PrimitiveType.Sphere, "LeafL", sprout, new Vector3(-0.1f, 0.22f, 0), new Vector3(0.2f, 0.045f, 0.13f), leaf, new Vector3(0, 0, -50));
            Prim(PrimitiveType.Sphere, "LeafR", sprout, new Vector3(0.1f, 0.25f, 0), new Vector3(0.2f, 0.045f, 0.13f), leaf, new Vector3(0, 0, 45));
            return rig;
        }

        // ------------------------------------------------------------------ particles

        public static ParticleSystem Particles(string name, Transform parent, Vector3 pos, string tex, bool additive,
            Color color, float size, float lifetime, float rate, float speed, Vector3 boxSize, float gravity = 0f, bool loop = true, int burst = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = loop;
            main.duration = loop ? 5f : 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;
            main.playOnAwake = loop;
            var em = ps.emission;
            em.rateOverTime = rate;
            if (burst > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMat(tex + (additive ? "_add" : "_alpha"), tex, additive);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        // ------------------------------------------------------------------ sky & post

        public static Material Sky(string name, Color tint, Color ground, float atmosphere, float exposure)
        {
            string path = MatDir + "/M_Sky_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(m, path); }
            m.SetFloat("_SunDisk", 2f);
            m.SetFloat("_SunSize", 0.05f);
            m.SetFloat("_SunSizeConvergence", 4f);
            m.SetFloat("_AtmosphereThickness", atmosphere);
            m.SetColor("_SkyTint", tint);
            m.SetColor("_GroundColor", ground);
            m.SetFloat("_Exposure", exposure);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static VolumeProfile Profile(string name, float exposure, float contrast, float saturation, float temperature,
            float bloom, float vignette, Color filter)
        {
            EnsureFolder(Root + "/Settings");
            string path = Root + "/Settings/VP_" + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            foreach (var c in p.components.ToArray()) { p.Remove(c.GetType()); Object.DestroyImmediate(c, true); }

            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var b = p.Add<Bloom>(true); b.intensity.Override(bloom); b.threshold.Override(0.95f); b.scatter.Override(0.7f);
            var ca = p.Add<ColorAdjustments>(true);
            ca.postExposure.Override(exposure); ca.contrast.Override(contrast); ca.saturation.Override(saturation); ca.colorFilter.Override(filter);
            var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(temperature);
            var v = p.Add<Vignette>(true); v.intensity.Override(vignette); v.smoothness.Override(0.45f);
            var smh = p.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.95f, 0.97f, 1.08f, 0f));
            foreach (var c in p.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            return p;
        }

        public static Volume AddVolume(string name, VolumeProfile profile, float weight, int priority)
        {
            var go = new GameObject(name);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = profile;
            v.weight = weight;
            v.priority = priority;
            return v;
        }

        public static void TuneRenderPipeline()
        {
            var assets = new List<RenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline != null) assets.Add(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                var a = QualitySettings.GetRenderPipelineAssetAt(i);
                if (a != null && !assets.Contains(a)) assets.Add(a);
            }
            foreach (var a in assets)
            {
                if (a is UniversalRenderPipelineAsset u)
                {
                    u.shadowDistance = 90f;
                    u.shadowCascadeCount = 2;
                    u.supportsHDR = true;
                    if (u.msaaSampleCount < 4) u.msaaSampleCount = 4;
                    EditorUtility.SetDirty(u);
                }
            }
        }

        public static void SetupCamera(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            cam.allowHDR = true;
        }

        public static Light Sun(Color color, float intensity, Vector3 euler)
        {
            var go = new GameObject("Sun");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = color;
            l.intensity = intensity;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.85f;
            go.transform.eulerAngles = euler;
            RenderSettings.sun = l;
            return l;
        }

        public static void Atmosphere(Material sky, Color fog, float fogDensity, float ambientIntensity)
        {
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.reflectionIntensity = 0.6f;
        }

        // ------------------------------------------------------------------ terrain

        public static Texture2D NoiseTexture(string name, Color a, Color b, float scale, float cracks, int seed)
        {
            EnsureFolder(Root + "/Art/Terrain");
            string path = Root + "/Art/Terrain/T_" + name + ".png";
            const int n = 512;
            var tex = new Texture2D(n, n, TextureFormat.RGB24, true);
            var rnd = new System.Random(seed);
            var pts = new Vector2[48];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2((float)rnd.NextDouble() * n, (float)rnd.NextDouble() * n);
            float ox = seed * 13.1f, oy = seed * 7.7f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // tileable fbm by sampling a torus-mapped domain
                float u = x / (float)n * Mathf.PI * 2f, v = y / (float)n * Mathf.PI * 2f;
                float nx = Mathf.Cos(u) * scale + ox, ny = Mathf.Sin(u) * scale + oy, nz = Mathf.Cos(v) * scale, nw = Mathf.Sin(v) * scale;
                float f = 0.5f * Mathf.PerlinNoise(nx + nz, ny + nw) + 0.3f * Mathf.PerlinNoise((nx - nw) * 2.1f, (ny + nz) * 2.1f)
                          + 0.2f * Mathf.PerlinNoise((nx + nw) * 4.3f, (ny - nz) * 4.3f);
                Color c = Color.Lerp(a, b, Mathf.SmoothStep(0.25f, 0.75f, f));
                if (cracks > 0f)
                {
                    float d1 = float.MaxValue, d2 = float.MaxValue;
                    foreach (var p in pts)
                    {
                        float dx = Mathf.Abs(x - p.x); dx = Mathf.Min(dx, n - dx);
                        float dy = Mathf.Abs(y - p.y); dy = Mathf.Min(dy, n - dy);
                        float d = dx * dx + dy * dy;
                        if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                    }
                    float edge = Mathf.Sqrt(d2) - Mathf.Sqrt(d1);
                    if (edge < 2.2f) c = Color.Lerp(c, c * 0.62f, cracks * (1f - edge / 2.2f));
                }
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static TerrainLayer Layer(string name, Texture2D tex, float tile, float smooth = 0.05f)
        {
            string path = Root + "/Art/Terrain/TL_" + name + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
            l.diffuseTexture = tex;
            l.tileSize = new Vector2(tile, tile);
            l.smoothness = smooth;
            l.metallic = 0f;
            EditorUtility.SetDirty(l);
            return l;
        }
    }
}
