using UnityEngine;
using UnityEngine.AI;
using TMPro;
using FICCT.Core;
using FICCT.NPC;
using FICCT.Player;
using FICCT.Building;

namespace FICCT.Missions
{
    /// <summary>
    /// Persona atrapada/herida: está acostada y no se mueve hasta que el jugador presiona E.
    /// Entonces se levanta y lo sigue (1.8 m detrás; espera si el jugador se aleja >10 m).
    /// Al entrar al AssemblyPoint queda Saved y avisa con GameEvents.RaiseOnPersonSaved.
    /// Toma el control de la persona: desactiva NpcController/NpcRoutine para que no evacúe sola.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(NavMeshAgent))]
    public class TrappedPerson : MonoBehaviour, IInteractable
    {
        public enum TrappedState { Trapped, Following, Saved }

        [Header("Seguimiento")]
        [SerializeField] float followSpeed = 2.2f;
        [SerializeField] float followDistance = 1.8f;
        [Tooltip("Si el jugador se aleja más que esto, la persona espera.")]
        [SerializeField] float waitDistance = 10f;
        [Tooltip("Si está más cerca que esto, se queda quieta.")]
        [SerializeField] float stopDistance = 2.2f;
        [SerializeField] float repathInterval = 0.3f;

        [Header("Señal visual")]
        [SerializeField] string helpText = "¡Ayuda!";
        [SerializeField] Color helpColor = new Color(1f, 0.55f, 0.1f);

        public TrappedState State { get; private set; } = TrappedState.Trapped;

        public string Prompt => State == TrappedState.Trapped ? "Ayudar (E)" : "";
        public bool CanInteract(GameObject who) => State == TrappedState.Trapped;

        NavMeshAgent agent;
        Transform player;
        Collider assemblyCollider;
        Vector3 homePos;
        Quaternion homeRot;
        float floorY;
        float nextRepath;
        float nextArrivalCheck;

        Transform labelT;
        Light beacon;
        Camera cam;

        // =====================================================
        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
        }

        void OnEnable()  => GameEvents.OnSimulationEnded += HandleEnded;
        void OnDisable() => GameEvents.OnSimulationEnded -= HandleEnded;

        void Start()
        {
            cam = Camera.main;
            homePos = transform.position;
            homeRot = transform.rotation;

            floorY = homePos.y;
            if (NavMesh.SamplePosition(homePos, out NavMeshHit hit, 3f, NavMesh.AllAreas)) floorY = hit.position.y;

            var ap = FindAnyObjectByType<AssemblyPoint>();
            if (ap != null) assemblyCollider = ap.GetComponent<Collider>();

            TakeControl();
            LieDown();
            BuildLabel();
        }

        /// <summary>Apaga la IA normal (NpcController, NpcRoutine, etc.) menos el placer del NavMesh.</summary>
        void TakeControl()
        {
            foreach (var mb in GetComponents<MonoBehaviour>())
            {
                if (mb == this || mb is NpcNavMeshPlacer) continue;

                if (mb is IInteractable)
                {
                    mb.enabled = false;
                    if (Application.isPlaying) Destroy(mb);
                    else DestroyImmediate(mb);
                    continue;
                }
                mb.StopAllCoroutines();
                mb.enabled = false;
            }
        }

