using UnityEngine;
using UnityEditor;
using TMPro;
using FICCT.Core;
using FICCT.Lighting;

namespace FICCT.EditorTools
{
    public static class ExitSignBuilder
    {
        const string GraphMatPath    = "Assets/_FICCT/Materials/ExitSign.mat";           // el tuyo (Shader Graph)
        const string FallbackMatPath = "Assets/_FICCT/Materials/FICCT_ExitSignFallback.mat";

        [MenuItem("Tools/FICCT/Place Exit Signs (T8.1)")]
        public static void PlaceExitSigns()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            var mat = GetMaterial(out bool usingGraph);
            var lighting = FxAssetUtil.GetOrCreateRoot("--- LIGHTING ---");
            var root = FxAssetUtil.RecreateChild(lighting.transform, "ExitSigns");

            int count = 0;

            // ASUNCION (BuildingLayout): puerta de la escalera principal en el pasillo ~X18 / Z=11.75;
            // acceso a la escalera de emergencia ~X57.5 en el pasillo (Z=10).
            // TMP 3D se lee desde el lado -Z local: la rotación apunta ese lado hacia quien mira.
                       // Solo la escalera principal (la de emergencia no existe en los planos actuales)
            for (int f = 0; f <= 4; f++)
            {
                float y = GameConstants.FloorY(f) + 2.75f;
                CreateSign(root, $"ExitSign_P{f}_MainStair", new Vector3(18f, y, 11.55f), Vector3.zero, "MainStair", mat); count++;
            }

            // Salidas reales de PB
            float yPB = GameConstants.FloorY(0) + 2.75f;
            // Salida principal: X=0, Z 2.5-10.5 → signo a X=1 mirando +X (al interior)
            CreateSign(root, "ExitSign_PB_MainExit", new Vector3(1f, yPB, 6.5f), new Vector3(0f, 90f, 0f), "MainExit", mat); count++;
            // Salida de emergencia: X=65, Z 0-3 → signo a X=64 mirando -X (al interior)
            CreateSign(root, "ExitSign_PB_EmergencyExit", new Vector3(64f, yPB, 1.5f), new Vector3(0f, 270f, 0f), "EmergencyExit", mat); count++;
            Selection.activeGameObject = root.gameObject;
            Debug.Log($"{count} señales creadas. Material: {(usingGraph ? "Shader Graph (ExitSign.mat)" : "RESPALDO (crea ExitSign.mat con el grafo y vuelve a ejecutar)")}.");
        }

        // =====================================================
        static Material GetMaterial(out bool usingGraph)
        {
            var graphMat = AssetDatabase.LoadAssetAtPath<Material>(GraphMatPath);
            if (graphMat != null) { usingGraph = true; return graphMat; }

            usingGraph = false;
            var fb = AssetDatabase.LoadAssetAtPath<Material>(FallbackMatPath);
            if (fb != null) return fb;

            FxAssetUtil.EnsureFolder("Assets/_FICCT", "Materials");
            fb = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            fb.SetColor("_BaseColor", new Color(0.04f, 0.28f, 0.07f));
            fb.EnableKeyword("_EMISSION");
            fb.SetColor("_EmissionColor", new Color(0.1f, 0.8f, 0.2f) * 1.0f);
            AssetDatabase.CreateAsset(fb, FallbackMatPath);
            AssetDatabase.SaveAssets();
            return fb;
        }

        static void CreateSign(Transform parent, string name, Vector3 pos, Vector3 euler, string group, Material mat)
        {
            var root = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(root, "Create " + name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(euler);

            // Panel
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(root.transform, false);
            panel.transform.localScale = new Vector3(0.9f, 0.3f, 0.05f);
            var rend = panel.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Texto 3D
            var labelGO = new GameObject("Label");
            labelGO.transform.SetParent(root.transform, false);
            labelGO.transform.localPosition = new Vector3(0f, 0f, -0.03f);
            var tmp = labelGO.AddComponent<TextMeshPro>();
            tmp.text = "SALIDA";
            tmp.fontSize = 2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(0.9f, 0.3f);

            var sign = root.AddComponent<ExitSign>();
            FxAssetUtil.SetRef(sign, "signRenderer", rend);
            FxAssetUtil.SetRef(sign, "label", tmp);

            var so = new SerializedObject(sign);
            var g = so.FindProperty("routeGroup");
            if (g != null) { g.stringValue = group; so.ApplyModifiedProperties(); }
        }
    }
}