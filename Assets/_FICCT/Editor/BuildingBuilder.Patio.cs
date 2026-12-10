using UnityEngine;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        static void BuildPatio(Transform envParent, int layer)
{
    var patioRoot = new GameObject("FICCT_Patio");
    patioRoot.transform.SetParent(envParent, false);

    var matGrass    = GetOrCreateMaterial("FICCT_Cesped",   new Color(0.30f, 0.55f, 0.25f), 0.05f, false);
    var matConcrete = GetOrCreateMaterial("FICCT_Concreto", new Color(0.72f, 0.72f, 0.70f), 0.10f, false);

    // 1. Suelo base: cubre 7x el área del edificio (125 × 80 m)
    //    X -30 a 95, Z -50 a 30. Atrapa TODAS las caídas.
    CreateBox(patioRoot.transform, "SueloBase",
        new Vector3(32.5f, -0.20f, -10f),
        new Vector3(125f, 0.30f, 80f),
        matConcrete, layer);

    // 2. Césped decorativo al fondo del edificio
    CreateBox(patioRoot.transform, "Cesped",
        new Vector3(32.5f, -0.10f, -25f),
        new Vector3(90f, 0.20f, 50f),
        matGrass, layer);

    // 3. Piso del patio de encuentro (elevado 10 cm sobre el césped)
    CreateBox(patioRoot.transform, "Piso_Patio",
        new Vector3(32.5f, -0.05f, -15f),
        new Vector3(35f, 0.30f, 20f), matConcrete, layer);

    // 4. Plaza de entrada frente a la fachada de PB (15 × 20 m)
    CreateBox(patioRoot.transform, "Piso_Entrada",
        new Vector3(-7.5f, -0.10f, 10f),
        new Vector3(15f, 0.20f, 20f), matConcrete, layer);

    // AssemblyPoint
    var ap = new GameObject("AssemblyPoint");
    ap.tag = "AssemblyPoint";
    ap.layer = layer;
    ap.transform.SetParent(patioRoot.transform, false);
    ap.transform.position = new Vector3(32.5f, 0f, -15f);
    var col = ap.AddComponent<BoxCollider>();
    col.isTrigger = true;
    col.size = new Vector3(20f, 6f, 20f);
    col.center = new Vector3(0f, 3f, 0f);
    ap.AddComponent<AssemblyPoint>();

    // Cartel
    CreateBox(patioRoot.transform, "Poste_Cartel",
        new Vector3(32.5f, 1.5f, -15f), new Vector3(0.15f, 3f, 0.15f), matConcrete, layer);
    CreateBox(patioRoot.transform, "Cartel_PuntoEncuentro",
        new Vector3(32.5f, 3.2f, -15f), new Vector3(3f, 0.7f, 0.05f), matConcrete, layer);

    // Límites del escenario (muros invisibles)
    float margin = 5f;
    float x0 = -margin, x1 = BuildingLayout.Length + margin;
    float z0 = -25f - margin, z1 = BuildingLayout.Width + margin;
    CreateInvisibleWall(patioRoot.transform, "Limit_Sur",   new Vector3((x0 + x1) * 0.5f, 2f, z0), new Vector3(x1 - x0, 6f, 0.5f), layer);
    CreateInvisibleWall(patioRoot.transform, "Limit_Norte", new Vector3((x0 + x1) * 0.5f, 2f, z1), new Vector3(x1 - x0, 6f, 0.5f), layer);
    CreateInvisibleWall(patioRoot.transform, "Limit_Oeste", new Vector3(x0, 2f, (z0 + z1) * 0.5f), new Vector3(0.5f, 6f, z1 - z0), layer);
    CreateInvisibleWall(patioRoot.transform, "Limit_Este",  new Vector3(x1, 2f, (z0 + z1) * 0.5f), new Vector3(0.5f, 6f, z1 - z0), layer);
}

        static void CreateInvisibleWall(Transform parent, string name, Vector3 center, Vector3 size, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.layer = layer;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
        }

        static void BuildExitPoints(Transform buildingParent, int layer)
        {
            // Salida principal: cara X=0 (frente del edificio, donde está la entrada).
            var main = new GameObject("ExitPoint_Principal");
            main.layer = layer;
            main.transform.SetParent(buildingParent, false);
            main.transform.position = new Vector3(-1f, 0f, 6f);
            var ep1 = main.AddComponent<ExitPoint>();
            ep1.type = ExitType.Main;
            var o1 = new GameObject("OutsidePoint").transform;
            o1.SetParent(main.transform, false);
            o1.position = new Vector3(-5f, 0f, 6f);
            ep1.outsidePoint = o1;
            main.tag = "Exit";

            // Salida de emergencia: muro este (X=65), Z=10.
            var em = new GameObject("ExitPoint_Emergencia");
            em.layer = layer;
            em.transform.SetParent(buildingParent, false);
            em.transform.position = new Vector3(BuildingLayout.Length + 1f, 0f, 10f);
            var ep2 = em.AddComponent<ExitPoint>();
            ep2.type = ExitType.Emergency;
            var o2 = new GameObject("OutsidePoint").transform;
            o2.SetParent(em.transform, false);
            o2.position = new Vector3(BuildingLayout.Length + 4f, 0f, 10f);
            ep2.outsidePoint = o2;
            em.tag = "Exit";
        }
    }
}