        // =====================================================
        //  Acostada <-> de pie
        // =====================================================
        void LieDown()
        {
            if (agent.enabled) agent.enabled = false;

            transform.rotation = Quaternion.Euler(82f, homeRot.eulerAngles.y, 0f);
            transform.position = homePos;

            // Bajar para que el cuerpo apoye en el piso (independiente de dónde esté el pivote).
            var rends = GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                transform.position += Vector3.up * (floorY - b.min.y + 0.02f);
            }
        }

        void StandUp()
        {
            transform.rotation = homeRot;
            transform.position = homePos;
            agent.enabled = true;

            if (!agent.isOnNavMesh) NavAgentUtil.TryPlace(agent, 2f);

            agent.speed = followSpeed;
            agent.isStopped = false;

            HideLabel();
        }

        // =====================================================
        //  Interacción (E)
        // =====================================================
        public void Interact(GameObject who)
        {
            Debug.Log($"[TrappedPerson] '{name}' Interact() llamado por {(who != null ? who.name : "null")}");
            if (State != TrappedState.Trapped) return;

            var fpc = who != null ? who.GetComponentInParent<FirstPersonController>() : null;
            player = fpc != null ? fpc.transform : (who != null ? who.transform.root : null);
            if (player == null) return;

            StandUp();
            State = TrappedState.Following;
            Debug.Log($"[TrappedPerson] '{name}' ayudada: ahora sigue al jugador.");
        }

        // =====================================================
        void Update()
        {
            switch (State)
            {
                case TrappedState.Trapped:
                    if (beacon != null) beacon.intensity = 1.5f + 1.5f * Mathf.Sin(Time.time * 6f);
                    break;

                case TrappedState.Following:
                    UpdateFollowing();
                    break;
            }
        }

        void LateUpdate()
        {
            if (State != TrappedState.Trapped || labelT == null) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 dir = labelT.position - cam.transform.position;
            if (dir.sqrMagnitude > 0.001f) labelT.rotation = Quaternion.LookRotation(dir);
        }

        void UpdateFollowing()
        {
            if (player == null || !NavAgentUtil.IsReady(agent)) return;

            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + repathInterval;
                float d = Vector3.Distance(transform.position, player.position);

                if (d > waitDistance || d < stopDistance)
                {
                    agent.isStopped = true;           // espera al jugador / ya está cerca
                }
                else
                {
                    agent.isStopped = false;
                    Vector3 behind = player.position - player.forward * followDistance;
                    if (NavMesh.SamplePosition(behind, out NavMeshHit h, 2f, NavMesh.AllAreas)) behind = h.position;
                    agent.SetDestination(behind);
                }
            }

            if (Time.time >= nextArrivalCheck)
            {
                nextArrivalCheck = Time.time + 0.25f;
                if (InsideAssemblyPoint()) MarkSaved();
            }
        }

        bool InsideAssemblyPoint()
        {
            if (assemblyCollider == null) return false;
            Bounds b = assemblyCollider.bounds;
            // Solo X/Z: el patio no está debajo de ningún piso del edificio.
            return b.Contains(new Vector3(transform.position.x, b.center.y, transform.position.z));
        }

        void MarkSaved()
        {
            if (State == TrappedState.Saved) return;
            State = TrappedState.Saved;

            if (NavAgentUtil.IsReady(agent)) agent.isStopped = true;
            Debug.Log($"[TrappedPerson] '{name}' SALVADA.");
            GameEvents.RaiseOnPersonSaved(gameObject);
        }

        void HandleEnded(EvacResult _)
        {
            if (State == TrappedState.Following && NavAgentUtil.IsReady(agent)) agent.isStopped = true;
        }

        // =====================================================
        //  Cartel "¡Ayuda!" + baliza de luz
        // =====================================================
        void BuildLabel()
{
    // Cartel grande "¡AYUDA!" flotante (visible desde lejos)
    var go = new GameObject($"HelpLabel_{name}");
    go.transform.position = homePos + Vector3.up * 2.4f;
    labelT = go.transform;

    var tmp = go.AddComponent<TextMeshPro>();
    tmp.text = "¡AYUDA!";
    tmp.fontSize = 6f;                              // ← mucho más grande
    tmp.fontStyle = FontStyles.Bold;
    tmp.alignment = TextAlignmentOptions.Center;
    tmp.color = new Color(1f, 0.9f, 0.1f);          // ← amarillo brillante
    tmp.rectTransform.sizeDelta = new Vector2(6f, 1.5f);
    tmp.outlineWidth = 0.3f;
    tmp.outlineColor = Color.black;

    // Baliza de luz pulsante (rango muy grande para ver desde otras aulas)
    var lightGO = new GameObject("Beacon");
    lightGO.transform.SetParent(go.transform, false);
    lightGO.transform.localPosition = new Vector3(0f, -0.5f, 0f);
    beacon = lightGO.AddComponent<Light>();
    beacon.type = LightType.Point;
    beacon.color = new Color(1f, 0.9f, 0.1f);
    beacon.range = 18f;                             // ← antes 5, ahora 18
    beacon.intensity = 4f;                          // ← antes 2, ahora 4
    beacon.shadows = LightShadows.None;
}

        void HideLabel()
        {
            if (labelT != null) labelT.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (labelT != null) Destroy(labelT.gameObject);
        }
    }
}