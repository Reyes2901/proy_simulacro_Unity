using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using Unity.AI.Navigation;
using FICCT.Core;
using FICCT.NPC;

namespace FICCT.EditorTools
{
    public static class NavMeshDoctor
    {
        static readonly string[] RequiredLayers = { "Environment", "Player", "NPC", "Interactable", "Fire", "Smoke" };
        const string NpcPrefabPath = "Assets/_FICCT/Prefabs/Npc.prefab";

        // =====================================================
        [MenuItem("Tools/FICCT/Diagnose NavMesh")]
        public static void DiagnoseMenu() => RunDiagnose();

        [MenuItem("Tools/FICCT/Fix NavMesh (layers + rebake + NPC prefab)")]
        public static void FixMenu()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            EnsureLayers();
            ReassignEnvironmentLayer();
            NavMeshSetup.BuildNavMesh();
            AddPlacerToNpcs();
            RunDiagnose();
        }

        // =====================================================
        //  1) Layers
        // =====================================================
        static void EnsureLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogError("No se pudo abrir ProjectSettings/TagManager.asset.");
                return;
            }

            var tagManager = new SerializedObject(assets[0]);
            var layers = tagManager.FindProperty("layers");
            bool changed = false;

            foreach (string layerName in RequiredLayers)
            {
                bool found = false;
                for (int i = 0; i < 32; i++)
                    if (layers.GetArrayElementAtIndex(i).stringValue == layerName) { found = true; break; }
                if (found) continue;

                for (int i = 8; i < 32; i++)   // 0-7 reservadas por Unity
                {
                    var slot = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(slot.stringValue))
                    {
                        slot.stringValue = layerName;
                        changed = true;
                        Debug.Log($"[NavMeshDoctor] Layer '{layerName}' creada en el slot {i}.");
                        break;
                    }
                }
            }

            if (changed)
            {
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }
        }

        // =====================================================
        //  2) Edificio y patio -> layer Environment (solo lo que está en Default)
        // =====================================================
        static void ReassignEnvironmentLayer()
        {
            int env = LayerMask.NameToLayer("Environment");
            if (env < 0) { Debug.LogError("La layer 'Environment' sigue sin existir."); return; }

            int count = 0;
            foreach (string rootName in new[] { "FICCT_Building", "FICCT_Patio" })
            {
                var root = GameObject.Find(rootName);
                if (root == null) continue;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.gameObject.layer != 0) continue;
                    t.gameObject.layer = env;
                    EditorUtility.SetDirty(t.gameObject);
                    count++;
                }
            }
            Debug.Log($"[NavMeshDoctor] {count} objeto(s) movidos de Default a Environment.");
        }

        // =====================================================
        //  3) NpcNavMeshPlacer en el prefab y en las instancias de la escena
        // =====================================================
        static void AddPlacerToNpcs()
        {
            var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(NpcPrefabPath);
            if (prefabAsset != null)
            {
                var contents = PrefabUtility.LoadPrefabContents(NpcPrefabPath);
                if (contents.GetComponent<NpcNavMeshPlacer>() == null)
                {
                    contents.AddComponent<NpcNavMeshPlacer>();
                    PrefabUtility.SaveAsPrefabAsset(contents, NpcPrefabPath);
                    Debug.Log("[NavMeshDoctor] NpcNavMeshPlacer agregado a Npc.prefab.");
                }
                PrefabUtility.UnloadPrefabContents(contents);
            }
            else Debug.LogWarning($"[NavMeshDoctor] No existe {NpcPrefabPath}.");

            foreach (var npc in Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None))
            {
                if (npc.GetComponent<NpcNavMeshPlacer>() == null)
                    Undo.AddComponent<NpcNavMeshPlacer>(npc.gameObject);
            }
        }

        // =====================================================
        //  4) Diagnóstico
        // =====================================================
        static void RunDiagnose()
        {
            var sb = new System.Text.StringBuilder();
            int errors = 0, warnings = 0;
            sb.AppendLine("=== FICCT NavMesh Doctor ===");

            // Layers
            foreach (string n in RequiredLayers)
                if (LayerMask.NameToLayer(n) < 0) { sb.AppendLine($"[ERROR] Layer '{n}' no existe."); errors++; }

            // Surface
            var env = GameObject.Find("--- ENVIRONMENT ---");
            var surface = env != null ? env.GetComponent<NavMeshSurface>() : null;
            if (surface == null) { sb.AppendLine("[ERROR] No hay NavMeshSurface en '--- ENVIRONMENT ---'."); errors++; }
            else
            {
                if (surface.layerMask.value == 0) { sb.AppendLine("[ERROR] NavMeshSurface.layerMask = 0 (Nothing)."); errors++; }
                if (surface.navMeshData == null)  { sb.AppendLine("[ERROR] NavMesh sin hornear (navMeshData vacío)."); errors++; }
            }

            // Geometría
            var tri = NavMesh.CalculateTriangulation();
            sb.AppendLine($"NavMesh: {tri.vertices.Length} vértices, {tri.indices.Length / 3} triángulos.");
            if (tri.vertices.Length == 0) { sb.AppendLine("[ERROR] El NavMesh está vacío."); errors++; }

            // Objetos del edificio aún en Default
            var building = GameObject.Find("FICCT_Building");
            if (building != null)
            {
                int def = 0;
                foreach (var t in building.GetComponentsInChildren<Transform>(true))
                    if (t.gameObject.layer == 0) def++;
                if (def > 0) { sb.AppendLine($"[WARN] {def} objetos del edificio siguen en layer Default."); warnings++; }
            }

            // Un punto en el pasillo de cada piso
            var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
            for (int f = 0; f <= 4; f++)
            {
                var p = new Vector3(36f, GameConstants.FloorY(f) + 0.1f, 10f);
                bool ok = NavMesh.SamplePosition(p, out _, 1.2f, filter);
                sb.AppendLine($"Piso {f} (pasillo X36,Z10): {(ok ? "OK" : "SIN NAVMESH")}");
                if (!ok) errors++;
            }

            // Ruta P4 -> patio
            var from = new Vector3(36f, GameConstants.FloorY(4) + 0.1f, 10f);
            var to   = new Vector3(30f, 0.1f, -15f);
            if (NavMesh.SamplePosition(from, out var hf, 3f, filter) && NavMesh.SamplePosition(to, out var ht, 3f, filter))
            {
                var path = new NavMeshPath();
                NavMesh.CalculatePath(hf.position, ht.position, filter, path);
                sb.AppendLine($"Ruta P4 -> patio: {path.status}");
                if (path.status != NavMeshPathStatus.PathComplete) { sb.AppendLine("[ERROR] No hay ruta completa del 4° piso al patio."); errors++; }
            }

            // Radio del agente
            var settings = NavMesh.GetSettingsByIndex(0);
            sb.AppendLine($"Agente Humanoid: radio {settings.agentRadius:0.00}, alto {settings.agentHeight:0.0}, escalón {settings.agentClimb:0.00}.");
            if (settings.agentRadius > 0.35f)
            {
                sb.AppendLine("[WARN] Radio > 0.35: las puertas de 1.2 m pueden cerrarse. " +
                              "Project Settings > AI > Navigation > Agents > Humanoid > Radius = 0.3 y vuelve a hornear.");
                warnings++;
            }

            // Prefab NPC
            var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NpcPrefabPath);
            if (npcPrefab != null && npcPrefab.GetComponent<NpcNavMeshPlacer>() == null)
            { sb.AppendLine("[WARN] Npc.prefab no tiene NpcNavMeshPlacer (ejecuta Fix)."); warnings++; }

            sb.AppendLine($"--> {errors} errores, {warnings} avisos.");
            if (errors > 0) Debug.LogError(sb.ToString()); else Debug.Log(sb.ToString());
        }
    }
}