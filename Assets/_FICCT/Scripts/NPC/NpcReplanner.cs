using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.NPC
{
    /// <summary>
    /// Va en el prefab Npc (no edita NpcController). Cuando se bloquea una ruta, los NPC en movimiento
    /// vuelven a pedir camino a su mismo destino (tras un pequeño retardo para que el carve se aplique).
    /// Si no hay camino completo, apuntan al AssemblyPoint.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcReplanner : MonoBehaviour
    {
        NavMeshAgent agent;

        void Awake() => agent = GetComponent<NavMeshAgent>();

        void OnEnable()  => GameEvents.OnRouteBlocked += HandleBlocked;
        void OnDisable() => GameEvents.OnRouteBlocked -= HandleBlocked;

        void HandleBlocked(Transform blocker)
        {
            if (isActiveAndEnabled) StartCoroutine(Replan());
        }

        IEnumerator Replan()
        {
            // Retardo aleatorio: evita que 20 agentes recalculen en el mismo frame y deja aplicar el carve.
            yield return new WaitForSeconds(Random.Range(0.3f, 1.0f));

            if (!NavAgentUtil.IsReady(agent)) yield break;
            if (agent.isStopped || !(agent.hasPath || agent.pathPending)) yield break;   // quieto / no va a ningún lado

            Vector3 destination = agent.destination;
            agent.ResetPath();
            agent.SetDestination(destination);

            yield return new WaitForSeconds(0.4f);
            if (!NavAgentUtil.IsReady(agent)) yield break;

            if (agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                var ap = FindAnyObjectByType<AssemblyPoint>();
                if (ap != null) agent.SetDestination(ap.transform.position);
            }
        }
    }
}