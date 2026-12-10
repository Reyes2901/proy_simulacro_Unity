using UnityEngine;
using TMPro;
using FICCT.Player;

namespace FICCT.UI
{
    // Controla el texto inferior ("Abrir puerta (E)") y la mirilla.
    // Se suscribe al evento del interactor para refrescar el prompt.
    public class InteractionPromptUI : MonoBehaviour
    {
        [SerializeField] TextMeshProUGUI promptLabel;
        [SerializeField] GameObject crosshair;
        [SerializeField] PlayerInteractor interactor;

        void OnEnable()
        {
            if (interactor != null) interactor.OnTargetChanged += SetPrompt;
            SetPrompt(null);
        }

        void OnDisable()
        {
            if (interactor != null) interactor.OnTargetChanged -= SetPrompt;
        }

        public void SetPrompt(string prompt)
        {
            if (promptLabel == null) return;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            promptLabel.text = hasPrompt ? prompt : "";
            promptLabel.gameObject.SetActive(hasPrompt);
        }
    }
}