using UnityEngine;
using FICCT.Core;

namespace FICCT.Fire
{
    /// <summary>Extintor colgado en la pared (layer Interactable). E = recogerlo.</summary>
    public class ExtinguisherPickup : MonoBehaviour, IInteractable
    {
        public string Prompt => "Recoger extintor (E)";

        public bool CanInteract(GameObject who)
        {
            var ext = who != null ? who.GetComponentInParent<Extinguisher>() : null;
            return ext != null && !ext.IsEquipped;
        }

        public void Interact(GameObject who)
        {
            var ext = who != null ? who.GetComponentInParent<Extinguisher>() : null;
            if (ext == null || ext.IsEquipped) return;

            ext.Equip();
            gameObject.SetActive(false);
        }
    }
}