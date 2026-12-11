using UnityEngine;
using UnityEngine.AI;

namespace FICCT.NPC
{
    /// <summary>
    /// Se ejecuta ANTES que NpcController/NpcRoutine (execution order -500).
    /// Garantiza que el agente esté sobre el NavMesh; si no lo logra, desactiva al NPC con un solo warning.
    /// Se agrega al prefab Npc con Tools > FICCT > Fix NavMesh.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcNavMeshPlacer : MonoBehaviour
    {
        [Tooltip("Distancia máxima (m) para ajustar al NavMesh. Debe ser < 3.6 para no saltar de piso.")]
        [SerializeField] float maxSnapDistance = 2f;

        public static int FailedCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => FailedCount = 0;

        void Start()
        {
            var agent = GetComponent<NavMeshAgent>();
            if (NavAgentUtil.TryPlace(agent, maxSnapDistance)) return;

            FailedCount++;
            Debug.LogWarning(
                $"[NpcNavMeshPlacer] '{name}' en {transform.position} no está sobre el NavMesh y se desactiva. " +
                "Ejecuta Tools > FICCT > Diagnose NavMesh.", this);

            agent.enabled = false;
            foreach (var mb in GetComponents<MonoBehaviour>())
                if (mb != this) mb.enabled = false;
        }
    }
}