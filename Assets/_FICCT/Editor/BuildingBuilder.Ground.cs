using System.Collections.Generic;
using UnityEngine;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        // PB: biblioteca (oeste), oficinas (centro), aulas (este-medio), baños (este).
        static void BuildGroundFloorRooms(Transform floorParent, Material matWall, Material matDoor, int layer)
        {
            var root = new GameObject("Rooms");
            root.transform.SetParent(floorParent, false);
            float y0 = 0f, wallH = GameConstants.WallHeight, t = GameConstants.WallThickness;

            float zS = BuildingLayout.CorridorStart;
            float zN = BuildingLayout.CorridorEnd;

            // ---- SUR: biblioteca (0-16, puerta doble en 8) + oficinas (24-56) + baños (56-65) ----
            CreateWall(root.transform, new Vector3(0, 0, zS), new Vector3(16, 0, zS),
                y0, wallH, t,
                MakeDoorOpeningsFromX(0, 16, new[] { 8f }, 1.6f),
                "Wall_Sur_Biblioteca", matWall, null, layer, false);
            CreateWall(root.transform, new Vector3(24, 0, zS), new Vector3(65, 0, zS),
                y0, wallH, t,
                MakeDoorOpeningsFromX(24, 65, new[] { 30f, 40f, 50f, 57f, 64f }, GameConstants.DoorWidth),
                "Wall_Sur_Este", matWall, null, layer, false);

            // ---- NORTE: oficinas (0-16, puertas 4 y 12) + oficinas este (24-56) + baños ----
            CreateWall(root.transform, new Vector3(0, 0, zN), new Vector3(16, 0, zN),
                y0, wallH, t,
                MakeDoorOpeningsFromX(0, 16, new[] { 4f, 12f }, GameConstants.DoorWidth),
                "Wall_Norte_Oeste", matWall, null, layer, false);
            CreateWall(root.transform, new Vector3(24, 0, zN), new Vector3(65, 0, zN),
                y0, wallH, t,
                MakeDoorOpeningsFromX(24, 65, new[] { 30f, 40f, 50f, 57f, 64f }, GameConstants.DoorWidth),
                "Wall_Norte_Este", matWall, null, layer, false);

            // ---- Transversales ----
            // Biblioteca: una sola sala grande, sin divisiones internas (solo limite X=16).
            CreateTransversal(root.transform, 16f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Biblio_Core_Sur", matWall, layer);
            CreateTransversal(root.transform, 16f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Biblio_Core_Norte", matWall, layer);

            // Núcleo (24) y aulas/oficinas (32, 40, 48).
            CreateTransversal(root.transform, 24f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Core_Este_Sur", matWall, layer);
            CreateTransversal(root.transform, 24f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Core_Este_Norte", matWall, layer);
            foreach (var x in new[] { 32f, 40f, 48f })
            {
                CreateTransversal(root.transform, x, 0f, BuildingLayout.SouthEnd, y0, wallH, t, $"T_Aula{x}_Sur", matWall, layer);
                CreateTransversal(root.transform, x, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, $"T_Aula{x}_Norte", matWall, layer);
            }

            // Limite aulas/baños (X=56) + split baños (X=60.5).
            CreateTransversal(root.transform, 56f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Bano_Oeste_Sur", matWall, layer);
            CreateTransversal(root.transform, 56f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Bano_Oeste_Norte", matWall, layer);
            CreateTransversal(root.transform, 60.5f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_BanoM_Sur", matWall, layer);
            CreateTransversal(root.transform, 60.5f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_BanoM_Norte", matWall, layer);

            // ---- Puertas ----
            var doorPrefab = GetOrCreateDoorPrefab(matDoor, layer);
            if (doorPrefab == null) return;

            // Biblioteca: puerta doble
            InstantiateDoor(root.transform, new Vector3(7.6f, y0, zS), Quaternion.identity, doorPrefab, "Door_PB_Biblio_Izq");
            InstantiateDoor(root.transform, new Vector3(8.4f, y0, zS), Quaternion.identity, doorPrefab, "Door_PB_Biblio_Der");

            // Oficinas norte (4, 12) y oficinas sur/norte este (30, 40, 50)
            foreach (var x in new[] { 4f, 12f })
                InstantiateDoor(root.transform, new Vector3(x, y0, zN), Quaternion.Euler(0, 180, 0), doorPrefab, $"Door_PB_Norte_{x}");
            foreach (var x in new[] { 30f, 40f, 50f })
            {
                InstantiateDoor(root.transform, new Vector3(x, y0, zS), Quaternion.identity, doorPrefab, $"Door_PB_Sur_{x}");
                InstantiateDoor(root.transform, new Vector3(x, y0, zN), Quaternion.Euler(0, 180, 0), doorPrefab, $"Door_PB_Norte_{x}");
            }

            // Baños (M=57, F=64), ambos lados
            foreach (var x in new[] { 57f, 64f })
            {
                InstantiateDoor(root.transform, new Vector3(x, y0, zS), Quaternion.identity, doorPrefab, $"Door_PB_Bano_Sur_{x}");
                InstantiateDoor(root.transform, new Vector3(x, y0, zN), Quaternion.Euler(0, 180, 0), doorPrefab, $"Door_PB_Bano_Norte_{x}");
            }

            // ---- RoomMarkers PB ----
            var markers = new GameObject("RoomMarkers");
            markers.transform.SetParent(root.transform, false);
            float zSMid = BuildingLayout.SouthEnd * 0.5f;
            float zNMid = (BuildingLayout.NorthStart + BuildingLayout.Width) * 0.5f;

            CreateMarker(markers.transform, 0, y0, "Biblioteca", RoomType.Biblioteca,
                new Vector3(8f, y0, zSMid), new Vector3(8f, y0, BuildingLayout.CorridorStart + 0.75f));
            CreateMarker(markers.transform, 0, y0, "Atencion", RoomType.Atencion,
                new Vector3(30f, y0, zSMid), new Vector3(30f, y0, BuildingLayout.CorridorStart + 0.75f));
            CreateMarker(markers.transform, 0, y0, "Oficina_PB_S1", RoomType.Oficina,
                new Vector3(40f, y0, zSMid), new Vector3(40f, y0, BuildingLayout.CorridorStart + 0.75f));
            CreateMarker(markers.transform, 0, y0, "Oficina_PB_S2", RoomType.Oficina,
                new Vector3(50f, y0, zSMid), new Vector3(50f, y0, BuildingLayout.CorridorStart + 0.75f));
            foreach (var x in new[] { 4f, 12f, 30f, 40f, 50f })
                CreateMarker(markers.transform, 0, y0, $"Oficina_PB_N_{x}", RoomType.Oficina,
                    new Vector3(x, y0, zNMid), new Vector3(x, y0, BuildingLayout.CorridorEnd - 0.75f));

            var xs = new[] { 58.25f, 62.75f };
            var lbl = new[] { "M", "F" };
            for (int i = 0; i < 2; i++)
            {
                CreateMarker(markers.transform, 0, y0, $"Bano_PB_S{i + 1}_{lbl[i]}", RoomType.Bano,
                    new Vector3(xs[i], y0, zSMid), new Vector3(xs[i], y0, BuildingLayout.CorridorStart + 0.75f));
                CreateMarker(markers.transform, 0, y0, $"Bano_PB_N{i + 1}_{lbl[i]}", RoomType.Bano,
                    new Vector3(xs[i], y0, zNMid), new Vector3(xs[i], y0, BuildingLayout.CorridorEnd - 0.75f));
            }
        }
    }
}