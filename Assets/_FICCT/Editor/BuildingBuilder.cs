using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    // Genera la carcasa del edificio FICCT: losas, muros exteriores con ventanas y techo.
    // Idempotente: ejecutar el menú varias veces destruye FICCT_Building y lo recrea.
    public static class BuildingBuilder
    {
        const string RootName    = "FICCT_Building";
        const string EnvRootName = "--- ENVIRONMENT ---";
        const string MatFolder   = "Assets/_FICCT/Materials";

        // ---------------------------------------------------------------
        // Menús
        // ---------------------------------------------------------------
        [MenuItem("Tools/FICCT/Build Building")]
        public static void BuildBuildingMenu()
        {
            BuildBuilding();
        }

        [MenuItem("Tools/FICCT/Clear Building")]
        public static void ClearBuildingMenu()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Clear Building no funciona en Play Mode. Detén el juego primero.");
                return;
            }
            GameObject envRoot = GameObject.Find(EnvRootName);
            if (envRoot == null) return;
            Transform existing = envRoot.transform.Find(RootName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
                Debug.Log("FICCT_Building eliminado.");
            }
        }

        // ---------------------------------------------------------------
        // Entrada principal
        // ---------------------------------------------------------------
        public static void BuildBuilding()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Build Building no funciona en Play Mode. Detén el juego primero.");
                return;
            }

            // 1) Raíz de entorno.
            GameObject envRoot = GameObject.Find(EnvRootName);
            if (envRoot == null)
            {
                envRoot = new GameObject(EnvRootName);
                Undo.RegisterCreatedObjectUndo(envRoot, "Create Environment Root");
                Debug.LogWarning($"No existía '{EnvRootName}'. Se creó en la raíz de la escena.");
            }

            // 2) Idempotencia: destruir FICCT_Building anterior.
            Transform previous = envRoot.transform.Find(RootName);
            if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);

            // 3) Nueva raíz.
            GameObject building = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(building, "Build FICCT Building");
            building.transform.SetParent(envRoot.transform, false);
            building.transform.localPosition = Vector3.zero;
            building.transform.localRotation = Quaternion.identity;
            building.transform.localScale = Vector3.one;

            // 4) Materiales (se crean una sola vez, se reutilizan en regeneraciones).
            Material matSlab  = GetOrCreateMaterial("FICCT_Slab",  new Color(0.55f, 0.55f, 0.55f), 0.10f, transparent: false);
            Material matWall  = GetOrCreateMaterial("FICCT_Wall",  new Color(0.92f, 0.92f, 0.92f), 0.15f, transparent: false);
            Material matGlass = GetOrCreateMaterial("FICCT_Glass", new Color(0.60f, 0.85f, 0.95f, 0.35f), 0.90f, transparent: true);

            int envLayer = LayerMask.NameToLayer("Environment");
            if (envLayer < 0)
            {
                Debug.LogWarning("Layer 'Environment' no existe. Asignando layer Default (0). " +
                                 "Revisa Project Settings > Tags and Layers (debería ser el 14).");
                envLayer = 0;
            }

            // 5) Pisos 0..4.
            for (int floor = 0; floor <= 4; floor++)
                BuildFloor(building.transform, floor, matSlab, matWall, matGlass, envLayer);

            // 6) Techo.
            BuildRoof(building.transform, matSlab, envLayer);

            AssetDatabase.SaveAssets();
            Selection.activeGameObject = building;
            Debug.Log($"FICCT_Building generado: 5 niveles + techo. Layer Environment = {envLayer}.");
        }

        // ---------------------------------------------------------------
        // Un piso
        // ---------------------------------------------------------------
        static void BuildFloor(Transform parent, int floor, Material matSlab, Material matWall, Material matGlass, int layer)
        {
            GameObject floorRoot = new GameObject($"Floor_{floor}");
            floorRoot.transform.SetParent(parent, false);

            float yTop = GameConstants.FloorY(floor);

            // Losa (por ahora sólida; T1.3 pasará huecos de escalera).
            Transform slabParent = new GameObject("Slab").transform;
            slabParent.SetParent(floorRoot.transform, false);
            CreateSlabWithHoles(slabParent, new List<Rect>(), yTop, "Slab", matSlab, layer);

            // Muros exteriores con ventanas.
            Transform wallsParent = new GameObject("ExteriorWalls").transform;
            wallsParent.SetParent(floorRoot.transform, false);
            BuildExteriorWalls(wallsParent, yTop, matWall, matGlass, layer);
        }

        // ---------------------------------------------------------------
        // Techo
        // ---------------------------------------------------------------
        static void BuildRoof(Transform parent, Material matSlab, int layer)
        {
            GameObject roofRoot = new GameObject("Roof");
            roofRoot.transform.SetParent(parent, false);

            float yTop = GameConstants.FloorY(5);
            Vector3 center = new Vector3(
                BuildingLayout.Length * 0.5f,
                yTop - GameConstants.SlabThickness * 0.5f,
                BuildingLayout.Width * 0.5f);
            Vector3 size = new Vector3(
                BuildingLayout.Length,
                GameConstants.SlabThickness,
                BuildingLayout.Width);

            CreateBox(roofRoot.transform, "RoofSlab", center, size, matSlab, layer);
        }

        // ---------------------------------------------------------------
        // Muros exteriores con ventanas
        // ---------------------------------------------------------------
        static void BuildExteriorWalls(Transform parent, float baseY,
                                       Material matWall, Material matGlass, int layer)
        {
            float len = BuildingLayout.Length;
            float wid = BuildingLayout.Width;
            float h   = GameConstants.WallHeight;
            float t   = GameConstants.WallThickness;

            // Ventanas: 1.5 x 1.2 m cada ~4 m, alféizar 1.0 m.
            const float winW = 1.5f, winH = 1.2f, winSill = 1.0f, winSpacing = 4f, winMargin = 2f;

            // SUR (Z = 0).
            CreateWall(parent, new Vector3(0, 0, 0), new Vector3(len, 0, 0),
                baseY, h, t,
                MakeWindowOpenings(len, winW, winH, winSill, winSpacing, winMargin),
                "Wall_Sur", matWall, matGlass, layer);

            // NORTE (Z = wid).
            CreateWall(parent, new Vector3(0, 0, wid), new Vector3(len, 0, wid),
                baseY, h, t,
                MakeWindowOpenings(len, winW, winH, winSill, winSpacing, winMargin),
                "Wall_Norte", matWall, matGlass, layer);

            // OESTE (X = 0).
            CreateWall(parent, new Vector3(0, 0, 0), new Vector3(0, 0, wid),
                baseY, h, t,
                MakeWindowOpenings(wid, winW, winH, winSill, winSpacing, winMargin),
                "Wall_Oeste", matWall, matGlass, layer);

            // ESTE (X = len).
            CreateWall(parent, new Vector3(len, 0, 0), new Vector3(len, 0, wid),
                baseY, h, t,
                MakeWindowOpenings(wid, winW, winH, winSill, winSpacing, winMargin),
                "Wall_Este", matWall, matGlass, layer);
        }

        // Un hueco rectangular a lo largo del muro.
        struct Opening
        {
            public float position;        // centro a lo largo del muro
            public float width;           // ancho del hueco
            public float height;          // alto del hueco
            public float thresholdHeight; // altura del alféizar (0 = puerta)
        }

        // Distribuye ventanas equiespaciadas con margen en los extremos.
        static List<Opening> MakeWindowOpenings(float wallLength, float winW, float winH,
                                                float sill, float spacing, float margin)
        {
            var list = new List<Opening>();
            float usable = wallLength - 2f * margin;
            int count = Mathf.FloorToInt(usable / spacing);
            if (count <= 0) return list;

            float step = usable / count;
            for (int i = 0; i < count; i++)
            {
                list.Add(new Opening
                {
                    position        = margin + step * (i + 0.5f),
                    width           = winW,
                    height          = winH,
                    thresholdHeight = sill
                });
            }
            return list;
        }

        // Crea un muro completo partiendo en segmentos alrededor de los huecos.
        static void CreateWall(Transform parent, Vector3 startXZ, Vector3 endXZ,
                               float baseY, float wallHeight, float thickness,
                               List<Opening> openings, string name,
                               Material matWall, Material matGlass, int layer)
        {
            Vector3 delta = endXZ - startXZ;
            float length = delta.magnitude;
            if (length < 0.001f) return;
            Vector3 dir = delta / length;

            if (openings == null || openings.Count == 0)
            {
                CreateWallSegment(parent, startXZ, dir, 0f, length, baseY, baseY + wallHeight,
                    thickness, $"{name}_Seg", matWall, layer);
                return;
            }

            openings.Sort((a, b) => a.position.CompareTo(b.position));

            float cursor = 0f;
            int idx = 0;
            foreach (var o in openings)
            {
                float os = o.position - o.width * 0.5f;
                float oe = o.position + o.width * 0.5f;

                // Sólido antes del hueco.
                if (os > cursor + 0.001f)
                {
                    CreateWallSegment(parent, startXZ, dir, cursor, os - cursor,
                        baseY, baseY + wallHeight, thickness,
                        $"{name}_Seg{idx}", matWall, layer);
                    idx++;
                }

                // Alféizar (debajo).
                if (o.thresholdHeight > 0.001f)
                {
                    CreateWallSegment(parent, startXZ, dir, os, o.width,
                        baseY, baseY + o.thresholdHeight, thickness,
                        $"{name}_Sill{idx}", matWall, layer);
                }

                // Dintel (encima).
                float top = o.thresholdHeight + o.height;
                if (top < wallHeight - 0.001f)
                {
                    CreateWallSegment(parent, startXZ, dir, os, o.width,
                        baseY + top, baseY + wallHeight, thickness,
                        $"{name}_Lintel{idx}", matWall, layer);
                }

                // Vidrio (rellena el hueco, con collider para que no se salga).
                CreateWallSegment(parent, startXZ, dir, os, o.width,
                    baseY + o.thresholdHeight, baseY + o.thresholdHeight + o.height,
                    thickness * 0.4f, $"{name}_Glass{idx}", matGlass, layer);

                cursor = oe;
            }

            // Sólido final.
            if (length > cursor + 0.001f)
            {
                CreateWallSegment(parent, startXZ, dir, cursor, length - cursor,
                    baseY, baseY + wallHeight, thickness,
                    $"{name}_SegEnd", matWall, layer);
            }
        }

        // Una caja de muro con su rotación según la dirección del muro.
        static void CreateWallSegment(Transform parent, Vector3 startXZ, Vector3 dir,
                                      float offsetAlongWall, float width,
                                      float y0, float y1, float thickness,
                                      string name, Material mat, int layer)
        {
            if (width < 0.001f || y1 - y0 < 0.001f) return;

            Vector3 center = startXZ + dir * (offsetAlongWall + width * 0.5f);
            center.y = (y0 + y1) * 0.5f;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            // Muro a lo largo de Z -> rotar 90°.
            if (Mathf.Abs(dir.z) > Mathf.Abs(dir.x))
                go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            else
                go.transform.rotation = Quaternion.identity;

            go.transform.localScale = new Vector3(width, y1 - y0, thickness);
            ApplyMaterial(go, mat);
            ApplyLayerAndStatic(go, layer);
        }

        // ---------------------------------------------------------------
        // Losas
        // ---------------------------------------------------------------
        // top en Y; bottom = top - SlabThickness. Si holes está vacío => caja única.
        // T1.3 pasará los huecos de escalera (Rect en XZ) y esta función los restará.
        static void CreateSlabWithHoles(Transform parent, List<Rect> holes, float yTop,
                                        string name, Material mat, int layer)
        {
            float yBottom = yTop - GameConstants.SlabThickness;

            if (holes == null || holes.Count == 0)
            {
                Vector3 center = new Vector3(
                    BuildingLayout.Length * 0.5f,
                    (yBottom + yTop) * 0.5f,
                    BuildingLayout.Width * 0.5f);
                Vector3 size = new Vector3(
                    BuildingLayout.Length,
                    GameConstants.SlabThickness,
                    BuildingLayout.Width);
                CreateBox(parent, name, center, size, mat, layer);
                return;
            }

            // TODO(T1.3): subdividir la losa alrededor de cada hueco.
            Debug.LogWarning("CreateSlabWithHoles: T1.3 aún no subdivide huecos. Se genera losa sólida.");
            CreateSlabWithHoles(parent, new List<Rect>(), yTop, name, mat, layer);
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------
        static GameObject CreateBox(Transform parent, string name, Vector3 center, Vector3 size,
                                    Material mat, int layer)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            ApplyMaterial(go, mat);
            ApplyLayerAndStatic(go, layer);
            return go;
        }

        static void ApplyMaterial(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        static void ApplyLayerAndStatic(GameObject go, int layer)
        {
            if (layer > 0) go.layer = layer;
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic    |
                StaticEditorFlags.NavigationStatic  |
                StaticEditorFlags.OccluderStatic    |
                StaticEditorFlags.OccludeeStatic);
        }

        static Material GetOrCreateMaterial(string name, Color color, float smoothness, bool transparent)
        {
            if (!AssetDatabase.IsValidFolder(MatFolder))
                AssetDatabase.CreateFolder("Assets/_FICCT", "Materials");

            string path = $"{MatFolder}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("No se encontró 'Universal Render Pipeline/Lit'. ¿El proyecto está en URP?");
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader);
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
    }
}