using UnityEngine;
using UnityEditor;
using TMPro;
using FICCT.Core;
using FICCT.Fire;
using FICCT.Missions;
using FICCT.UI;

namespace FICCT.EditorTools
{
    public static class HudBuilder
    {
        [MenuItem("Tools/FICCT/Create HUD (T9.1)")]
        public static void CreateHud()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            var uiRoot = FxAssetUtil.GetOrCreateRoot("--- UI ---");
            var old = uiRoot.transform.Find("UI_Hud");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var canvasGO = new GameObject("UI_Hud");
            canvasGO.transform.SetParent(uiRoot.transform, false);
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create HUD");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            // Raíz que se oculta en Briefing/Ended
            var rootGO = new GameObject("HudRoot");
            rootGO.transform.SetParent(canvasGO.transform, false);
            Stretch(rootGO.AddComponent<RectTransform>());

            // ---- Destello de daño (pantalla completa) ----
            var flashGO = NewImage(rootGO.transform, "DamageFlash", new Color(0.8f, 0f, 0f, 0f));
            Stretch(flashGO.GetComponent<RectTransform>());

            // ---- Vida (abajo-izquierda) ----
            var hpBg = NewImage(rootGO.transform, "HealthBg", new Color(0f, 0f, 0f, 0.6f));
            Place(hpBg.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40), new Vector2(440, 32));
            var hpFill = NewImage(hpBg.transform, "Fill", new Color(0.2f, 0.85f, 0.3f));
            var hfr = hpFill.GetComponent<RectTransform>();
            hfr.anchorMin = Vector2.zero; hfr.anchorMax = Vector2.one;
            hfr.offsetMin = new Vector2(3, 3); hfr.offsetMax = new Vector2(-3, -3);
            var hpLabel = Label(hpBg.transform, "HealthLabel", "100", 24f, FontStyles.Bold, TextAlignmentOptions.Center,
                                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // ---- Cronómetro y estado (arriba-centro) ----
            var timer = Label(rootGO.transform, "Timer", "00:00", 54f, FontStyles.Bold, TextAlignmentOptions.Center,
                              new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(400, 70));
            var state = Label(rootGO.transform, "State", "", 34f, FontStyles.Bold, TextAlignmentOptions.Center,
                              new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(900, 50));

            // ---- Contadores (arriba-derecha) ----
            var counters = Label(rootGO.transform, "Counters", "", 32f, FontStyles.Bold, TextAlignmentOptions.TopRight,
                                 new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(420, 100));

            // ---- Misiones (arriba-izquierda) ----
            var missions = Label(rootGO.transform, "Missions", "", 28f, FontStyles.Normal, TextAlignmentOptions.TopLeft,
                                 new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(760, 170));

            // ---- Mensajes (centro-abajo) ----
            var message = Label(rootGO.transform, "Message", "", 42f, FontStyles.Bold, TextAlignmentOptions.Center,
                                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(1500, 70));
            message.color = new Color(1f, 0.9f, 0.3f);

            // ---- Extintor (abajo-derecha) ----
            var extRoot = new GameObject("ExtinguisherBar");
            extRoot.transform.SetParent(rootGO.transform, false);
            Place(extRoot.AddComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(340, 70));
            var extBg = NewImage(extRoot.transform, "Bg", new Color(0f, 0f, 0f, 0.6f));
            var ebr = extBg.GetComponent<RectTransform>();
            ebr.anchorMin = new Vector2(0, 0); ebr.anchorMax = new Vector2(1, 0.45f); ebr.offsetMin = ebr.offsetMax = Vector2.zero;
            var extFill = NewImage(extBg.transform, "Fill", new Color(0.9f, 0.9f, 0.95f));
            var efr = extFill.GetComponent<RectTransform>();
            efr.anchorMin = Vector2.zero; efr.anchorMax = Vector2.one;
            efr.offsetMin = new Vector2(3, 3); efr.offsetMax = new Vector2(-3, -3);
            Label(extRoot.transform, "ExtLabel", "EXTINTOR", 26f, FontStyles.Bold, TextAlignmentOptions.BottomRight,
                  new Vector2(0, 0.45f), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // ---- Controlador ----
            var hud = canvasGO.AddComponent<HudController>();
            FxAssetUtil.SetRef(hud, "root", rootGO);
            FxAssetUtil.SetRef(hud, "healthFill", hfr);
            FxAssetUtil.SetRef(hud, "healthFillImage", hpFill);
            FxAssetUtil.SetRef(hud, "healthLabel", hpLabel);
            FxAssetUtil.SetRef(hud, "damageFlash", flashGO);
            FxAssetUtil.SetRef(hud, "timerLabel", timer);
            FxAssetUtil.SetRef(hud, "stateLabel", state);
            FxAssetUtil.SetRef(hud, "countersLabel", counters);
            FxAssetUtil.SetRef(hud, "missionsLabel", missions);
            FxAssetUtil.SetRef(hud, "messageLabel", message);
            FxAssetUtil.SetRef(hud, "extinguisherRoot", extRoot);
            FxAssetUtil.SetRef(hud, "extinguisherFill", efr);

            // ---- Apagar los HUD provisionales ----
            SetBool(Object.FindAnyObjectByType<GameManager>(),    "showDebugOverlay", false);
            SetBool(Object.FindAnyObjectByType<MissionManager>(), "showDebugOverlay", false);
            SetBool(Object.FindAnyObjectByType<Extinguisher>(),   "useDebugGUI", false);

            Selection.activeGameObject = canvasGO;
            Debug.Log("HUD creado (UI_Hud). Overlays OnGUI desactivados.");
        }

        // =====================================================
        static void SetBool(Object target, string field, bool value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) return;
            p.boolValue = value;
            so.ApplyModifiedProperties();
        }

        static UnityEngine.UI.Image NewImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static TextMeshProUGUI Label(Transform parent, string name, string text, float size, FontStyles style,
                                     TextAlignmentOptions align, Vector2 aMin, Vector2 aMax, Vector2 pivot,
                                     Vector2 pos, Vector2 sizeDelta)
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
            Place(rt, aMin, aMax, pivot, pos, sizeDelta);
            if (aMin != aMax) { rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
            return tmp;
        }
    }
}
