using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using FICCT.Player;

namespace FICCT.Core
{
    /// <summary>
    /// Director del simulacro.
    /// Flujo: Briefing (ENTER) -> Normal (preAlarmTime) -> Alarm -> Ended.
    /// Singleton simple (sin DontDestroyOnLoad): vive en "--- MANAGERS ---".
    /// </summary>
    [DisallowMultipleComponent]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Tiempos")]
        [Tooltip("Segundos en estado Normal antes de que suene la alarma automática.")]
        [SerializeField] float preAlarmTime = 25f;
        [Tooltip("Tiempo máximo del simulacro, contado desde que empieza el estado Normal.")]
        [SerializeField] float timeLimit = 240f;

        [Header("Condiciones de éxito")]
        [Tooltip("Fracción mínima de NPC evacuados para considerar éxito.")]
        [Range(0f, 1f)] [SerializeField] float minEvacuatedFraction = 0.7f;
        [Tooltip("Personas atrapadas que hay que rescatar. 0 = no se exige (subir a 3 cuando exista T6.1).")]
        [SerializeField] int minRescuesForSuccess = 0;
        [Tooltip("Total de personas rescatables (para mostrar x/y en resultados).")]
        [SerializeField] int totalRescuables = 4;
        [Tooltip("Total de misiones del simulacro (para mostrar x/y en resultados).")]
        [SerializeField] int missionsTotal = 2;

        [Header("Opciones")]
        [Tooltip("Permite reiniciar con R en estado Ended. Desactivar cuando exista ResultsScreen (T6.3).")]
        [SerializeField] bool skipBriefing = true;
        [SerializeField] bool allowRestartKey = true;
        [SerializeField] bool showDebugOverlay = true;

        [Header("Referencias (se autodetectan si están vacías)")]
        [SerializeField] FirstPersonController player;
        [SerializeField] EvacuationTracker tracker;

        // ---------------- Estado público ----------------
        public GameState State { get; private set; } = GameState.Briefing;
        /// <summary>Segundos desde que empezó el estado Normal (se congela en Ended).</summary>
        public float ElapsedTime { get; private set; }
        /// <summary>Segundos desde que sonó la alarma (0 si aún no suena).</summary>
        public float AlarmElapsedTime => alarmStarted ? ElapsedTime - alarmStartTime : 0f;
        public float TimeLimit => timeLimit;
        public float PreAlarmTime => preAlarmTime;
        public bool IsAlarmActive => State == GameState.Alarm;
        /// <summary>True si la alarma la activó el jugador (pulsador, T6.2).</summary>
        public bool AlarmWasManual { get; private set; }
        public bool PlayerAtAssemblyPoint { get; private set; }
        public bool PlayerDead { get; private set; }
        public int MissionsDone { get; private set; }

        public event Action<GameState> OnStateChanged;

        // ---------------- Internos ----------------
        bool alarmStarted;
        float alarmStartTime;
        readonly HashSet<string> completedMissions = new HashSet<string>();

        // =====================================================
        //  Ciclo de vida
        // =====================================================
        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;

