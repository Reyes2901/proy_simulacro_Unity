using UnityEngine;
using UnityEngine.AI;

namespace FICCT.NPC
{
    /// <summary>
    /// Helpers para usar un NavMeshAgent sin spamear errores cuando todavía no está sobre el NavMesh.
    /// Úsalos en cualquier script nuevo (Fase 5+). Los scripts viejos siguen igual.
    /// </summary>
    public static class NavAgentUtil
    {
        public static bool IsReady(NavMeshAgent agent) =>
            agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;

        /// <summary>Si el agente no está en el NavMesh, lo coloca en el punto más cercano (radios crecientes).</summary>
        public static bool TryPlace(NavMeshAgent agent, float maxDistance = 2f)
        {
            if (agent == null || !agent.isActiveAndEnabled) return false;
            if (agent.isOnNavMesh) return true;

            var filter = new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };

            Vector3 p = agent.transform.position;
            float[] radii = { 0.5f, 1f, maxDistance };
            foreach (float r in radii)
            {
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, r, filter) && agent.Warp(hit.position))
                    return true;
            }
            return false;
        }

        public static bool SafeSetDestination(NavMeshAgent agent, Vector3 destination)
        {
            if (!IsReady(agent)) return false;
            return agent.SetDestination(destination);
        }

        public static void SafeStop(NavMeshAgent agent, bool stop)
        {
            if (IsReady(agent)) agent.isStopped = stop;
        }

        public static void SafeResetPath(NavMeshAgent agent)
        {
            if (IsReady(agent)) agent.ResetPath();
        }

        public static bool HasArrived(NavMeshAgent agent, float tolerance = 0.4f)
        {
            if (!IsReady(agent) || agent.pathPending) return false;
            return agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, tolerance);
        }
    }
}