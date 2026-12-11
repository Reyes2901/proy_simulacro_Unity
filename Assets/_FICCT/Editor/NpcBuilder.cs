using UnityEngine;
using UnityEditor;
using FICCT.NPC;
using FICCT.Core;
using FICCT.Building;
using FICCT.Building.EditorTools;


namespace FICCT.EditorTools
{
    public static class NpcBuilder
    {
        const string PrefabPath = "Assets/_FICCT/Prefabs/Npc.prefab";
        const string MatPath    = "Assets/_FICCT/Materials/FICCT_NpcBase.mat";

        [MenuItem("Tools/FICCT/Create Npc System")]
        public static void CreateNpcSystem()
        {
            var envRoot = GameObject.Find("--- ENVIRONMENT ---");
            if (envRoot == null)
            {
                Debug.LogError("[NpcBuilder] No existe '--- ENVIRONMENT ---'. Ejecuta primero Tools > FICCT > Build Building.");
                return;
            }

            var old = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (old != null) AssetDatabase.DeleteAsset(PrefabPath);
            var prefab = BuildPrefab();
            if (prefab == null) return;

            // AUTO-BAKE NavMesh
            Debug.Log("[NpcBuilder] Horneando NavMesh automáticamente...");
            NavMeshSetup.BuildNavMesh();

            var tri = UnityEngine.AI.NavMesh.CalculateTriangulation();
            int verts = (tri.vertices == null) ? 0 : tri.vertices.Length;
            if (verts < 3)
            {
                Debug.LogError("[NpcBuilder] ✗ El NavMesh NO se generó (0 vértices). Revisa errores arriba.");
                return;
            }
            Debug.Log($"[NpcBuilder] ✓ NavMesh OK: {verts} vértices.");

            var existingSpawner = Object.FindAnyObjectByType<NpcSpawner>();
            if (existingSpawner != null)
            {
                var so2 = new SerializedObject(existingSpawner);
                so2.FindProperty("npcPrefab").objectReferenceValue = prefab;
                so2.ApplyModifiedProperties();
                Selection.activeGameObject = existingSpawner.gameObject;
                Debug.Log("NpcSpawner actualizado con prefab y NavMesh re-horneado.");
                return;
            }

            var npcRoot = GameObject.Find("--- NPCS ---");
            if (npcRoot == null)
            {
                npcRoot = new GameObject("--- NPCS ---");
                Undo.RegisterCreatedObjectUndo(npcRoot, "Create NPCS Root");
            }

            var spawner = npcRoot.AddComponent<NpcSpawner>();
            var so = new SerializedObject(spawner);
            so.FindProperty("npcPrefab").objectReferenceValue = prefab;
            so.ApplyModifiedProperties();
            Selection.activeGameObject = npcRoot;
            Debug.Log("✓ NpcSpawner creado con NavMesh horneado.");
        }

        [MenuItem("Tools/FICCT/Full Rebuild (all)")]
        public static void FullRebuild()
        {
            BuildingBuilder.CleanAllMenu();
            BuildingBuilder.BuildBuilding();
            CreateNpcSystem();
            Debug.Log("✓ Full Rebuild: edificio + NavMesh + NPC system completos.");
        }

        static GameObject BuildPrefab()
        {
            int npcLayer = LayerMask.NameToLayer("NPC");
            if (npcLayer < 0) { Debug.LogError("Layer 'NPC' no existe."); return null; }

            if (!AssetDatabase.IsValidFolder("Assets/_FICCT/Prefabs"))
                AssetDatabase.CreateFolder("Assets/_FICCT", "Prefabs");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.6f, 0.6f, 0.6f);
                AssetDatabase.CreateAsset(mat, MatPath);
            }

            var root = new GameObject("Npc");
            root.layer = npcLayer;

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.3f; col.height = 1.8f; col.center = new Vector3(0f, 0.9f, 0f);

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;

            var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.3f; agent.height = 1.8f; agent.speed = 2f;
            agent.stoppingDistance = 0.5f; agent.angularSpeed = 360f; agent.acceleration = 8f;
            agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.baseOffset = 0f;

            AddPrim(root, npcLayer, PrimitiveType.Capsule, "Body",
                new Vector3(0f, 1.05f, 0f), new Vector3(0.35f, 0.35f, 0.35f), Quaternion.identity, mat);
            AddPrim(root, npcLayer, PrimitiveType.Sphere, "Head",
                new Vector3(0f, 1.55f, 0f), new Vector3(0.3f, 0.3f, 0.3f), Quaternion.identity, mat);
            AddPrim(root, npcLayer, PrimitiveType.Cylinder, "ArmL",
                new Vector3(-0.22f, 1.15f, 0f), new Vector3(0.08f, 0.25f, 0.08f), Quaternion.Euler(0f, 0f, 12f), mat);
            AddPrim(root, npcLayer, PrimitiveType.Cylinder, "ArmR",
                new Vector3(0.22f, 1.15f, 0f), new Vector3(0.08f, 0.25f, 0.08f), Quaternion.Euler(0f, 0f, -12f), mat);
            AddPrim(root, npcLayer, PrimitiveType.Cylinder, "LegL",
                new Vector3(-0.1f, 0.35f, 0f), new Vector3(0.1f, 0.35f, 0.1f), Quaternion.identity, mat);
            AddPrim(root, npcLayer, PrimitiveType.Cylinder, "LegR",
                new Vector3(0.1f, 0.35f, 0f), new Vector3(0.1f, 0.35f, 0.1f), Quaternion.identity, mat);

            root.AddComponent<NpcController>();
            root.AddComponent<NpcRoutine>();
            root.AddComponent<DisorientedBehaviour>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"Npc.prefab creado en {PrefabPath}");
            return prefab;
        }

        static void AddPrim(GameObject parent, int layer, PrimitiveType type, string name,
                            Vector3 localPos, Vector3 scale, Quaternion rot, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}