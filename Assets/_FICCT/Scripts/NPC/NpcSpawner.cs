using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using FICCT.Building;

namespace FICCT.NPC
{
    public class NpcSpawner : MonoBehaviour
    {
        [Header("Prefab")]
        [SerializeField] GameObject npcPrefab;

        [Header("Perfiles")]
        [SerializeField] List<NpcProfile> profiles = new List<NpcProfile>();

        [Header("Distribucion por piso")]
        [SerializeField] int countPB = 3;
        [SerializeField] int countP1 = 5;
        [SerializeField] int countP2 = 5;
        [SerializeField] int countP3 = 5;
        [SerializeField] int countP4 = 8;

        [Header("Colores")]
        [SerializeField] List<Color> colors = new List<Color>
        {
            new Color(0.80f, 0.20f, 0.20f),
            new Color(0.20f, 0.60f, 0.20f),
            new Color(0.20f, 0.40f, 0.80f),
            new Color(0.80f, 0.80f, 0.20f),
            new Color(0.60f, 0.30f, 0.60f),
        };

        readonly List<GameObject> _spawned = new List<GameObject>();

        void Start()
        {
            var tri = NavMesh.CalculateTriangulation();
            int verts = (tri.vertices == null) ? 0 : tri.vertices.Length;
            Debug.Log($"[NpcSpawner] NavMesh: {verts} vértices triangulados.");

            if (verts < 3)
            {
                Debug.LogError("[NpcSpawner] ✗ NO hay NavMesh en la escena. " +
                    "Ejecuta: Tools > FICCT > Full Rebuild (all). NPCs NO serán spawneados.");
                return;
            }

            if (profiles.Count == 0)
            {
                var loaded = Resources.LoadAll<NpcProfile>("NpcProfiles");
                if (loaded != null) profiles.AddRange(loaded);
                if (profiles.Count == 0)
                    Debug.LogWarning("[NpcSpawner] No hay perfiles en Resources/NpcProfiles.");
            }

            SpawnAll();
        }

        [ContextMenu("Respawn")]
        public void SpawnAll()
        {
            foreach (var go in _spawned) if (go != null) Destroy(go);
            _spawned.Clear();
            if (npcPrefab == null) { Debug.LogError("[NpcSpawner] Falta npcPrefab."); return; }

            var markers = Object.FindObjectsByType<RoomMarker>(FindObjectsSortMode.None);
            var byFloor = new Dictionary<int, List<RoomMarker>>();
            foreach (var m in markers)
            {
                if (!byFloor.TryGetValue(m.floor, out var list)) { list = new List<RoomMarker>(); byFloor[m.floor] = list; }
                list.Add(m);
            }

            SpawnOnFloor(0, countPB, byFloor);
            SpawnOnFloor(1, countP1, byFloor);
            SpawnOnFloor(2, countP2, byFloor);
            SpawnOnFloor(3, countP3, byFloor);
            SpawnOnFloor(4, countP4, byFloor);

            Debug.Log($"[NpcSpawner] Total: {_spawned.Count} NPCs spawneados.");
            EnsureDisoriented(2);
        }

        void SpawnOnFloor(int floor, int count, Dictionary<int, List<RoomMarker>> byFloor)
        {
            if (!byFloor.TryGetValue(floor, out var list) || list.Count == 0)
            { Debug.LogWarning($"[NpcSpawner] Piso {floor}: sin RoomMarkers."); return; }

            var pool = new List<RoomMarker>(list);
            for (int i = pool.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }

            float floorY = floor * 3.6f;
            int spawned = 0;

            for (int i = 0; i < count; i++)
            {
                var marker = pool[i % pool.Count];
                Vector3 pos = marker.inside != null ? marker.inside.position : marker.transform.position;

                if (!TrySampleNavMesh(pos, floorY, out Vector3 spawnPos))
                {
                    Debug.LogWarning($"[NpcSpawner] Piso {floor}: saltando NPC (sin NavMesh cerca de X={pos.x:F1} Z={pos.z:F1}).");
                    continue;  // NO forzar
                }

                var npc = Instantiate(npcPrefab, spawnPos, Quaternion.identity);
                npc.name = $"NPC_{floor}_{i}";
                npc.transform.SetParent(transform);

                var agent = npc.GetComponent<NavMeshAgent>();
                if (agent != null) agent.Warp(spawnPos);

                var controller = npc.GetComponent<NpcController>();
                if (controller != null && profiles.Count > 0)
                    controller.AssignProfile(profiles[Random.Range(0, profiles.Count)]);

                ApplyRandomColor(npc);
                _spawned.Add(npc);
                spawned++;
            }
            Debug.Log($"[NpcSpawner] Piso {floor}: {spawned}/{count} spawneados.");
        }

        bool TrySampleNavMesh(Vector3 origin, float expectedY, out Vector3 result)
        {
            float[] yOffsets = { 0.1f, 0.5f, 1.0f, 2.0f };
            float[] radii    = { 1.5f, 2.5f, 4f, 6f };
            foreach (var yOff in yOffsets)
            {
                var probe = new Vector3(origin.x, expectedY + yOff, origin.z);
                foreach (var r in radii)
                {
                    if (NavMesh.SamplePosition(probe, out var hit, r, NavMesh.AllAreas)
                        && Mathf.Abs(hit.position.y - expectedY) <= 0.6f)
                    { result = hit.position; return true; }
                }
            }
            result = Vector3.zero;
            return false;
        }

        void EnsureDisoriented(int target)
        {
            if (profiles.Count == 0) return;
            var disorientedProfile = profiles.Find(p => p.startsDisoriented);
            if (disorientedProfile == null) return;
            int applied = 0;
            for (int attempts = 0; attempts < 30 && applied < target && _spawned.Count > 0; attempts++)
            {
                var npc = _spawned[Random.Range(0, _spawned.Count)];
                var ctrl = npc.GetComponent<NpcController>();
                if (ctrl == null || ctrl.Profile == disorientedProfile) continue;
                ctrl.AssignProfile(disorientedProfile);
                applied++;
            }
            Debug.Log($"[NpcSpawner] {applied} NPCs marcados como desorientados.");
        }

        void ApplyRandomColor(GameObject npc)
        {
            if (colors.Count == 0) return;
            var renderers = npc.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var mat = new Material(renderers[0].sharedMaterial);
            var c = colors[Random.Range(0, colors.Count)];
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            mat.color = c;
            foreach (var r in renderers) r.sharedMaterial = mat;
        }
    }
}