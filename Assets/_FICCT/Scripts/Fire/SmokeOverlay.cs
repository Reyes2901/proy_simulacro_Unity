using UnityEngine;
using UnityEngine.UI;

namespace FICCT.Fire
{
    /// <summary>
    /// Viñeta gris en el HUD y niebla cuando el jugador está dentro de un SmokeZone.
    /// Lee SmokeZone.PlayerDensity (suavizado) y restaura la niebla original al salir.
    /// </summary>
    public class SmokeOverlay : MonoBehaviour
    {
        [SerializeField] Image overlay;
        [SerializeField] float maxAlpha = 0.75f;
        [SerializeField] float maxFogDensity = 0.25f;
        [SerializeField] Color fogColor = new Color(0.18f, 0.18f, 0.18f);
        [SerializeField] float smoothing = 3f;

        float smoothed;
        bool fogOverridden;
        bool baseFog;
        FogMode baseMode;
        Color baseColor;
        float baseDensity;

        void Start() => CacheFog();

        void CacheFog()
        {
            baseFog = RenderSettings.fog;
            baseMode = RenderSettings.fogMode;
            baseColor = RenderSettings.fogColor;
            baseDensity = RenderSettings.fogDensity;
        }

        void Update()
        {
            float since = Time.time - SmokeZone.PlayerDensityTime;
            float target = (since >= 0f && since < 0.15f) ? SmokeZone.PlayerDensity : 0f;
            smoothed = Mathf.Lerp(smoothed, target, 1f - Mathf.Exp(-smoothing * Time.deltaTime));

            if (overlay != null)
            {
                var c = overlay.color;
                c.a = smoothed * maxAlpha;
                overlay.color = c;
            }

            if (smoothed > 0.01f)
            {
                if (!fogOverridden) { CacheFog(); fogOverridden = true; }
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = Mathf.Lerp(baseDensity, maxFogDensity, smoothed);
            }
            else if (fogOverridden)
            {
                RestoreFog();
            }
        }

        void RestoreFog()
        {
            RenderSettings.fog = baseFog;
            RenderSettings.fogMode = baseMode;
            RenderSettings.fogColor = baseColor;
            RenderSettings.fogDensity = baseDensity;
            fogOverridden = false;
        }

        void OnDestroy()
        {
            if (fogOverridden) RestoreFog();
        }
    }
}