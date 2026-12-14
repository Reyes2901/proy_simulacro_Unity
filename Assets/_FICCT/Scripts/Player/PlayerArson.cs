using UnityEngine;
using FICCT.Core;
using FICCT.Fire;

namespace FICCT.Player
{
    /// <summary>
    /// iMac como "anti-extintor". Clic izquierdo = rayo corto:
    ///   - FireSource → aviva el fuego.
    ///   - Ignitable → lo prende.
    ///   - Cualquier otra cosa → instancia Fire.prefab en el punto.
    /// Tiene carga limitada y FX de chispas + humo en el punto de impacto.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerArson : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] Camera viewCamera;
        [SerializeField] GameObject firePrefab;
        [SerializeField] Transform handSocket;
        [SerializeField] GameObject pcHandModelPrefab;

        [Header("Uso")]
        [SerializeField] float range          = 4.5f;
        [SerializeField] float fireRate       = 8f;
        [SerializeField] float avivarRate     = 0.35f;
        [SerializeField] float chargeMax      = 100f;
        [SerializeField] float chargePerShot  = 2.5f;

        [Header("FX (auto si están vacíos)")]
        [SerializeField] ParticleSystem sparkFX;
        [SerializeField] ParticleSystem smokeFX;

        float charge;
        float nextShotTime;
        bool  hasPc;
        GameObject handModel;
        bool fxBuilt;

        public bool  HasPc     => hasPc;
        public float Charge    => charge;
        public float ChargeMax => chargeMax;

        void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            charge = chargeMax;
        }

        // ============================================================
        //  Equipar
        // ============================================================
        public void EquipPc(Transform source)
        {
            hasPc = true;

            if (handSocket != null)
            {
                if (pcHandModelPrefab != null)
                {
                    handModel = Instantiate(pcHandModelPrefab, handSocket);
                    handModel.transform.localPosition = Vector3.zero;
                    handModel.transform.localRotation = Quaternion.identity;
                }
                else
                {
                    handModel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    handModel.name = "PC_HandModel";
                    handModel.transform.SetParent(handSocket, false);
                    handModel.transform.localPosition = new Vector3(0.05f, -0.05f, 0.10f);
                    handModel.transform.localScale    = new Vector3(0.18f, 0.14f, 0.02f);
                    var rend = handModel.GetComponent<Renderer>();
                    if (rend != null) rend.material.color = new Color(0.86f, 0.87f, 0.89f);
                }
            }

            if (!fxBuilt) BuildFX();
            Debug.Log("[PlayerArson] iMac equipada.");
        }

        // ============================================================
        //  Loop
        // ============================================================
        void Update()
        {
            if (!hasPc) return;
            if (Input.GetMouseButton(0) && Time.time >= nextShotTime && charge > 0f)
            {
                nextShotTime = Time.time + 1f / fireRate;
                TryIgnite();
            }
        }

        void TryIgnite()
        {
            charge = Mathf.Max(0f, charge - chargePerShot);
            if (charge <= 0f)
            {
                Debug.Log("[PlayerArson] iMac sin batería.");
                return;
            }

            Vector3 origin = viewCamera.transform.position;
            Vector3 dir    = viewCamera.transform.forward;
            if (!Physics.Raycast(origin, dir, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
            {
                EmitFX(origin + dir * range * 0.7f);
                return;
            }

            EmitFX(hit.point);

            var fs = hit.collider.GetComponentInParent<FireSource>();
            if (fs != null) { fs.AddIntensity(avivarRate / fireRate); return; }

            var ign = hit.collider.GetComponentInParent<Ignitable>();
            if (ign != null && ign.TryIgnite()) return;

            if (firePrefab != null)
            {
                Vector3 spawn = hit.point + hit.normal * 0.05f;
                Instantiate(firePrefab, spawn, Quaternion.identity);
            }
        }

        // ============================================================
        //  FX
        // ============================================================
        void BuildFX()
        {
            fxBuilt = true;

            if (sparkFX == null)
                sparkFX = CreateBurstFX("PC_SparksFX",
                    new Color(1f, 0.7f, 0.1f),
                    lifetime: 0.4f, speed: 3.5f, size: 0.035f, maxParticles: 40);

            if (smokeFX == null)
                smokeFX = CreateBurstFX("PC_SmokeFX",
                    new Color(0.25f, 0.25f, 0.25f, 0.7f),
                    lifetime: 1.6f, speed: 1.0f, size: 0.18f, maxParticles: 20, gravity: -0.1f);
        }

        ParticleSystem CreateBurstFX(string name, Color col,
            float lifetime, float speed, float size, int maxParticles, float gravity = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            // ⚠️ CLAVE: parar el sistema ANTES de tocar main.duration.
            //    Unity crea el ParticleSystem en estado "playing";
            //    cambiar main.duration estando en playing lanza:
            //    "Setting the duration while system is still playing is not supported."
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration          = 0.5f;
            main.loop              = false;
            main.startLifetime     = lifetime;
            main.startSpeed        = speed;
            main.startSize         = size;
            main.startColor        = col;
            main.maxParticles      = maxParticles;
            main.gravityModifier   = gravity;
            main.simulationSpace   = ParticleSystemSimulationSpace.World;
            main.playOnAwake       = false;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius    = 0.05f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var shader   = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
                renderer.material = new Material(shader) { color = col };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows    = false;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        void EmitFX(Vector3 worldPos)
        {
            if (sparkFX != null)
            {
                var ep = new ParticleSystem.EmitParams { position = worldPos };
                sparkFX.Emit(ep, 6);
            }
            if (smokeFX != null)
            {
                var ep = new ParticleSystem.EmitParams { position = worldPos };
                smokeFX.Emit(ep, 2);
            }
        }
    }
}