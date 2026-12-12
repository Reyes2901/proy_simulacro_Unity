using UnityEngine;
using FICCT.Core;
using FICCT.Building;
using FICCT.Fire;

namespace FICCT.Missions
{
    /// <summary>
    /// Misión "cerrar la puerta del aula en llamas": hay que cerrarla dentro de los primeros
    /// windowSeconds de alarma. Mientras esté cerrada, el humo cercano crece al smokeSlowdown (30%).
    /// Lee Door.IsOpen por polling (no depende de eventos de Door).
    /// </summary>
    public class CloseDoorMission : MonoBehaviour
    {
        [SerializeField] Door door;
        [SerializeField] float windowSeconds = 60f;
        [Range(0.05f, 1f)] [SerializeField] float smokeSlowdown = 0.3f;
        [SerializeField] float smokeRadius = 7f;

        bool done;
        bool failed;
        float alarmStart = -1f;
        float nextCheck;
        float nextSmoke;

        void Update()
        {
            if (door == null || Time.time < nextCheck) return;
            nextCheck = Time.time + 0.2f;

            var gm = GameManager.Instance;
            if (gm == null || (gm.State != GameState.Normal && gm.State != GameState.Alarm)) return;

            if (gm.State == GameState.Alarm && alarmStart < 0f) alarmStart = Time.time;

            bool closed = !door.IsOpen;
            bool inWindow = alarmStart < 0f || Time.time - alarmStart <= windowSeconds;

            if (!done && !failed && closed && inWindow)
            {
                done = true;
                Debug.Log("[CloseDoorMission] Puerta cerrada a tiempo.");
                GameEvents.RaiseOnMissionCompleted("door");
            }
            else if (!done && !failed && alarmStart >= 0f && !inWindow)
            {
                failed = true;
                if (MissionManager.Instance != null) MissionManager.Instance.Fail("door");
            }

            if (Time.time >= nextSmoke)
            {
                nextSmoke = Time.time + 1f;
                ApplySmokeSlowdown(closed ? smokeSlowdown : 1f);
            }
        }

        void ApplySmokeSlowdown(float multiplier)
        {
            foreach (var zone in FindObjectsByType<SmokeZone>(FindObjectsSortMode.None))
            {
                if (zone == null || !zone.gameObject.activeInHierarchy) continue;
                if (Vector3.Distance(zone.transform.position, door.transform.position) <= smokeRadius)
                    zone.GrowthMultiplier = multiplier;
            }
        }
    }
}