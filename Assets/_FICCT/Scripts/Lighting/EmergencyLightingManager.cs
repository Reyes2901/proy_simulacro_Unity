using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using FICCT.Core;

namespace FICCT.Lighting
{
    /// <summary>
    /// Al empezar la emergencia: parpadeo breve y corte de las luces normales; encendido gradual de las
    /// luces de emergencia (ámbar, "respiran"); baja la luz ambiente y el sol para que el interior quede en penumbra.
    /// Luces normales = objetos con tag "NormalLight" (si existen) o las que crea por código.
    /// </summary>
    public class EmergencyLightingManager : MonoBehaviour
    {
        [Header("Luces normales")]
        [SerializeField] bool autoCreateNormalLights = true;
        [SerializeField] Color normalColor = new Color(1f, 0.96f, 0.88f);
        [SerializeField] float normalIntensity = 1.6f;
        [SerializeField] float normalRange = 11f;

        [Header("Luces de emergencia")]
        [SerializeField] Color emergencyColor = new Color(1f, 0.55f, 0.15f);
        [SerializeField] float emergencyIntensity = 1.6f;
        [SerializeField] float emergencyRange = 7f;

        [Header("Transición")]
        [SerializeField] float flickerSeconds = 0.4f;
        [SerializeField] float fadeSeconds = 1.5f;
        [Range(0f, 1f)] [SerializeField] float emergencyAmbientFactor = 0.12f;
        [Range(0f, 1f)] [SerializeField] float sunEmergencyFactor = 0.3f;
        [SerializeField] Light sun;

        // ASUNCION: pasillo central en Z=10; escalera principal en X16..24, Z11.75..20.
        static readonly float[] NormalXs    = { 10f, 28f, 46f, 60f };
        static readonly float[] EmergencyXs = { 8f, 24f, 40f, 56f };
        const float CorridorZ = 10f;
        const float LightHeight = 3f;

        readonly List<Light> normalLights = new List<Light>();
        readonly List<Light> emergencyLights = new List<Light>();

        Transform container;
        bool emergencyActive;
        bool ambientCaptured;
        AmbientMode baseAmbientMode;
        float baseAmbientIntensity;
        Color baseAmbientLight, baseSky, baseEquator, baseGround;
        float baseSunIntensity;

        // =====================================================
        void Awake()
        {
            var lighting = GameObject.Find("--- LIGHTING ---");
            container = new GameObject("GeneratedLights").transform;
            if (lighting != null) container.SetParent(lighting.transform, false);

            FindTaggedNormalLights();
        }

        void OnEnable()  => GameEvents.OnAlarmStarted += HandleAlarm;
        void OnDisable() => GameEvents.OnAlarmStarted -= HandleAlarm;

        void Start()
        {
            if (normalLights.Count == 0 && autoCreateNormalLights) CreateNormalLights();
            CreateEmergencyLights();

            if (sun == null) sun = RenderSettings.sun != null ? RenderSettings.sun : FindDirectionalLight();
        }

        void OnDestroy()
        {
            if (ambientCaptured) ApplyAmbient(0f);
            if (sun != null && ambientCaptured) sun.intensity = baseSunIntensity;
        }

        // =====================================================
        void FindTaggedNormalLights()
        {
            try
            {
                foreach (var go in GameObject.FindGameObjectsWithTag("NormalLight"))
                    foreach (var l in go.GetComponentsInChildren<Light>(true))
                        if (!normalLights.Contains(l)) normalLights.Add(l);
            }
            catch (UnityException) { /* el tag NormalLight no existe todavía: se ignora */ }
        }

