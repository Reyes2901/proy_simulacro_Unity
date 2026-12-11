using UnityEngine;
using UnityEngine.AI;              // NavMeshCollectGeometry vive aqui
using UnityEditor;
using Unity.AI.Navigation;         // NavMeshSurface

namespace FICCT.EditorTools
{
    public static class NavMeshSetup
    {
        [MenuItem("Tools/FICCT/Build NavMesh")]
        public static void BuildNavMeshMenu() => BuildNavMesh();

        [MenuItem("Tools/FICCT/Clear NavMesh")]
        public static void ClearNavMeshMenu()
        {
            var envRoot = GameObject.Find("--- ENVIRONMENT ---");
            if (envRoot == null) { Debug.LogWarning("No existe '--- ENVIRONMENT ---'."); return; }
            var surface = envRoot.GetComponent<NavMeshSurface>();
            if (surface != null) { surface.RemoveData(); Debug.Log("NavMesh eliminado."); }
        }

        public static void BuildNavMesh()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Detén Play Mode antes de hornear el NavMesh.");
                return;
            }

            var envRoot = GameObject.Find("--- ENVIRONMENT ---");
            if (envRoot == null)
            {
                Debug.LogError("No existe '--- ENVIRONMENT ---'. Primero Tools > FICCT > Build Building.");
                return;
            }

            var surface = envRoot.GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                surface = envRoot.AddComponent<NavMeshSurface>();
                Undo.RegisterCreatedObjectUndo(surface, "Add NavMeshSurface");
            }

            surface.collectObjects = CollectObjects.All;
            surface.useGeometry   = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask     = LayerMask.GetMask("Environment");
            surface.defaultArea   = 0;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.15f;
            surface.overrideTileSize  = true;
            surface.tileSize  = 128;

            surface.BuildNavMesh();
            AssetDatabase.SaveAssets();
            Debug.Log("NavMesh horneado. Revisa Window > AI > Navigation para verlo en Scene View.");
        }
    }
}