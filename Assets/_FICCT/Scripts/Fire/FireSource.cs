using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FICCT.Core;
using FICCT.Player;

namespace FICCT.Fire
{
    /// <summary>
    /// Un foco de fuego. intensity 0..1; >= largeThreshold es Large y NO se puede apagar.
    /// Crece con el tiempo mientras el simulacro está en Normal/Alarm. Daña al jugador dentro del trigger.
    /// </summary>
    public class FireSource : MonoBehaviour
    {
        /// <summary>Fuegos vivos (lo usa SmokeManager y FireSpreadManager).</summary>
        public static readonly List<FireSource> Active = new List<FireSource>();

        [Header("Intensidad")]
        [Range(0f, 1f)] [SerializeField] float intensity = 0.25f;
        [SerializeField] float growthPerSecond = 0.02f;
        [Tooltip("Desde esta intensidad el fuego es Large y no se apaga.")]
        [SerializeField] float largeThreshold = 0.6f;
        [SerializeField] float extinguishPerSecond = 0.5f;
        [SerializeField] float extinguishedBelow = 0.02f;

        [Header("Daño al jugador")]
        [SerializeField] float damagePerSecond = 15f;

        [Header("Visual (los asigna Tools > FICCT > Create Fire System)")]
        [SerializeField] Transform visual;
        [SerializeField] ParticleSystem flames;
        [SerializeField] Light fireLight;
        [SerializeField] SphereCollider trigger;
        [SerializeField] AudioSource fireAudio;
        [SerializeField] float baseEmission = 28f;
        [SerializeField] float baseLightIntensity = 2.5f;

        public float Intensity => intensity;
        public FireSize Size => intensity >= largeThreshold ? FireSize.Large : FireSize.Small;
        public bool IsExtinguished { get; private set; }
        public bool IsExtinguishable => !IsExtinguished && Size == FireSize.Small;

        public event Action<FireSource> OnExtinguished;
        public event Action<FireSource> OnBecameLarge;

        bool wasLarge;
        float flickerSeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear();

        // =====================================================
        void Awake()
        {
            flickerSeed = UnityEngine.Random.value * 100f;
            wasLarge = Size == FireSize.Large;
        }

        void OnEnable()
        {
            if (!IsExtinguished && !Active.Contains(this)) Active.Add(this);
        }

        void OnDisable() => Active.Remove(this);

        void Start() => ApplyVisuals();

        void Update()
        {
            if (IsExtinguished) return;

            var gm = GameManager.Instance;
            bool running = gm == null || gm.State == GameState.Normal || gm.State == GameState.Alarm;

            if (running && intensity < 1f)
            {
                intensity = Mathf.Min(1f, intensity + growthPerSecond * Time.deltaTime);
                if (!wasLarge && Size == FireSize.Large)
                {
                    wasLarge = true;
                    Debug.Log($"[FireSource] '{name}' se volvió GRANDE (ya no se puede apagar).");
                    OnBecameLarge?.Invoke(this);
                }
            }

            ApplyVisuals();
        }

        // =====================================================
        /// <summary>Usado por FireSpreadManager justo después de instanciar.</summary>
        public void Ignite(float startIntensity)
        {
            intensity = Mathf.Clamp01(startIntensity);
            wasLarge = Size == FireSize.Large;
            ApplyVisuals();
        }
        public void AddIntensity(float delta) => intensity = Mathf.Clamp01(intensity + delta);
        
        /// <summary>
        /// El extintor llama esto cada frame mientras rocía. Devuelve false si el fuego es Large
        /// (no se puede apagar) o ya está apagado.
        /// </summary>
        public bool ApplyExtinguisher(float dt)
        {
            if (IsExtinguished || Size == FireSize.Large) return false;

            intensity -= extinguishPerSecond * dt;
            if (intensity <= extinguishedBelow) Extinguish();
            else ApplyVisuals();
            return true;
        }

        void Extinguish()
        {
            if (IsExtinguished) return;
            IsExtinguished = true;
            intensity = 0f;
            Active.Remove(this);

            if (flames != null) flames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (fireLight != null) fireLight.enabled = false;
            if (trigger != null) trigger.enabled = false;
            if (fireAudio != null) fireAudio.Stop();

            Debug.Log($"[FireSource] '{name}' apagado.");
            OnExtinguished?.Invoke(this);
            StartCoroutine(HideVisualLater(3f));
        }

        IEnumerator HideVisualLater(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (visual != null) visual.gameObject.SetActive(false);
        }

        // =====================================================
        void ApplyVisuals()
        {
            if (visual != null)
                visual.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.8f, intensity);

            if (flames != null)
            {
                var em = flames.emission;
                em.rateOverTimeMultiplier = baseEmission * (0.4f + intensity);
            }

            if (fireLight != null)
            {
                float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 8f, flickerSeed);
                fireLight.intensity = baseLightIntensity * (0.3f + intensity) * flicker;
                fireLight.range = Mathf.Lerp(3f, 7f, intensity);
            }

            if (trigger != null) trigger.radius = Mathf.Lerp(0.6f, 1.6f, intensity);

            if (fireAudio != null)
                fireAudio.volume = Mathf.Lerp(0.15f, 0.7f, intensity);
        }

        void OnTriggerStay(Collider other)
        {
            if (IsExtinguished) return;
            var hp = other.GetComponentInParent<PlayerHealth>();
            if (hp != null) hp.TakeDamage(damagePerSecond * Time.deltaTime);
        }
    }
}