        static Light FindDirectionalLight()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) return l;
            return null;
        }

        Light MakePointLight(string name, Vector3 pos, Color color, float intensity, float range, bool enabled)
        {
            var go = new GameObject(name);
            go.transform.SetParent(container, false);
            go.transform.position = pos;

            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.enabled = enabled;
            return l;
        }

        void CreateNormalLights()
        {
            for (int f = 0; f <= 4; f++)
                foreach (float x in NormalXs)
                    normalLights.Add(MakePointLight($"NormalLight_P{f}_X{(int)x}",
                        new Vector3(x, GameConstants.FloorY(f) + LightHeight, CorridorZ),
                        normalColor, normalIntensity, normalRange, true));
        }

        void CreateEmergencyLights()
        {
            for (int f = 0; f <= 4; f++)
            {
                float y = GameConstants.FloorY(f) + LightHeight;
                foreach (float x in EmergencyXs)
                    emergencyLights.Add(MakePointLight($"EmergencyLight_P{f}_X{(int)x}",
                        new Vector3(x, y, CorridorZ), emergencyColor, 0f, emergencyRange, false));

                // escalera principal
                emergencyLights.Add(MakePointLight($"EmergencyLight_P{f}_Stairs",
                    new Vector3(20f, y, 16f), emergencyColor, 0f, emergencyRange, false));
            }
        }

        // =====================================================
        void HandleAlarm() => StartCoroutine(EmergencyRoutine());

        IEnumerator EmergencyRoutine()
        {
            // 1) Parpadeo y corte de las luces normales
            float t = 0f;
            while (t < flickerSeconds)
            {
                foreach (var l in normalLights) if (l != null) l.enabled = Random.value > 0.5f;
                t += 0.05f;
                yield return new WaitForSeconds(0.05f);
            }
            foreach (var l in normalLights) if (l != null) l.enabled = false;

            GameEvents.RaiseOnEmergencyStateChanged(EmergencyState.Emergency);
            Debug.Log("[EmergencyLighting] Luces normales cortadas; solo emergencia.");

            // 2) Encendido gradual de emergencia + penumbra
            CaptureAmbient();
            foreach (var l in emergencyLights) if (l != null) { l.intensity = 0f; l.enabled = true; }

            t = 0f;
            int frame = 0;
            while (t < fadeSeconds)
            {
                float k = Mathf.Clamp01(t / fadeSeconds);
                foreach (var l in emergencyLights) if (l != null) l.intensity = emergencyIntensity * k;
                ApplyAmbient(k);
                if (sun != null) sun.intensity = Mathf.Lerp(baseSunIntensity, baseSunIntensity * sunEmergencyFactor, k);
                if (++frame % 15 == 0) DynamicGI.UpdateEnvironment();
                t += Time.deltaTime;
                yield return null;
            }

            ApplyAmbient(1f);
            if (sun != null) sun.intensity = baseSunIntensity * sunEmergencyFactor;
            DynamicGI.UpdateEnvironment();
            emergencyActive = true;
        }

        void Update()
        {
            if (!emergencyActive) return;

            // "Respiración" suave de las luces de emergencia
            float t = Time.time * 2f;
            for (int i = 0; i < emergencyLights.Count; i++)
            {
                var l = emergencyLights[i];
                if (l == null) continue;
                l.intensity = emergencyIntensity * (0.88f + 0.12f * Mathf.Sin(t + i * 0.7f));
            }
        }

        // =====================================================
        //  Ambiente
        // =====================================================
        void CaptureAmbient()
        {
            if (ambientCaptured) return;
            ambientCaptured = true;

            baseAmbientMode = RenderSettings.ambientMode;
            baseAmbientIntensity = RenderSettings.ambientIntensity;
            baseAmbientLight = RenderSettings.ambientLight;
            baseSky = RenderSettings.ambientSkyColor;
            baseEquator = RenderSettings.ambientEquatorColor;
            baseGround = RenderSettings.ambientGroundColor;
            baseSunIntensity = sun != null ? sun.intensity : 1f;
        }

        /// <summary>k = 0 -> ambiente original; k = 1 -> ambiente de emergencia.</summary>
        void ApplyAmbient(float k)
        {
            float f = Mathf.Lerp(1f, emergencyAmbientFactor, k);

            if (baseAmbientMode == AmbientMode.Skybox)
            {
                RenderSettings.ambientIntensity = baseAmbientIntensity * f;
            }
            else
            {
                RenderSettings.ambientLight = baseAmbientLight * f;
                RenderSettings.ambientSkyColor = baseSky * f;
                RenderSettings.ambientEquatorColor = baseEquator * f;
                RenderSettings.ambientGroundColor = baseGround * f;
            }
        }
    }
}