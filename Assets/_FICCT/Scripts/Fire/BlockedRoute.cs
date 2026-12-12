using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using FICCT.Core;

namespace FICCT.Fire
{
    /// <summary>
    /// Bloqueo físico + de NavMesh (derrumbe o fuego). Empieza apagado; a los triggerAfterAlarmSeconds
    /// de alarma se activa: collider sólido (para el jugador), NavMeshObstacle con carve (para los NPC),
    /// escombros visuales y, opcional, fuegos. Dispara GameEvents.OnRouteBlocked.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(NavMeshObstacle))]
    public class BlockedRoute : MonoBehaviour
    {
        public enum BlockType { Debris, Fire }

        [Header("Identidad")]
        [Tooltip("Grupo de señales que pasan a 'Bloqueada' (ExitSign.routeGroup).")]
        [SerializeField] string routeGroup = "MainStair";
        [SerializeField] BlockType type = BlockType.Debris;

        [Header("Disparo")]
        [SerializeField] float triggerAfterAlarmSeconds = 70f;

        
        [Header("Volumen (el transform es el CENTRO)")]
        [SerializeField] Vector3 size = new Vector3(8f, 3.2f, 3.7f);

        [Header("Visual")]
        [SerializeField] int debrisPieces = 14;
        [Tooltip("Opcional: Fire.prefab. Se usa si type=Fire o si fireCount > 0.")]
        [SerializeField] GameObject firePrefab;
        [SerializeField] int fireCount = 2;
        [Range(0f, 1f)] [SerializeField] float fireIntensity = 0.8f;

        [Header("Validación (ruta que debe seguir existiendo)")]
        [SerializeField] Vector3 validationStart = new Vector3(36f, 14.5f, 10f);   // pasillo P4
        [SerializeField] Vector3 validationEnd = new Vector3(30f, 0.1f, -15f);     // patio

        public string RouteGroup => routeGroup;
        public bool IsBlocked { get; private set; }

        BoxCollider box;
        NavMeshObstacle obstacle;
        Coroutine waitRoutine;

        // =====================================================
        void Awake()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = Vector3.zero;
            box.size = size;
            box.enabled = false;

            obstacle = GetComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = Vector3.zero;
            obstacle.size = size;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            obstacle.enabled = false;
        }

        void OnEnable()  => GameEvents.OnAlarmStarted += HandleAlarm;

        void OnDisable()
        {
            GameEvents.OnAlarmStarted -= HandleAlarm;
            if (waitRoutine != null) { StopCoroutine(waitRoutine); waitRoutine = null; }
        }

        void HandleAlarm()
        {
            if (waitRoutine != null) StopCoroutine(waitRoutine);
            waitRoutine = StartCoroutine(WaitAndBlock());
        }

        IEnumerator WaitAndBlock()
        {
            yield return new WaitForSeconds(triggerAfterAlarmSeconds);

            var gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Alarm) yield break;
            Block();
        }

        // =====================================================
        /// <summary>Activa el bloqueo. También disponible en el menú contextual del componente (en Play).</summary>
        [ContextMenu("Block Now")]
        public void Block()
        {
            if (IsBlocked || !Application.isPlaying) return;
            IsBlocked = true;

            box.enabled = true;
            obstacle.enabled = true;     // carve: recorta el NavMesh

            BuildDebris();
            if (type == BlockType.Fire || (firePrefab != null && fireCount > 0)) SpawnFires();

            Debug.Log($"[BlockedRoute] '{name}' BLOQUEADA (grupo {routeGroup}).");
            GameEvents.RaiseOnRouteBlocked(transform);
            StartCoroutine(ValidateRoute());
        }

        void BuildDebris()
        {
            var root = new GameObject("Debris").transform;
            root.SetParent(transform, false);

            // Material gris clonado del primitivo (ya incluido en el build).
            var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mat = new Material(probe.GetComponent<Renderer>().sharedMaterial);
            Destroy(probe);
            Color c = new Color(0.32f, 0.3f, 0.28f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            mat.color = c;

            float baseY = -size.y * 0.5f;
            for (int i = 0; i < debrisPieces; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(piece.GetComponent<Collider>());       // el collider sólido es el BoxCollider del bloqueo
                piece.transform.SetParent(root, false);

                float s = Random.Range(0.4f, 1.3f);
                piece.transform.localScale = new Vector3(s, s * Random.Range(0.5f, 1.2f), s * Random.Range(0.6f, 1.4f));
                piece.transform.localPosition = new Vector3(
                    Random.Range(-size.x * 0.45f, size.x * 0.45f),
                    baseY + piece.transform.localScale.y * 0.5f + Random.Range(0f, size.y * 0.3f),
                    Random.Range(-size.z * 0.45f, size.z * 0.45f));
                piece.transform.localRotation = Random.rotation;
                piece.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        void SpawnFires()
        {
            if (firePrefab == null) return;

            float baseY = transform.position.y - size.y * 0.5f + 0.05f;
            for (int i = 0; i < fireCount; i++)
            {
                var pos = new Vector3(
                    transform.position.x + Random.Range(-size.x * 0.35f, size.x * 0.35f),
                    baseY,
                    transform.position.z + Random.Range(-size.z * 0.35f, size.z * 0.35f));

                var go = Instantiate(firePrefab, pos, Quaternion.identity, transform);
                var fs = go.GetComponent<FireSource>();
                if (fs != null) fs.Ignite(fireIntensity);
            }
        }

        IEnumerator ValidateRoute()
        {
            yield return new WaitForSeconds(0.6f);   // deja que el carve se aplique

            var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(validationStart, out NavMeshHit a, 3f, filter) ||
                !NavMesh.SamplePosition(validationEnd, out NavMeshHit b, 3f, filter))
            {
                Debug.LogWarning("[BlockedRoute] No se pudo validar la ruta (puntos fuera del NavMesh).");
                yield break;
            }

            var path = new NavMeshPath();
            NavMesh.CalculatePath(a.position, b.position, filter, path);
            if (path.status == NavMeshPathStatus.PathComplete)
                Debug.Log("[BlockedRoute] Ruta alternativa OK (P4 -> patio por la salida que sigue abierta).");
            else
                Debug.LogError($"[BlockedRoute] Tras el bloqueo NO hay ruta completa P4 -> patio ({path.status}). " +
                               "Revisa el tamaño del bloqueo o la escalera de emergencia.");
        }

        void OnDrawGizmos()
        {
            Gizmos.color = IsBlocked ? new Color(1f, 0f, 0f, 0.5f) : new Color(1f, 0.5f, 0f, 0.35f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.DrawCube(Vector3.zero, size);
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}