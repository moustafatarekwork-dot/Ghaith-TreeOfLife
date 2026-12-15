using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Ghaith.EditorTools
{
    /// <summary>Writes the size of every Kenney model to KenneyBounds.tsv (used to lay out scenes).</summary>
    public static class KenneyCatalog
    {
        [MenuItem("Ghaith/Dev/Dump Kenney Bounds")]
        public static void Dump()
        {
            var sb = new StringBuilder("path\tsizeX\tsizeY\tsizeZ\tminX\tminY\tminZ\tmaterials\n");
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Kenney" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                var inst = (GameObject)Object.Instantiate(go);
                inst.transform.position = Vector3.zero;
                var rs = inst.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) { Object.DestroyImmediate(inst); continue; }
                Bounds b = rs[0].bounds;
                var mats = new StringBuilder();
                foreach (var r in rs)
                {
                    b.Encapsulate(r.bounds);
                    foreach (var m in r.sharedMaterials) if (m != null) mats.Append(m.name).Append(',');
                }
                sb.AppendFormat("{0}\t{1:F2}\t{2:F2}\t{3:F2}\t{4:F2}\t{5:F2}\t{6:F2}\t{7}\n",
                    Path.GetFileNameWithoutExtension(path), b.size.x, b.size.y, b.size.z, b.min.x, b.min.y, b.min.z, mats);
                Object.DestroyImmediate(inst);
            }
            File.WriteAllText("KenneyBounds.tsv", sb.ToString());
            Debug.Log("[Ghaith] Wrote KenneyBounds.tsv");
        }
    }
}
