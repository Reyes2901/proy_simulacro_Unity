using UnityEngine;

namespace FICCT.Building
{
    // Marcador de escalera. Consumido por T7.1 para forzar waypoints de evacuacion
    // cuando la salida principal quede bloqueada.
    public class StairCore : MonoBehaviour
    {
        [Tooltip("True = escalera de emergencia (este). False = escalera principal (nucleo).")]
        public bool isEmergency;

        [Tooltip("Puntos inferiores por piso (indice 0 = PB).")]
        public Vector3[] bottom;

        [Tooltip("Puntos superiores por piso (indice 0 = PB).")]
        public Vector3[] top;
    }
}