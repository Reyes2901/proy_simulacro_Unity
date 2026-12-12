using UnityEngine;
using UnityEditor;
using FICCT.Lighting;
using FICCT.Player;

namespace FICCT.EditorTools
{
    public static class EmergencyLightingBuilder
    {
        [MenuItem("Tools/FICCT/Create Emergency Lighting (T8.2)")]
        public static void CreateEmergencyLighting()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            EnsureTag("NormalLight");

            var managers = FxAssetUtil.GetOrCreateRoot("--- MANAGERS ---");
            FxAssetUtil.GetOrCreateRoot("--- LIGHTING ---");

            var old = managers.transform.Find("EmergencyLightingManager");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var go = new GameObject("EmergencyLightingManager");
            Undo.RegisterCreatedObjectUndo(go, "Create EmergencyLightingManager");
            go.transform.SetParent(managers.transform, false);
            var mgr = go.AddComponent<EmergencyLightingManager>();

            Light sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null) FxAssetUtil.SetRef(mgr, "sun", sun);
            else Debug.LogWarning("No hay Directional Light: el interior no se oscurecerá con el sol.");

            // Linterna (PLUS)
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            if (player != null && player.GetComponent<PlayerFlashlight>() == null)
                Undo.AddComponent<PlayerFlashlight>(player.gameObject);

            Selection.activeGameObject = go;
            Debug.Log("EmergencyLightingManager creado (+ linterna F). Tag 'NormalLight' disponible.");
        }

        static void EnsureTag(string tag)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;

            var tagManager = new SerializedObject(assets[0]);
            var tags = tagManager.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;

            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }
}