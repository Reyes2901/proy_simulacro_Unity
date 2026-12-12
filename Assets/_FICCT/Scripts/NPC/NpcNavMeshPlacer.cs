using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace FICCT.NPC
{
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcNavMeshPlacer : MonoBehaviour
    {
        [Tooltip("Distancia máxima (m) para ajustar al NavMesh.")]
        [SerializeField] float maxSnapDistance = 3f;

        [Tooltip("Tiempo de reintento antes de destruir el NPC.")]
        [SerializeField] float retryDuration = 3f;

        public static int FailedCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => FailedCount = 0;

        void Awake()
        {
            // Deshabilitar comportamiento hasta estar sobre NavMesh
            ToggleBehavior(false);
        }

        void Start()
        {
            var agent = GetComponent<NavMeshAgent>();
            if (agent == null) return;

            if (TryPlaceNow(agent))
            {
                ToggleBehavior(true);
                return;
            }

            StartCoroutine(RetryPlace(agent));
        }

        bool TryPlaceNow(NavMeshAgent agent)
        {
            if (agent == null) return false;
            if (!agent.enabled) agent.enabled = true;
            if (agent.isOnNavMesh) return true;

            var filter = new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = NavMesh.AllAreas
            };

            Vector3 p = agent.transform.position;
            float[] radii = { 0.3f, 0.6f, 1.0f, 2.0f, maxSnapDistance };
            foreach (float r in radii)
            {
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, r, filter) && agent.Warp(hit.position))
                    return true;
            }
            return false;
        }

        IEnumerator RetryPlace(NavMeshAgent agent)
        {
            float t = 0f;
            while (t < retryDuration)
            {
                if (TryPlaceNow(agent))
                {
                    ToggleBehavior(true);
                    Debug.Log($"[NpcNavMeshPlacer] '{name}' colocado tras {t:0.0}s.");
                    yield break;
                }
                t += Time.deltaTime;
                yield return null;
            }

            FailedCount++;
            Debug.LogWarning($"[NpcNavMeshPlacer] '{name}' en {transform.position:F1} sin NavMesh. Destruyendo.");
            Destroy(gameObject);
        }

        void ToggleBehavior(bool enabled)
        {
            foreach (var mb in GetComponents<MonoBehaviour>())
            {
                if (mb == this) continue;
                if (mb is NpcNavMeshPlacer) continue;
                if (mb is NpcController || mb is NpcRoutine || mb is DisorientedBehaviour || mb is NpcReplanner)
                    mb.enabled = enabled;
            }
        }
    }
}