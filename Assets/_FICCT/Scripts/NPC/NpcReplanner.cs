using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.NPC
{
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
            // Esperar a que el carve del obstáculo se aplique
            yield return new WaitForSeconds(Random.Range(0.5f, 1.2f));

            if (!NavAgentUtil.IsReady(agent)) yield break;
            if (!(agent.hasPath || agent.pathPending)) yield break;

            Vector3 destination = agent.destination;

            // Intento 1: mismo destino original (por si el carve abrió un camino alterno)
            agent.ResetPath();
            agent.SetDestination(destination);
            yield return new WaitForSeconds(0.5f);

            if (!NavAgentUtil.IsReady(agent)) yield break;

            // Intento 2: si el path no se completó, apuntar al AssemblyPoint
            // (alcanzable vía escalera de emergencia exterior)
            if (agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                var ap = Object.FindAnyObjectByType<AssemblyPoint>();
                if (ap != null)
                {
                    agent.ResetPath();
                    yield return null;
                    agent.SetDestination(ap.transform.position);
                }
            }
        }
    }
}