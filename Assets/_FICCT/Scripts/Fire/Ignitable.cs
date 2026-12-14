using UnityEngine;

namespace FICCT.Fire
{
    public class Ignitable : MonoBehaviour
    {
        [SerializeField] bool canBeIgnited = true;
        [SerializeField] GameObject firePrefabOverride;
        [SerializeField] float igniteDelay = 0f;

        public bool TryIgnite()
        {
            if (!canBeIgnited) return false;
            var prefab = firePrefabOverride;
            if (prefab != null)
                Instantiate(prefab, transform.position + Vector3.up * 0.2f, Quaternion.identity);
            return true;
        }
    }
}