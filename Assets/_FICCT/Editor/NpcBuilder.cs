using UnityEngine;
using UnityEditor;
using FICCT.NPC;

namespace FICCT.EditorTools
{
    public static class NpcBuilder
    {
        const string PrefabPath = "Assets/_FICCT/Prefabs/Npc.prefab";
        const string MatPath    = "Assets/_FICCT/Materials/FICCT_NpcBase.mat";

        [MenuItem("Tools/FICCT/Create Npc System")]
        public static void CreateNpcSystem()
        {
            // Borrar prefab viejo si existe
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (old != null) AssetDatabase.DeleteAsset(PrefabPath);

            var prefab = BuildPrefab();
            if (prefab == null) return;

            var existingSpawner = Object.FindAnyObjectByType<NpcSpawner>();
            if (existingSpawner != null)
            {
                Debug.LogWarning($"Ya existe NpcSpawner en '{existingSpawner.gameObject.name}'.");
                Selection.activeGameObject = existingSpawner.gameObject;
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
            Debug.Log("NpcSpawner agregado a '--- NPCS ---' con prefab humanoid.");
        }

        static GameObject BuildPrefab()
        {
            int npcLayer = LayerMask.NameToLayer("NPC");
            if (npcLayer < 0) { Debug.LogError("Layer 'NPC' no existe (slot 10)."); return null; }

            if (!AssetDatabase.IsValidFolder("Assets/_FICCT/Prefabs"))
                AssetDatabase.CreateFolder("Assets/_FICCT", "Prefabs");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.6f, 0.6f, 0.6f);
                AssetDatabase.CreateAsset(mat, MatPath);
            }

            // ---- Root (pies a Y=0) ----
            var root = new GameObject("Npc");
            root.layer = npcLayer;
            root.transform.position = Vector3.zero;

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.3f;
            col.height = 1.8f;
            col.center = new Vector3(0f, 0.9f, 0f);

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.speed = 2f;
            agent.stoppingDistance = 0.5f;
            agent.angularSpeed = 360f;
            agent.acceleration = 8f;
            agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.baseOffset = 0f;

            // ---- Body (capsule center en 1.05, 0.7m de alto) ----
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.layer = npcLayer;
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            body.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = mat;

            // ---- Head (sphere center en 1.55) ----
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.layer = npcLayer;
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            head.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.GetComponent<Renderer>().sharedMaterial = mat;

            // ---- Brazos (2 cylindros, center en 1.15) ----
            for (int i = 0; i < 2; i++)
            {
                var arm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                arm.name = i == 0 ? "ArmL" : "ArmR";
                arm.layer = npcLayer;
                arm.transform.SetParent(root.transform, false);
                float sign = i == 0 ? -1f : 1f;
                arm.transform.localPosition = new Vector3(0.22f * sign, 1.15f, 0f);
                arm.transform.localScale = new Vector3(0.08f, 0.25f, 0.08f);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, sign * -12f);
                Object.DestroyImmediate(arm.GetComponent<Collider>());
                arm.GetComponent<Renderer>().sharedMaterial = mat;
            }

            // ---- Piernas (2 cylindros, center en 0.35) ----
            for (int i = 0; i < 2; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = i == 0 ? "LegL" : "LegR";
                leg.layer = npcLayer;
                leg.transform.SetParent(root.transform, false);
                float sign = i == 0 ? -1f : 1f;
                leg.transform.localPosition = new Vector3(0.1f * sign, 0.35f, 0f);
                leg.transform.localScale = new Vector3(0.1f, 0.35f, 0.1f);
                Object.DestroyImmediate(leg.GetComponent<Collider>());
                leg.GetComponent<Renderer>().sharedMaterial = mat;
            }

            // ---- NpcController ----
            root.AddComponent<NpcController>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"Npc.prefab humanoid creado en {PrefabPath}");
            return prefab;
        }
    }
}