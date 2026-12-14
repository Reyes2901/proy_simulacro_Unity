using UnityEngine;
using UnityEditor;
using FICCT.Core;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        [MenuItem("Tools/FICCT/▶ Diagnose Desks (P3+P4)")]
        public static void DiagnoseDesksMenu()
        {
            string[] keywords = {
                "mesa", "banca", "pupitre", "desk", "bench",
                "pc", "monitor", "silla", "chair", "computadora"
            };

            float floor3 = GameConstants.FloorY(3);      // 10.8
            float floor4 = GameConstants.FloorY(4);      // 14.4

            Debug.Log("========== DIAGNÓSTICO DE MESAS/BANCAS ==========");
            Debug.Log($"P3 empieza en Y={floor3:F2}, P4 en Y={floor4:F2}");

            int total = 0;
            var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);

            foreach (var t in all)
            {
                if (t == null) continue;
                string n = t.name.ToLowerInvariant();

                bool match = false;
                foreach (var k in keywords) { if (n.Contains(k)) { match = true; break; } }
                if (!match) continue;

                // Solo P3+ (descartamos PB/P1/P2)
                if (t.position.y < floor3 - 1f) continue;

                // Altura relativa al piso
                float refFloor = (t.position.y >= floor4 - 0.5f) ? floor4 : floor3;
                float relY = t.position.y - refFloor;

                var col = t.GetComponent<Collider>();
                var rb  = t.GetComponent<Rigidbody>();
                var rend = t.GetComponent<Renderer>();

                Debug.Log(
                    $"[DIAG] '{t.name}'\n" +
                    $"      XZ=({t.position.x:F2}, {t.position.z:F2})  Y={t.position.y:F2}  (relY piso={relY:F2} m)\n" +
                    $"      escala=({t.lossyScale.x:F2}, {t.lossyScale.y:F2}, {t.lossyScale.z:F2})\n" +
                    $"      layer={LayerMask.LayerToName(t.gameObject.layer)}\n" +
                    $"      collider={(col != null ? col.GetType().Name : "❌ NINGUNO")}\n" +
                    $"      rigidbody={(rb != null ? "sí" : "no")}\n" +
                    $"      renderer={(rend != null ? "sí" : "no")}\n" +
                    $"      padre='{t.parent?.name}'");

                if (col != null)
                {
                    var b = col.bounds;
                    Debug.Log($"      BOUNDS: center.Y={b.center.y:F2}  top.Y={b.max.y:F2}  size=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2})");
                }

                total++;
            }

            Debug.Log($"========== TOTAL: {total} objetos encontrados ==========");
            if (total == 0)
                Debug.LogError("[DIAG] No hay mesas con nombres reconocibles. " +
                    "Ejecuta 'Tools > FICCT > Build Building' completo o revisa los nombres de los objetos.");
        }
    }
}