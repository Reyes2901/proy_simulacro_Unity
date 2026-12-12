using UnityEngine;
using UnityEditor;
using FICCT.Core;
using FICCT.Fire;
using FICCT.NPC;

namespace FICCT.EditorTools
{
    public static class BlockedRouteBuilder
    {
        const string NpcPrefabPath  = "Assets/_FICCT/Prefabs/Npc.prefab";
        const string FirePrefabPath = "Assets/_FICCT/Prefabs/Fire.prefab";

        // ASUNCION (BuildingLayout): escalera principal en X 16..24, Z 11.75..20; el tramo A arranca en X~17.
        // El volumen cubre la boca de la escalera en PB (X 16..21, Z 11.3..15).
        static readonly Vector3 CenterPB = new Vector3(20f, 1.6f, 13.15f);

        [MenuItem("Tools/FICCT/Create Blocked Route (T7.1)")]
        public static void CreateBlockedRoute()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            var gameplay = FxAssetUtil.GetOrCreateRoot("--- GAMEPLAY ---");
            var root = FxAssetUtil.RecreateChild(gameplay.transform, "BlockedRoutes");

            var go = new GameObject("BlockedRoute_MainStairFoot");
            Undo.RegisterCreatedObjectUndo(go, "Create BlockedRoute");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(CenterPB.x, GameConstants.FloorY(0) + CenterPB.y, CenterPB.z);
            go.layer = FxAssetUtil.LayerOrDefault("Environment");

            var br = go.AddComponent<BlockedRoute>();   // agrega BoxCollider + NavMeshObstacle
            var firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefabPath);
            if (firePrefab != null) FxAssetUtil.SetRef(br, "firePrefab", firePrefab);
            else Debug.LogWarning("Sin Fire.prefab: el bloqueo será solo de escombros (ejecuta Create Fire System).");

            AddReplannerToNpcs();

            Selection.activeGameObject = go;
            Debug.Log("BlockedRoute creada en el pie de la escalera principal (PB) y NpcReplanner agregado a los NPC.");
        }

        static void AddReplannerToNpcs()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NpcPrefabPath);
            if (prefab != null)
            {
                var contents = PrefabUtility.LoadPrefabContents(NpcPrefabPath);
                if (contents.GetComponent<NpcReplanner>() == null)
                {
                    contents.AddComponent<NpcReplanner>();
                    PrefabUtility.SaveAsPrefabAsset(contents, NpcPrefabPath);
                    Debug.Log("NpcReplanner agregado a Npc.prefab.");
                }
                PrefabUtility.UnloadPrefabContents(contents);
            }
            else Debug.LogWarning($"No existe {NpcPrefabPath}.");

            foreach (var npc in Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None))
                if (npc.GetComponent<NpcReplanner>() == null)
                    Undo.AddComponent<NpcReplanner>(npc.gameObject);
        }
    }
}