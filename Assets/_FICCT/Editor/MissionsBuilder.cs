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

        [MenuItem("Tools/FICCT/Create Missions (T6.1)")]
        public static void CreateTrapped()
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
            {
                Debug.LogError($"No existe {NpcPrefabPath}. Crea el prefab NPC primero.");
            }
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

            // Ajustes de GameManager
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                SetFloat(gm, "preAlarmTime", 60f);
                SetInt(gm, "minRescuesForSuccess", 3);
                SetInt(gm, "totalRescuables", Mathf.Max(created, 4));
            }
            else Debug.LogWarning("No hay GameManager: ejecuta Tools > FICCT > Create Game Flow.");

            Selection.activeGameObject = trappedRoot.gameObject;
            Debug.Log($"Misiones T6.1: MissionManager + {created} personas atrapadas. preAlarmTime=60s.");
        }

        static Vector3 SnapToFloor(int floor, float x, float z)
        {
            var p = new Vector3(x, GameConstants.FloorY(floor) + 0.05f, z);
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) return hit.position;
            Debug.LogWarning($"Sin NavMesh cerca de ({x},{z}) piso {floor}: ejecuta Tools > FICCT > Fix NavMesh.");
            return p;
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"Campo '{field}' no existe."); return; }
            p.floatValue = value; so.ApplyModifiedProperties();
        }

        static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"Campo '{field}' no existe."); return; }
            p.intValue = value; so.ApplyModifiedProperties();
        }
    }
}