            if (player == null)  player  = FindAnyObjectByType<FirstPersonController>();
            if (tracker == null) tracker = FindAnyObjectByType<EvacuationTracker>();
        }

        void OnEnable()
        {
            GameEvents.OnPlayerDied       += HandlePlayerDied;
            GameEvents.OnMissionCompleted += HandleMissionCompleted;
        }

        void OnDisable()
        {
            GameEvents.OnPlayerDied       -= HandlePlayerDied;
            GameEvents.OnMissionCompleted -= HandleMissionCompleted;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (skipBriefing)
            {
                StartSimulation();
                Debug.Log("[GameManager] Briefing saltado — estado: Normal, input activo.");
            }
            else
            {
                SetPlayerInput(false);
                Debug.Log("[GameManager] Briefing activo. Presiona ENTER.");
            }
        }

        void Update()
        {
            switch (State)
            {
                case GameState.Briefing:
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                        StartSimulation();
                    break;

                case GameState.Normal:
                    ElapsedTime += Time.deltaTime;
                    if (ElapsedTime >= preAlarmTime) StartAlarm(false);
                    break;

                case GameState.Alarm:
                    ElapsedTime += Time.deltaTime;
                    if (ElapsedTime >= timeLimit) EndSimulation("Se agotó el tiempo");
                    break;

                case GameState.Ended:
                    if (allowRestartKey && Input.GetKeyDown(KeyCode.R)) RestartScene();
                    break;
            }
        }

        // =====================================================
        //  API pública
        // =====================================================

        /// <summary>Briefing -> Normal. Libera al jugador y arranca el cronómetro.</summary>
        public void StartSimulation()
        {
            if (State != GameState.Briefing) return;

            ElapsedTime = 0f;
            SetState(GameState.Normal);
            SetPlayerInput(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        /// <summary>
        /// Normal -> Alarm. Lo llama el temporizador (manual=false) o el pulsador de T6.2 (manual=true).
        /// </summary>
        public void StartAlarm(bool manual = false)
        {
            if (State != GameState.Normal) return;

            AlarmWasManual = manual;
            alarmStarted = true;
            alarmStartTime = ElapsedTime;
            SetState(GameState.Alarm);
            GameEvents.RaiseOnAlarmStarted();
            Debug.Log($"[GameManager] ¡ALARMA! (manual={manual}) en t={ElapsedTime:0.0}s");
        }

        /// <summary>El EvacuationTracker avisa que el jugador pisó el punto de encuentro con la alarma activa.</summary>
        public void NotifyPlayerAtAssemblyPoint()
        {
            if (State == GameState.Alarm) PlayerAtAssemblyPoint = true;
        }

        /// <summary>
        /// Intenta cerrar el simulacro evaluando éxito/fracaso. Solo si la alarma está activa
        /// y el jugador ya llegó al punto de encuentro. Devuelve true si cerró.
        /// </summary>
        public bool TryEndSimulation()
        {
            if (State != GameState.Alarm || !PlayerAtAssemblyPoint) return false;
            EndSimulation(null);
            return true;
        }

        /// <summary>
        /// Cierra el simulacro. Con failReason != null es un fracaso forzado (muerte, tiempo).
        /// Con null evalúa las condiciones de éxito.
        /// </summary>
        public void EndSimulation(string failReason = null)
        {
            if (State == GameState.Ended) return;

            int evacuated = tracker != null ? tracker.Evacuated : 0;
            int totalNpc  = tracker != null ? tracker.TotalNpc  : 0;
            int saved     = tracker != null ? tracker.SavedByPlayer : 0;
            float fraction = totalNpc > 0 ? (float)evacuated / totalNpc : 1f;

            bool success;
            string reason;

            if (!string.IsNullOrEmpty(failReason))
            {
                success = false; reason = failReason;
            }
            else if (PlayerDead)
            {
                success = false; reason = "Moriste";
            }
            else if (!PlayerAtAssemblyPoint)
            {
                success = false; reason = "No llegaste al punto de encuentro";
            }
            else if (fraction < minEvacuatedFraction)
            {
                success = false;
                reason = $"Solo evacuó el {Mathf.RoundToInt(fraction * 100f)}% de las personas";
            }
            else if (saved < minRescuesForSuccess)
            {
                success = false;
                reason = $"Faltó rescatar personas ({saved}/{minRescuesForSuccess})";
            }
            else
            {
                success = true; reason = "¡Evacuación exitosa!";
            }

            var result = new EvacResult
            {
                time          = alarmStarted ? ElapsedTime - alarmStartTime : ElapsedTime,
                saved         = saved,
                totalToSave   = totalRescuables,
                missionsDone  = MissionsDone,
                missionsTotal = missionsTotal,
                success       = success,
                reason        = reason
            };

            SetState(GameState.Ended);
            SetPlayerInput(false);
            Debug.Log($"[GameManager] FIN -> {(success ? "ÉXITO" : "FRACASO")} | {reason} | " +
                      $"tiempo={result.time:0.0}s evacuados={evacuated}/{totalNpc} salvados={saved}/{totalRescuables} " +
                      $"misiones={MissionsDone}/{missionsTotal}");
            GameEvents.RaiseOnSimulationEnded(result);
        }

        /// <summary>Limpia eventos estáticos y recarga la escena actual.</summary>
        public void RestartScene()
        {
            Time.timeScale = 1f;
            GameEvents.ResetAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // =====================================================
        //  Handlers
        // =====================================================
        void HandlePlayerDied()
        {
            PlayerDead = true;
            EndSimulation("Moriste");
        }

        void HandleMissionCompleted(string missionId)
        {
            if (!string.IsNullOrEmpty(missionId) && !completedMissions.Add(missionId)) return;
            MissionsDone++;
        }

        // =====================================================
        //  Utilidades
        // =====================================================
        void SetState(GameState newState)
        {
            if (State == newState) return;
            State = newState;
            Debug.Log($"[GameManager] Estado -> {newState} (t={ElapsedTime:0.0}s)");
            OnStateChanged?.Invoke(newState);
        }

        void SetPlayerInput(bool enabled)
        {
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            if (player != null) player.InputEnabled = enabled;
        }

        void OnGUI()
        {
            if (!showDebugOverlay) return;
            GUI.Label(new Rect(10f, 10f, 480f, 24f),
                $"[{State}]  t = {ElapsedTime:0.0}s / {timeLimit:0}s" +
                (State == GameState.Alarm ? $"   (alarma hace {AlarmElapsedTime:0.0}s)" : ""));
        }
    }
}