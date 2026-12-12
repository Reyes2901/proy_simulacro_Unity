using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        const string RootName    = "FICCT_Building";
        const string EnvRootName = "--- ENVIRONMENT ---";
        const string MatFolder   = "Assets/_FICCT/Materials";
        const string DoorPrefabPath = "Assets/_FICCT/Prefabs/Door.prefab";

        const float MS_A_X0 = 17f, MS_A_X1 = 22.5f, MS_A_Zc = 13f,   MS_A_W = 2f;
        const float MS_B_X0 = 17f, MS_B_X1 = 22.5f, MS_B_Zc = 16.5f, MS_B_W = 2f;
        const float MS_L_X0 = 22.5f, MS_L_X1 = 24f, MS_L_Z0 = 12f,   MS_L_Z1 = 17.5f;
        const float MS_RUN_Y = 1.8f;

        [MenuItem("Tools/FICCT/Build Building")]
        public static void BuildBuildingMenu() => BuildBuilding();

        [MenuItem("Tools/FICCT/Clean All")]
        public static void CleanAllMenu()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode."); return; }
            var envRoot = GameObject.Find(EnvRootName);
            if (envRoot == null) { Debug.Log("No hay --- ENVIRONMENT ---."); return; }
            int count = 0;
            var toDestroy = new List<GameObject>();
            foreach (Transform child in envRoot.transform)
                if (child.name.StartsWith("FICCT_Building") || child.name.StartsWith("FICCT_Patio"))
                    toDestroy.Add(child.gameObject);
            foreach (var go in toDestroy) { Undo.DestroyObjectImmediate(go); count++; }
            Debug.Log($"Clean All: {count} objeto(s) eliminado(s).");
        }

        public static void BuildBuilding()
        {
            if (Application.isPlaying) { Debug.LogError("Build Building no funciona en Play Mode."); return; }

            var envRoot = GameObject.Find(EnvRootName);
            if (envRoot == null)
            {
                envRoot = new GameObject(EnvRootName);
                Undo.RegisterCreatedObjectUndo(envRoot, "Create Environment Root");
            }

            var toDestroy = new List<GameObject>();
            foreach (Transform child in envRoot.transform)
                if (child.name.StartsWith("FICCT_Building") || child.name.StartsWith("FICCT_Patio"))
                    toDestroy.Add(child.gameObject);
            foreach (var go in toDestroy) Undo.DestroyObjectImmediate(go);

            var building = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(building, "Build FICCT Building");
            building.transform.SetParent(envRoot.transform, false);
            building.transform.localPosition = Vector3.zero;

            Material matSlab         = GetOrCreateMaterial("FICCT_Slab",         new Color(0.55f, 0.55f, 0.55f),      0.10f, false);
            Material matWall         = GetOrCreateMaterial("FICCT_Wall",         new Color(0.92f, 0.92f, 0.92f),      0.15f, false);
            Material matGlass        = GetOrCreateMaterial("FICCT_Glass",        new Color(0.60f, 0.85f, 0.95f, 0.35f), 0.90f, true);
            Material matDoor         = GetOrCreateMaterial("FICCT_Door",         new Color(0.55f, 0.30f, 0.10f),      0.30f, false);
            Material matRailing      = GetOrCreateMaterial("FICCT_Railing",      new Color(0.30f, 0.30f, 0.30f),      0.70f, false);
            Material matElevator     = GetOrCreateMaterial("FICCT_Elevator",     new Color(0.40f, 0.42f, 0.45f),      0.60f, false);
            Material matElevatorDoor = GetOrCreateMaterial("FICCT_ElevatorDoor", new Color(0.30f, 0.32f, 0.35f),      0.85f, false);

            int envLayer = LayerMask.NameToLayer("Environment");
            if (envLayer < 0) { Debug.LogWarning("Layer 'Environment' no existe."); envLayer = 0; }

            for (int floor = 0; floor <= 4; floor++)
                BuildFloor(building.transform, floor, matSlab, matWall, matGlass, matDoor, matRailing, matElevator, matElevatorDoor, envLayer);

            BuildRoof(building.transform, matSlab, envLayer);
            BuildPatio(envRoot.transform, envLayer);
            BuildExitPoints(building.transform, envLayer);

            AssetDatabase.SaveAssets();
            Selection.activeGameObject = building;
            Debug.Log($"FICCT_Building generado. Layer Environment = {envLayer}.");
        }

        static void BuildFloor(Transform parent, int floor,
                       Material matSlab, Material matWall, Material matGlass,
                       Material matDoor, Material matRailing,
                       Material matElevator, Material matElevatorDoor, int layer)
        {
            var floorRoot = new GameObject($"Floor_{floor}");
            floorRoot.transform.SetParent(parent, false);

            float yTop = GameConstants.FloorY(floor);

            var slabParent = new GameObject("Slab").transform;
            slabParent.SetParent(floorRoot.transform, false);
            CreateSlabWithHoles(slabParent, GetSlabHolesForFloor(floor), yTop, "Slab", matSlab, layer);

            var wallsParent = new GameObject("ExteriorWalls").transform;
            wallsParent.SetParent(floorRoot.transform, false);
            BuildExteriorWalls(wallsParent, floor, yTop, matWall, matGlass, matRailing, layer);

            if (floor == 0) BuildGroundFloorRooms(floorRoot.transform, matWall, matDoor, layer);
            else            BuildFloorRooms     (floorRoot.transform, floor, matWall, matDoor, matRailing, layer);

            BuildMainStair(floorRoot.transform, floor, matSlab, matRailing, layer);
            BuildElevator (floorRoot.transform, floor, matElevator, matElevatorDoor, layer);
            BuildProps    (floorRoot.transform, floor, layer);
                BuildEmergencyStairs(floorRoot.transform, floor, layer);
            BuildStairSafetyRails(floorRoot.transform, floor, layer);
        }

        internal static List<Rect> GetSlabHolesForFloor(int floor)
        {
            var holes = new List<Rect>();
            if (floor == 0) return holes;
            // Hueco único: caja de escaleras completa X 16-24, Z 11.75-20.
            // Sin losa encima = sin techo bajo en ningún tramo.
            holes.Add(new Rect(16f, 11.75f, 8f, 8.25f));
            return holes;
        }

        static void BuildMainStair(Transform parent, int floor, Material matRamp, Material matRailing, int layer)
{
    if (floor >= 4) return;
    float y0    = GameConstants.FloorY(floor);
    float yHalf = y0 + 1.8f;
    float y1    = y0 + 3.6f;

    var mainRoot = new GameObject($"Stair_Main_{floor}_to_{floor + 1}");
    mainRoot.transform.SetParent(parent, false);

    // ---- Tramo A (oeste, asciende hacia NORTE): X 17-19, Z 11.75 → 15.5, y 0 → 1.8 ----
    Vector3 aBottom = new Vector3(18f, y0,    11.75f);
    Vector3 aTop    = new Vector3(18f, yHalf, 15.5f);
    CreateRamp(mainRoot.transform, aBottom, aTop, 2f, matRamp, layer, "Tramo_A");

    // ---- Tramo B (este, asciende hacia SUR): X 21-23, Z 15.5 → 11.75, y 1.8 → 3.6 ----
    Vector3 bBottom = new Vector3(22f, yHalf, 15.5f);
    Vector3 bTop    = new Vector3(22f, y1,    11.75f);
    CreateRamp(mainRoot.transform, bBottom, bTop, 2f, matRamp, layer, "Tramo_B");

    // ---- Descanso (norte, une los dos tramos): X 17-23, Z 15.5-20, y=1.8 ----
    CreateBox(mainRoot.transform, "Landing",
        new Vector3(20f, yHalf - 0.1f, 17.75f),
        new Vector3(6f, 0.2f, 4.5f), matRamp, layer);

    // ---- Divisor central (rellena el hueco entre tramos): X 19-21, Z 11.75-15.5, y 0-3.6 ----
    // Sin esto, el jugador podría caer en el hueco entre los tramos.
    CreateBox(mainRoot.transform, "Divider_Central",
        new Vector3(20f, y0 + 1.8f, 13.625f),
        new Vector3(2f, 3.6f, 3.75f), matRailing, layer);

    // ---- Barandas (solo bordes exteriores) ----
    Vector3 up = Vector3.up * 1f;
    CreateRamp(mainRoot.transform,
        aBottom + new Vector3(-1f, 0, 0) + up, aTop + new Vector3(-1f, 0, 0) + up,
        0.05f, matRailing, layer, "Baranda_A_W");
    CreateRamp(mainRoot.transform,
        bBottom + new Vector3(1f, 0, 0) + up, bTop + new Vector3(1f, 0, 0) + up,
        0.05f, matRailing, layer, "Baranda_B_E");
    CreateBox(mainRoot.transform, "Baranda_Landing_N",
        new Vector3(20f, yHalf + 0.5f, 19.95f),
        new Vector3(6f, 1f, 0.05f), matRailing, layer);

    if (floor == 0)
    {
        var marker = new GameObject("StairCore_Main");
        marker.transform.SetParent(parent, false);
        var sc = marker.AddComponent<StairCore>();
        sc.isEmergency = false;
        var bottoms = new Vector3[4];
        var tops = new Vector3[4];
        for (int f = 0; f < 4; f++)
        {
            float fy = GameConstants.FloorY(f);
            bottoms[f] = new Vector3(18f, fy,        11.75f);
            tops[f]    = new Vector3(22f, fy + 3.6f, 11.75f);
        }
        sc.bottom = bottoms;
        sc.top = tops;
    }
}

        static void BuildElevator(Transform parent, int floor, Material matElevator, Material matElevatorDoor, int layer)
        {
            const float x0 = 18f, x1 = 22f, z0 = 4f, z1 = 8f;
            const float t = 0.15f;
            float y0 = GameConstants.FloorY(floor);
            float wallH = GameConstants.WallHeight;

            var elevRoot = new GameObject($"Elevador_{floor}");
            elevRoot.transform.SetParent(parent, false);

            CreateTransversal(elevRoot.transform, x0, z0, z1, y0, wallH, t, "Wall_W", matElevator, layer);
            CreateTransversal(elevRoot.transform, x1, z0, z1, y0, wallH, t, "Wall_E", matElevator, layer);
            CreateWall(elevRoot.transform, new Vector3(x0, 0, z0), new Vector3(x1, 0, z0),
                y0, wallH, t, null, "Wall_S", matElevator, null, layer, false);
            var openings = new List<Opening> {
                new Opening { position = 19.2f - x0, width = 1.4f, height = 2.2f, thresholdHeight = 0f },
                new Opening { position = 20.8f - x0, width = 1.4f, height = 2.2f, thresholdHeight = 0f }
            };
            CreateWall(elevRoot.transform, new Vector3(x0, 0, z1), new Vector3(x1, 0, z1),
                y0, wallH, t, openings, "Wall_N", matElevator, null, layer, false);

            CreateBox(elevRoot.transform, "Puerta_Izq",
                new Vector3(19.2f, y0 + 1.1f, z1), new Vector3(1.4f, 2.2f, 0.05f), matElevatorDoor, layer);
            CreateBox(elevRoot.transform, "Puerta_Der",
                new Vector3(20.8f, y0 + 1.1f, z1), new Vector3(1.4f, 2.2f, 0.05f), matElevatorDoor, layer);
        }

        static void BuildRoof(Transform parent, Material matSlab, int layer)
        {
            var roofRoot = new GameObject("Roof");
            roofRoot.transform.SetParent(parent, false);
            float yTop = GameConstants.FloorY(5);
            CreateBox(roofRoot.transform, "RoofSlab",
                new Vector3(BuildingLayout.Length * 0.5f, yTop - GameConstants.SlabThickness * 0.5f, BuildingLayout.Width * 0.5f),
                new Vector3(BuildingLayout.Length, GameConstants.SlabThickness, BuildingLayout.Width),
                matSlab, layer);
        }

        // ============================================================
        //  MUROS EXTERIORES
        //  Z=0 (frente/patio):  Wall_Sur   — X 0-65  (cara larga)
        //  Z=20 (fondo):        Wall_Norte — X 0-65  (cara larga)
        //  X=0 (tu Norte):      Wall_Oeste — Z 0-20  (cara ancha, entrada)
        //  X=65 (tu Sur):       Wall_Este  — Z 0-20  (cara ancha)
        // ============================================================
