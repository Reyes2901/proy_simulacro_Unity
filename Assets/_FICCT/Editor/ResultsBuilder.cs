using UnityEngine;
using UnityEngine.EventSystems;
using UnityEditor;
using TMPro;
using FICCT.Core;
using FICCT.UI;

namespace FICCT.EditorTools
{
    public static class ResultsBuilder
    {
        [MenuItem("Tools/FICCT/Create Results Screen (T6.3)")]
        public static void CreateResultsScreen()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            var uiRoot = FxAssetUtil.GetOrCreateRoot("--- UI ---");

            var old = uiRoot.transform.Find("UI_Results");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var canvasGO = new GameObject("UI_Results");
            canvasGO.transform.SetParent(uiRoot.transform, false);
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Results UI");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;

            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // ---- Panel ----
            var panelGO = new GameObject("Panel");
            panelGO.transform.SetParent(canvasGO.transform, false);
            var bg = panelGO.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0f, 0f, 0f, 0.88f);
            var pr = panelGO.GetComponent<RectTransform>();
            pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
            pr.offsetMin = Vector2.zero; pr.offsetMax = Vector2.zero;

            // ---- Labels ----
            var title   = Label(panelGO.transform, "Title",   "SIMULACRO", 76f, FontStyles.Bold,
                                TextAlignmentOptions.Center, new Vector2(0f, 380f), new Vector2(1600f, 110f));
            var reason  = Label(panelGO.transform, "Reason",  "", 40f, FontStyles.Normal,
                                TextAlignmentOptions.Center, new Vector2(0f, 290f), new Vector2(1600f, 70f));
            var stats   = Label(panelGO.transform, "Stats",   "", 38f, FontStyles.Normal,
                                TextAlignmentOptions.TopLeft, new Vector2(-430f, 40f), new Vector2(800f, 460f));
            var missions = Label(panelGO.transform, "Missions", "", 38f, FontStyles.Normal,
                                TextAlignmentOptions.TopLeft, new Vector2(430f, 40f), new Vector2(800f, 460f));

            // ---- Botón reiniciar ----
            var btnGO = new GameObject("RestartButton");
            btnGO.transform.SetParent(panelGO.transform, false);
            var btnImg = btnGO.AddComponent<UnityEngine.UI.Image>();
            btnImg.color = new Color(0.9f, 0.35f, 0.1f);
            var btn = btnGO.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = btnImg;
            var br = btnGO.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
            br.sizeDelta = new Vector2(520f, 100f);
            br.anchoredPosition = new Vector2(0f, -360f);

            var btnLabel = Label(btnGO.transform, "Label", "REINICIAR  (R)", 44f, FontStyles.Bold,
                                 TextAlignmentOptions.Center, Vector2.zero, new Vector2(520f, 100f));

            // ---- Controlador ----
            var results = canvasGO.AddComponent<ResultsScreen>();
            FxAssetUtil.SetRef(results, "panel", panelGO);
            FxAssetUtil.SetRef(results, "titleLabel", title);
            FxAssetUtil.SetRef(results, "reasonLabel", reason);
            FxAssetUtil.SetRef(results, "statsLabel", stats);
            FxAssetUtil.SetRef(results, "missionsLabel", missions);
            FxAssetUtil.SetRef(results, "restartButton", btn);

            panelGO.SetActive(false);   // oculto hasta que termine el simulacro

            // ---- EventSystem (necesario para el botón) ----
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
            }

            // ---- GameManager: ahora el reinicio lo maneja ResultsScreen ----
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                var so = new SerializedObject(gm);
                var p = so.FindProperty("allowRestartKey");
                if (p != null) { p.boolValue = false; so.ApplyModifiedProperties(); }
            }

            Selection.activeGameObject = canvasGO;
            Debug.Log("Results Screen creada (UI_Results). GameManager.allowRestartKey = false.");
        }

        static TextMeshProUGUI Label(Transform parent, string name, string text, float size, FontStyles style,
                                     TextAlignmentOptions align, Vector2 pos, Vector2 sizeDelta)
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
            rt.anchoredPosition = pos;
            return tmp;
        }
    }
}