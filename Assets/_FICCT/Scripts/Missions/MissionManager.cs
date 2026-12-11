using System;
using System.Collections.Generic;
using UnityEngine;
using FICCT.Core;

namespace FICCT.Missions
{
    public enum MissionStatus { Pending, Completed, Failed }

    [Serializable]
    public class Mission
    {
        public string id;
        public string title;
        public MissionStatus status = MissionStatus.Pending;

        public Mission(string id, string title)
        {
            this.id = id;
            this.title = title;
        }
    }

    /// <summary>
    /// Lleva el estado de las misiones. Se alimenta solo de GameEvents (no depende de otras clases):
    ///  - "rescue": se completa al salvar requiredRescues personas (OnPersonSaved).
    ///  - "alarm":  la completa AlarmPullStation; falla si la alarma suena sola.
    ///  - "door":   la completa/falla CloseDoorMission.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        [SerializeField] int requiredRescues = 3;
        [SerializeField] bool showDebugOverlay = true;

        readonly List<Mission> missions = new List<Mission>();
        readonly HashSet<GameObject> saved = new HashSet<GameObject>();

        public IReadOnlyList<Mission> Missions => missions;
        public int SavedCount { get; private set; }
        public int TotalTrapped { get; private set; }
        public int RequiredRescues => requiredRescues;
        public event Action OnMissionsChanged;

        void Awake()
        {
            Instance = this;
            missions.Clear();
            missions.Add(new Mission("rescue", $"Rescatar {requiredRescues} personas atrapadas"));
            missions.Add(new Mission("alarm",  "Activar el pulsador de alarma"));
            missions.Add(new Mission("door",   "Cerrar la puerta del aula en llamas"));
        }

        void OnEnable()
        {
            GameEvents.OnPersonSaved      += HandlePersonSaved;
            GameEvents.OnMissionCompleted += HandleMissionCompleted;
            GameEvents.OnAlarmStarted     += HandleAlarmStarted;
        }

        void OnDisable()
        {
            GameEvents.OnPersonSaved      -= HandlePersonSaved;
            GameEvents.OnMissionCompleted -= HandleMissionCompleted;
            GameEvents.OnAlarmStarted     -= HandleAlarmStarted;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            TotalTrapped = FindObjectsByType<TrappedPerson>(FindObjectsSortMode.None).Length;
            OnMissionsChanged?.Invoke();
        }

        // =====================================================
        public MissionStatus GetStatus(string id)
        {
            var m = Find(id);
            return m != null ? m.status : MissionStatus.Pending;
        }

        /// <summary>Marca una misión como fallida (solo si seguía pendiente).</summary>
        public void Fail(string id)
        {
            var m = Find(id);
            if (m == null || m.status != MissionStatus.Pending) return;
            m.status = MissionStatus.Failed;
            Debug.Log($"[MissionManager] Misión fallida: {m.title}");
            OnMissionsChanged?.Invoke();
        }

        Mission Find(string id)
        {
            foreach (var m in missions) if (m.id == id) return m;
            return null;
        }

        // =====================================================
        void HandlePersonSaved(GameObject person)
        {
            if (person == null || !saved.Add(person)) return;
            SavedCount++;
            OnMissionsChanged?.Invoke();

            if (SavedCount >= requiredRescues && GetStatus("rescue") == MissionStatus.Pending)
                GameEvents.RaiseOnMissionCompleted("rescue");   // vuelve por HandleMissionCompleted
        }

        void HandleMissionCompleted(string id)
        {
            var m = Find(id);
            if (m == null || m.status != MissionStatus.Pending) return;
            m.status = MissionStatus.Completed;
            Debug.Log($"[MissionManager] Misión cumplida: {m.title}");
            OnMissionsChanged?.Invoke();
        }

        void HandleAlarmStarted()
        {
            var gm = GameManager.Instance;
            if (gm != null && !gm.AlarmWasManual) Fail("alarm");   // sonó sola: no se activó el pulsador
        }

        // HUD provisional (T9.1 lo reemplaza leyendo Missions/OnMissionsChanged)
        void OnGUI()
        {
            if (!showDebugOverlay) return;

            float y = 58f;
            GUI.Label(new Rect(10f, y, 460f, 24f), $"Salvados: {SavedCount}/{TotalTrapped}  (meta {requiredRescues})");
            foreach (var m in missions)
            {
                y += 20f;
                string mark = m.status == MissionStatus.Completed ? "[X]" : m.status == MissionStatus.Failed ? "[-]" : "[ ]";
                GUI.Label(new Rect(10f, y, 460f, 24f), $"{mark} {m.title}");
            }
        }
    }
}