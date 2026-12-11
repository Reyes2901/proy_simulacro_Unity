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
            // Carga automatica de perfiles si no estan asignados
            if (profiles.Count == 0)
            {
                var loaded = Resources.LoadAll<NpcProfile>("NpcProfiles");
                if (loaded != null) profiles.AddRange(loaded);
                if (profiles.Count == 0)
                    Debug.LogWarning("[NpcSpawner] No se encontraron perfiles en Resources/NpcProfiles. Usa Tools > FICCT > Create Npc Profiles.");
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
            Debug.Log($"[NpcSpawner] {_spawned.Count} NPCs spawneados (total esperado 26).");
        }

        void SpawnOnFloor(int floor, int count, Dictionary<int, List<RoomMarker>> byFloor)
        {
            if (!byFloor.TryGetValue(floor, out var list) || list.Count == 0)
            { Debug.LogWarning($"[NpcSpawner] Piso {floor}: sin RoomMarkers."); return; }

            // Shuffle para no concentrar en el mismo room
            var pool = new List<RoomMarker>(list);
            for (int i = pool.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }

            float floorY = floor * 3.6f;
            for (int i = 0; i < count; i++)
            {
                var marker = pool[i % pool.Count];
                Vector3 pos = marker.inside != null ? marker.inside.position : marker.transform.position;

                if (NavMesh.SamplePosition(pos, out var hit, 1.5f, NavMesh.AllAreas))
                {
                    Vector3 spawnPos = hit.position;
                    spawnPos.y = floorY;
                    var npc = Instantiate(npcPrefab, spawnPos, Quaternion.identity);
                    npc.name = $"NPC_{floor}_{i}";
                    npc.transform.SetParent(transform);

                    var agent = npc.GetComponent<NavMeshAgent>();
                    if (agent != null) agent.Warp(spawnPos);

                    // Perfil aleatorio
                    var controller = npc.GetComponent<NpcController>();
                    if (controller != null && profiles.Count > 0)
                    {
                        var prof = profiles[Random.Range(0, profiles.Count)];
                        controller.AssignProfile(prof);
                    }

                    ApplyRandomColor(npc);
                    _spawned.Add(npc);
                }
                else Debug.LogWarning($"[NpcSpawner] Piso {floor}: sin NavMesh cerca de {pos}.");
            }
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