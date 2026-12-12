using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using FICCT.Core;
using FICCT.Building;
using FICCT.Missions;

namespace FICCT.EditorTools
{
    public static class MissionsBuilder
    {
        const string NpcPrefabPath = "Assets/_FICCT/Prefabs/Npc.prefab";

        static readonly (int floor, float x, float z, string name)[] TrappedSpots =
        {
            (2, 42f,  3f, "P2_Aula_S3_humo"),
            (3, 60f, 15f, "P3_Bano_Este"),
            (1,  8f,  4f, "P1_Oficina_Oeste"),
            (4, 44f, 16f, "P4_Lab_N3"),
        };

        [MenuItem("Tools/FICCT/Create Missions (T6.1 + T6.2)")]
        public static void CreateMissions()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            var gameplay = FxAssetUtil.GetOrCreateRoot("--- GAMEPLAY ---");
            var managers = FxAssetUtil.GetOrCreateRoot("--- MANAGERS ---");

            // MissionManager
            var oldMgr = managers.transform.Find("MissionManager");
            if (oldMgr != null) Object.DestroyImmediate(oldMgr.gameObject);
            var mgrGO = new GameObject("MissionManager");
            Undo.RegisterCreatedObjectUndo(mgrGO, "Create MissionManager");
            mgrGO.transform.SetParent(managers.transform, false);
            mgrGO.AddComponent<MissionManager>();

            // Personas atrapadas
            var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NpcPrefabPath);
            var trappedRoot = FxAssetUtil.RecreateChild(gameplay.transform, "TrappedPeople");
            int created = 0;

            if (npcPrefab == null)
                Debug.LogError($"No existe {NpcPrefabPath}.");
            else
            {
                int layer = LayerMask.NameToLayer("NPC");
                if (layer < 0) layer = LayerMask.NameToLayer("Interactable");
                if (layer < 0) layer = 0;

                foreach (var s in TrappedSpots)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab, trappedRoot);
                    go.name = $"Trapped_{s.name}";
                    go.transform.position = SnapToFloor(s.floor, s.x, s.z);
                    SetLayerRecursive(go, layer);
                    go.AddComponent<TrappedPerson>();
                    created++;
                }
            }

            // Pulsador de alarma (P2, pared sur del pasillo)
            var oldPull = gameplay.transform.Find("AlarmPullStation");
            if (oldPull != null) Object.DestroyImmediate(oldPull.gameObject);

            int interactable = FxAssetUtil.LayerOrDefault("Interactable");
            var pullGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pullGO.name = "AlarmPullStation";
            Undo.RegisterCreatedObjectUndo(pullGO, "Create AlarmPullStation");
            pullGO.transform.SetParent(gameplay.transform, false);
            pullGO.transform.position = new Vector3(31.5f, GameConstants.FloorY(2) + 1.3f, 8.42f);
            pullGO.transform.localScale = new Vector3(0.22f, 0.28f, 0.08f);
            pullGO.layer = interactable;

            var red = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.9f, 0.05f, 0.05f) };
            red.SetColor("_BaseColor", new Color(0.9f, 0.05f, 0.05f));
            var rend = pullGO.GetComponent<Renderer>();
            rend.sharedMaterial = red;

            var col = pullGO.GetComponent<BoxCollider>();
            col.size = new Vector3(1.6f, 1.4f, 4f);
            col.isTrigger = true;   // FIX: evita bloquear al jugador

            var pull = pullGO.AddComponent<AlarmPullStation>();
            FxAssetUtil.SetRef(pull, "visual", rend);

            // Misión cerrar puerta (puerta del aula 2-S2)
            var oldDoorM = managers.transform.Find("CloseDoorMission");
            if (oldDoorM != null) Object.DestroyImmediate(oldDoorM.gameObject);

            var door = FindNearestDoor(new Vector3(36f, GameConstants.FloorY(2), 8.25f));
            if (door != null)
            {
                var dmGO = new GameObject("CloseDoorMission");
                Undo.RegisterCreatedObjectUndo(dmGO, "Create CloseDoorMission");
                dmGO.transform.SetParent(managers.transform, false);
                var dm = dmGO.AddComponent<CloseDoorMission>();
                FxAssetUtil.SetRef(dm, "door", door);
                Debug.Log($"CloseDoorMission usa '{door.name}'.");
            }
            else Debug.LogWarning("No hay Door cerca del aula 2-S2.");

            // Ajustes GameManager
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                SetFloat(gm, "preAlarmTime", 60f);
                SetInt(gm, "minRescuesForSuccess", 3);
                SetInt(gm, "totalRescuables", Mathf.Max(created, 4));
                SetInt(gm, "missionsTotal", door != null ? 3 : 2);
            }

            Selection.activeGameObject = trappedRoot.gameObject;
            Debug.Log($"T6.1+T6.2: {created} atrapados, pulsador, MissionManager" +
                      $"{(door != null ? ", CloseDoorMission" : "")}. preAlarmTime=60s.");
        }

        static Vector3 SnapToFloor(int floor, float x, float z)
        {
            var p = new Vector3(x, GameConstants.FloorY(floor) + 0.05f, z);
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) return hit.position;
            return p;
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        static Door FindNearestDoor(Vector3 point)
        {
            Door best = null; float bestD = 3f;
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
            {
                float dist = Vector3.Distance(d.transform.position, point);
                if (dist < bestD) { bestD = dist; best = d; }
            }
            return best;
        }

        static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(field);
            if (p == null) return; p.floatValue = value; so.ApplyModifiedProperties();
        }

        static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(field);
            if (p == null) return; p.intValue = value; so.ApplyModifiedProperties();
        }
    }
}