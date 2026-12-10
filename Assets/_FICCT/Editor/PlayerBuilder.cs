using UnityEngine;
using UnityEditor;
using FICCT.Player;
using FICCT.UI;

namespace FICCT.EditorTools
{
    public static class PlayerBuilder
    {
        [MenuItem("Tools/FICCT/Create Player")]
        public static void CreatePlayer()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0)
            {
                Debug.LogError("Layer 'Player' no existe. Slot 9 en Project Settings > Tags and Layers.");
                return;
            }

            var existing = Object.FindFirstObjectByType<FirstPersonController>();
            if (existing != null)
            {
                Debug.LogWarning($"Ya existe un Player ('{existing.gameObject.name}'). Borralo primero.");
                Selection.activeGameObject = existing.gameObject;
                return;
            }

            // ---- Player ----
            var root = new GameObject("Player");
            root.tag = "Player";
            root.layer = playerLayer;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 45f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            // ---- Cámara ----
            var camGO = new GameObject("CameraRoot");
            camGO.transform.SetParent(root.transform, false);
            camGO.transform.localPosition = new Vector3(0f, 1.7f, 0f);

            var cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            camGO.AddComponent<AudioListener>();
            camGO.tag = "MainCamera";

            // ---- FPS + Health ----
            var fpc = root.AddComponent<FirstPersonController>();
            var so = new SerializedObject(fpc);
            so.FindProperty("cameraRoot").objectReferenceValue = camGO.transform;
            so.ApplyModifiedProperties();
            root.AddComponent<PlayerHealth>();

            // ---- Interactor ----
            var interactor = camGO.AddComponent<PlayerInteractor>();
            var iso = new SerializedObject(interactor);
            iso.FindProperty("viewCamera").objectReferenceValue = cam;
            iso.ApplyModifiedProperties();

            // ---- Posición ----
            root.transform.position = new Vector3(-2f, 0.1f, 6.5f);
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            // ---- UI ----
            CreateInteractionUI(interactor);

            Selection.activeGameObject = root;
            Debug.Log("Player + Interactor + UI de interacción creados en (-2, 0.1, 6.5).");
        }

        static void CreateInteractionUI(PlayerInteractor interactor)
        {
            var uiRoot = GameObject.Find("--- UI ---");
            if (uiRoot == null)
            {
                uiRoot = new GameObject("--- UI ---");
                Undo.RegisterCreatedObjectUndo(uiRoot, "Create UI Root");
            }

            // Borrar canvas viejo si existe
            var oldCanvas = uiRoot.transform.Find("UI_Interaction");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas.gameObject);

            var canvasGO = new GameObject("UI_Interaction");
            canvasGO.transform.SetParent(uiRoot.transform, false);
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Interaction UI");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // ---- Crosshair (punto central) ----
            var crosshairGO = new GameObject("Crosshair");
            crosshairGO.transform.SetParent(canvasGO.transform, false);

            var cImg = crosshairGO.AddComponent<UnityEngine.UI.Image>();
            cImg.color = new Color(1f, 1f, 1f, 0.85f);
            cImg.raycastTarget = false;

            var cRect = crosshairGO.GetComponent<RectTransform>();
            cRect.anchorMin = cRect.anchorMax = new Vector2(0.5f, 0.5f);
            cRect.pivot = new Vector2(0.5f, 0.5f);
            cRect.sizeDelta = new Vector2(4f, 4f);
            cRect.anchoredPosition = Vector2.zero;

            // ---- Prompt text (abajo centro) ----
            var promptGO = new GameObject("PromptText");
            promptGO.transform.SetParent(canvasGO.transform, false);

            var tmp = promptGO.AddComponent<TMPro.TextMeshProUGUI>();
            tmp.text = "";
            tmp.fontSize = 30f;
            tmp.color = Color.white;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            var pRect = promptGO.GetComponent<RectTransform>();
            pRect.anchorMin = pRect.anchorMax = new Vector2(0.5f, 0.12f);
            pRect.pivot = new Vector2(0.5f, 0.5f);
            pRect.sizeDelta = new Vector2(700f, 70f);
            pRect.anchoredPosition = Vector2.zero;

            // ---- Controlador ----
            var ui = canvasGO.AddComponent<InteractionPromptUI>();
            var uso = new SerializedObject(ui);
            uso.FindProperty("promptLabel").objectReferenceValue = tmp;
            uso.FindProperty("crosshair").objectReferenceValue = crosshairGO;
            uso.FindProperty("interactor").objectReferenceValue = interactor;
            uso.ApplyModifiedProperties();
        }
    }
}