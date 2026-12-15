using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ghaith.EditorTools
{
    /// <summary>Renders scene views to PNG from batch mode, so layouts can be checked without opening the Editor.</summary>
    public static class PreviewRender
    {
        public static void Shot(string file, Vector3 camPos, Vector3 lookAt, float fov = 50f, int w = 1600, int h = 900)
        {
            var go = new GameObject("PreviewCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 500f;
            go.transform.position = camPos;
            go.transform.LookAt(lookAt);
            var main = Camera.main;
            if (main != null)
            {
                cam.clearFlags = main.clearFlags;
                cam.backgroundColor = main.backgroundColor;
                var src = main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                var dst = cam.GetUniversalAdditionalCameraData();
                if (src != null) { dst.renderPostProcessing = src.renderPostProcessing; dst.antialiasing = src.antialiasing; }
            }
            else
            {
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }

    public static class KenneyTest
    {
        public static void RoofTest()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            string[] names = { "roof", "roof-gable", "roof-gable-end", "roof-gable-top", "roof-point", "roof-corner", "roof-flat", "roof-high", "roof-left", "roof-right" };
            for (int i = 0; i < names.Length; i++)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Kenney/Town/Models/" + names[i] + ".fbx");
                if (p == null) continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
                g.transform.position = new Vector3(i * 2f, 0, 0);
                var wall = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Kenney/Town/Models/wall-door.fbx"));
                wall.transform.position = new Vector3(i * 2f, -1.2f, 0);
                wall.transform.eulerAngles = new Vector3(0, i * 90, 0);
            }
            PreviewRender.Shot("PreviewShots/roof_front.png", new Vector3(9, 2.5f, -9), new Vector3(9, 0, 0), 55);
            PreviewRender.Shot("PreviewShots/roof_side.png", new Vector3(-6, 3f, 6), new Vector3(6, 0, 0), 55);
        }
    }
}
