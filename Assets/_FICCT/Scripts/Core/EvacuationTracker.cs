using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FICCT.Building;
using FICCT.NPC;

namespace FICCT.Core
{
    /// <summary>
    /// Cuenta cuántas personas llegaron al AssemblyPoint y cuántas rescató el jugador.
    /// Cuando el jugador llega con la alarma activa, espera unos segundos (para que lleguen
    /// los NPC que lo siguen) y le pide al GameManager cerrar el simulacro.
    /// </summary>
    public class EvacuationTracker : MonoBehaviour
    {
        public static EvacuationTracker Instance { get; private set; }

        [SerializeField] AssemblyPoint assemblyPoint;
        [Tooltip("Segundos de espera tras la llegada del jugador antes de cerrar el simulacro.")]
        [SerializeField] float playerGraceSeconds = 3f;

        public int Evacuated { get; private set; }
        public int TotalNpc { get; private set; }
        public int SavedByPlayer { get; private set; }
        public float EvacuatedFraction => TotalNpc > 0 ? (float)Evacuated / TotalNpc : 0f;

        /// <summary>Se dispara cuando cambia Evacuated, TotalNpc o SavedByPlayer.</summary>
        public event Action OnCountChanged;

        readonly HashSet<GameObject> arrived = new HashSet<GameObject>();
        readonly HashSet<GameObject> savedSet = new HashSet<GameObject>();
        Coroutine endRoutine;

        // =====================================================
        void Awake()
        {
            Instance = this;
            if (assemblyPoint == null) assemblyPoint = FindAnyObjectByType<AssemblyPoint>();
            if (assemblyPoint == null)
                Debug.LogWarning("[EvacuationTracker] No hay AssemblyPoint en la escena (Build Building lo crea).");
        }

        void OnEnable()
        {
            if (assemblyPoint != null) assemblyPoint.OnPersonArrived += HandleArrival;
            GameEvents.OnPersonSaved   += HandlePersonSaved;
            GameEvents.OnAlarmStarted  += RecountNpcs;
        }

        void OnDisable()
        {
            if (assemblyPoint != null) assemblyPoint.OnPersonArrived -= HandleArrival;
            GameEvents.OnPersonSaved   -= HandlePersonSaved;
            GameEvents.OnAlarmStarted  -= RecountNpcs;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        IEnumerator Start()
        {
            // Esperar a que NpcSpawner termine de instanciar (lo hace en su Start).
            yield return null;
            yield return null;
            RecountNpcs();
        }

        // =====================================================
        void RecountNpcs()
        {
            TotalNpc = FindObjectsByType<NpcController>(FindObjectsSortMode.None).Length;
            Debug.Log($"[EvacuationTracker] NPC en escena: {TotalNpc}");
            OnCountChanged?.Invoke();
        }

        void HandleArrival(GameObject who)
        {
            if (who == null) return;

            // ---- Jugador ----
            if (who.CompareTag("Player") || who.transform.root.CompareTag("Player"))
            {
                OnPlayerArrived();
                return;
            }

            // ---- NPC (una sola vez por persona) ----
            var npc = who.GetComponentInParent<NpcController>();
            GameObject key = npc != null ? npc.gameObject : who;
            if (!arrived.Add(key)) return;

            Evacuated++;
            Debug.Log($"[EvacuationTracker] Evacuados: {Evacuated}/{TotalNpc}");
            OnCountChanged?.Invoke();
        }

        void HandlePersonSaved(GameObject person)
        {
            if (person == null || !savedSet.Add(person)) return;
            SavedByPlayer++;
            if (arrived.Add(person)) Evacuated++;   // los rescatados también cuentan como evacuados
            Debug.Log($"[EvacuationTracker] Salvados por el jugador: {SavedByPlayer} | Evacuados: {Evacuated}/{TotalNpc}");
            OnCountChanged?.Invoke();
        }

        void OnPlayerArrived()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Alarm) return;   // solo cuenta con alarma activa

            gm.NotifyPlayerAtAssemblyPoint();
            if (endRoutine == null) endRoutine = StartCoroutine(EndAfterGrace());
        }

        IEnumerator EndAfterGrace()
        {
            Debug.Log($"[EvacuationTracker] Jugador en el punto de encuentro. Cierre en {playerGraceSeconds:0.#}s...");
            yield return new WaitForSeconds(playerGraceSeconds);

            var gm = GameManager.Instance;
            if (gm != null) gm.TryEndSimulation();
            endRoutine = null;
        }
    }
}