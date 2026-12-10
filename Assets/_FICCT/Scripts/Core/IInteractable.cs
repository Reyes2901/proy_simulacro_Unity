using UnityEngine;

namespace FICCT.Core
{
    // Todo lo que se puede activar con E.
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract(GameObject who);
        void Interact(GameObject who);
    }
}