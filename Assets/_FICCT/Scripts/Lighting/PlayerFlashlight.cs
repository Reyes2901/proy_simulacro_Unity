using UnityEngine;
using FICCT.Core;

namespace FICCT.Lighting
{
    /// <summary>Linterna del jugador (tecla F), batería ilimitada. Solo durante el simulacro.</summary>
    public class PlayerFlashlight : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        [SerializeField] KeyCode key = KeyCode.F;
        [SerializeField] float range = 18f;
        [SerializeField] float spotAngle = 55f;
        [SerializeField] float intensity = 3.5f;

        Light spot;

        void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>(true);
            if (viewCamera == null) { enabled = false; return; }

            var go = new GameObject("Flashlight");
            go.transform.SetParent(viewCamera.transform, false);
            go.transform.localPosition = new Vector3(0.15f, -0.1f, 0.1f);

            spot = go.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = range;
            spot.spotAngle = spotAngle;
            spot.intensity = intensity;
            spot.color = new Color(1f, 0.97f, 0.9f);
            spot.shadows = LightShadows.None;
            spot.enabled = false;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool running = gm != null && (gm.State == GameState.Normal || gm.State == GameState.Alarm);

            if (!running) { spot.enabled = false; return; }
            if (Input.GetKeyDown(key)) spot.enabled = !spot.enabled;
        }
    }
}