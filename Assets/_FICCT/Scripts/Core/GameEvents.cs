using System;
using UnityEngine;

namespace FICCT.Core
{
    // Bus de eventos estático. Todos los sistemas se comunican por aquí.
    public static class GameEvents
    {
        public static event Action OnAlarmStarted;
        public static event Action<Transform> OnRouteBlocked;
        public static event Action<GameObject> OnPersonSaved;
        public static event Action<string> OnMissionCompleted;
        public static event Action OnPlayerDied;
        public static event Action<EvacResult> OnSimulationEnded;
        public static event Action<EmergencyState> OnEmergencyStateChanged;

        public static void RaiseOnAlarmStarted() => OnAlarmStarted?.Invoke();
        public static void RaiseOnRouteBlocked(Transform t) => OnRouteBlocked?.Invoke(t);
        public static void RaiseOnPersonSaved(GameObject go) => OnPersonSaved?.Invoke(go);
        public static void RaiseOnMissionCompleted(string id) => OnMissionCompleted?.Invoke(id);
        public static void RaiseOnPlayerDied() => OnPlayerDied?.Invoke();
        public static void RaiseOnSimulationEnded(EvacResult r) => OnSimulationEnded?.Invoke(r);
        public static void RaiseOnEmergencyStateChanged(EmergencyState s) => OnEmergencyStateChanged?.Invoke(s);

        // Se llama al reiniciar la escena para no dejar suscriptores colgados.
        public static void ResetAll()
        {
            OnAlarmStarted = null;
            OnRouteBlocked = null;
            OnPersonSaved = null;
            OnMissionCompleted = null;
            OnPlayerDied = null;
            OnSimulationEnded = null;
            OnEmergencyStateChanged = null;
        }
    }
}