static void BuildExteriorWalls(Transform parent, int floor, float baseY, Material matWall, Material matGlass, Material matRailing, int layer)
{
    float len = BuildingLayout.Length, wid = BuildingLayout.Width;
    float h = GameConstants.WallHeight, t = GameConstants.WallThickness;
    const float winW = 1.5f, winH = 1.2f, winSill = 1.0f, winSpacing = 4f, winMargin = 2f;

    var southOpenings = MakeWindowOpenings(len, winW, winH, winSill, winSpacing, winMargin);
    var northOpenings = MakeWindowOpenings(len, winW, winH, winSill, winSpacing, winMargin);
    var westOpenings  = MakeWindowOpenings(wid, winW, winH, winSill, winSpacing, winMargin);
    var eastOpenings  = MakeWindowOpenings(wid, winW, winH, winSill, winSpacing, winMargin);

    // ============================================
    //  OPENINGS ESPECIALES (antes de cualquier return)
    // ============================================

    // OESTE (X=0): entrada principal en PB
    if (floor == 0)
    {
        westOpenings.Clear();
        westOpenings.Add(new Opening { position = 6.5f, width = 8f, height = 3.3f, thresholdHeight = 0f });
    }

    // ESTE (X=65): puerta a escalera de emergencia en P1-P4
    if (floor >= 1)
    {
        // Eliminar ventanas que se solapen con Z 8-12
        eastOpenings.RemoveAll(o => (o.position + o.width * 0.5f) > 8f && (o.position - o.width * 0.5f) < 12f);
        // Apertura 3m en Z 8.5-11.5, alto 2.4m — acceso a escalera exterior
        eastOpenings.Add(new Opening { position = 10f, width = 3f, height = 2.4f, thresholdHeight = 0f });
    }
    else
    {
        // PB: salida trasera de emergencia en Z 0-3
        eastOpenings.RemoveAll(o => o.position < 4f);
        eastOpenings.Add(new Opening { position = 1.5f, width = 3f, height = 2.5f, thresholdHeight = 0f });
    }

    // SUR (Z=0): P1 balcón ocupa X 0-8 → sin muro ahí
    if (floor == 1)
        southOpenings = southOpenings.FindAll(o => o.position >= 8f);

    // NORTE (Z=20): P1 balcón ocupa X 0-8 → sin muro ahí
    if (floor == 1)
        northOpenings = northOpenings.FindAll(o => o.position >= 8f);

    // ============================================
    //  CREAR LOS 4 MUROS (sin return temprano)
    // ============================================

    // SUR (Z=0)
    if (floor == 0)
    {
        // PB: sin pared sur (corredor abierto al patio)
    }
    else if (floor == 1)
    {
        CreateWall(parent, new Vector3(8, 0, 0), new Vector3(len, 0, 0), baseY, h, t,
            southOpenings, "Wall_Sur", matWall, matGlass, layer);
    }
    else
    {
        CreateWall(parent, new Vector3(0, 0, 0), new Vector3(len, 0, 0), baseY, h, t,
            southOpenings, "Wall_Sur", matWall, matGlass, layer);
    }

    // NORTE (Z=wid)
    if (floor == 1)
    {
        CreateWall(parent, new Vector3(8, 0, wid), new Vector3(len, 0, wid), baseY, h, t,
            northOpenings, "Wall_Norte", matWall, matGlass, layer);
    }
    else
    {
        CreateWall(parent, new Vector3(0, 0, wid), new Vector3(len, 0, wid), baseY, h, t,
            northOpenings, "Wall_Norte", matWall, matGlass, layer);
    }

    // OESTE (X=0) y ESTE (X=len) — siempre completos
    CreateWall(parent, new Vector3(0, 0, 0), new Vector3(0, 0, wid), baseY, h, t,
    westOpenings, "Wall_Oeste", matWall, null, layer, addGlass: false);
    CreateWall(parent, new Vector3(len, 0, 0), new Vector3(len, 0, wid), baseY, h, t,
    eastOpenings, "Wall_Este", matWall, null, layer, addGlass: false);
}

        internal struct Opening
        {
            public float position, width, height, thresholdHeight;
        }

        internal static List<Opening> MakeWindowOpenings(float wallLength, float winW, float winH, float sill, float spacing, float margin)
        {
            var list = new List<Opening>();
            float usable = wallLength - 2f * margin;
            int count = Mathf.FloorToInt(usable / spacing);
            if (count <= 0) return list;
            float step = usable / count;
            for (int i = 0; i < count; i++)
                list.Add(new Opening { position = margin + step * (i + 0.5f), width = winW, height = winH, thresholdHeight = sill });
            return list;
        }

        internal static List<Opening> MakeDoorOpeningsFromX(float startX, float endX, float[] doorCentersX, float doorWidth)
        {
            var list = new List<Opening>();
            foreach (var x in doorCentersX)
                if (x >= startX && x <= endX)
                    list.Add(new Opening { position = x - startX, width = doorWidth, height = GameConstants.DoorHeight, thresholdHeight = 0f });
            return list;
        }

        internal static void CreateWall(Transform parent, Vector3 startXZ, Vector3 endXZ, float baseY, float wallHeight, float thickness,
                                        List<Opening> openings, string name, Material matWall, Material matGlass, int layer, bool addGlass = true)
        {
            Vector3 delta = endXZ - startXZ;
            float length = delta.magnitude;
            if (length < 0.001f) return;
            Vector3 dir = delta / length;

            if (openings == null || openings.Count == 0)
            {
                CreateWallSegment(parent, startXZ, dir, 0f, length, baseY, baseY + wallHeight, thickness, $"{name}_Seg", matWall, layer);
                return;
            }

            openings.Sort((a, b) => a.position.CompareTo(b.position));

            float cursor = 0f;
            int idx = 0;
            foreach (var o in openings)
            {
                float oStart = Mathf.Clamp(o.position - o.width * 0.5f, 0f, length);
                float oEnd   = Mathf.Clamp(o.position + o.width * 0.5f, 0f, length);
                if (oEnd <= oStart) continue;
                if (oStart < cursor) oStart = cursor;
                if (oEnd <= oStart) continue;

                if (oStart > cursor + 0.001f)
                {
                    CreateWallSegment(parent, startXZ, dir, cursor, oStart - cursor, baseY, baseY + wallHeight, thickness, $"{name}_Seg{idx}", matWall, layer);
                    idx++;
                }
                if (o.thresholdHeight > 0.001f)
                    CreateWallSegment(parent, startXZ, dir, oStart, oEnd - oStart, baseY, baseY + o.thresholdHeight, thickness, $"{name}_Sill{idx}", matWall, layer);
                float top = o.thresholdHeight + o.height;
                if (top < wallHeight - 0.001f)
                    CreateWallSegment(parent, startXZ, dir, oStart, oEnd - oStart, baseY + top, baseY + wallHeight, thickness, $"{name}_Lintel{idx}", matWall, layer);
                if (addGlass && matGlass != null)
                    CreateWallSegment(parent, startXZ, dir, oStart, oEnd - oStart,
                        baseY + o.thresholdHeight, baseY + o.thresholdHeight + o.height,
                        thickness * 0.4f, $"{name}_Glass{idx}", matGlass, layer);
                cursor = oEnd;
            }
            if (length > cursor + 0.001f)
                CreateWallSegment(parent, startXZ, dir, cursor, length - cursor, baseY, baseY + wallHeight, thickness, $"{name}_SegEnd", matWall, layer);
        }

        static void CreateWallSegment(Transform parent, Vector3 startXZ, Vector3 dir,
                                      float offsetAlongWall, float width, float y0, float y1, float thickness,
                                      string name, Material mat, int layer)
        {
            if (width < 0.001f || y1 - y0 < 0.001f) return;
            Vector3 center = startXZ + dir * (offsetAlongWall + width * 0.5f);
            center.y = (y0 + y1) * 0.5f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = Mathf.Abs(dir.z) > Mathf.Abs(dir.x) ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
            go.transform.localScale = new Vector3(width, y1 - y0, thickness);
            ApplyMaterial(go, mat);
            ApplyLayerAndStatic(go, layer);
        }

        internal static void CreateTransversal(Transform parent, float x, float z0, float z1, float y0, float wallH, float t, string name, Material mat, int layer)
        {
            CreateWall(parent, new Vector3(x, 0, z0), new Vector3(x, 0, z1), y0, wallH, t, null, name, mat, null, layer, false);
        }

        static void CreateSlabWithHoles(Transform parent, List<Rect> holes, float yTop, string name, Material mat, int layer)
        {
            float yBottom = yTop - GameConstants.SlabThickness;
            float yCenter = (yBottom + yTop) * 0.5f;

            if (holes == null || holes.Count == 0)
            {
                CreateBox(parent, name,
                    new Vector3(BuildingLayout.Length * 0.5f, yCenter, BuildingLayout.Width * 0.5f),
                    new Vector3(BuildingLayout.Length, GameConstants.SlabThickness, BuildingLayout.Width),
                    mat, layer);
                return;
            }

            var xsRaw = new List<float> { 0f, BuildingLayout.Length };
            var zsRaw = new List<float> { 0f, BuildingLayout.Width };
            foreach (var h in holes) { xsRaw.Add(h.xMin); xsRaw.Add(h.xMax); zsRaw.Add(h.yMin); zsRaw.Add(h.yMax); }
            xsRaw.Sort(); zsRaw.Sort();
            var xs = DedupSorted(xsRaw, 0.001f);
            var zs = DedupSorted(zsRaw, 0.001f);

            int cells = 0, skipped = 0;
            for (int i = 0; i < xs.Count - 1; i++)
            for (int j = 0; j < zs.Count - 1; j++)
            {
                float xa = xs[i], xb = xs[i + 1], za = zs[j], zb = zs[j + 1];
                if (xb - xa < 0.01f || zb - za < 0.01f) continue;
                var c = new Vector2((xa + xb) * 0.5f, (za + zb) * 0.5f);
                bool inHole = false;
                foreach (var h in holes) if (h.Contains(c)) { inHole = true; break; }
                if (inHole) { skipped++; continue; }
                CreateBox(parent, $"{name}_Cell_{i}_{j}",
                    new Vector3((xa + xb) * 0.5f, yCenter, (za + zb) * 0.5f),
                    new Vector3(xb - xa, GameConstants.SlabThickness, zb - za),
                    mat, layer);
                cells++;
            }
            Debug.Log($"{name}: {cells} cajas creadas, {skipped} celdas omitidas.");
        }

        static List<float> DedupSorted(List<float> sorted, float tol)
        {
            var o = new List<float>(sorted.Count);
            foreach (var v in sorted) if (o.Count == 0 || Mathf.Abs(v - o[o.Count - 1]) > tol) o.Add(v);
            return o;
        }

        internal static GameObject CreateBox(Transform parent, string name, Vector3 center, Vector3 size, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            ApplyMaterial(go, mat);
            ApplyLayerAndStatic(go, layer);
            return go;
        }

        static void CreateRamp(Transform parent, Vector3 bottom, Vector3 top, float width, Material mat, int layer, string name)
        {
            Vector3 delta = top - bottom;
            float len = delta.magnitude;
            if (len < 0.01f) return;
            Vector3 center = (bottom + top) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta / len, Vector3.up);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(width, 0.2f, len);
            ApplyMaterial(go, mat);
            ApplyLayerAndStatic(go, layer);
        }

        static void ApplyMaterial(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        internal static void ApplyLayerAndStatic(GameObject go, int layer)
        {
            if (layer > 0) go.layer = layer;
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic |
                StaticEditorFlags.OccluderStatic |
                StaticEditorFlags.OccludeeStatic);
        }

        internal static Material GetOrCreateMaterial(string name, Color color, float smoothness, bool transparent)
        {
            if (!AssetDatabase.IsValidFolder(MatFolder))
                AssetDatabase.CreateFolder("Assets/_FICCT", "Materials");

            string path = $"{MatFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (transparent)
            {
                mat.SetOverrideTag("RenderType", "Transparent");
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend"))   mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
            return mat;
        }

        internal static GameObject GetOrCreateDoorPrefab(Material matDoor, int layer)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_FICCT/Prefabs"))
                AssetDatabase.CreateFolder("Assets/_FICCT", "Prefabs");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPrefabPath);
            if (existing != null) return existing;

            var tempRoot = new GameObject("Door");
            tempRoot.layer = layer;
            var pivot = new GameObject("Pivot");
            pivot.transform.SetParent(tempRoot.transform, false);
            pivot.transform.localPosition = new Vector3(-0.6f, 0f, 0f);
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.transform.SetParent(pivot.transform, false);
            panel.transform.localPosition = new Vector3(0.6f, 1.1f, 0f);
            panel.transform.localScale = new Vector3(1.2f, 2.2f, 0.05f);
            panel.GetComponent<Renderer>().sharedMaterial = matDoor;
            panel.layer = layer;
            var doorComp = tempRoot.AddComponent<Door>();
            doorComp.SetupPivot(pivot.transform);
            var obstacle = tempRoot.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(1.2f, 2.2f, 0.1f);
            obstacle.center = new Vector3(0f, 1.1f, 0f);
            obstacle.carving = true;
            obstacle.enabled = false;
            pivot.transform.localRotation = Quaternion.Euler(0f, doorComp.openAngle, 0f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, DoorPrefabPath);
            Object.DestroyImmediate(tempRoot);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        internal static void InstantiateDoor(Transform parent, Vector3 pos, Quaternion rot, GameObject prefab, string name)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.name = name;
        }
                // ============================================================
        //  Safety rails invisibles alrededor del hueco de escalera
        //  Previenen que el jugador caiga. No afectan a NPCs (NavMesh ya excluye el hueco).
        // ============================================================
        static void BuildStairSafetyRails(Transform parent, int floor, int layer)
{
    if (floor == 0) return;

    float y0 = GameConstants.FloorY(floor);
    float railH = GameConstants.WallHeight;
    float t = 0.1f;

    // --- Entradas al stairwell (Z=11.75): solo X 17-19 y X 21-23 pueden pasar ---
    CreateInvisibleRail(parent, "SafetyRail_EntryW",
        new Vector3(16.5f, y0 + railH * 0.5f, 11.75f), new Vector3(1f, railH, t), layer);
    CreateInvisibleRail(parent, "SafetyRail_EntryC",
        new Vector3(20f, y0 + railH * 0.5f, 11.75f), new Vector3(2f, railH, t), layer);
    CreateInvisibleRail(parent, "SafetyRail_EntryE",
        new Vector3(23.5f, y0 + railH * 0.5f, 11.75f), new Vector3(1f, railH, t), layer);

    // --- Barandas laterales en los bordes de las rampas (evita caer del lado) ---
    // Rampa A (X 17-19): rail en X=17 (borde oeste)
    CreateInvisibleRail(parent, "SafetyRail_RampA_W",
        new Vector3(17f, y0 + railH * 0.5f, 15.875f), new Vector3(t, railH, 8.25f), layer);
    // Rampa B (X 21-23): rail en X=23 (borde este)
    CreateInvisibleRail(parent, "SafetyRail_RampB_E",
        new Vector3(23f, y0 + railH * 0.5f, 15.875f), new Vector3(t, railH, 8.25f), layer);
}

        static void CreateInvisibleRail(Transform parent, string name, Vector3 center, Vector3 size, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.layer = layer;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
        }
    }
    
}