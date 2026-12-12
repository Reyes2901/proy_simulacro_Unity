using UnityEngine;
using FICCT.Core;

namespace FICCT.Missions
{
    /// <summary>
    /// Pulsador de alarma (caja roja en la pared). Solo sirve antes de que suene la alarma:
    /// activarlo dispara la alarma al instante y cumple la misión "alarm".
    /// Si la alarma suena sola, MissionManager marca la misión como fallida.
    /// </summary>
    public class AlarmPullStation : MonoBehaviour, IInteractable
    {
        [SerializeField] Renderer visual;

        bool used;

        public string Prompt => "Activar pulsador de alarma (E)";

        public bool CanInteract(GameObject who)
        {
            var gm = GameManager.Instance;
            return !used && gm != null && gm.State == GameState.Normal;
        }

        public void Interact(GameObject who)
        {
            if (!CanInteract(who)) return;
            used = true;

            GameManager.Instance.StartAlarm(true);              // manual = true
            GameEvents.RaiseOnMissionCompleted("alarm");

            if (visual != null)
            {
                var mat = visual.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.35f, 0.02f, 0.02f));
                mat.color = new Color(0.35f, 0.02f, 0.02f);
            }
            Debug.Log("[AlarmPullStation] Pulsador activado.");
        }
    }
}