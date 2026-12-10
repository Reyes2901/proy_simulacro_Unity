using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        const string DoorPrefabPath = "Assets/_FICCT/Prefabs/Door.prefab";

        // ==============================================================
        //  Entrada principal
        // ==============================================================
        static void BuildRooms(Transform floorParent, int floor, Material matWall, Material matDoor, Material matRailing, int layer)
        {
            if (floor == 0) return; // PB lo construye T1.4

            var roomsRoot = new GameObject("Rooms");
            roomsRoot.transform.SetParent(floorParent, false);

            float y0   = GameConstants.FloorY(floor);
            float wallH = GameConstants.WallHeight;
            float t     = GameConstants.WallThickness;

            BuildCorridorWall(roomsRoot.transform, floor, y0, wallH, t, isSouth: true,  matWall, layer);
            BuildCorridorWall(roomsRoot.transform, floor, y0, wallH, t, isSouth: false, matWall, layer);
            BuildTransversalWalls(roomsRoot.transform, floor, y0, wallH, t, matWall, layer);

            var doorPrefab = GetOrCreateDoorPrefab(matDoor, layer);
            PlaceDoors(roomsRoot.transform, floor, y0, doorPrefab);

            CreateRoomMarkers(roomsRoot.transform, floor, y0);

            if (floor == 1) BuildBalcony(roomsRoot.transform, y0, matRailing, layer);
            if (floor == 1 || floor == 2) BuildBench(roomsRoot.transform, floor, y0, matWall, layer);
        }

        // ==============================================================
        //  Muros de pasillo
        // ==============================================================
        static void BuildCorridorWall(Transform parent, int floor, float y0, float wallH, float t, bool isSouth, Material matWall, int layer)
        {
            float z = isSouth ? BuildingLayout.CorridorStart : BuildingLayout.CorridorEnd;
            string prefix = isSouth ? "WallPasillo_Sur" : "WallPasillo_Norte";

            // Bloque OESTE (X 0-16)
            if (floor == 4)
            {
                // P4: AULA MAGNA ocupa todo X 0-16, Z 0-20. No hay muro de pasillo en el oeste.
                // Su única puerta (doble) está en X=16, dentro del muro del núcleo (BuildTransversalWalls).
            }
            else if (floor == 1 && isSouth)
            {
                // P1: balcón X 0-6; oficinas X 6-16 con 2 puertas.
                CreateWall(parent, new Vector3(6, 0, z), new Vector3(16, 0, z),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(6, 16, new[] { 8.5f, 13.5f }, GameConstants.DoorWidth),
                    $"{prefix}_Oeste", matWall, null, layer, addGlass: false);
            }
            else
            {
                // P1 norte, P2, P3 (sur y norte): 2 oficinas X 0-16 con puertas en 4 y 12.
                CreateWall(parent, new Vector3(0, 0, z), new Vector3(16, 0, z),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(0, 16, new[] { 4f, 12f }, GameConstants.DoorWidth),
                    $"{prefix}_Oeste", matWall, null, layer, addGlass: false);
            }

            // Núcleo X 16-24: GAP (lo ocupa T1.3).

            // Aulas + bloque ESTE (X 24-65): 4 aulas + 2 baños por lado.
            CreateWall(parent, new Vector3(24, 0, z), new Vector3(65, 0, z),
                y0, wallH, t,
                MakeDoorOpeningsFromX(24, 65, new[] { 28f, 36f, 44f, 52f, 57f, 64f }, GameConstants.DoorWidth),
                $"{prefix}_Este", matWall, null, layer, addGlass: false);
        }

        // ==============================================================
        //  Muros transversales
        // ==============================================================
        static void BuildTransversalWalls(Transform parent, int floor, float y0, float wallH, float t, Material matWall, int layer)
        {
            // ---- Bloque OESTE (divisiones internas) ----
            if (floor == 1)
            {
                // P1 sur: balcón (0-6) + oficinas (6-11, 11-16). División en X=11.
                CreateTransversal(parent, 11f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Oeste1_Sur", matWall, layer);
                // P1 norte: 2 oficinas (0-8, 8-16).
                CreateTransversal(parent, 8f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Oeste1_Norte", matWall, layer);
            }
            else if (floor == 4)
            {
                // P4: AULA MAGNA abarca todo el bloque oeste X 0-16. Sin divisiones internas.
                // Los muros este del aula magna se hacen abajo (X=16 con doble puerta).
            }
            else
            {
                // P2-P3: 2 oficinas por lado (X 0-8, 8-16) sur y norte.
                CreateTransversal(parent, 8f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Oeste1_Sur", matWall, layer);
                CreateTransversal(parent, 8f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Oeste1_Norte", matWall, layer);
            }

            // ---- Muro OESTE del núcleo (X=16) ----
            if (floor == 4)
            {
                // P4: muro completo con doble puerta (2.4 m) centrada en Z=10.2.
                CreateWall(parent, new Vector3(16, 0, 0), new Vector3(16, 0, BuildingLayout.Width),
                    y0, wallH, t,
                    new List<Opening> {
                        new Opening { position = 10.2f, width = 2.4f, height = GameConstants.DoorHeight, thresholdHeight = 0f }
                    },
                    "T_Nucleo_Oeste", matWall, null, layer, addGlass: false);
            }
            else
            {
                CreateTransversal(parent, 16f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Nucleo_Oeste_Sur", matWall, layer);
                CreateTransversal(parent, 16f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Nucleo_Oeste_Norte", matWall, layer);
            }

            // ---- Muro ESTE del núcleo (X=24) ----
            CreateTransversal(parent, 24f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Nucleo_Este_Sur", matWall, layer);
            CreateTransversal(parent, 24f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Nucleo_Este_Norte", matWall, layer);

            // ---- Divisiones entre aulas (X=32, 40, 48) ----
            foreach (var x in new[] { 32f, 40f, 48f })
            {
                CreateTransversal(parent, x, 0f, BuildingLayout.SouthEnd, y0, wallH, t, $"T_Aula{x}_Sur", matWall, layer);
                CreateTransversal(parent, x, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, $"T_Aula{x}_Norte", matWall, layer);
            }

            // ---- Límite aulas / baños (X=56) ----
            CreateTransversal(parent, 56f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Este_Oeste_Sur", matWall, layer);
            CreateTransversal(parent, 56f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Este_Oeste_Norte", matWall, layer);

            // ---- División baños (X=60.5, 2 por lado) ----
            CreateTransversal(parent, 60.5f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Bano_Sur", matWall, layer);
            CreateTransversal(parent, 60.5f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Bano_Norte", matWall, layer);
        }

        static void CreateTransversal(Transform parent, float x, float z0, float z1, float y0, float wallH, float t, string name, Material mat, int layer)
        {
            CreateWall(parent, new Vector3(x, 0, z0), new Vector3(x, 0, z1),
                y0, wallH, t, null, name, mat, null, layer, addGlass: false);
        }

        // ==============================================================
        //  Puertas (prefab)
        // ==============================================================
        static void PlaceDoors(Transform parent, int floor, float y0, GameObject doorPrefab)
        {
            if (doorPrefab == null) { Debug.LogError("Door prefab nulo."); return; }

            var southDoors = GetDoorCentersX(floor, isSouth: true);
            var northDoors = GetDoorCentersX(floor, isSouth: false);
            float zS = BuildingLayout.CorridorStart;
            float zN = BuildingLayout.CorridorEnd;

            foreach (var x in southDoors)
                InstantiateDoor(parent, new Vector3(x, y0, zS), Quaternion.identity,
                    doorPrefab, $"Door_S_{floor}_{x:F1}");

            foreach (var x in northDoors)
                InstantiateDoor(parent, new Vector3(x, y0, zN), Quaternion.Euler(0, 180, 0),
                    doorPrefab, $"Door_N_{floor}_{x:F1}");

            // P4: doble puerta del AULA MAGNA en el muro X=16, Z 9.0 / 11.4 (se abre hacia el núcleo).
            if (floor == 4)
            {
                InstantiateDoor(parent, new Vector3(16f, y0, 9.0f), Quaternion.Euler(0,  90, 0),
                    doorPrefab, "Door_AulaMagna_P4_Izq");
                InstantiateDoor(parent, new Vector3(16f, y0, 11.4f), Quaternion.Euler(0, -90, 0),
                    doorPrefab, "Door_AulaMagna_P4_Der");
            }
        }

        static void InstantiateDoor(Transform parent, Vector3 pos, Quaternion rot, GameObject prefab, string name)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.name = name;
        }

        // Puertas del pasillo por piso (X 0-16 oeste, 28/36/44/52 aulas, 57/64 baños).
        // En P4 NO hay puertas en el oeste del pasillo: la doble puerta del aula magna se crea aparte.
        static List<float> GetDoorCentersX(int floor, bool isSouth)
        {
            var xs = new List<float>();

            if (floor == 4)
            {
                // P4: bloque oeste = AULA MAGNA (sin puertas al pasillo).
            }
            else if (floor == 1 && isSouth)
            {
                xs.Add(8.5f); xs.Add(13.5f);
            }
            else
            {
                xs.Add(4f); xs.Add(12f);
            }

            xs.Add(28f); xs.Add(36f); xs.Add(44f); xs.Add(52f);
            xs.Add(57f); xs.Add(64f);
            return xs;
        }

        static GameObject GetOrCreateDoorPrefab(Material matDoor, int layer)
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
            obstacle.shape   = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.size    = new Vector3(1.2f, 2.2f, 0.1f);
            obstacle.center  = new Vector3(0f, 1.1f, 0f);
            obstacle.carving = true;
            obstacle.enabled = false;

            pivot.transform.localRotation = Quaternion.Euler(0f, doorComp.openAngle, 0f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, DoorPrefabPath);
            Object.DestroyImmediate(tempRoot);
            AssetDatabase.SaveAssets();
            Debug.Log($"Door.prefab creado en {DoorPrefabPath}");
            return prefab;
        }

        // ==============================================================
        //  RoomMarkers
        // ==============================================================
        static void CreateRoomMarkers(Transform parent, int floor, float y0)
        {
            var markersRoot = new GameObject("RoomMarkers");
            markersRoot.transform.SetParent(parent, false);

            float zMidSouth = (0f + BuildingLayout.SouthEnd) * 0.5f;
            float zMidNorth = (BuildingLayout.NorthStart + BuildingLayout.Width) * 0.5f;

            // ---- Bloque OESTE ----
            if (floor == 4)
            {
                // AULA MAGNA: un único ambiente grande.
                CreateMarker(markersRoot.transform, floor, y0, "AULA_MAGNA", RoomType.Auditorio,
                    new Vector3(8f, y0, 10f),                  // centro del bloque oeste
                    new Vector3(16f, y0, BuildingLayout.CorridorStart + 0.75f));
            }
            else if (floor == 1)
            {
                CreateMarker(markersRoot.transform, floor, y0, "Balcon_1", RoomType.Hall,
                    new Vector3(3f, y0, zMidSouth),
                    new Vector3(6f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, "Oficina_1_S1", RoomType.Oficina,
                    new Vector3(8.5f, y0, zMidSouth),
                    new Vector3(8.5f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, "Oficina_1_S2", RoomType.Oficina,
                    new Vector3(13.5f, y0, zMidSouth),
                    new Vector3(13.5f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, "Oficina_1_N1", RoomType.Oficina,
                    new Vector3(4f, y0, zMidNorth),
                    new Vector3(4f, y0, BuildingLayout.CorridorEnd - 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, "Oficina_1_N2", RoomType.Oficina,
                    new Vector3(12f, y0, zMidNorth),
                    new Vector3(12f, y0, BuildingLayout.CorridorEnd - 0.75f));
            }
            else
            {
                CreateMarker(markersRoot.transform, floor, y0, $"Oficina_{floor}_S1", RoomType.Oficina,
                    new Vector3(4f, y0, zMidSouth), new Vector3(4f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, $"Oficina_{floor}_S2", RoomType.Oficina,
                    new Vector3(12f, y0, zMidSouth), new Vector3(12f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, $"Oficina_{floor}_N1", RoomType.Oficina,
                    new Vector3(4f, y0, zMidNorth), new Vector3(4f, y0, BuildingLayout.CorridorEnd - 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, $"Oficina_{floor}_N2", RoomType.Oficina,
                    new Vector3(12f, y0, zMidNorth), new Vector3(12f, y0, BuildingLayout.CorridorEnd - 0.75f));
            }

            // ---- Aulas (X 24-56) ----
            var type   = (floor == 4) ? RoomType.Lab : RoomType.Aula;
            var prefix = (floor == 4) ? "Lab"          : "Aula";
            for (int i = 0; i < 4; i++)
            {
                float x = BuildingLayout.ClassStart + BuildingLayout.AulaWidth * (i + 0.5f);
                CreateMarker(markersRoot.transform, floor, y0, $"{prefix}_{floor}_S{i + 1}", type,
                    new Vector3(x, y0, zMidSouth), new Vector3(x, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, $"{prefix}_{floor}_N{i + 1}", type,
                    new Vector3(x, y0, zMidNorth), new Vector3(x, y0, BuildingLayout.CorridorEnd - 0.75f));
            }

            // ---- Baños (X 56-65) ----
            var banoXs = new[] { 58.25f, 62.75f };
            for (int i = 0; i < 2; i++)
            {
                CreateMarker(markersRoot.transform, floor, y0, $"Bano_{floor}_S{i + 1}", RoomType.Bano,
                    new Vector3(banoXs[i], y0, zMidSouth), new Vector3(banoXs[i], y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(markersRoot.transform, floor, y0, $"Bano_{floor}_N{i + 1}", RoomType.Bano,
                    new Vector3(banoXs[i], y0, zMidNorth), new Vector3(banoXs[i], y0, BuildingLayout.CorridorEnd - 0.75f));
            }
        }

        static void CreateMarker(Transform parent, int floor, float y0, string roomId, RoomType type,
                                 Vector3 roomCenter, Vector3 doorCorridorPoint)
        {
            var go = new GameObject($"RM_{roomId}");
            go.transform.SetParent(parent, false);
            go.transform.position = roomCenter;

            var inside = new GameObject("Inside");
            inside.transform.SetParent(go.transform, false);
            inside.transform.position = roomCenter + Vector3.up * 1f;

            var door = new GameObject("Door");
            door.transform.SetParent(go.transform, false);
            door.transform.position = doorCorridorPoint + Vector3.up * 1f;

            var m = go.AddComponent<RoomMarker>();
            m.floor    = floor;
            m.roomId   = roomId;
            m.roomType = type;
            m.inside   = inside.transform;
            m.door     = door.transform;
        }

        // ==============================================================
        //  Balcón P1 y banca P1/P2
        // ==============================================================
        static void BuildBalcony(Transform parent, float y0, Material matRailing, int layer)
        {
            float railH = 1f, railT = 0.10f;
            CreateBox(parent, "Baranda_Balcon",
                new Vector3(6f, y0 + railH * 0.5f, BuildingLayout.SouthEnd * 0.5f),
                new Vector3(railT, railH, BuildingLayout.SouthEnd),
                matRailing, layer);
        }

        static void BuildBench(Transform parent, int floor, float y0, Material mat, int layer)
        {
            CreateBox(parent, $"Banca_{floor}",
                new Vector3(61f, y0 + 0.25f, 9.0f),
                new Vector3(0.4f, 0.5f, 2f),
                mat, layer);
        }

        // ==============================================================
        //  Helper: openings de puertas
        // ==============================================================
        static List<Opening> MakeDoorOpeningsFromX(float startX, float endX, float[] doorCentersX, float doorWidth)
        {
            var list = new List<Opening>();
            foreach (var x in doorCentersX)
            {
                if (x >= startX && x <= endX)
                {
                    list.Add(new Opening
                    {
                        position        = x - startX,
                        width           = doorWidth,
                        height          = GameConstants.DoorHeight,
                        thresholdHeight = 0f
                    });
                }
            }
            return list;
        }
    }
}