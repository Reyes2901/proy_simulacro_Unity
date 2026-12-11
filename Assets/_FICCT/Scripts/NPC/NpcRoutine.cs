using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using FICCT.Building;

namespace FICCT.NPC
{
    [RequireComponent(typeof(NpcController))]
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcRoutine : MonoBehaviour
    {
        [Header("Configuracion")]
        [SerializeField] RoutineType routineType = RoutineType.Walker;

        [Header("Tiempos")]
        [SerializeField] float walkMinWait = 2f;
        [SerializeField] float walkMaxWait = 6f;
        [SerializeField] float insideMinWait = 5f;
        [SerializeField] float insideMaxWait = 15f;

        [Header("Limites")]
        [SerializeField] int maxNpcPerRoom = 3;

        NpcController _controller;
        NavMeshAgent _agent;
        RoomMarker _currentReservation;

        readonly List<RoomMarker> _floorRooms = new List<RoomMarker>();
        Coroutine _routineCoroutine;
        bool _routineStarted;
        float _lastRetry;

        public void SetProfile(NpcProfile profile)
        {
            if (profile == null) return;
            routineType = profile.routineType;
        }

        void Awake()
        {
            _controller = GetComponent<NpcController>();
            _agent = GetComponent<NavMeshAgent>();
        }

        void OnEnable()
        {
            if (_controller != null) _controller.OnStateChanged += HandleStateChanged;
        }

        void OnDisable()
        {
            if (_controller != null) _controller.OnStateChanged -= HandleStateChanged;
            StopRoutine();
            ReleaseCurrentReservation();
        }

        void Start()
        {
            CacheFloorRooms();
            if (_controller.CurrentState == NpcController.NpcState.Routine)
                BeginRoutine();
        }

        void Update()
        {
            // Reintento defensivo: si el Start de NpcController se ejecuto antes que el nuestro,
            // BeginRoutine pudo fallar por rooms no cacheados. Reintentamos periodicamente.
            if (_controller.CurrentState == NpcController.NpcState.Routine && !_routineStarted)
            {
                if (Time.time - _lastRetry > 0.3f)
                {
                    _lastRetry = Time.time;
                    BeginRoutine();
                }
            }
        }

        void HandleStateChanged(NpcController.NpcState state)
        {
            if (state == NpcController.NpcState.Routine) BeginRoutine();
            else { StopRoutine(); ReleaseCurrentReservation(); }
        }

        void CacheFloorRooms()
        {
            _floorRooms.Clear();
            int floor = Mathf.RoundToInt(transform.position.y / 3.6f);
            var markers = Object.FindObjectsByType<RoomMarker>(FindObjectsSortMode.None);
            foreach (var m in markers)
                if (m.floor == floor) _floorRooms.Add(m);
        }

        void BeginRoutine()
        {
            if (_routineStarted) return;
            if (_floorRooms.Count == 0) CacheFloorRooms();
            if (_floorRooms.Count == 0) return;   // reintenta en Update

            _routineStarted = true;
            Debug.Log($"[NpcRoutine] {name}: rutina {routineType} iniciada (piso {Mathf.RoundToInt(transform.position.y / 3.6f)}, {_floorRooms.Count} rooms).");

            if (routineType == RoutineType.Stationary) return;
            if (_routineCoroutine != null) StopCoroutine(_routineCoroutine);
            _routineCoroutine = StartCoroutine(RoutineLoop());
        }

        void StopRoutine()
        {
            if (_routineCoroutine != null) { StopCoroutine(_routineCoroutine); _routineCoroutine = null; }
            _routineStarted = false;
        }

        IEnumerator RoutineLoop()
        {
            yield return new WaitForSeconds(Random.Range(0.5f, 2f));
            while (_controller.CurrentState == NpcController.NpcState.Routine)
            {
                if (routineType == RoutineType.Walker) yield return WalkerCycle();
                else if (routineType == RoutineType.Pacer) yield return PacerCycle();
                else yield break;
            }
        }

        IEnumerator WalkerCycle()
        {
            var target = PickRoom();
            if (target == null) { yield return new WaitForSeconds(3f); yield break; }
            ReserveRoom(target);
            yield return MoveTo(target.door, 1.5f);
            if (target.inside != null)
            {
                yield return MoveTo(target.inside, 1f);
                yield return new WaitForSeconds(Random.Range(insideMinWait, insideMaxWait));
                yield return MoveTo(target.door, 1f);
            }
            ReleaseCurrentReservation();
            yield return new WaitForSeconds(Random.Range(walkMinWait, walkMaxWait));
        }

        IEnumerator PacerCycle()
        {
            var a = PickRoom(); var b = PickRoom();
            if (a == null || b == null || a == b) { yield return new WaitForSeconds(3f); yield break; }
            yield return MoveTo(a.door, 1f);
            yield return new WaitForSeconds(Random.Range(2f, 4f));
            yield return MoveTo(b.door, 1f);
            yield return new WaitForSeconds(Random.Range(2f, 4f));
        }

        IEnumerator MoveTo(Transform target, float stop)
        {
            if (target == null) yield break;
            if (!NavMesh.SamplePosition(target.position, out var hit, 2f, NavMesh.AllAreas)) yield break;
            _agent.isStopped = false;
            _agent.stoppingDistance = stop;
            _agent.SetDestination(hit.position);

            float t = 0f;
            while (t < 20f)
            {
                if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.1f) yield break;
                if (_controller.CurrentState != NpcController.NpcState.Routine) yield break;
                t += Time.deltaTime;
                yield return null;
            }
        }

        void ReserveRoom(RoomMarker m)
        {
            if (m == null) return;
            ReleaseCurrentReservation();
            m.occupied++;
            _currentReservation = m;
        }

        void ReleaseCurrentReservation()
        {
            if (_currentReservation != null)
            { _currentReservation.occupied = Mathf.Max(0, _currentReservation.occupied - 1); _currentReservation = null; }
        }

        RoomMarker PickRoom()
        {
            if (_floorRooms.Count == 0) return null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                var m = _floorRooms[Random.Range(0, _floorRooms.Count)];
                if (m != null && m.occupied < maxNpcPerRoom && m.door != null) return m;
            }
            return null;
        }
    }
}