using UnityEngine;
using FICCT.Core;

namespace FICCT.Player
{
    // Raycast desde la cámara. Detecta IInteractable (puertas, futuros extintores/NPC).
    // Si el jugador pulsa E y hay objetivo, llama Interact().
    [RequireComponent(typeof(Camera))]
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Raycast")]
        [SerializeField] Camera viewCamera;
        [SerializeField] float maxDistance = 2.5f;
        [SerializeField] LayerMask interactionMask;

        public event System.Action<string> OnTargetChanged;
        public string CurrentPrompt { get; private set; }

        IInteractable _currentTarget;

        void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponent<Camera>();
            if (viewCamera == null) viewCamera = Camera.main;

            if (interactionMask == 0)
            {
                int env   = LayerMask.NameToLayer("Environment");
                int inter = LayerMask.NameToLayer("Interactable");
                int npc   = LayerMask.NameToLayer("NPC");
                if (env   >= 0) interactionMask |= 1 << env;
                if (inter  >= 0) interactionMask |= 1 << inter;
                if (npc   >= 0) interactionMask |= 1 << npc;
            }
        }

        void Update()
        {
            if (viewCamera == null) return;

            IInteractable found = null;
            if (Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out RaycastHit hit, maxDistance, interactionMask, QueryTriggerInteraction.Collide))
            {
                found = hit.collider.GetComponentInParent<IInteractable>();
                if (found != null && !found.CanInteract(gameObject)) found = null;
            }

            if (found != _currentTarget)
            {
                _currentTarget = found;
                CurrentPrompt = found?.Prompt;
                OnTargetChanged?.Invoke(CurrentPrompt);
            }

            if (_currentTarget != null && Input.GetKeyDown(KeyCode.E))
                _currentTarget.Interact(gameObject);
        }
    }
}