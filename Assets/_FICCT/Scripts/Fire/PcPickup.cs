using UnityEngine;
using FICCT.Core;
using FICCT.Player;

namespace FICCT.Fire
{
    /// <summary>
    /// iMac recogible. Al pulsar E, se equipa en el jugador y se puede usar
    /// como "anti-extintor": dispara fuego en lugar de apagarlo.
    /// </summary>
    public class PcPickup : MonoBehaviour, IInteractable
    {
        [Header("Prompt")]
        [SerializeField] string promptIdle = "Recoger iMac (E)";

        [Header("Referencias")]
        [SerializeField] PlayerArson playerArson;   // se autocompleta si hay uno en escena

        public string Prompt => promptIdle;
        public bool CanInteract(GameObject who) => true;

        public void Interact(GameObject who)
        {
            if (playerArson == null)
                playerArson = Object.FindAnyObjectByType<PlayerArson>();
            if (playerArson == null)
            {
                Debug.LogWarning("[PcPickup] No hay PlayerArson en escena.");
                return;
            }

            // El jugador solo puede llevar un objeto "equipado" (extintor o iMac)
            if (playerArson.HasPc) return;

            playerArson.EquipPc(transform);
            // Se oculta del mundo (como el extintor del muro)
            gameObject.SetActive(false);
        }
    }
}