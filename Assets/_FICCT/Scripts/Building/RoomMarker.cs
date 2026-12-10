using UnityEngine;

namespace FICCT.Building
{
    // Punto de referencia de un ambiente. Lo consume T3.3 (rutinas de NPC).
    public class RoomMarker : MonoBehaviour
    {
        [Header("Identificacion")]
        public int floor;
        public string roomId;
        public RoomType roomType;

        [Header("Puntos")]
        [Tooltip("Punto en el pasillo, frente a la puerta (donde el NPC espera para entrar).")]
        public Transform door;

        [Tooltip("Centro del ambiente, a 1 m sobre el piso (destino final del NPC).")]
        public Transform inside;
    }

    public enum RoomType
    {
        Aula, Lab, Oficina, Auditorio, Bano, Biblioteca, Atencion, Hall, Escalera
    }
}