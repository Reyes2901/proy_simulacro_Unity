using UnityEngine;
using FICCT.Core;

namespace FICCT.Building
{
    public enum ExitType { Main, Emergency }

    public class ExitPoint : MonoBehaviour
    {
        public ExitType type = ExitType.Main;

        [Tooltip("Hacia donde aparece el jugador al salir (patio).")]
        public Transform outsidePoint;

        public EmergencyState state = EmergencyState.Normal;
    }
}