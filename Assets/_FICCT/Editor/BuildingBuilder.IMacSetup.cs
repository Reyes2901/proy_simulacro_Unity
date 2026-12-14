using UnityEngine;
using UnityEngine.UI;          // ← NUEVO: CanvasScaler, GraphicRaycaster, Image
using UnityEditor;
using FICCT.Core;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        // ============================================================
        //  2.5 · Auto-configura Player.prefab con PlayerArson + HandSocket
        // ============================================================
[MenuItem("Tools/FICCT/▶ Wire Player Prefab (IMac)")]
public static void WirePlayerPrefabMenu()
{
    // ---- 1) Buscar prefab en rutas habituales ----
    string[] candidatePaths = {
        "Assets/_FICCT/Prefabs/Player.prefab",
        "Assets/Prefabs/Player.prefab",
        "Assets/_FICCT/Player.prefab",
        "Assets/Player.prefab"
    };

    GameObject prefab = null;
    string prefabPath = null;
    foreach (var path in candidatePaths)
    {
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (obj != null) { prefab = obj; prefabPath = path; break; }
    }

    // ---- 2) Si no hay prefab, buscar en escena por tag ----
    if (prefab == null)
    {
        var scenePlayer = GameObject.FindGameObjectWithTag("Player");
        if (scenePlayer != null)
        {
            string dir = "Assets/_FICCT/Prefabs";
            if (!AssetDatabase.IsValidFolder("Assets/_FICCT"))
                AssetDatabase.CreateFolder("Assets", "_FICCT");
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets/_FICCT", "Prefabs");

            prefabPath = dir + "/Player.prefab";
            prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
                scenePlayer, prefabPath, InteractionMode.AutomatedAction);

            Debug.Log($"[WirePlayer] Player de escena guardado como prefab: {prefabPath}");
        }
    }

    // ---- 3) Si aún no hay, buscar CUALQUIER .prefab con FirstPersonController ----
    if (prefab == null)
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) continue;
            if (go.GetComponentInChildren<FICCT.Player.FirstPersonController>(true) != null)
            {
                prefab = go; prefabPath = path;
                Debug.Log($"[WirePlayer] Prefab detectado por componente: {path}");
                break;
            }
        }
    }

    // ---- 4) Si no existe, abortar con instrucciones claras ----
    if (prefab == null)
    {
        EditorUtility.DisplayDialog(
            "Wire Player (IMac)",
            "No encontré Player.prefab ni un GameObject con tag 'Player' en la escena.\n\n" +
            "Solución rápida:\n" +
            "  1) Crea un GameObject en la escena.\n" +
            "  2) Ponle tag 'Player' y añádele CharacterController + FirstPersonController.\n" +
            "  3) Vuelve a correr este menú.\n\n" +
            "O ejecuta primero: Tools > FICCT > Create Player.",
            "Entendido");
        return;
    }

    // ---- 5) Cargar y modificar el prefab ----
    var contents = PrefabUtility.LoadPrefabContents(prefabPath);
    try
    {
        // CameraRoot: buscar por nombre, o el padre de la Camera
        Transform camRoot = contents.transform.Find("CameraRoot");
        Camera cam = contents.GetComponentInChildren<Camera>(true);
        if (camRoot == null && cam != null)
            camRoot = cam.transform.parent != null ? cam.transform.parent : cam.transform;

        if (camRoot == null)
        {
            Debug.LogError("[WirePlayer] No hay CameraRoot ni Camera en el prefab.");
            return;
        }
        if (cam == null) cam = camRoot.GetComponentInChildren<Camera>(true);

        // HandSocket
        Transform hs = camRoot.Find("HandSocket");
        if (hs == null)
        {
            var go = new GameObject("HandSocket");
            go.transform.SetParent(camRoot, false);
            go.transform.localPosition = new Vector3(0.25f, -0.20f, 0.45f);
            go.transform.localRotation = Quaternion.identity;
            hs = go.transform;
        }

        // PlayerArson
        var arson = contents.GetComponent<FICCT.Player.PlayerArson>();
        if (arson == null) arson = contents.AddComponent<FICCT.Player.PlayerArson>();

        // Wire por SerializedObject
        var so = new SerializedObject(arson);

        var pCam = so.FindProperty("viewCamera");
        if (pCam != null) pCam.objectReferenceValue = cam;

        var firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_FICCT/Prefabs/Fire.prefab");
        var pFire = so.FindProperty("firePrefab");
        if (pFire != null) pFire.objectReferenceValue = firePrefab;

        var pHs = so.FindProperty("handSocket");
        if (pHs != null) pHs.objectReferenceValue = hs;

        so.ApplyModifiedProperties();

        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        AssetDatabase.SaveAssets();

        Debug.Log($"[WirePlayer] Configurado: {prefabPath}\n" +
                  $"  PlayerArson añadido\n" +
                  $"  HandSocket {(hs != null ? "OK" : "NULL")}\n" +
                  $"  Fire.prefab {(firePrefab != null ? "OK" : "NO ENCONTRADO")}");
    }
    finally
    {
        PrefabUtility.UnloadPrefabContents(contents);
    }
}
// ============================================================
//  HUD de la iMac (barra de carga). Crea "UI_ArsonHud" en --- UI ---
// ============================================================
[MenuItem("Tools/FICCT/▶ Create IMac HUD")]
public static void CreateIMacHudMenu()
{
    var oldRoot = GameObject.Find("UI_ArsonHud");
    if (oldRoot != null) Object.DestroyImmediate(oldRoot);

    var uiParent = GameObject.Find("--- UI ---");
    var rootGO = new GameObject("UI_ArsonHud");
    if (uiParent != null) rootGO.transform.SetParent(uiParent.transform, false);

    var canvas = rootGO.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    canvas.sortingOrder = 5;
    var scaler = rootGO.AddComponent<CanvasScaler>();
    scaler.uiScaleMode       = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920, 1080);
    rootGO.AddComponent<GraphicRaycaster>();

    // Panel inferior derecho
    var panel = new GameObject("Panel");
    panel.transform.SetParent(rootGO.transform, false);
    var rt = panel.AddComponent<RectTransform>();
    rt.anchorMin = new Vector2(1f, 0f);
    rt.anchorMax = new Vector2(1f, 0f);
    rt.pivot     = new Vector2(1f, 0f);
    rt.anchoredPosition = new Vector2(-40, 40);
    rt.sizeDelta = new Vector2(320, 60);

    // Label
    var labelGO = new GameObject("Label");
    labelGO.transform.SetParent(panel.transform, false);
    var lrt = labelGO.AddComponent<RectTransform>();
    lrt.anchorMin = new Vector2(0, 1);
    lrt.anchorMax = new Vector2(1, 1);
    lrt.pivot     = new Vector2(0.5f, 1f);
    lrt.anchoredPosition = Vector2.zero;
    lrt.sizeDelta = new Vector2(0, 26);
    var tmp = labelGO.AddComponent<TMPro.TextMeshProUGUI>();
    tmp.text = "iMac 100%";
    tmp.fontSize = 20;
    tmp.alignment = TMPro.TextAlignmentOptions.Left;
    tmp.color = Color.white;

    // Barra de fondo
    var bgGO = new GameObject("BarBackground");
    bgGO.transform.SetParent(panel.transform, false);
    var bgRT = bgGO.AddComponent<RectTransform>();
    bgRT.anchorMin = new Vector2(0, 0);
    bgRT.anchorMax = new Vector2(1, 0);
    bgRT.pivot     = new Vector2(0.5f, 0f);
    bgRT.anchoredPosition = new Vector2(0, 0);
    bgRT.sizeDelta = new Vector2(0, 22);
    var bgImg = bgGO.AddComponent<UnityEngine.UI.Image>();
    bgImg.color = new Color(0f, 0f, 0f, 0.6f);

    // Barra de relleno
    var fillGO = new GameObject("BarFill");
    fillGO.transform.SetParent(bgGO.transform, false);
    var fillRT = fillGO.AddComponent<RectTransform>();
    fillRT.anchorMin = Vector2.zero;
    fillRT.anchorMax = Vector2.one;
    fillRT.offsetMin = new Vector2(2, 2);
    fillRT.offsetMax = new Vector2(-2, -2);
    var fillImg = fillGO.AddComponent<UnityEngine.UI.Image>();
    fillImg.color = new Color(1f, 0.6f, 0.1f);
    fillImg.type  = UnityEngine.UI.Image.Type.Filled;
    fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
    fillImg.fillAmount = 1f;

    // Componente controlador
    var ctrl = rootGO.AddComponent<FICCT.UI.ArsonHudController>();
    var so   = new SerializedObject(ctrl);
    so.FindProperty("rootGroup").objectReferenceValue = panel;
    so.FindProperty("chargeFill").objectReferenceValue = fillImg;
    so.FindProperty("label").objectReferenceValue = tmp;
    so.ApplyModifiedProperties();

    panel.SetActive(false);
    Selection.activeGameObject = rootGO;
    Debug.Log("[IMac HUD] 'UI_ArsonHud' creado bajo '--- UI ---'.");
}

        // ============================================================
        //  2.6 · Marca automáticamente objetos como Ignitable
        //  (papeleras, cortinas, mesas, sillas, pupitres)
        // ============================================================
        
        [MenuItem("Tools/FICCT/▶ Mark Ignitables")]
        public static void MarkIgnitablesMenu()
        {
            string[] patterns = {
                "papelera", "papeleras", "trash", "basurero",
                "cortina", "cortinas", "curtain",
                "mesa", "mesas", "desk", "desks",
                "silla", "sillas", "chair", "chairs",
                "pupitre", "pupitres"
            };

            int count = 0;
            var all = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var go in all)
            {
                if (go == null) continue;
                if (go.GetComponent<FICCT.Fire.Ignitable>() != null) continue;

                string n = go.name.ToLowerInvariant();
                bool match = false;
                foreach (var p in patterns)
                {
                    if (n.Contains(p)) { match = true; break; }
                }
                if (!match) continue;

                go.AddComponent<FICCT.Fire.Ignitable>();
                count++;
            }

            Debug.Log($"[Ignitable] {count} objetos marcados como incendiables.");
            EditorUtility.DisplayDialog("Ignitable",
                $"Marcados {count} objetos.\n\nSi faltan objetos, renómbralos con palabras clave " +
                "(papelera, cortina, mesa, silla, pupitre) o añade Ignitable a mano.", "OK");
        }
    }
}