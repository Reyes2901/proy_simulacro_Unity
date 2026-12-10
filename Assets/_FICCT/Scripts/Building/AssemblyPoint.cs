using System;
using System.Collections.Generic;
using UnityEngine;

namespace FICCT.Building
{
    [RequireComponent(typeof(BoxCollider))]
    public class AssemblyPoint : MonoBehaviour
    {
        public event Action<GameObject> OnPersonArrived;

        readonly HashSet<GameObject> _inside = new HashSet<GameObject>();
        public int Count => _inside.Count;

        void Reset()
        {
            var col = GetComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(20f, 6f, 20f);
            col.center = new Vector3(0f, 3f, 0f);
        }

        void OnTriggerEnter(Collider other)
        {
            var go = other.attachedRigidbody ? other.attachedRigidbody.gameObject : other.gameObject;
            if (_inside.Add(go))
                OnPersonArrived?.Invoke(go);
        }

        void OnTriggerExit(Collider other)
        {
            var go = other.attachedRigidbody ? other.attachedRigidbody.gameObject : other.gameObject;
            _inside.Remove(go);
        }

        public bool Contains(Vector3 world)
        {
            var col = GetComponent<BoxCollider>();
            var local = transform.InverseTransformPoint(world);
            var c = col.center;
            var e = col.size * 0.5f;
            return Mathf.Abs(local.x - c.x) <= e.x &&
                   Mathf.Abs(local.y - c.y) <= e.y &&
                   Mathf.Abs(local.z - c.z) <= e.z;
        }
    }
}