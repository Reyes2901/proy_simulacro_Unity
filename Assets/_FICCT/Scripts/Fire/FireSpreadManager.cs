using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FICCT.Core;

namespace FICCT.Fire
{
    /// <summary>
    /// Propagación radial del fuego: desde el foco inicial, cada 12-20 s aparece un fuego nuevo en el
    /// nodo no alcanzado más cercano a cualquier fuego previo. Solo con alarma activa.
    /// No sube a pisos superiores hasta pasados 60 s de alarma. Máximo 8 fuegos simultáneos.
    /// </summary>
    public class FireSpreadManager : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] FireSource initialFire;
        [SerializeField] GameObject firePrefab;
        [Tooltip("Se autodetectan con FindObjectsByType si está vacío.")]
        [SerializeField] FireSpreadNode[] nodes;

        [Header("Propagación")]
        [SerializeField] Vector2 spreadInterval = new Vector2(12f, 20f);
        [SerializeField] int maxSimultaneousFires = 8;
        [SerializeField] float newFireStartIntensity = 0.2f;
        [Tooltip("Piso del foco inicial. Los nodos de pisos mayores esperan upperFloorDelayAfterAlarm.")]
        [SerializeField] int originFloor = 2;
        [SerializeField] float upperFloorDelayAfterAlarm = 60f;

        public event Action<FireSource> OnFireSpawned;

        float alarmStartTime;
        Coroutine routine;
        Transform fireRoot;

        void Awake()
        {
            if (nodes == null || nodes.Length == 0)
                nodes = FindObjectsByType<FireSpreadNode>(FindObjectsSortMode.None);

            foreach (var n in nodes) if (n != null) n.reached = false;

            var gameplay = GameObject.Find("--- GAMEPLAY ---");
            var fires = gameplay != null ? gameplay.transform.Find("Fires") : null;
            fireRoot = fires != null ? fires : transform;
        }

        void OnEnable()  => GameEvents.OnAlarmStarted += HandleAlarm;
        void OnDisable() => GameEvents.OnAlarmStarted -= HandleAlarm;

        void HandleAlarm()
        {
            alarmStartTime = Time.time;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(SpreadRoutine());
        }

        IEnumerator SpreadRoutine()
        {
            var reachedPoints = new List<Vector3>();
            reachedPoints.Add(initialFire != null ? initialFire.transform.position : transform.position);

            while (true)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(spreadInterval.x, spreadInterval.y));

                var gm = GameManager.Instance;
                if (gm != null && gm.State != GameState.Alarm) yield break;
                if (AllReached()) yield break;
                if (CountLiveFires() >= maxSimultaneousFires) continue;

                var node = PickNextNode(reachedPoints);
                if (node == null) continue;   // todavía no hay nodos elegibles (esperando tiempos)

                node.reached = true;
                reachedPoints.Add(node.transform.position);
                Spawn(node.transform.position);
            }
        }

        bool AllReached()
        {
            foreach (var n in nodes) if (n != null && !n.reached) return false;
            return true;
        }

        int CountLiveFires()
        {
            int c = 0;
            foreach (var f in FireSource.Active) if (f != null && !f.IsExtinguished) c++;
            return c;
        }

        FireSpreadNode PickNextNode(List<Vector3> reachedPoints)
        {
            float elapsed = Time.time - alarmStartTime;
            FireSpreadNode best = null;
            float bestDist = float.MaxValue;

            foreach (var n in nodes)
            {
                if (n == null || n.reached) continue;
                if (elapsed < n.minAlarmSeconds) continue;
                if (n.floor > originFloor && elapsed < upperFloorDelayAfterAlarm) continue;

                float d = float.MaxValue;
                foreach (var p in reachedPoints)
                    d = Mathf.Min(d, Vector3.Distance(p, n.transform.position));

                if (d < bestDist) { bestDist = d; best = n; }
            }
            return best;
        }

        void Spawn(Vector3 position)
        {
            if (firePrefab == null)
            {
                Debug.LogError("[FireSpreadManager] Falta firePrefab. Ejecuta Tools > FICCT > Create Fire System (T5.1).");
                return;
            }

            var go = Instantiate(firePrefab, position, Quaternion.identity, fireRoot);
            go.name = $"Fire_{FireSource.Active.Count}_spread";
            var fs = go.GetComponent<FireSource>();
            if (fs == null) return;

            fs.Ignite(newFireStartIntensity);
            Debug.Log($"[FireSpreadManager] Nuevo fuego en {position}.");
            OnFireSpawned?.Invoke(fs);
        }
    }
}