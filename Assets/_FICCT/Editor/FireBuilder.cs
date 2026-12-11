using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using FICCT.Core;
using FICCT.Fire;

namespace FICCT.EditorTools
{
    public static class FireBuilder
    {
        const string PrefabPath = "Assets/_FICCT/Prefabs/Fire.prefab";

        // ASUNCION: coordenadas según BuildingLayout (aulas X 24-56, pasillo Z 8.25-11.75).
        // (piso, x, z, minAlarmSeconds)
        static readonly (int floor, float x, float z, float minAlarm)[] Nodes =
        {
            (2, 36f, 10f,  0f),    // pasillo frente al aula del foco
            (2, 28f, 10f, 10f),
            (2, 44f, 10f, 15f),
            (2, 28f,  4f, 20f),    // Aula_2_S1
            (2, 44f,  4f, 25f),    // Aula_2_S3
            (2, 22f, 10f, 20f),    // hall del núcleo (junto a la escalera)
            (2, 36f, 16f, 30f),    // Aula_2_N2
            (2, 52f, 10f, 35f),
            (2, 28f, 16f, 40f),    // Aula_2_N1
            (1, 36f, 10f, 40f),    // piso 1
            (1, 22f, 10f, 50f),
            (0, 36f, 10f, 60f),    // planta baja
            (3, 36f, 10f, 60f),    // piso 3 (solo tras 60 s de alarma)
            (3, 22f, 10f, 70f),
        };

        [MenuItem("Tools/FICCT/Create Fire System (T5.1)")]
        public static void CreateFireSystem()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            var prefab = CreateFirePrefab();
            var gameplay = FxAssetUtil.GetOrCreateRoot("--- GAMEPLAY ---");
            var managers = FxAssetUtil.GetOrCreateRoot("--- MANAGERS ---");

            // ---------- Nodos ----------
            var nodesRoot = FxAssetUtil.RecreateChild(gameplay.transform, "FireNodes");
            foreach (var n in Nodes)
            {
                var go = new GameObject($"FireNode_P{n.floor}_X{(int)n.x}_Z{(int)n.z}");
                go.transform.SetParent(nodesRoot, false);
                go.transform.position = SnapToFloor(n.floor, n.x, n.z);
                var node = go.AddComponent<FireSpreadNode>();
                node.floor = n.floor;
                node.minAlarmSeconds = n.minAlarm;
            }

            // ---------- Foco inicial (Aula_2_S2) ----------
            var firesRoot = FxAssetUtil.RecreateChild(gameplay.transform, "Fires");
            var initialGO = (GameObject)PrefabUtility.InstantiatePrefab(prefab, firesRoot);
            initialGO.name = "Fire_Initial";
            initialGO.transform.position = SnapToFloor(2, 36f, 4f);
            var initialFire = initialGO.GetComponent<FireSource>();
            FxAssetUtil.SetFloat(initialFire, "intensity", 0.12f);   // pequeño al inicio; grande poco después de la alarma

            // ---------- Manager ----------
            var old = managers.transform.Find("FireSpreadManager");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var mgrGO = new GameObject("FireSpreadManager");
            Undo.RegisterCreatedObjectUndo(mgrGO, "Create FireSpreadManager");
            mgrGO.transform.SetParent(managers.transform, false);
            var mgr = mgrGO.AddComponent<FireSpreadManager>();
            FxAssetUtil.SetRef(mgr, "initialFire", initialFire);
            FxAssetUtil.SetRef(mgr, "firePrefab", prefab);

            Selection.activeGameObject = initialGO;
            Debug.Log($"Fire System creado: Fire.prefab, foco inicial en Aula_2_S2, {Nodes.Length} nodos y FireSpreadManager.");
        }

        // =====================================================
        static Vector3 SnapToFloor(int floor, float x, float z)
        {
            var p = new Vector3(x, GameConstants.FloorY(floor) + 0.05f, z);
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) return hit.position;
            return p;
        }

        static GameObject CreateFirePrefab()
        {
            FxAssetUtil.EnsureFolder("Assets/_FICCT", "Prefabs");

            var matFire = FxAssetUtil.GetOrCreateParticleMaterial("FICCT_Fire", additive: true);

            var root = new GameObject("Fire");
            root.layer = FxAssetUtil.LayerOrDefault("Fire");

            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.2f;
            trigger.center = new Vector3(0f, 0.6f, 0f);

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var ps = visual.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            FxFactory.ConfigureFlames(ps, matFire);

            var lightGO = new GameObject("FireLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 1f, 0f);
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.2f);
            light.range = 5f;
            light.intensity = 2.5f;
            light.shadows = LightShadows.None;

            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = true;
            audio.loop = true;
            audio.spatialBlend = 1f;
            audio.minDistance = 2f;
            audio.maxDistance = 14f;
            audio.volume = 0.3f;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Fuego.wav");   // clip de la clase anterior
            if (clip != null) audio.clip = clip;

            var fs = root.AddComponent<FireSource>();
            FxAssetUtil.SetRef(fs, "visual", visual.transform);
            FxAssetUtil.SetRef(fs, "flames", ps);
            FxAssetUtil.SetRef(fs, "fireLight", light);
            FxAssetUtil.SetRef(fs, "trigger", trigger);
            FxAssetUtil.SetRef(fs, "fireAudio", audio);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }
    }
}