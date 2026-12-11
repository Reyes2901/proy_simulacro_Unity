using UnityEngine;

namespace FICCT.Fire
{
    /// <summary>Punto donde el fuego puede aparecer al propagarse. Se coloca desde el builder.</summary>
    public class FireSpreadNode : MonoBehaviour
    {
        [Tooltip("Piso del nodo: 0=PB ... 4=P4.")]
        public int floor;
        [Tooltip("Segundos mínimos de alarma antes de que este nodo pueda prenderse.")]
        public float minAlarmSeconds;
        [HideInInspector] public bool reached;

        void OnDrawGizmos()
        {
            Gizmos.color = reached ? Color.red : new Color(1f, 0.5f, 0f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.3f, 0.4f);
        }
    }
}