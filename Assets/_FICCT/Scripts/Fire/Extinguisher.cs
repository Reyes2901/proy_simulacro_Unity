using System;
using UnityEngine;
using FICCT.Core;

namespace FICCT.Fire
{
    /// <summary>
    /// Va en el Player (raíz). Tras recoger un extintor: clic izquierdo = rociar.
    /// Raycast desde la cámara (alcance 6 m) + partículas de espuma. Apaga fuegos Small;
    /// con fuegos Large avisa "evacúa". La carga se agota (12/s sobre 100).
    /// HUD provisional con OnGUI (T9.1 lo reemplazará usando los eventos).
    /// </summary>
    public class Extinguisher : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] Camera viewCamera;
        [SerializeField] Material foamMaterial;

        [Header("Parámetros")]
        [SerializeField] float range = 6f;
        [SerializeField] float maxCharge = 100f;
        [SerializeField] float drainPerSecond = 12f;
        [SerializeField] float tooBigHintInterval = 5f;
        [SerializeField] Vector3 heldLocalPosition = new Vector3(0.3f, -0.32f, 0.6f);

        [Header("HUD provisional")]
        [Tooltip("Desactivar cuando exista HudController.")]
        [SerializeField] bool useDebugGUI = true;

        public bool IsEquipped { get; private set; }
        public bool IsSpraying { get; private set; }
        public float Charge { get; private set; }
        public float MaxCharge => maxCharge;

        /// <summary>(carga actual, carga máxima)</summary>
        public event Action<float, float> OnChargeChanged;
        /// <summary>Mensajes para el HUD.</summary>
        public event Action<string> OnHint;

        GameObject heldModel;
        ParticleSystem foam;
        int ignoreMask;
        float nextTooBigHint;
        string hintText = "";
        float hintUntil;
        bool emptyHinted;

        void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>(true);
            Charge = maxCharge;
            ignoreMask = LayerMask.GetMask("Player", "NPC", "Smoke", "Interactable");

            if (viewCamera == null)
            {
                Debug.LogError("[Extinguisher] No encontré la cámara del jugador.");
                enabled = false;
                return;
            }

            BuildHeldModel();
            BuildFoam();
        }

        // =====================================================
        public void Equip()
        {
            if (IsEquipped) return;
            IsEquipped = true;
            Charge = maxCharge;
            emptyHinted = false;
            if (heldModel != null) heldModel.SetActive(true);
            OnChargeChanged?.Invoke(Charge, maxCharge);
            ShowHint("Extintor equipado: mantén clic izquierdo para rociar");
        }

        void Update()
        {
            if (!IsEquipped) return;

            var gm = GameManager.Instance;
            bool canUse = gm == null || gm.State == GameState.Normal || gm.State == GameState.Alarm;
            bool want = canUse && Input.GetMouseButton(0);

            if (want && Charge <= 0f)
            {
                want = false;
                if (!emptyHinted) { emptyHinted = true; ShowHint("Extintor vacío"); }
            }

            SetSpraying(want);
            if (!want) return;

            float dt = Time.deltaTime;
            Charge = Mathf.Max(0f, Charge - drainPerSecond * dt);
            OnChargeChanged?.Invoke(Charge, maxCharge);

            SprayRaycast(dt);
        }

        void SprayRaycast(float dt)
        {
            var camT = viewCamera.transform;
            var ray = new Ray(camT.position, camT.forward);

            if (!Physics.Raycast(ray, out RaycastHit hit, range, ~ignoreMask, QueryTriggerInteraction.Collide))
                return;

            var fire = hit.collider.GetComponentInParent<FireSource>();
            if (fire == null || fire.IsExtinguished) return;

            if (!fire.ApplyExtinguisher(dt) && Time.time >= nextTooBigHint)
            {
                nextTooBigHint = Time.time + tooBigHintInterval;
                ShowHint("¡Fuego demasiado grande, evacúa!");
            }
        }

        void SetSpraying(bool spraying)
        {
            if (spraying == IsSpraying) return;
            IsSpraying = spraying;
            if (foam == null) return;
            if (spraying) foam.Play(); else foam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void ShowHint(string text)
        {
            hintText = text;
            hintUntil = Time.time + 3f;
            Debug.Log($"[Extinguisher] {text}");
            OnHint?.Invoke(text);
        }

        // =====================================================
        //  Modelo en mano y espuma (se crean por código)
        // =====================================================
        void BuildHeldModel()
        {
            heldModel = new GameObject("HeldExtinguisher");
            heldModel.transform.SetParent(viewCamera.transform, false);
            heldModel.transform.localPosition = heldLocalPosition;
            heldModel.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(heldModel.transform, false);
            body.transform.localScale = new Vector3(0.12f, 0.2f, 0.12f);
            Tint(body, new Color(0.8f, 0.05f, 0.05f));

            var valve = GameObject.CreatePrimitive(PrimitiveType.Cube);
            valve.name = "Valve";
            Destroy(valve.GetComponent<Collider>());
            valve.transform.SetParent(heldModel.transform, false);
            valve.transform.localPosition = new Vector3(0f, 0.23f, 0.03f);
            valve.transform.localScale = new Vector3(0.05f, 0.05f, 0.12f);
            Tint(valve, new Color(0.1f, 0.1f, 0.1f));

            heldModel.SetActive(false);
        }

        static void Tint(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            var mat = new Material(r.sharedMaterial);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildFoam()
        {
            var go = new GameObject("ExtinguisherFoam");
            go.transform.SetParent(viewCamera.transform, false);
            go.transform.localPosition = heldLocalPosition + new Vector3(0f, 0.12f, 0.35f);
            go.transform.localRotation = Quaternion.identity;

            foam = go.AddComponent<ParticleSystem>();
            foam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (foamMaterial == null)
                Debug.LogWarning("[Extinguisher] Falta foamMaterial (Tools > FICCT > Create Extinguishers lo asigna).");
            FxFactory.ConfigureFoam(foam, foamMaterial);
            foam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // =====================================================
        //  HUD provisional
        // =====================================================
        void OnGUI()
        {
            if (!useDebugGUI) return;

            if (IsEquipped)
            {
                GUI.Label(new Rect(10f, 34f, 300f, 24f), $"Extintor: {Mathf.CeilToInt(Charge)} / {Mathf.CeilToInt(maxCharge)}");
            }

            if (!string.IsNullOrEmpty(hintText) && Time.time < hintUntil)
            {
                var style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 26,
                    fontStyle = FontStyle.Bold
                };
                GUI.Label(new Rect(0f, Screen.height * 0.72f, Screen.width, 50f), hintText, style);
            }
        }
    }
}