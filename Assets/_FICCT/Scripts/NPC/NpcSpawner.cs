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

        void Start() => SpawnAll();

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
            {
                Debug.LogWarning($"[NpcSpawner] Piso {floor}: sin RoomMarkers.");
                return;
            }

            float floorY = floor * 3.6f;

            for (int i = 0; i < count; i++)
            {
                var marker = list[Random.Range(0, list.Count)];
                Vector3 pos = marker.inside != null ? marker.inside.position : marker.transform.position;
                // pos esta a floor + 1 (Y del marker), SamplePosition busca NavMesh debajo

                if (NavMesh.SamplePosition(pos, out var hit, 1.5f, NavMesh.AllAreas))
                {
                    // Pies al piso. Si SamplePosition devolvio Y raro (por rampa), forzar floor.
                    Vector3 spawnPos = hit.position;
                    if (Mathf.Abs(spawnPos.y - floorY) > 0.5f) spawnPos.y = floorY;
                    else spawnPos.y = floorY;

                    var npc = Instantiate(npcPrefab, spawnPos, Quaternion.identity);
                    npc.name = $"NPC_{floor}_{i}";
                    npc.transform.SetParent(transform);

                    // Forzar Warp al NavMesh (por si el prefab no toca exactamente)
                    var agent = npc.GetComponent<NavMeshAgent>();
                    if (agent != null) agent.Warp(spawnPos);

                    ApplyRandomColor(npc);
                    _spawned.Add(npc);
                }
                else
                {
                    Debug.LogWarning($"[NpcSpawner] Piso {floor}: sin NavMesh cerca de {pos}. " +
                        "Verifica que Build NavMesh cubra los RoomMarkers.");
                }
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

        void OnDrawGizmosSelected()
        {
            var markers = Object.FindObjectsByType<RoomMarker>(FindObjectsSortMode.None);
            Gizmos.color = Color.cyan;
            foreach (var m in markers)
            {
                var pos = m.inside != null ? m.inside.position : m.transform.position;
                Gizmos.DrawWireSphere(pos, 0.4f);
            }
        }
    }
}