using UnityEngine;

namespace FICCT.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] Transform cameraRoot;

        [Header("Movimiento")]
        [SerializeField] float walkSpeed = 3.5f;
        [SerializeField] float runSpeed = 5.25f;
        [SerializeField] float crouchSpeed = 1.8f;
        [SerializeField] float gravity = -9.81f;
        [SerializeField] float mouseSensitivity = 2f;
        [SerializeField] float verticalLookClamp = 85f;
        
        //
        [Header("Spawn forzado")]
        [SerializeField] bool forceSpawnOnStart = true;
        [SerializeField] Vector3 spawnPosition = new Vector3(-2f, 0.1f, 6.5f);
        [SerializeField] float spawnYaw = 90f;

        // Configuración de altura del jugador
        [Header("Agacharse")]
        [SerializeField] float standHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.1f;
        [SerializeField] float standEyeHeight = 1.7f;
        [SerializeField] float crouchEyeHeight = 1.0f;
        [SerializeField] float crouchLerpSpeed = 8f;

        public bool InputEnabled { get; set; } = true;
        public bool IsCrouching { get; private set; }
        public Vector3 Velocity => _velocity;

        CharacterController _cc;
        float _pitch;
        float _yaw;
        Vector3 _velocity;
        bool _cursorLocked;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (cameraRoot == null && Camera.main != null) cameraRoot = Camera.main.transform;
        }
        static readonly Vector3 SpawnPos = new Vector3(3f, 0.1f, 10f);   // dentro del edificio, en el corredor
        const float SpawnYaw = 90f; 
        
        void OnEnable()
        {
            LockCursor(true);
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = SpawnPos;
            transform.rotation = Quaternion.Euler(0f, SpawnYaw, 0f);
            _yaw = SpawnYaw;
            if (cc != null) cc.enabled = true;
            Debug.Log($"[Player] Spawn en {SpawnPos} yaw={SpawnYaw}");
        }

        void OnDisable() => LockCursor(false);

        void Update()
        {
            if (!InputEnabled) { _velocity = Vector3.zero; return; }

            if (Input.GetKeyDown(KeyCode.Escape)) LockCursor(false);
            if (Input.GetMouseButtonDown(0) && !_cursorLocked) LockCursor(true);

            if (_cursorLocked) Look();

            Crouch();
            Move();
        }

        void Look()
        {
            _yaw   += Input.GetAxis("Mouse X") * mouseSensitivity;
            _pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, -verticalLookClamp, verticalLookClamp);

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraRoot != null) cameraRoot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        void Crouch()
        {
            bool wantCrouch = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
            if (wantCrouch) IsCrouching = true;
            else if (IsCrouching && !IsCeilingAbove()) IsCrouching = false;

            float targetH = IsCrouching ? crouchHeight : standHeight;
            if (!Mathf.Approximately(_cc.height, targetH))
            {
                float newH = Mathf.Lerp(_cc.height, targetH, Time.deltaTime * crouchLerpSpeed);
                _cc.height = newH;
                _cc.center = new Vector3(0f, newH * 0.5f, 0f);
            }

            if (cameraRoot != null)
            {
                float targetEye = IsCrouching ? crouchEyeHeight : standEyeHeight;
                var p = cameraRoot.localPosition;
                p.y = Mathf.Lerp(p.y, targetEye, Time.deltaTime * crouchLerpSpeed);
                cameraRoot.localPosition = p;
            }
        }

        bool IsCeilingAbove()
        {
            return Physics.SphereCast(transform.position + Vector3.up * 0.5f,
                0.2f, Vector3.up, out _, standHeight - 0.5f);
        }

        void Move()
        {
            float speed = IsCrouching
                ? crouchSpeed
                : (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? runSpeed : walkSpeed);

            Vector3 input = (transform.right * Input.GetAxisRaw("Horizontal") +
                             transform.forward * Input.GetAxisRaw("Vertical")).normalized;
            Vector3 horizontal = input * speed;

            if (_cc.isGrounded && _velocity.y < 0f) _velocity.y = -2f;
            _velocity.y += gravity * Time.deltaTime;

            _cc.Move((horizontal + _velocity) * Time.deltaTime);
        }

        void LockCursor(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}