using UnityEngine;
using FICCT.Player;

namespace FICCT.Fire
{
    /// <summary>
    /// Volumen de humo ligado a un FireSource. La densidad sube con el tiempo y el volumen se expande.
    /// Daño al jugador: de pie > agachado (ambos x densidad). Si el fuego se apaga, el humo se disipa.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class SmokeZone : MonoBehaviour
    {
        // ---- Lo lee SmokeOverlay (viñeta + niebla) ----
        public static float PlayerDensity { get; private set; }
        public static float PlayerDensityTime { get; private set; } = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { PlayerDensity = 0f; PlayerDensityTime = -10f; }

        static void ReportPlayerDensity(float d)
        {
            if (Time.time - PlayerDensityTime > 0.1f) PlayerDensity = d;
            else PlayerDensity = Mathf.Max(PlayerDensity, d);
            PlayerDensityTime = Time.time;
        }

        [Header("Crecimiento")]
        [Tooltip("Densidad por segundo (se multiplica por 0.5 + intensidad del fuego).")]
        [SerializeField] float densityPerSecond = 0.04f;
        [SerializeField] Vector3 startSize = new Vector3(3f, 3.3f, 3f);
        [SerializeField] Vector3 maxSize = new Vector3(16f, 3.3f, 14f);
        [SerializeField] float expandSeconds = 60f;
        [SerializeField] float decayPerSecond = 0.15f;

        [Header("Daño (hp/s a densidad 1)")]
        [SerializeField] float damageStanding = 8f;
        [SerializeField] float damageCrouched = 2.5f;
        [SerializeField] float minDensityForDamage = 0.05f;

        [Header("Referencias")]
        [SerializeField] BoxCollider box;
        [SerializeField] ParticleSystem particles;

        public float Density { get; private set; }
                /// <summary>1 = normal. CloseDoorMission lo baja (p. ej. 0.3) mientras la puerta está cerrada.</summary>
        public float GrowthMultiplier { get; set; } = 1f;
        
        FireSource source;
        float expandT;

        void Awake()
        {
            if (box == null) box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        public void Initialize(FireSource fire)
        {
            source = fire;
            Density = 0.05f;
            expandT = 0f;
            ApplyShape();
            if (particles != null) particles.Play();
        }

        void Update()
        {
            bool burning = source != null && !source.IsExtinguished;

            if (burning)
            {
                Density = Mathf.Min(1f, Density + densityPerSecond * GrowthMultiplier * (0.5f + source.Intensity) * Time.deltaTime);
                expandT = Mathf.Min(1f, expandT + GrowthMultiplier * Time.deltaTime / expandSeconds);
            }
            else
            {
                Density -= decayPerSecond * Time.deltaTime;
                if (Density <= 0f)
                {
                    Density = 0f;
                    if (particles != null) particles.Stop();
                    gameObject.SetActive(false);
                    return;
                }
            }

            ApplyShape();
        }

        void ApplyShape()
        {
            Vector3 size = Vector3.Lerp(startSize, maxSize, Mathf.SmoothStep(0f, 1f, expandT));
            box.size = size;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);

            if (particles != null)
            {
                particles.transform.localPosition = new Vector3(0f, size.y - 0.4f, 0f);
                var shape = particles.shape;
                shape.scale = new Vector3(size.x * 0.8f, 0.2f, size.z * 0.8f);
                var em = particles.emission;
                em.rateOverTimeMultiplier = Mathf.Lerp(0f, 14f, Density);
            }
        }

        void OnTriggerStay(Collider other)
        {
            if (Density < minDensityForDamage) return;

            var hp = other.GetComponentInParent<PlayerHealth>();
            if (hp == null) return;

            var fpc = other.GetComponentInParent<FirstPersonController>();
            bool crouched = fpc != null && fpc.IsCrouching;

            float dps = (crouched ? damageCrouched : damageStanding) * Density;
            hp.TakeDamage(dps * Time.deltaTime);
            ReportPlayerDensity(Density);
        }
    }
}