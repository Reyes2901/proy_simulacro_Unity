using UnityEngine;
using UnityEditor;
using FICCT.Core;
using FICCT.Building;
using System.Reflection;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        // ============================================================
        //  Constantes del diseño iMac 24" escaladas a metros
        // ============================================================
        const float IM_W        = 0.547f;
        const float IM_H        = 0.400f;
        const float IM_D        = 0.032f;
        const float IM_CHIN_H   = 0.055f;
        const float IM_BEZEL    = 0.018f;
        const float IM_BASE_W   = 0.230f;
        const float IM_BASE_D   = 0.200f;
        const float IM_BASE_H   = 0.018f;
        const float IM_NECK_H   = 0.190f;
        const float IM_HINGE_R  = 0.028f;
        const float IM_TILT_DEG = 6f;

        static readonly Color C_Alu     = new Color(0.86f, 0.87f, 0.89f);
        static readonly Color C_AluDark = new Color(0.70f, 0.71f, 0.73f);
        static readonly Color C_White   = new Color(0.97f, 0.97f, 0.96f);
        static readonly Color C_Screen  = new Color(0.045f, 0.05f, 0.06f);
        static readonly Color C_Key     = new Color(0.92f, 0.92f, 0.92f);

        // ============================================================
        //  1) MENÚ: Genera el prefab IMac.prefab
        // ============================================================
        [MenuItem("Tools/FICCT/▶ Build IMac Prefab")]
        public static void BuildIMacPrefabMenu()
        {
            const string dir  = "Assets/_FICCT/Prefabs";
            const string path = dir + "/IMac.prefab";
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets/_FICCT", "Prefabs");

            var matAlu    = GetOrCreateMaterial("FICCT_Alu_Silver",    C_Alu,     0.35f, false);
            var matAluDk  = GetOrCreateMaterial("FICCT_Alu_Dark",      C_AluDark, 0.50f, false);
            var matWhite  = GetOrCreateMaterial("FICCT_Plastic_White", C_White,   0.30f, false);
            var matScreen = GetOrCreateMaterial("FICCT_Screen_Off",    C_Screen,  0.15f, false);
            var matKey    = GetOrCreateMaterial("FICCT_Key_White",     C_Key,     0.28f, false);

            var root = new GameObject("IMac_24");

            // Base rectangular
            CreateBox(root.transform, "Base",
                new Vector3(0, IM_BASE_H * 0.5f, 0),
                new Vector3(IM_BASE_W, IM_BASE_H, IM_BASE_D), matAlu, 0);

            // Cuello en L
            CreateBox(root.transform, "Neck",
                new Vector3(0, IM_BASE_H + IM_NECK_H * 0.5f, -IM_BASE_D * 0.35f),
                new Vector3(0.060f, IM_NECK_H, 0.020f), matAluDk, 0);

            // Bisagra trasera
            var hingeGO = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hingeGO.name = "Hinge";
            hingeGO.transform.SetParent(root.transform, false);
            hingeGO.transform.localPosition = new Vector3(0, IM_BASE_H + IM_NECK_H, -IM_BASE_D * 0.35f);
            hingeGO.transform.localRotation = Quaternion.Euler(0, 0, 90);
            hingeGO.transform.localScale    = new Vector3(IM_HINGE_R * 2, 0.10f, IM_HINGE_R * 2);
            ApplyMaterial(hingeGO, matAluDk);
            ApplyLayerAndStatic(hingeGO, 0);

            // Cuerpo inclinable
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            body.localPosition = new Vector3(0, IM_BASE_H + IM_NECK_H, -IM_BASE_D * 0.35f);
            body.localRotation = Quaternion.Euler(-IM_TILT_DEG, 0, 0);
            float panelCenterY = IM_H * 0.5f - 0.01f;

            // Panel trasero
            CreateBox(body, "Panel",
                new Vector3(0, panelCenterY, 0),
                new Vector3(IM_W, IM_H, IM_D), matAlu, 0);

            // Marco blanco
            CreateBox(body, "Bezel",
                new Vector3(0, panelCenterY, IM_D * 0.5f + 0.002f),
                new Vector3(IM_W - 0.004f, IM_H - 0.004f, 0.004f), matWhite, 0);

            // Pantalla
            float screenH = IM_H - IM_CHIN_H - IM_BEZEL * 2f;
            float screenW = IM_W - IM_BEZEL * 2f;
            CreateBox(body, "Screen",
                new Vector3(0, IM_BEZEL + screenH * 0.5f + IM_CHIN_H, IM_D * 0.5f + 0.005f),
                new Vector3(screenW, screenH, 0.002f), matScreen, 0);

            // Barbilla
            CreateBox(body, "Chin",
                new Vector3(0, IM_CHIN_H * 0.5f + 0.001f, IM_D * 0.5f + 0.005f),
                new Vector3(IM_W - 0.010f, IM_CHIN_H - 0.004f, 0.001f), matWhite, 0);

            // 4 USB-C traseros
            for (int i = 0; i < 4; i++)
            {
                var port = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                port.name = $"USBC_{i}";
                port.transform.SetParent(body, false);
                port.transform.localPosition = new Vector3(
                    -0.08f + i * 0.032f, 0.030f, -IM_D * 0.5f - 0.001f);
                port.transform.localRotation = Quaternion.Euler(90, 0, 0);
                port.transform.localScale    = new Vector3(0.006f, 0.001f, 0.006f);
                ApplyMaterial(port, matAluDk);
                ApplyLayerAndStatic(port, 0);
            }

            // Botón de encendido
            var btn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            btn.name = "PowerBtn";
            btn.transform.SetParent(body, false);
            btn.transform.localPosition = new Vector3(0.20f, 0.030f, -IM_D * 0.5f - 0.002f);
            btn.transform.localRotation = Quaternion.Euler(90, 0, 0);
            btn.transform.localScale    = new Vector3(0.012f, 0.002f, 0.012f);
            ApplyMaterial(btn, matAluDk);
            ApplyLayerAndStatic(btn, 0);

            // Teclado
            var kbRoot = new GameObject("Keyboard").transform;
            kbRoot.SetParent(root.transform, false);
            kbRoot.localPosition = new Vector3(0, IM_BASE_H + 0.003f, 0.16f);
            kbRoot.localRotation = Quaternion.identity;

            CreateBox(kbRoot, "KB_Body",
                new Vector3(0, 0.004f, 0),
                new Vector3(0.28f, 0.008f, 0.11f), matAlu, 0);

            int cols = 13, rows = 4;
            float keyW = 0.018f, keyD = 0.018f, gap = 0.002f;
            float startX = -(cols - 1) * (keyW + gap) * 0.5f;
            float startZ = -(rows - 1) * (keyD + gap) * 0.5f;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    CreateBox(kbRoot, $"Key_{r}_{c}",
                        new Vector3(startX + c * (keyW + gap), 0.011f, startZ + r * (keyD + gap)),
                        new Vector3(keyW, 0.004f, keyD), matKey, 0);

            // Ratón
            var mouseRoot = new GameObject("Mouse").transform;
            mouseRoot.SetParent(root.transform, false);
            mouseRoot.localPosition = new Vector3(0.20f, IM_BASE_H + 0.008f, 0.16f);

            var mBody = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mBody.name = "Mouse_Body";
            mBody.transform.SetParent(mouseRoot, false);
            mBody.transform.localPosition = Vector3.zero;
            mBody.transform.localScale    = new Vector3(0.070f, 0.026f, 0.110f);
            ApplyMaterial(mBody, matWhite);
            ApplyLayerAndStatic(mBody, 0);

            var scroll = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scroll.name = "Mouse_Scroll";
            scroll.transform.SetParent(mouseRoot, false);
            scroll.transform.localPosition = new Vector3(0, 0.012f, -0.025f);
            scroll.transform.localRotation = Quaternion.Euler(90, 0, 0);
            scroll.transform.localScale    = new Vector3(0.006f, 0.001f, 0.006f);
            ApplyMaterial(scroll, matAluDk);
            ApplyLayerAndStatic(scroll, 0);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = prefab;
            Debug.Log($"[IMac] Prefab creado en {path}");
        }

        // ============================================================
        //  2) MENÚ: Coloca iMacs sobre pupitres reales en P3+P4
        // ============================================================
        [MenuItem("Tools/FICCT/▶ Place IMacs (P3+P4)")]
        public static void PlaceIMacsMenu()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_FICCT/Prefabs/IMac.prefab");
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("IMac", "Primero ejecuta 'Build IMac Prefab'.", "OK");
                return;
            }

            int interactableLayer = LayerMask.NameToLayer("Interactable");
            if (interactableLayer < 0)
            {
                EditorUtility.DisplayDialog("IMac",
                    "No existe el layer 'Interactable'.", "OK");
                return;
            }

            // Medidas reales del diagnóstico:
            //   Pupitre Transform.Y = floorY + 0.40; bounds.max.y = floorY + 0.78
            const float DESK_TOP_OFFSET  = 0.78f;
            const float DESK_RADIUS_XZ   = 6.0f;
            const float DESK_TOLERANCE_Y = 1.0f;

            var old = GameObject.Find("FICCT_IMacs");
            if (old != null) Object.DestroyImmediate(old);
            var container = new GameObject("FICCT_IMacs");

            int placedOnDesk = 0;
            int placedFallback = 0;
            var markers = Object.FindObjectsByType<RoomMarker>(FindObjectsSortMode.None);

            foreach (var rm in markers)
            {
                if (rm == null || rm.inside == null) continue;
                if (rm.floor < 3) continue;
                if (!IsClassroomLike(rm)) continue;

                float floorY = GameConstants.FloorY(rm.floor);
                Vector3 centerXZ = new Vector3(rm.inside.position.x, floorY, rm.inside.position.z);

                // Pantalla hacia el lado opuesto a la puerta (pasillo Z 8.25..11.75)
                bool isSouthRoom = centerXZ.z < 10f;
                Quaternion rot = isSouthRoom
                    ? Quaternion.Euler(0, 180f, 0)
                    : Quaternion.identity;

                // 1) Mesas reales por nombre
                var desks = FindDesksNear(centerXZ, DESK_RADIUS_XZ, floorY, DESK_TOLERANCE_Y);
                if (desks.Count > 0)
                {
                    foreach (var d in desks)
                    {
                        float topY = d.Collider != null
                            ? d.Collider.bounds.max.y + 0.001f
                            : floorY + DESK_TOP_OFFSET;

                        Vector3 p = new Vector3(d.Transform.position.x, topY, d.Transform.position.z);
                        string sfx = $"{rm.floor}_{rm.roomId}_desk_{d.Transform.name}";
                        SpawnIMac(prefab, container.transform, p, rot, sfx, interactableLayer);
                        placedOnDesk++;
                        Debug.Log($"[IMac] {sfx} → Y={p.y:F3} (top de mesa)");
                    }
                    continue;
                }

// 2) Fallback: NO hay mesas en el aula → crear mesa auto + iMac encima
int gridCols = 3, gridRows = 3;
float dx = 1.6f, dz = 1.6f;
float sX = -(gridCols - 1) * dx * 0.5f;
float sZ = -(gridRows - 1) * dz * 0.5f;

int envLayer = LayerMask.NameToLayer("Environment");
var matDesk  = GetOrCreateMaterial("FICCT_AutoDesk",
    new Color(0.58f, 0.46f, 0.34f), 0.45f, false);   // madera clara

for (int r = 0; r < gridRows; r++)
{
    for (int cc = 0; cc < gridCols; cc++)
    {
        Vector3 probe = centerXZ + new Vector3(sX + cc * dx, 0, sZ + r * dz);
        float deskH = DESK_TOP_OFFSET;   // 0.78 m, igual que pupitre T1.5

        // --- Mesa automática (1.2 × 0.78 × 0.6) ---
        var desk = GameObject.CreatePrimitive(PrimitiveType.Cube);
        desk.name = $"AutoDesk_{rm.floor}_{rm.roomId}_{r}_{cc}";
        desk.transform.SetParent(container.transform, false);
        desk.transform.position   = new Vector3(probe.x, floorY + deskH * 0.5f, probe.z);
        desk.transform.rotation   = rot;
        desk.transform.localScale = new Vector3(1.2f, deskH, 0.6f);
        var deskRend = desk.GetComponent<Renderer>();
        if (deskRend != null) deskRend.sharedMaterial = matDesk;
        desk.layer = envLayer;
        UnityEditor.GameObjectUtility.SetStaticEditorFlags(desk,
            UnityEditor.StaticEditorFlags.NavigationStatic |
            UnityEditor.StaticEditorFlags.BatchingStatic);

        // --- iMac ENCIMA de la mesa (top exacto) ---
        float topY = floorY + deskH + 0.001f;
        Vector3 p  = new Vector3(probe.x, topY, probe.z);
        string sfx = $"{rm.floor}_{rm.roomId}_autodesk_{r}_{cc}";
        SpawnIMac(prefab, container.transform, p, rot, sfx, interactableLayer);
        placedFallback++;
    }
}
Debug.Log($"[IMac] Aula {rm.roomId} (P{rm.floor}): sin mesas → creadas 9 mesas auto + iMacs a Y={floorY + DESK_TOP_OFFSET:F2}.");
            }

            Debug.Log($"[IMac] TOTAL: {placedOnDesk} sobre mesas reales + {placedFallback} en rejilla fallback = {placedOnDesk + placedFallback} iMacs.");
        }

        // ============================================================
        //  3) MENÚ: Elimina las PCs cubo de T1.5 en P3/P4
        // ============================================================
        [MenuItem("Tools/FICCT/▶ Remove T1.5 PCs (P3+P4)")]
        public static void RemoveOldPcsMenu()
        {
            float floor3 = GameConstants.FloorY(3);
            float floor4 = GameConstants.FloorY(4);

            int removed = 0;
            var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (t == null) continue;
                string n = t.name.ToLowerInvariant();
                if (!(n.StartsWith("pc_") || n.Contains("_pc_") || n.StartsWith("monitor"))) continue;
                if (t.position.y < floor3 - 1f) continue;
                if (t.position.y > floor4 + 5f) continue;

                Object.DestroyImmediate(t.gameObject);
                removed++;
            }
            Debug.Log($"[IMac] Eliminadas {removed} 'PCs' cubo de T1.5 en P3/P4.");
        }

        // ============================================================
        //  HELPER: ¿es aula/lab/oficina? (reflexión robusta)
        // ============================================================
        static bool IsClassroomLike(RoomMarker rm)
        {
            const BindingFlags FLAGS = BindingFlags.Public | BindingFlags.Instance;
            var t = typeof(RoomMarker);

            var field = t.GetField("roomType", FLAGS)
                     ?? t.GetField("type",     FLAGS)
                     ?? t.GetField("kind",     FLAGS);

            if (field != null)
            {
                var val = field.GetValue(rm);
                if (val != null)
                {
                    string s = val.ToString();
                    return s == "Aula" || s == "Lab" || s == "Oficina";
                }
            }

            string rid = (rm.roomId ?? "").ToLowerInvariant();
            if (rid.Contains("bano") || rid.Contains("baño") || rid.Contains("servicio")) return false;
            if (rid.Contains("escalera") || rid.Contains("stair")) return false;
            if (rid.Contains("hall") || rid.Contains("pasillo")) return false;
            if (rid.Contains("auditorio")) return false;
            if (rid.Contains("biblioteca")) return false;
            return true;
        }

        // ============================================================
        //  HELPER: encuentra mesas/pupitres/bancas cerca de un punto
        // ============================================================
        static System.Collections.Generic.List<DeskInfo> FindDesksNear(
            Vector3 centerXZ, float radiusXZ, float floorY, float toleranceY)
        {
            var result = new System.Collections.Generic.List<DeskInfo>();
            string[] keywords = { "mesa", "banca", "pupitre", "desk", "bench" };

            var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (t == null) continue;

                float dx = t.position.x - centerXZ.x;
                float dz = t.position.z - centerXZ.z;
                if (dx * dx + dz * dz > radiusXZ * radiusXZ) continue;
                if (Mathf.Abs(t.position.y - floorY) > toleranceY) continue;

                string n = t.name.ToLowerInvariant();
                bool match = false;
                foreach (var k in keywords) { if (n.Contains(k)) { match = true; break; } }
                if (!match) continue;

                var col = t.GetComponent<Collider>();
                if (col == null) col = t.GetComponentInChildren<Collider>();
                if (col == null) continue;

                result.Add(new DeskInfo { Transform = t, Collider = col });
            }
            return result;
        }

        // ============================================================
        //  HELPER: instancia el prefab + layer recursivo + PcPickup
        // ============================================================
        static void SpawnIMac(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot,
                              string suffix, int layer)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.name = $"IMac_{suffix}";
            SetLayerRecursive(go, layer);
            if (go.GetComponent<FICCT.Fire.PcPickup>() == null)
                go.AddComponent<FICCT.Fire.PcPickup>();
        }

        // ============================================================
        //  HELPER: aplica layer al GO y a TODOS sus hijos
        //  ⚠️ ÚNICA DEFINICIÓN. NO DUPLICAR.
        // ============================================================
        static void SetLayerRecursive(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        // ============================================================
        //  STRUCT auxiliar (dentro de la clase, fuera de cualquier método)
        // ============================================================
        struct DeskInfo
        {
            public Transform Transform;
            public Collider  Collider;
        }
    }
}