using UnityEngine;
using UnityEngine.AI;
using FICCT.Core;

namespace FICCT.Building
{
    // Puerta con bisagra. IInteractable para T2.2 (tecla E).
    public class Door : MonoBehaviour, IInteractable
    {
        [Header("Bisagra")]
        [SerializeField] Transform pivot;
        [SerializeField] float openSpeed = 6f;
        public float openAngle = 95f;

        [Header("Estado")]
        [SerializeField] bool isOpen = true;    // Inicia ABIERTA para no bloquear NPCs.

        [Header("NavMesh")]
        [SerializeField] NavMeshObstacle carveObstacle;  // Se activa solo si cerrada.

        public bool IsOpen => isOpen;

        public event System.Action OnToggled;

        public string Prompt => isOpen ? "Cerrar puerta (E)" : "Abrir puerta (E)";
        public bool CanInteract(GameObject who) => true;

        // Llamado por el builder de Editor al crear el prefab.
        public void SetupPivot(Transform p)
        {
            pivot = p;
            carveObstacle = GetComponent<NavMeshObstacle>();
        }

        void Start()
        {
            // Estado visual inicial según isOpen.
            if (pivot != null)
                pivot.localRotation = isOpen ? Quaternion.Euler(0f, openAngle, 0f) : Quaternion.identity;
            if (carveObstacle != null) carveObstacle.enabled = !isOpen;
        }

        public void Toggle()
        {
            isOpen = !isOpen;
            if (carveObstacle != null) carveObstacle.enabled = !isOpen;
            StopAllCoroutines();
            StartCoroutine(AnimatePivot());
            OnToggled?.Invoke();
        }

        public void Interact(GameObject who) => Toggle();

        System.Collections.IEnumerator AnimatePivot()
        {
            if (pivot == null) yield break;
            Quaternion from = pivot.localRotation;
            Quaternion to   = isOpen ? Quaternion.Euler(0f, openAngle, 0f) : Quaternion.identity;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * openSpeed;
                pivot.localRotation = Quaternion.Slerp(from, to, Mathf.Clamp01(t));
                yield return null;
            }
            pivot.localRotation = to;
        }
    }
}