using System.Collections.Generic;
using UnityEngine;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        // Pisos 1-4: oficinas oeste, aulas centro, baños este, balcón void en P1.
        static void BuildFloorRooms(Transform floorParent, int floor, Material matWall, Material matDoor, Material matRailing, int layer)
        {
            var roomsRoot = new GameObject("Rooms");
            roomsRoot.transform.SetParent(floorParent, false);

            float y0 = GameConstants.FloorY(floor);
            float wallH = GameConstants.WallHeight;
            float t = GameConstants.WallThickness;

            BuildCorridorWalls(roomsRoot.transform, floor, y0, wallH, t, matWall, layer);
            BuildTransversals (roomsRoot.transform, floor, y0, wallH, t, matWall, layer);
            PlaceFloorDoors   (roomsRoot.transform, floor, y0, matDoor, layer);
            CreateRoomMarkers (roomsRoot.transform, floor, y0);

            if (floor == 1) BuildBalcony(roomsRoot.transform, y0, matRailing, layer);
        }

        // ---------------------------------------------------------------
        // Muros de pasillo
        // ---------------------------------------------------------------
        static void BuildCorridorWalls(Transform parent, int floor, float y0, float wallH, float t, Material matWall, int layer)
        {
            float zS = BuildingLayout.CorridorStart;
            float zN = BuildingLayout.CorridorEnd;

            // ---- SUR ----
            if (floor == 4)
            {
                // P4: AULA MAGNA ocupa X 0-16 completo. Sin muro de pasillo ahi.
            }
            else if (floor == 1)
            {
                // P1: balcon void X 0-6 (sin muro); oficinas X 6-16 (puertas 8.5, 13.5).
                CreateWall(parent, new Vector3(6, 0, zS), new Vector3(16, 0, zS),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(6, 16, new[] { 8.5f, 13.5f }, GameConstants.DoorWidth),
                    "WallPasillo_Sur_Oeste", matWall, null, layer, false);
            }
            else
            {
                // P2-P3: oficinas X 0-16 (puertas 4, 12).
                CreateWall(parent, new Vector3(0, 0, zS), new Vector3(16, 0, zS),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(0, 16, new[] { 4f, 12f }, GameConstants.DoorWidth),
                    "WallPasillo_Sur_Oeste", matWall, null, layer, false);
            }

            // ---- NORTE ----
            if (floor == 4)
            {
                // P4: aula magna hasta X=16; oficinas X 16-24 son del core. Sin muro de pasillo ahi.
            }
            else
            {
                CreateWall(parent, new Vector3(0, 0, zN), new Vector3(16, 0, zN),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(0, 16, new[] { 4f, 12f }, GameConstants.DoorWidth),
                    "WallPasillo_Norte_Oeste", matWall, null, layer, false);
            }

            // Núcleo X 16-24: GAP (oficinas core ya lo cubren).

            // Aulas (24-56) + baños (56-65), ambos lados.
            CreateWall(parent, new Vector3(24, 0, zS), new Vector3(65, 0, zS),
                y0, wallH, t,
                MakeDoorOpeningsFromX(24, 65, new[] { 28f, 36f, 44f, 52f, 57f, 64f }, GameConstants.DoorWidth),
                "WallPasillo_Sur_Este", matWall, null, layer, false);
            CreateWall(parent, new Vector3(24, 0, zN), new Vector3(65, 0, zN),
                y0, wallH, t,
                MakeDoorOpeningsFromX(24, 65, new[] { 28f, 36f, 44f, 52f, 57f, 64f }, GameConstants.DoorWidth),
                "WallPasillo_Norte_Este", matWall, null, layer, false);
        }

        // ---------------------------------------------------------------
        // Muros transversales
        // ---------------------------------------------------------------
        static void BuildTransversals(Transform parent, int floor, float y0, float wallH, float t, Material matWall, int layer)
        {
            // ---- Bloque OESTE ----
            if (floor == 4)
            {
                // AULA MAGNA X 0-16: muro ESTE en X=16 con doble puerta (2.4 m) al nucleo.
                CreateWall(parent, new Vector3(16, 0, 0), new Vector3(16, 0, BuildingLayout.Width),
                    y0, wallH, t,
                    new List<Opening> {
                        new Opening { position = 10.2f, width = 2.4f, height = GameConstants.DoorHeight, thresholdHeight = 0f }
                    },
                    "T_AulaMagna_Este", matWall, null, layer, false);
            }
            else if (floor == 1)
            {
                // P1: 2 oficinas sur en X 6-11, 11-16 (division X=11); norte en X 0-8, 8-16.
                CreateTransversal(parent, 11f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Oeste_Sur", matWall, layer);
                CreateTransversal(parent,  8f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Oeste_Norte", matWall, layer);
                // Limite X=16 (oficinas oeste / nucleo): solo donde hay oficinas.
                CreateTransversal(parent, 16f, 6f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Oeste_CoreSur", matWall, layer);
                CreateTransversal(parent, 16f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Oeste_CoreNorte", matWall, layer);
            }
            else
            {
                // P2-P3: division X=8 en sur y norte.
                CreateTransversal(parent, 8f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Oeste_Sur", matWall, layer);
                CreateTransversal(parent, 8f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Oeste_Norte", matWall, layer);
                // Limite X=16.
                CreateTransversal(parent, 16f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Oeste_CoreSur", matWall, layer);
                CreateTransversal(parent, 16f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Oeste_CoreNorte", matWall, layer);
            }

            // ---- Nucleo ESTE (X=24) ----
            CreateTransversal(parent, 24f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Core_Este_Sur", matWall, layer);
            CreateTransversal(parent, 24f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Core_Este_Norte", matWall, layer);

            // ---- Divisiones aulas (X=32, 40, 48) ----
            foreach (var x in new[] { 32f, 40f, 48f })
            {
                CreateTransversal(parent, x, 0f, BuildingLayout.SouthEnd, y0, wallH, t, $"T_Aula{x}_Sur", matWall, layer);
                CreateTransversal(parent, x, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, $"T_Aula{x}_Norte", matWall, layer);
            }

            // ---- Limite aulas / baños (X=56) ----
            CreateTransversal(parent, 56f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Bano_Oeste_Sur", matWall, layer);
            CreateTransversal(parent, 56f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Bano_Oeste_Norte", matWall, layer);

            // ---- Split de baños M/F (X=60.5) ----
            CreateTransversal(parent, 60.5f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_BanoM_Sur", matWall, layer);
            CreateTransversal(parent, 60.5f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_BanoM_Norte", matWall, layer);
        }

        // ---------------------------------------------------------------
        // Puertas
        // ---------------------------------------------------------------
        static void PlaceFloorDoors(Transform parent, int floor, float y0, Material matDoor, int layer)
        {
            var doorPrefab = GetOrCreateDoorPrefab(matDoor, layer);
            if (doorPrefab == null) { Debug.LogError("Door prefab nulo."); return; }

            var zS = BuildingLayout.CorridorStart;
            var zN = BuildingLayout.CorridorEnd;

            // SUR oeste
            if (floor == 1) {
                foreach (var x in new[] { 8.5f, 13.5f })
                    InstantiateDoor(parent, new Vector3(x, y0, zS), Quaternion.identity, doorPrefab, $"Door_S_Oeste_{x}");
            } else if (floor != 4) {
                foreach (var x in new[] { 4f, 12f })
                    InstantiateDoor(parent, new Vector3(x, y0, zS), Quaternion.identity, doorPrefab, $"Door_S_Oeste_{x}");
            }

            // NORTE oeste (P4 sin oficinas en oeste, tiene aula magna)
            if (floor != 4) {
                foreach (var x in new[] { 4f, 12f })
                    InstantiateDoor(parent, new Vector3(x, y0, zN), Quaternion.Euler(0, 180, 0), doorPrefab, $"Door_N_Oeste_{x}");
            }

            // Aulas + baños en ambos lados (SUR + NORTE)
            foreach (var x in new[] { 28f, 36f, 44f, 52f, 57f, 64f }) {
                InstantiateDoor(parent, new Vector3(x, y0, zS), Quaternion.identity,     doorPrefab, $"Door_S_Este_{x}");
                InstantiateDoor(parent, new Vector3(x, y0, zN), Quaternion.Euler(0,180,0), doorPrefab, $"Door_N_Este_{x}");
            }

            // P4: doble puerta del aula magna en X=16, Z 9.0 / 11.4 (abren al nucleo, no al pasillo)
            if (floor == 4)
            {
                InstantiateDoor(parent, new Vector3(16f, y0, 9.0f),  Quaternion.Euler(0,  90, 0), doorPrefab, "Door_AulaMagna_Izq");
                InstantiateDoor(parent, new Vector3(16f, y0, 11.4f), Quaternion.Euler(0, -90, 0), doorPrefab, "Door_AulaMagna_Der");
            }
        }

        // ---------------------------------------------------------------
        // RoomMarkers
        // ---------------------------------------------------------------
        static void CreateRoomMarkers(Transform parent, int floor, float y0)
        {
            var root = new GameObject("RoomMarkers");
            root.transform.SetParent(parent, false);
            float zS = (0f + BuildingLayout.SouthEnd) * 0.5f;
            float zN = (BuildingLayout.NorthStart + BuildingLayout.Width) * 0.5f;

            // ---- Bloque OESTE ----
            if (floor == 4)
            {
                CreateMarker(root.transform, floor, y0, "AULA_MAGNA", RoomType.Auditorio,
                    new Vector3(8f, y0, 10f),
                    new Vector3(16f, y0, 10.2f));
            }
            else if (floor == 1)
            {
                CreateMarker(root.transform, floor, y0, "Oficina_1_S1", RoomType.Oficina,
                    new Vector3(8.5f, y0, zS), new Vector3(8.5f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(root.transform, floor, y0, "Oficina_1_S2", RoomType.Oficina,
                    new Vector3(13.5f, y0, zS), new Vector3(13.5f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(root.transform, floor, y0, "Oficina_1_N1", RoomType.Oficina,
                    new Vector3(4f, y0, zN), new Vector3(4f, y0, BuildingLayout.CorridorEnd - 0.75f));
                CreateMarker(root.transform, floor, y0, "Oficina_1_N2", RoomType.Oficina,
                    new Vector3(12f, y0, zN), new Vector3(12f, y0, BuildingLayout.CorridorEnd - 0.75f));
            }
            else
            {
                CreateMarker(root.transform, floor, y0, $"Oficina_{floor}_S1", RoomType.Oficina,
                    new Vector3(4f, y0, zS), new Vector3(4f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(root.transform, floor, y0, $"Oficina_{floor}_S2", RoomType.Oficina,
                    new Vector3(12f, y0, zS), new Vector3(12f, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(root.transform, floor, y0, $"Oficina_{floor}_N1", RoomType.Oficina,
                    new Vector3(4f, y0, zN), new Vector3(4f, y0, BuildingLayout.CorridorEnd - 0.75f));
                CreateMarker(root.transform, floor, y0, $"Oficina_{floor}_N2", RoomType.Oficina,
                    new Vector3(12f, y0, zN), new Vector3(12f, y0, BuildingLayout.CorridorEnd - 0.75f));
            }

            // ---- Aulas (o laboratorios en P4) ----
            var type   = (floor == 4) ? RoomType.Lab : RoomType.Aula;
            var prefix = (floor == 4) ? "Lab"          : "Aula";
            for (int i = 0; i < 4; i++)
            {
                float x = BuildingLayout.ClassStart + BuildingLayout.AulaWidth * (i + 0.5f);
                CreateMarker(root.transform, floor, y0, $"{prefix}_{floor}_S{i + 1}", type,
                    new Vector3(x, y0, zS), new Vector3(x, y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(root.transform, floor, y0, $"{prefix}_{floor}_N{i + 1}", type,
                    new Vector3(x, y0, zN), new Vector3(x, y0, BuildingLayout.CorridorEnd - 0.75f));
            }

            // ---- Baños (al final del pasillo, 2 sur + 2 norte) ----
            var xs = new[] { 58.25f, 62.75f };
            var labels = new[] { "M", "F" };
            for (int i = 0; i < 2; i++)
            {
                CreateMarker(root.transform, floor, y0, $"Bano_{floor}_S{i + 1}_{labels[i]}", RoomType.Bano,
                    new Vector3(xs[i], y0, zS), new Vector3(xs[i], y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(root.transform, floor, y0, $"Bano_{floor}_N{i + 1}_{labels[i]}", RoomType.Bano,
                    new Vector3(xs[i], y0, zN), new Vector3(xs[i], y0, BuildingLayout.CorridorEnd - 0.75f));
            }
        }

        static void CreateMarker(Transform parent, int floor, float y0, string roomId, RoomType type,
                                 Vector3 center, Vector3 doorPoint)
        {
            var go = new GameObject($"RM_{roomId}");
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            var inside = new GameObject("Inside");
            inside.transform.SetParent(go.transform, false);
            inside.transform.position = center + Vector3.up * 1f;

            var door = new GameObject("Door");
            door.transform.SetParent(go.transform, false);
            door.transform.position = doorPoint + Vector3.up * 1f;

            var m = go.AddComponent<RoomMarker>();
            m.floor = floor;
            m.roomId = roomId;
            m.roomType = type;
            m.inside = inside.transform;
            m.door = door.transform;
        }

        // ---------------------------------------------------------------
        // Balcón P1: VOID sobre la biblioteca. Barandas en los bordes abiertos.
        // ---------------------------------------------------------------
        static void BuildBalcony(Transform parent, float y0, Material matRailing, int layer)
        {
            float railH = 1f, railT = 0.10f;

            // Baranda norte (Z=8.25, X 0-6): protege al caminar por el corredor.
            CreateBox(parent, "Baranda_Balcon_Corredor",
                new Vector3(3f, y0 + railH * 0.5f, BuildingLayout.SouthEnd - railT * 0.5f),
                new Vector3(6f, railH, railT), matRailing, layer);

            // Baranda este (X=6, Z 0-8.25): protege del lado de las oficinas.
            CreateBox(parent, "Baranda_Balcon_Este",
                new Vector3(6f - railT * 0.5f, y0 + railH * 0.5f, BuildingLayout.SouthEnd * 0.5f),
                new Vector3(railT, railH, BuildingLayout.SouthEnd), matRailing, layer);
        }
    }
}