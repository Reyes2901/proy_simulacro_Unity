using UnityEngine;
using UnityEditor;
using TMPro;
using FICCT.Core;
using FICCT.Player;
using FICCT.UI;
using FICCT.Building;

namespace FICCT.EditorTools
{
    public static class GameFlowBuilder
    {
        const string ManagersRootName = "--- MANAGERS ---";
        const string UIRootName       = "--- UI ---";
        const string AlarmClipPath    = "Assets/Audio/Alarma.wav";   // clip de la clase anterior, si existe

        [MenuItem("Tools/FICCT/Create Game Flow")]
        public static void CreateGameFlow()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Detén Play Mode antes de crear el Game Flow.");
                return;
            }

            var existing = Object.FindAnyObjectByType<GameManager>();
            if (existing != null)
            {
                Debug.LogWarning($"Ya existe un GameManager ('{existing.gameObject.name}'). Bórralo primero para recrearlo.");
                Selection.activeGameObject = existing.gameObject;
                return;
            }

            var managersRoot = GetOrCreateRoot(ManagersRootName);
            var uiRoot       = GetOrCreateRoot(UIRootName);

            // ---------- GameManager + EvacuationTracker + AlarmSystem ----------
            var go = new GameObject("GameManager");
            Undo.RegisterCreatedObjectUndo(go, "Create GameManager");
            go.transform.SetParent(managersRoot.transform, false);

            var gm      = go.AddComponent<GameManager>();
            var tracker = go.AddComponent<EvacuationTracker>();
            var alarm   = go.AddComponent<AlarmSystem>();     // RequireComponent agrega el AudioSource

            var player   = Object.FindAnyObjectByType<FirstPersonController>();
            var assembly = Object.FindAnyObjectByType<AssemblyPoint>();

            if (player == null)   Debug.LogWarning("No hay Player en la escena. Usa Tools > FICCT > Create Player.");
            if (assembly == null) Debug.LogWarning("No hay AssemblyPoint. Usa Tools > FICCT > Build Building.");

            SetRef(gm,      "player",        player);
            SetRef(gm,      "tracker",       tracker);
            SetRef(tracker, "assemblyPoint", assembly);

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AlarmClipPath);
            if (clip != null) SetRef(alarm, "sirenClip", clip);

            // ---------- Briefing UI ----------
            CreateBriefingUI(uiRoot.transform);

            Selection.activeGameObject = go;
            EditorUtility.SetDirty(go);
            Debug.Log("Game Flow creado: GameManager + EvacuationTracker + AlarmSystem + UI_Briefing. " +
                      "Presiona Play y luego ENTER.");
        }

        // =====================================================
        static GameObject GetOrCreateRoot(string name)
        {
            var root = GameObject.Find(name);
            if (root == null)
            {
                root = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(root, "Create " + name);
            }
            return root;
        }

        static void SetRef(Component target, string field, Object value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogWarning($"[GameFlowBuilder] Campo '{field}' no existe en {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        static void CreateBriefingUI(Transform uiRoot)
        {
            var old = uiRoot.Find("UI_Briefing");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var canvasGO = new GameObject("UI_Briefing");
            canvasGO.transform.SetParent(uiRoot, false);
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Briefing UI");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // ---- Panel oscuro a pantalla completa ----
            var panelGO = new GameObject("Panel");
            panelGO.transform.SetParent(canvasGO.transform, false);
            var img = panelGO.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0f, 0f, 0f, 0.85f);
            var pRect = panelGO.GetComponent<RectTransform>();
            pRect.anchorMin = Vector2.zero;
            pRect.anchorMax = Vector2.one;
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;

            // ---- Labels ----
            var title = CreateLabel(panelGO.transform, "Title", BriefingUI.DefaultTitle, 64f,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0f, 360f), new Vector2(1500f, 100f));
            title.color = new Color(1f, 0.45f, 0.15f);

            var body = CreateLabel(panelGO.transform, "Body", BriefingUI.DefaultBody, 34f,
                FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(0f, 20f), new Vector2(1200f, 620f));

            var hint = CreateLabel(panelGO.transform, "Hint", BriefingUI.DefaultHint, 42f,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0f, -400f), new Vector2(1200f, 80f));
            hint.color = new Color(1f, 0.9f, 0.3f);

            // ---- Controlador ----
            var ui = canvasGO.AddComponent<BriefingUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("panel").objectReferenceValue      = panelGO;
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("bodyLabel").objectReferenceValue  = body;
            so.FindProperty("hintLabel").objectReferenceValue  = hint;
            so.ApplyModifiedProperties();
        }

        static TextMeshProUGUI CreateLabel(Transform parent, string name, string text, float size,
            FontStyles style, TextAlignmentOptions align, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;
            return tmp;
        }
    }
}