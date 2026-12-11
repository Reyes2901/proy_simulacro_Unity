using UnityEngine;

namespace FICCT.Building
{
    public class RoomMarker : MonoBehaviour
    {
        [Header("Identificacion")]
        public int floor;
        public string roomId;
        public RoomType roomType;

        [Header("Puntos")]
        public Transform door;
        public Transform inside;

        [Tooltip("Contador de NPCs dentro (lo usa NpcRoutine). No editar a mano.")]
        public int occupied;
    }

    public enum RoomType { Aula, Lab, Oficina, Auditorio, Bano, Biblioteca, Atencion, Hall, Escalera }
}