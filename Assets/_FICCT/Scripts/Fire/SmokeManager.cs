using System.Collections.Generic;
using UnityEngine;
using FICCT.Core;

namespace FICCT.Fire
{
    /// <summary>
    /// Crea un SmokeZone por cada fuego. El humo empieza con la alarma (antes no hay humo).
    /// </summary>
    public class SmokeManager : MonoBehaviour
    {
        [SerializeField] GameObject smokeZonePrefab;
        [SerializeField] FireSpreadManager spread;

        readonly Dictionary<FireSource, SmokeZone> zones = new Dictionary<FireSource, SmokeZone>();
        bool alarmActive;
        Transform zonesRoot;

        void Awake()
        {
            var gameplay = GameObject.Find("--- GAMEPLAY ---");
            var root = gameplay != null ? gameplay.transform.Find("SmokeZones") : null;
            zonesRoot = root != null ? root : transform;
        }

        void OnEnable() => GameEvents.OnAlarmStarted += HandleAlarm;

        void OnDisable()
        {
            GameEvents.OnAlarmStarted -= HandleAlarm;
            if (spread != null) spread.OnFireSpawned -= HandleFireSpawned;
        }

        void Start()
        {
            if (spread == null) spread = FindAnyObjectByType<FireSpreadManager>();
            if (spread != null) spread.OnFireSpawned += HandleFireSpawned;
        }

        void HandleAlarm()
        {
            alarmActive = true;
            foreach (var fire in FireSource.Active.ToArray()) CreateZone(fire);
        }

        void HandleFireSpawned(FireSource fire)
        {
            if (alarmActive) CreateZone(fire);
        }

        void CreateZone(FireSource fire)
        {
            if (fire == null || zones.ContainsKey(fire)) return;
            if (smokeZonePrefab == null)
            {
                Debug.LogError("[SmokeManager] Falta smokeZonePrefab. Ejecuta Tools > FICCT > Create Smoke System (T5.2).");
                return;
            }

            var go = Instantiate(smokeZonePrefab, fire.transform.position, Quaternion.identity, zonesRoot);
            go.name = $"SmokeZone_{zones.Count}";
            var zone = go.GetComponent<SmokeZone>();
            if (zone == null) return;

            zone.Initialize(fire);
            zones[fire] = zone;
        }
    }
}