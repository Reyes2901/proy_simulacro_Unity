using System.Collections.Generic;
using UnityEngine;

namespace FICCT.Core
{
    /// <summary>
    /// Sirena (AudioSource en loop) + luces rojas parpadeantes con lámparas emisivas en los pasillos.
    /// Se activa con GameEvents.OnAlarmStarted y se apaga con OnSimulationEnded.
    /// Si no hay clip asignado genera una sirena por código. Si no hay luces asignadas, las crea.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AlarmSystem : MonoBehaviour
    {
        [Header("Audio")]
        [Tooltip("Opcional. Si es null se genera una sirena por código.")]
        [SerializeField] AudioClip sirenClip;
        [Range(0f, 1f)] [SerializeField] float volume = 0.6f;

        [Header("Luces")]
        [Tooltip("Opcional. Si está vacío y autoCreate=true se crean luces en el pasillo de cada piso.")]
        [SerializeField] Light[] alarmLights;
        [SerializeField] bool autoCreateCorridorLights = true;
        [SerializeField] Color alarmColor = new Color(1f, 0.05f, 0.05f);
        [SerializeField] float maxIntensity = 6f;
        [SerializeField] float lightRange = 7f;
        [Tooltip("Parpadeos por segundo.")]
        [SerializeField] float blinkHz = 1.5f;
        [SerializeField] float emissionBoost = 3f;

        AudioSource audioSource;
        readonly List<Light> lights = new List<Light>();
        readonly List<Material> lampMaterials = new List<Material>();
        bool active;

        // ASUNCION: pasillo central en Z=10 (8.25..11.75); 3 puntos por piso a lo largo de X.
        static readonly float[] CorridorXs = { 10f, 32f, 54f };
        const float CorridorZ = 10f;
        const float LampHeight = 3f;

        // =====================================================
        void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.spatialBlend = 0f;          // 2D: se oye en todo el edificio
            audioSource.volume = volume;

            if (sirenClip == null) sirenClip = BuildSirenClip();
            audioSource.clip = sirenClip;
        }

        void OnEnable()
        {
            GameEvents.OnAlarmStarted      += Activate;
            GameEvents.OnSimulationEnded   += HandleEnded;
        }

        void OnDisable()
        {
            GameEvents.OnAlarmStarted      -= Activate;
            GameEvents.OnSimulationEnded   -= HandleEnded;
        }

        void Start()
        {
            if (alarmLights != null)
                foreach (var l in alarmLights)
                    if (l != null) lights.Add(l);

            if (lights.Count == 0 && autoCreateCorridorLights)
                CreateCorridorLights();

            SetLights(0f, false);
        }

        void OnDestroy()
        {
            foreach (var m in lampMaterials)
                if (m != null) Destroy(m);
        }

        // =====================================================
        void Activate()
        {
            if (active) return;
            active = true;
            audioSource.volume = volume;
            audioSource.Play();
            Debug.Log("[AlarmSystem] Sirena y luces activadas.");
        }

        void HandleEnded(EvacResult _)
        {
            active = false;
            audioSource.Stop();
            SetLights(0f, false);
        }

        void Update()
        {
            if (!active) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * blinkHz * Mathf.PI * 2f);   // 0..1
            SetLights(k, true);
        }

        // =====================================================
        //  Luces + lámparas emisivas
        // =====================================================
        void SetLights(float k, bool on)
        {
            foreach (var l in lights)
            {
                if (l == null) continue;
                l.enabled = on;
                l.intensity = maxIntensity * k;
            }

            Color emission = on ? alarmColor * Mathf.Lerp(0.2f, emissionBoost, k) : Color.black;
            foreach (var m in lampMaterials)
                if (m != null) m.SetColor("_EmissionColor", emission);
        }

        void CreateCorridorLights()
        {
            var lightingRoot = GameObject.Find("--- LIGHTING ---");
            var container = new GameObject("AlarmLights").transform;
            if (lightingRoot != null) container.SetParent(lightingRoot.transform, false);

            for (int floor = 0; floor <= 4; floor++)
            {
                foreach (float x in CorridorXs)
                {
                    var go = new GameObject($"AlarmLight_F{floor}_X{(int)x}");
                    go.transform.SetParent(container, false);
                    go.transform.position = new Vector3(x, GameConstants.FloorY(floor) + LampHeight, CorridorZ);

                    var l = go.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = alarmColor;
                    l.range = lightRange;
                    l.intensity = 0f;
                    l.shadows = LightShadows.None;
                    l.enabled = false;
                    lights.Add(l);

                    CreateLamp(go.transform);
                }
            }
        }

        void CreateLamp(Transform parent)
        {
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lamp.name = "Lamp";
            var col = lamp.GetComponent<Collider>();
            if (col != null) Destroy(col);

            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            lamp.transform.localScale = new Vector3(0.35f, 0.12f, 0.35f);

            var r = lamp.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Se clona el material por defecto del primitivo (ya incluido en el build; evita Shader.Find).
            var mat = new Material(r.sharedMaterial);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", alarmColor);
            mat.color = alarmColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            r.sharedMaterial = mat;
            lampMaterials.Add(mat);
        }

        // =====================================================
        //  Sirena generada por código (barrido 650-950 Hz, 2 s en loop)
        // =====================================================
        static AudioClip BuildSirenClip()
        {
            const int rate = 44100;
            const float duration = 2f;
            int n = Mathf.RoundToInt(rate * duration);
            var data = new float[n];
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;                         // 0..1
                float tri = 1f - Mathf.Abs(2f * u - 1f);        // 0..1..0
                float freq = Mathf.Lerp(650f, 950f, tri);
                phase += 2f * Mathf.PI * freq / rate;
                data[i] = Mathf.Sin(phase) * 0.35f;
            }

            var clip = AudioClip.Create("Siren_Generated", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}