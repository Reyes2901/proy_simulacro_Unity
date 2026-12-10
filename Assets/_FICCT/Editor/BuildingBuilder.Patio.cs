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

            var matGrass    = GetOrCreateMaterial("FICCT_Cesped",    new Color(0.30f, 0.55f, 0.25f), 0.05f, false);
            var matConcrete = GetOrCreateMaterial("FICCT_Concreto",  new Color(0.72f, 0.72f, 0.70f), 0.10f, false);

            CreateBox(patioRoot.transform, "Cesped",
                new Vector3(BuildingLayout.Length * 0.5f, -0.10f, -35f),
                new Vector3(90f, 0.20f, 70f), matGrass, layer);
                
            CreateBox(patioRoot.transform, "Piso_Patio",
                new Vector3(32.5f, 0.25f, -15f),
                new Vector3(35f, 0.30f, 20f), matConcrete, layer);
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

            // Cartel del punto de encuentro
            CreateBox(patioRoot.transform, "Poste_Cartel",
                new Vector3(32.5f, 1.5f, -15f), new Vector3(0.15f, 3f, 0.15f), matConcrete, layer);
            CreateBox(patioRoot.transform, "Cartel_PuntoEncuentro",
                new Vector3(32.5f, 3.2f, -15f), new Vector3(3f, 0.7f, 0.05f), matConcrete, layer);

            // Limites del escenario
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
            // Salida principal: muro SUR, X=8.
            var main = new GameObject("ExitPoint_Principal");
            main.layer = layer;
            main.transform.SetParent(buildingParent, false);
            main.transform.position = new Vector3(8f, 0f, -1f);
            var ep1 = main.AddComponent<ExitPoint>();
            ep1.type = ExitType.Main;
            var outside1 = new GameObject("OutsidePoint").transform;
            outside1.SetParent(main.transform, false);
            outside1.position = new Vector3(8f, 0f, -4f);
            ep1.outsidePoint = outside1;
            main.tag = "Exit";

            // Salida de emergencia: muro ESTE, Z=10.
            var emergency = new GameObject("ExitPoint_Emergencia");
            emergency.layer = layer;
            emergency.transform.SetParent(buildingParent, false);
            emergency.transform.position = new Vector3(BuildingLayout.Length + 1f, 0f, 10f);
            var ep2 = emergency.AddComponent<ExitPoint>();
            ep2.type = ExitType.Emergency;
            var outside2 = new GameObject("OutsidePoint").transform;
            outside2.SetParent(emergency.transform, false);
            outside2.position = new Vector3(BuildingLayout.Length + 4f, 0f, 10f);
            ep2.outsidePoint = outside2;
            emergency.tag = "Exit";
        }
    }
}