using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.NPC
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcController : MonoBehaviour
    {
        public enum NpcState { Idle, Routine, Evacuating, Disoriented, Trapped, Following, Saved, Dead }

        [Header("Movimiento")]
        [SerializeField] float baseSpeed = 2f;
        [SerializeField] float evacuationSpeedMultiplier = 1.4f;
        [SerializeField] float reactionDelayMin = 0f;
        [SerializeField] float reactionDelayMax = 4f;

        [Header("Referencias")]
        [SerializeField] NavMeshAgent agent;
        [SerializeField] NpcProfile profile;

        public event System.Action<NpcState> OnStateChanged;
        public NpcState CurrentState { get; private set; } = NpcState.Idle;
        public AssemblyPoint Assembly { get; private set; }
        public NpcProfile Profile => profile;

        Vector3 _assemblyPos;
        bool _hasAssembly;
        float _stuckTimer;

        // ---- Helper ----
        bool AgentReady => agent != null && agent.enabled && agent.isOnNavMesh;

        void Awake()
        {
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled) agent.speed = baseSpeed;
        }

        void OnEnable()
        {
            GameEvents.OnAlarmStarted += HandleAlarm;
            GameEvents.OnRouteBlocked += HandleRouteBlocked;
        }

        void OnDisable()
        {
            GameEvents.OnAlarmStarted -= HandleAlarm;
            GameEvents.OnRouteBlocked -= HandleRouteBlocked;
        }

        void Start()
        {
            if (profile != null)
            {
                baseSpeed = profile.RollSpeed();
                reactionDelayMin = profile.reactionDelayMin;
                reactionDelayMax = profile.reactionDelayMax;
                if (AgentReady) agent.speed = baseSpeed;
                var routine = GetComponent<NpcRoutine>();
                if (routine != null) routine.SetProfile(profile);
            }

            var ap = Object.FindAnyObjectByType<AssemblyPoint>();
            if (ap != null) { Assembly = ap; _assemblyPos = ap.transform.position; _hasAssembly = true; }

            // No llamamos SetState(Routine) si el agent no esta listo.
            // NpcNavMeshPlacer se encarga de colocarlo; en cuanto lo logra,
            // dispara SetState(Routine) via NpcNavMeshPlacer.OnPlaced callback.
            if (CurrentState == NpcState.Idle && AgentReady)
                SetState(NpcState.Routine);
        }

        void Update()
        {
            // Reintento: si estamos Idle y el agent ya esta listo (NpcNavMeshPlacer lo coloco), pasamos a Routine.
            if (CurrentState == NpcState.Idle && AgentReady)
                SetState(NpcState.Routine);

            if (CurrentState == NpcState.Evacuating) UpdateEvacuating();
        }

        void HandleAlarm()
        {
            if (CurrentState != NpcState.Idle && CurrentState != NpcState.Routine) return;
            if (profile != null && profile.startsDisoriented)
                SetState(NpcState.Disoriented);
            else
                SetState(NpcState.Evacuating);
        }

        void HandleRouteBlocked(Transform blocked) => Replan();

        void UpdateEvacuating()
        {
            if (!_hasAssembly || !AgentReady) return;
            if (Assembly != null && Assembly.Contains(transform.position)) { SetState(NpcState.Saved); return; }

            if (agent.velocity.magnitude < 0.05f && !agent.pathPending)
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer > 3f) { Replan(); _stuckTimer = 0f; }
            }
            else _stuckTimer = 0f;
        }

        public void SetState(NpcState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            StopAllCoroutines();
            OnStateChanged?.Invoke(newState);

            switch (newState)
            {
                case NpcState.Evacuating:
                    StartCoroutine(EvacuateCoroutine());
                    break;
                case NpcState.Following:
                    StartCoroutine(FollowCoroutine());
                    break;
                case NpcState.Saved:
                case NpcState.Trapped:
                case NpcState.Disoriented:
                    if (AgentReady) { agent.isStopped = true; agent.ResetPath(); }
                    break;
                case NpcState.Routine:
                case NpcState.Idle:
                    if (AgentReady) { agent.isStopped = false; agent.speed = baseSpeed; }
                    break;
            }
        }

        public void ForceState(NpcState state) => SetState(state);
        public void AssignProfile(NpcProfile p) { profile = p; }

        IEnumerator EvacuateCoroutine()
        {
            yield return new WaitForSeconds(Random.Range(reactionDelayMin, reactionDelayMax));
            if (CurrentState != NpcState.Evacuating) yield break;
            if (!AgentReady) yield break;
            agent.isStopped = false;
            agent.speed = baseSpeed * evacuationSpeedMultiplier;
            if (_hasAssembly) agent.SetDestination(_assemblyPos);
        }

        IEnumerator FollowCoroutine()
        {
            if (!AgentReady) yield break;
            agent.isStopped = false;
            agent.speed = baseSpeed * 1.1f;

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) { SetState(NpcState.Evacuating); yield break; }

            while (CurrentState == NpcState.Following)
            {
                if (!AgentReady) { yield return new WaitForSeconds(0.5f); continue; }
                if (Assembly != null && Assembly.Contains(transform.position)) { SetState(NpcState.Saved); yield break; }

                float dist = Vector3.Distance(transform.position, player.transform.position);
                if (dist > 8f) agent.isStopped = true;
                else if (dist > 2f) { agent.isStopped = false; agent.SetDestination(player.transform.position); }
                else agent.isStopped = true;

                yield return new WaitForSeconds(0.3f);
            }
        }

        public void Replan()
        {
            if (!_hasAssembly || CurrentState != NpcState.Evacuating) return;
            if (!AgentReady) return;
            if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
                if (Vector3.Distance(hit.position, transform.position) > 0.5f) agent.Warp(hit.position);
            agent.ResetPath();
            agent.SetDestination(_assemblyPos);
        }
    }
}