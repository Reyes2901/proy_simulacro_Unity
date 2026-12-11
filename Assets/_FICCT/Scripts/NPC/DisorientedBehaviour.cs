using UnityEngine;
using FICCT.Core;

namespace FICCT.NPC
{
    // Solo activo si el perfil tiene startsDisoriented = true.
    // En estado Disoriented, el jugador puede pulsar E para guiarlo (-> Following).
    public class DisorientedBehaviour : MonoBehaviour, IInteractable
    {
        NpcController _controller;
        bool _canGuide;
        GameObject _floatingText;

        public string Prompt => "Guiar (E)";

        public bool CanInteract(GameObject who) =>
            _canGuide && _controller != null && _controller.CurrentState == NpcController.NpcState.Disoriented;

        public void Interact(GameObject who)
        {
            if (!_canGuide) return;
            _canGuide = false;
            _controller.ForceState(NpcController.NpcState.Following);
            if (_floatingText != null) _floatingText.SetActive(false);
        }

        void Awake()
        {
            _controller = GetComponent<NpcController>();
        }

        void OnEnable()
        {
            if (_controller != null) _controller.OnStateChanged += HandleStateChanged;
        }

        void OnDisable()
        {
            if (_controller != null) _controller.OnStateChanged -= HandleStateChanged;
        }

        void HandleStateChanged(NpcController.NpcState state)
        {
            bool isDisoriented = (state == NpcController.NpcState.Disoriented);

            if (isDisoriented && _floatingText == null)
                CreateFloatingText();

            if (_floatingText != null) _floatingText.SetActive(isDisoriented);

            _canGuide = isDisoriented;
        }

        void CreateFloatingText()
        {
            var go = new GameObject("FloatingText_Disoriented");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.2f, 0f);

            var tmp = go.AddComponent<TMPro.TextMeshPro>();
            tmp.text = "¡Estoy perdido!";
            tmp.fontSize = 0.4f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.2f);
            tmp.rectTransform.sizeDelta = new Vector2(2f, 0.5f);

            _floatingText = go;
        }
    }
}