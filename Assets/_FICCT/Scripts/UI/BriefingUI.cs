using UnityEngine;
using TMPro;
using FICCT.Core;

namespace FICCT.UI
{
    /// <summary>
    /// Pantalla inicial: título, controles y misiones. Se muestra solo en estado Briefing.
    /// El texto se escribe desde el builder (Tools > FICCT > Create Game Flow) y aquí solo
    /// se rellena si algún label está vacío. Evitamos símbolos fuera de Latin-1 (la fuente TMP por defecto no los trae).
    /// </summary>
    public class BriefingUI : MonoBehaviour
    {
        public const string DefaultTitle = "SIMULACRO DE INCENDIO - FICCT";

        public const string DefaultBody =
            "CONTROLES\n" +
            "WASD ........ Moverse\n" +
            "Shift ........ Correr\n" +
            "C / Ctrl .... Agacharse (el humo daña menos agachado)\n" +
            "E ............ Interactuar (puertas, rescatar, pulsador)\n" +
            "Clic izq. .... Usar el extintor\n" +
            "\n" +
            "MISIONES\n" +
            "* Evacuar el edificio y llegar al patio\n" +
            "* Rescatar al menos 3 personas atrapadas\n" +
            "* Activar el pulsador de alarma\n" +
            "\n" +
            "Los fuegos grandes no se apagan: evacúa.";

        public const string DefaultHint = "Presiona ENTER para comenzar";

        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text bodyLabel;
        [SerializeField] TMP_Text hintLabel;

        GameManager manager;

        void Start()
        {
            if (titleLabel != null && string.IsNullOrEmpty(titleLabel.text)) titleLabel.text = DefaultTitle;
            if (bodyLabel  != null && string.IsNullOrEmpty(bodyLabel.text))  bodyLabel.text  = DefaultBody;
            if (hintLabel  != null && string.IsNullOrEmpty(hintLabel.text))  hintLabel.text  = DefaultHint;

            manager = GameManager.Instance;
            if (manager == null)
            {
                Debug.LogWarning("[BriefingUI] No hay GameManager en la escena. Usa Tools > FICCT > Create Game Flow.");
                return;
            }

            manager.OnStateChanged += HandleState;
            HandleState(manager.State);
        }

        void OnDestroy()
        {
            if (manager != null) manager.OnStateChanged -= HandleState;
        }

        void Update()
        {
            // Pulso suave del texto "ENTER".
            if (hintLabel != null && panel != null && panel.activeSelf)
                hintLabel.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f);
        }

        void HandleState(GameState state)
        {
            if (panel != null) panel.SetActive(state == GameState.Briefing);
        }
    }
}