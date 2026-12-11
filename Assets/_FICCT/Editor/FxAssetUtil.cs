using System.IO;
using UnityEngine;
using UnityEditor;

namespace FICCT.EditorTools
{
    /// <summary>Utilidades compartidas por FireBuilder, SmokeBuilder y ExtinguisherBuilder.</summary>
    internal static class FxAssetUtil
    {
        const string MatFolder = "Assets/_FICCT/Materials";
        const string TexPath   = MatFolder + "/FICCT_SoftParticle.png";

        internal static Texture2D GetOrCreateSoftTexture()
        {
            EnsureFolder("Assets/_FICCT", "Materials");

            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
            if (existing != null) return existing;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);   // smoothstep
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            File.WriteAllBytes(TexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(TexPath);

            var importer = AssetImporter.GetAtPath(TexPath) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        }

        internal static Material GetOrCreateParticleMaterial(string name, bool additive)
        {
            EnsureFolder("Assets/_FICCT", "Materials");
            string path = $"{MatFolder}/{name}.mat";

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var mat = new Material(shader);
            var tex = GetOrCreateSoftTexture();
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);                 // Transparent
            if (mat.HasProperty("_Blend"))   mat.SetFloat("_Blend", additive ? 2f : 0f);   // 2 = Additive, 0 = Alpha
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend",
                additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
            return mat;
        }

        internal static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }

        internal static GameObject GetOrCreateRoot(string name)
        {
            var root = GameObject.Find(name);
            if (root == null)
            {
                root = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(root, "Create " + name);
            }
            return root;
        }

        /// <summary>Hijo directo con ese nombre; se destruye si existía y se crea limpio.</summary>
        internal static Transform RecreateChild(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            return go.transform;
        }

        internal static int LayerOrDefault(string name)
        {
            int l = LayerMask.NameToLayer(name);
            if (l < 0) Debug.LogWarning($"[FX] Layer '{name}' no existe (ejecuta Tools > FICCT > Fix NavMesh). Se usa Default.");
            return l < 0 ? 0 : l;
        }

        internal static void SetRef(Object target, string field, Object value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[FX] Campo '{field}' no existe en {target.GetType().Name}."); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        internal static void SetFloat(Object target, string field, float value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[FX] Campo '{field}' no existe en {target.GetType().Name}."); return; }
            p.floatValue = value;
            so.ApplyModifiedProperties();
        }
    }
}