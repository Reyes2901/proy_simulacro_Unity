using UnityEngine;
using TMPro;
using FICCT.Core;
using FICCT.Fire;

namespace FICCT.Lighting
{
    /// <summary>
    /// Señal de salida con 3 estados (Normal / Emergency / Blocked).
    /// Con el Shader Graph ExitSign (propiedad _State) solo se escribe el estado en el material.
    /// Sin él, anima _EmissionColor por código (respaldo).
    /// - Alarma -> Emergency (parpadeo lento).
    /// - Ruta bloqueada -> Blocked (rojo, parpadeo rápido) si coincide el routeGroup
    ///   (o, sin grupo, si está dentro de blockRadius).
    /// </summary>
    public class ExitSign : MonoBehaviour
    {
        static readonly int StateId = Shader.PropertyToID("_State");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Referencias")]
        [SerializeField] Renderer signRenderer;
        [SerializeField] TMP_Text label;

        [Header("Comportamiento")]
        [Tooltip("MainStair / EmergencyStair / MainExit / EmergencyExit. Vacío = por radio.")]
        [SerializeField] string routeGroup = "";
        [SerializeField] float blockRadius = 9f;
        [SerializeField] EmergencyState state = EmergencyState.Normal;

        [Header("Respaldo sin Shader Graph")]
        [SerializeField] Color colorNormal = new Color(0.1f, 0.8f, 0.2f);
        [SerializeField] Color colorEmergency = new Color(0.2f, 1f, 0.3f);
        [SerializeField] Color colorBlocked = new Color(1f, 0.1f, 0.05f);
        [SerializeField] float blinkSlowHz = 1.2f;
        [SerializeField] float blinkFastHz = 4f;
        [SerializeField] float fallbackIntensity = 2.5f;

        public EmergencyState State => state;

        Material mat;
        bool useGraph;

        // =====================================================
        void Awake()
        {
            if (signRenderer == null) signRenderer = GetComponentInChildren<Renderer>();
            if (signRenderer == null) { enabled = false; return; }

            mat = signRenderer.material;                 // instancia propia
            useGraph = mat.HasProperty(StateId);
            if (!useGraph) mat.EnableKeyword("_EMISSION");

            SetState(state);
        }

        void OnEnable()
        {
            GameEvents.OnAlarmStarted          += HandleAlarm;
            GameEvents.OnRouteBlocked          += HandleRouteBlocked;
            GameEvents.OnEmergencyStateChanged += HandleGlobalState;
        }

        void OnDisable()
        {
            GameEvents.OnAlarmStarted          -= HandleAlarm;
            GameEvents.OnRouteBlocked          -= HandleRouteBlocked;
            GameEvents.OnEmergencyStateChanged -= HandleGlobalState;
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }

        // =====================================================
        public void SetState(EmergencyState s)
        {
            state = s;

            if (useGraph && mat != null) mat.SetFloat(StateId, (float)s);

            if (label != null)
            {
                bool blocked = s == EmergencyState.Blocked;
                label.text = blocked ? "BLOQUEADA" : "SALIDA";
                label.fontSize = blocked ? 1.4f : 2f;
            }
        }

        void Update()
        {
            if (useGraph || mat == null) return;   // con Shader Graph el parpadeo lo hace el shader

            Color c;
            float k;
            switch (state)
            {
                case EmergencyState.Emergency:
                    c = colorEmergency;
                    k = Mathf.Sin(Time.time * blinkSlowHz * Mathf.PI * 2f) > 0f ? 1f : 0.4f;
                    break;
                case EmergencyState.Blocked:
                    c = colorBlocked;
                    k = Mathf.Sin(Time.time * blinkFastHz * Mathf.PI * 2f) > 0f ? 1f : 0f;
                    break;
                default:
                    c = colorNormal;
                    k = 0.4f;
                    break;
            }

            if (mat.HasProperty(EmissionId)) mat.SetColor(EmissionId, c * (fallbackIntensity * k));
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, c * 0.35f);
        }

        // =====================================================
        void HandleAlarm()
        {
            if (state == EmergencyState.Normal) SetState(EmergencyState.Emergency);
        }

        void HandleGlobalState(EmergencyState s)
        {
            if (s == EmergencyState.Blocked) return;         // Blocked es por señal, no global
            if (state == EmergencyState.Blocked) return;
            SetState(s);
        }

        void HandleRouteBlocked(Transform blocker)
        {
            if (blocker == null) return;

            bool match = false;
            var route = blocker.GetComponent<BlockedRoute>();

            if (route != null && !string.IsNullOrEmpty(routeGroup))
                match = string.Equals(route.RouteGroup, routeGroup, System.StringComparison.OrdinalIgnoreCase);
            else if (string.IsNullOrEmpty(routeGroup))
                match = Vector3.Distance(blocker.position, transform.position) <= blockRadius;

            if (match) SetState(EmergencyState.Blocked);
        }
    }
}