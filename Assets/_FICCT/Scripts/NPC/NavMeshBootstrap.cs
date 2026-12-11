using UnityEngine;
using UnityEngine.AI;

namespace FICCT.NPC
{
    // Verifica al iniciar que el NavMesh conecta todos los pisos con el punto de encuentro.
    // Lo agrega NavMeshSetup.cs al mismo GameObject que el NavMeshSurface.
    public class NavMeshBootstrap : MonoBehaviour
    {
        [Header("Puntos de prueba")]
        [SerializeField] Vector3 p4TestPoint = new Vector3(20f, 14.4f, 10f);
        [SerializeField] Vector3 p2TestPoint = new Vector3(20f, 7.2f, 10f);
        [SerializeField] Vector3 pbTestPoint = new Vector3(20f, 0.1f, 10f);
        [SerializeField] Vector3 assemblyTestPoint = new Vector3(32.5f, 0.1f, -15f);

        void Start()
        {
            VerifyPath("PB Hall → AssemblyPoint",  pbTestPoint,       assemblyTestPoint);
            VerifyPath("P2 pasillo → AssemblyPoint", p2TestPoint,    assemblyTestPoint);
            VerifyPath("P4 pasillo → AssemblyPoint", p4TestPoint,    assemblyTestPoint);
        }

        void VerifyPath(string label, Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var fromHit, 3f, NavMesh.AllAreas))
            {
                Debug.LogError($"[NavMesh] {label}: no hay NavMesh cerca del origen {from}");
                return;
            }
            if (!NavMesh.SamplePosition(to, out var toHit, 3f, NavMesh.AllAreas))
            {
                Debug.LogError($"[NavMesh] {label}: no hay NavMesh cerca del destino {to}");
                return;
            }

            var path = new NavMeshPath();
            bool ok = NavMesh.CalculatePath(fromHit.position, toHit.position, NavMesh.AllAreas, path);

            if (ok && path.status == NavMeshPathStatus.PathComplete)
            {
                float length = 0f;
                for (int i = 1; i < path.corners.Length; i++)
                    length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                Debug.Log($"[NavMesh] {label}: OK ({path.corners.Length} corners, {length:F1}m)");
            }
            else
            {
                Debug.LogError($"[NavMesh] {label}: FALLO (status={path.status}). " +
                               "Revisa el hueco de escalera (X 16-24, Z 11.75-20) y las rampas.");
            }
        }
    }
}