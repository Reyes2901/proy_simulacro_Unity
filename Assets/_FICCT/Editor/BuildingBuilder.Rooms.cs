using System.Collections.Generic;
using UnityEngine;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        static void BuildFloorRooms(Transform floorParent, int floor, Material matWall, Material matDoor, Material matRailing, int layer)
        {
            var root = new GameObject("Rooms");
            root.transform.SetParent(floorParent, false);
            float y0 = GameConstants.FloorY(floor);
            float wallH = GameConstants.WallHeight;
            float t = GameConstants.WallThickness;
            float zS = BuildingLayout.CorridorStart;
            float zN = BuildingLayout.CorridorEnd;

            if (floor == 1) BuildP1(root.transform, y0, wallH, t, zS, zN, matWall, matDoor, matRailing, layer);
            else             BuildStandard(root.transform, floor, y0, wallH, t, zS, zN, matWall, matDoor, matRailing, layer);
        }

        // ============================================================
        //  P1: balcón abierto X 0-8 + 2 oficinas X 8-16 + resto estándar
        // ============================================================
        static void BuildP1(Transform root, float y0, float wallH, float t, float zS, float zN,
                            Material matWall, Material matDoor, Material matRailing, int layer)
        {
            // ---- Balcón X 0-8 (abierto) ----
            CreateBox(root, "Baranda_Balcon_Frente",
                new Vector3(0.04f, y0 + 0.55f, 10f), new Vector3(0.08f, 1.1f, 20f), matRailing, layer);
            CreateBox(root, "Baranda_Balcon_Sur",
                new Vector3(4f, y0 + 0.55f, 0.04f), new Vector3(8f, 1.1f, 0.08f), matRailing, layer);
            CreateBox(root, "Baranda_Balcon_Norte",
                new Vector3(4f, y0 + 0.55f, BuildingLayout.Width - 0.04f), new Vector3(8f, 1.1f, 0.08f), matRailing, layer);
            // Columnas estructurales del balcón (soportan la losa de P2)
            CreateBox(root, "Columna_Balcon_Frontal",
                new Vector3(0.3f, y0 + wallH * 0.5f, 0.5f), new Vector3(0.3f, wallH, 0.3f), matWall, layer);
            CreateBox(root, "Columna_Balcon_Trasera",
                new Vector3(0.3f, y0 + wallH * 0.5f, BuildingLayout.Width - 0.5f),
                new Vector3(0.3f, wallH, 0.3f), matWall, layer);
            // Bancas del balcón
            var matBench = GetOrCreateMaterial("FICCT_Banca", new Color(0.45f, 0.30f, 0.15f), 0.20f, false);
            for (int i = 0; i < 3; i++)
            {
                CreateBox(root, $"Banca_Balcon_S_{i}", new Vector3(2f + i * 2f, y0 + 0.25f, 5f),
                    new Vector3(1.6f, 0.5f, 0.6f), matBench, layer);
                CreateBox(root, $"Banca_Balcon_N_{i}", new Vector3(2f + i * 2f, y0 + 0.25f, 15f),
                    new Vector3(1.6f, 0.5f, 0.6f), matBench, layer);
            }

            // ---- Oficinas X 8-16 (cerradas, con puerta al pasillo) ----
            // Muros transversales de las oficinas (oeste y este)
            CreateWall(root, new Vector3(8, 0, 0), new Vector3(8, 0, BuildingLayout.SouthEnd),
                y0, wallH, t, null, "T_Balcon_Ofi1_W", matWall, null, layer, false);
            CreateWall(root, new Vector3(8, 0, BuildingLayout.NorthStart), new Vector3(8, 0, BuildingLayout.Width),
                y0, wallH, t, null, "T_Balcon_Ofi2_W", matWall, null, layer, false);
            CreateWall(root, new Vector3(16, 0, 0), new Vector3(16, 0, BuildingLayout.SouthEnd),
                y0, wallH, t, null, "T_Core_Ofi1_E", matWall, null, layer, false);
            CreateWall(root, new Vector3(16, 0, BuildingLayout.NorthStart), new Vector3(16, 0, BuildingLayout.Width),
                y0, wallH, t, null, "T_Core_Ofi2_E", matWall, null, layer, false);

            // ---- Muro SUR del pasillo (Z=8.25): 8-16 (ofi1) + 24-65 (aulas/baños) ----
            CreateWall(root, new Vector3(8, 0, zS), new Vector3(16, 0, zS),
                y0, wallH, t,
                new List<Opening> { new Opening { position = 4f, width = 1.2f, height = 2.2f, thresholdHeight = 0f } },
                "WallPasillo_Sur_Oeste", matWall, null, layer, false);
            var surEste = new List<Opening>();
            surEste.AddRange(MakeDoorOpeningsFromX(24, 65, new[] { 28f, 36f, 44f, 52f }, GameConstants.DoorWidth));
            surEste.AddRange(MakeDoorOpeningsFromX(24, 65, new[] { 58.25f, 62.75f }, GameConstants.DoorWidth));
            CreateWall(root, new Vector3(24, 0, zS), new Vector3(65, 0, zS),
                y0, wallH, t, surEste, "WallPasillo_Sur_Este", matWall, null, layer, false);

            // ---- Muro NORTE del pasillo (Z=11.75): 8-16 (ofi2) + 24-48 (aulas 1-3) + 56-65 (baños) ----
            CreateWall(root, new Vector3(8, 0, zN), new Vector3(16, 0, zN),
                y0, wallH, t,
                new List<Opening> { new Opening { position = 4f, width = 1.2f, height = 2.2f, thresholdHeight = 0f } },
                "WallPasillo_Norte_Oeste", matWall, null, layer, false);
            CreateWall(root, new Vector3(24, 0, zN), new Vector3(48, 0, zN),
                y0, wallH, t,
                MakeDoorOpeningsFromX(24, 48, new[] { 28f, 36f, 44f }, GameConstants.DoorWidth),
                "WallPasillo_Norte_Este1", matWall, null, layer, false);
            // Hueco 48-56 (bancas, abierto al pasillo)
            CreateWall(root, new Vector3(56, 0, zN), new Vector3(65, 0, zN),
                y0, wallH, t,
                MakeDoorOpeningsFromX(56, 65, new[] { 58.25f, 62.75f }, GameConstants.DoorWidth),
                "WallPasillo_Norte_Este2", matWall, null, layer, false);

            // ---- Transversales generales (aulas y baños) ----
            CreateTransversal(root, 24f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Core_Este_Sur", matWall, layer);
            CreateTransversal(root, 24f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Core_Este_Norte", matWall, layer);
            foreach (var x in new[] { 32f, 40f, 48f })
            {
                CreateTransversal(root, x, 0f, BuildingLayout.SouthEnd, y0, wallH, t, $"T_Aula{x}_Sur", matWall, layer);
                CreateTransversal(root, x, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, $"T_Aula{x}_Norte", matWall, layer);
            }
            CreateTransversal(root, 56f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Bano_Oeste_Sur", matWall, layer);
            CreateTransversal(root, 56f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Bano_Oeste_Norte", matWall, layer);
            CreateTransversal(root, 60.5f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_BanoM_Sur", matWall, layer);
            CreateTransversal(root, 60.5f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_BanoM_Norte", matWall, layer);

            // ---- Puertas ----
            var doorPrefab = GetOrCreateDoorPrefab(matDoor, layer);
            if (doorPrefab != null)
            {
                InstantiateDoor(root, new Vector3(12f, y0, zS), Quaternion.identity,       doorPrefab, "Door_Ofi1");
                InstantiateDoor(root, new Vector3(12f, y0, zN), Quaternion.Euler(0,180,0), doorPrefab, "Door_Ofi2");
                foreach (var x in new[] { 28f, 36f, 44f, 52f })
                    InstantiateDoor(root, new Vector3(x, y0, zS), Quaternion.identity, doorPrefab, $"Door_AulaS_{x}");
                foreach (var x in new[] { 28f, 36f, 44f })
                    InstantiateDoor(root, new Vector3(x, y0, zN), Quaternion.Euler(0,180,0), doorPrefab, $"Door_AulaN_{x}");
                foreach (var x in new[] { 58.25f, 62.75f })
                {
                    InstantiateDoor(root, new Vector3(x, y0, zS), Quaternion.identity,       doorPrefab, $"Door_BanoS_{x}");
                    InstantiateDoor(root, new Vector3(x, y0, zN), Quaternion.Euler(0,180,0), doorPrefab, $"Door_BanoN_{x}");
                }
            }

            // ---- Bancas área 48-56 norte (abierta al pasillo) ----
            for (int i = 0; i < 3; i++)
                CreateBox(root, $"Banca_Bench_{i}", new Vector3(50f + i * 2f, y0 + 0.25f, 16f),
                    new Vector3(1.6f, 0.5f, 0.6f), matBench, layer);

            // ---- RoomMarkers ----
            var markers = new GameObject("RoomMarkers");
            markers.transform.SetParent(root, false);
            float zSMid = BuildingLayout.SouthEnd * 0.5f;
            float zNMid = (BuildingLayout.NorthStart + BuildingLayout.Width) * 0.5f;

            CreateMarker(markers.transform, 1, y0, "Balcon", RoomType.Hall, new Vector3(4f, y0, 10f), new Vector3(8f, y0, 10f));
            CreateMarker(markers.transform, 1, y0, "Oficina_1", RoomType.Oficina, new Vector3(12f, y0, zSMid), new Vector3(12f, y0, zS + 0.75f));
            CreateMarker(markers.transform, 1, y0, "Oficina_2", RoomType.Oficina, new Vector3(12f, y0, zNMid), new Vector3(12f, y0, zN - 0.75f));
            for (int i = 0; i < 4; i++)
            {
                float x = 24f + 8f * (i + 0.5f);
                CreateMarker(markers.transform, 1, y0, $"Aula_1_S{i+1}", RoomType.Aula, new Vector3(x, y0, zSMid), new Vector3(x, y0, zS + 0.75f));
                if (i != 3)
                    CreateMarker(markers.transform, 1, y0, $"Aula_1_N{i+1}", RoomType.Aula, new Vector3(x, y0, zNMid), new Vector3(x, y0, zN - 0.75f));
            }
            CreateMarker(markers.transform, 1, y0, "BenchArea", RoomType.Hall, new Vector3(52f, y0, zNMid), new Vector3(52f, y0, zN - 0.75f));
            var bxs = new[] { 58.25f, 62.75f };
            var lbl = new[] { "M", "F" };
            for (int i = 0; i < 2; i++)
            {
                CreateMarker(markers.transform, 1, y0, $"Bano_1_S{lbl[i]}", RoomType.Bano, new Vector3(bxs[i], y0, zSMid), new Vector3(bxs[i], y0, zS + 0.75f));
                CreateMarker(markers.transform, 1, y0, $"Bano_1_N{lbl[i]}", RoomType.Bano, new Vector3(bxs[i], y0, zNMid), new Vector3(bxs[i], y0, zN - 0.75f));
            }
        }

        // ============================================================
        //  P2, P3, P4: estructura estándar
        // ============================================================
        static void BuildStandard(Transform root, int floor, float y0, float wallH, float t, float zS, float zN,
                                  Material matWall, Material matDoor, Material matRailing, int layer)
        {
            bool benchArea = (floor == 2);
            float westStart = (floor == 4) ? 16f : 0f;

            // ---- Muro SUR del pasillo: [westStart,16] + [24,65] ----
            if (westStart < 16f)
            {
                CreateWall(root, new Vector3(westStart, 0, zS), new Vector3(16, 0, zS),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(westStart, 16, new[] { 4f, 12f }, GameConstants.DoorWidth),
                    "WallPasillo_Sur_Oeste", matWall, null, layer, false);
            }
            var surEste = new List<Opening>();
            surEste.AddRange(MakeDoorOpeningsFromX(24, 65, new[] { 28f, 36f, 44f, 52f }, GameConstants.DoorWidth));
            surEste.AddRange(MakeDoorOpeningsFromX(24, 65, new[] { 58.25f, 62.75f }, GameConstants.DoorWidth));
            CreateWall(root, new Vector3(24, 0, zS), new Vector3(65, 0, zS),
                y0, wallH, t, surEste, "WallPasillo_Sur_Este", matWall, null, layer, false);

            // ---- Muro NORTE del pasillo: PARTIDO en X 16-24 (fix escaleras) ----
            if (westStart < 16f)
            {
                CreateWall(root, new Vector3(westStart, 0, zN), new Vector3(16, 0, zN),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(westStart, 16, new[] { 4f, 12f }, GameConstants.DoorWidth),
                    "WallPasillo_Norte_Oeste", matWall, null, layer, false);
            }
            if (benchArea)
            {
                // Segmento 24-48 (aulas 1-3) + hueco 48-56 (bancas) + segmento 56-65 (baños)
                CreateWall(root, new Vector3(24, 0, zN), new Vector3(48, 0, zN),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(24, 48, new[] { 28f, 36f, 44f }, GameConstants.DoorWidth),
                    "WallPasillo_Norte_Este1", matWall, null, layer, false);
                CreateWall(root, new Vector3(56, 0, zN), new Vector3(65, 0, zN),
                    y0, wallH, t,
                    MakeDoorOpeningsFromX(56, 65, new[] { 58.25f, 62.75f }, GameConstants.DoorWidth),
                    "WallPasillo_Norte_Este2", matWall, null, layer, false);
            }
            else
            {
                var norteEste = new List<Opening>();
                norteEste.AddRange(MakeDoorOpeningsFromX(24, 65, new[] { 28f, 36f, 44f, 52f }, GameConstants.DoorWidth));
                norteEste.AddRange(MakeDoorOpeningsFromX(24, 65, new[] { 58.25f, 62.75f }, GameConstants.DoorWidth));
                CreateWall(root, new Vector3(24, 0, zN), new Vector3(65, 0, zN),
                    y0, wallH, t, norteEste, "WallPasillo_Norte_Este", matWall, null, layer, false);
            }

            // ---- Transversales ----
            if (floor == 4)
            {
                CreateWall(root, new Vector3(16, 0, 0), new Vector3(16, 0, BuildingLayout.Width),
                    y0, wallH, t,
                    new List<Opening> {
                        new Opening { position = 9.0f,  width = 1.4f, height = 2.2f, thresholdHeight = 0f },
                        new Opening { position = 11.4f, width = 1.4f, height = 2.2f, thresholdHeight = 0f }
                    },
                    "T_AulaMagna_Este", matWall, null, layer, false);
            }
            else if (floor >= 2)
            {
                CreateTransversal(root, 8f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Oficinas_Sur", matWall, layer);
                CreateTransversal(root, 8f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Oficinas_Norte", matWall, layer);
                CreateTransversal(root, 16f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Oeste_Core_Sur", matWall, layer);
                CreateTransversal(root, 16f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Oeste_Core_Norte", matWall, layer);
            }
            CreateTransversal(root, 24f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Core_Este_Sur", matWall, layer);
            CreateTransversal(root, 24f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Core_Este_Norte", matWall, layer);
            foreach (var x in new[] { 32f, 40f, 48f })
            {
                CreateTransversal(root, x, 0f, BuildingLayout.SouthEnd, y0, wallH, t, $"T_Aula{x}_Sur", matWall, layer);
                CreateTransversal(root, x, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, $"T_Aula{x}_Norte", matWall, layer);
            }
            CreateTransversal(root, 56f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_Bano_Oeste_Sur", matWall, layer);
            CreateTransversal(root, 56f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_Bano_Oeste_Norte", matWall, layer);
            CreateTransversal(root, 60.5f, 0f, BuildingLayout.SouthEnd, y0, wallH, t, "T_BanoM_Sur", matWall, layer);
            CreateTransversal(root, 60.5f, BuildingLayout.NorthStart, BuildingLayout.Width, y0, wallH, t, "T_BanoM_Norte", matWall, layer);

            // ---- Puertas ----
            var doorPrefab = GetOrCreateDoorPrefab(matDoor, layer);
            if (doorPrefab == null) return;

            if (floor >= 2 && floor <= 3)
            {
                InstantiateDoor(root, new Vector3(4f, y0, zS),  Quaternion.identity,       doorPrefab, "Door_OfiS1");
                InstantiateDoor(root, new Vector3(12f, y0, zS), Quaternion.identity,       doorPrefab, "Door_OfiS2");
                InstantiateDoor(root, new Vector3(4f, y0, zN),  Quaternion.Euler(0,180,0), doorPrefab, "Door_OfiN1");
                InstantiateDoor(root, new Vector3(12f, y0, zN), Quaternion.Euler(0,180,0), doorPrefab, "Door_OfiN2");
            }
            foreach (var x in new[] { 28f, 36f, 44f, 52f })
                InstantiateDoor(root, new Vector3(x, y0, zS), Quaternion.identity, doorPrefab, $"Door_AulaS_{x}");
            foreach (var x in benchArea ? new[] { 28f, 36f, 44f } : new[] { 28f, 36f, 44f, 52f })
                InstantiateDoor(root, new Vector3(x, y0, zN), Quaternion.Euler(0,180,0), doorPrefab, $"Door_AulaN_{x}");
            foreach (var x in new[] { 58.25f, 62.75f })
            {
                InstantiateDoor(root, new Vector3(x, y0, zS), Quaternion.identity,       doorPrefab, $"Door_BanoS_{x}");
                InstantiateDoor(root, new Vector3(x, y0, zN), Quaternion.Euler(0,180,0), doorPrefab, $"Door_BanoN_{x}");
            }
            if (floor == 4)
            {
                InstantiateDoor(root, new Vector3(16f, y0, 9.0f),  Quaternion.Euler(0, 90, 0), doorPrefab, "Door_AulaMagna_Izq");
                InstantiateDoor(root, new Vector3(16f, y0, 11.4f), Quaternion.Euler(0,-90, 0), doorPrefab, "Door_AulaMagna_Der");
            }

            // Bancas área 48-56 norte (solo P2)
            if (benchArea)
            {
                var matBench = GetOrCreateMaterial("FICCT_Banca", new Color(0.45f, 0.30f, 0.15f), 0.20f, false);
                for (int i = 0; i < 3; i++)
                    CreateBox(root, $"Banca_Bench_{i}", new Vector3(50f + i * 2f, y0 + 0.25f, 16f),
                        new Vector3(1.6f, 0.5f, 0.6f), matBench, layer);
            }

            // ---- RoomMarkers ----
            var markers = new GameObject("RoomMarkers");
            markers.transform.SetParent(root, false);
            float zSMid = BuildingLayout.SouthEnd * 0.5f;
            float zNMid = (BuildingLayout.NorthStart + BuildingLayout.Width) * 0.5f;

            if (floor == 4)
                CreateMarker(markers.transform, 4, y0, "AULA_MAGNA", RoomType.Auditorio, new Vector3(8f, y0, 10f), new Vector3(16f, y0, 10.2f));
            else
            {
                CreateMarker(markers.transform, floor, y0, $"Oficina_{floor}_S1", RoomType.Oficina, new Vector3(4f, y0, zSMid), new Vector3(4f, y0, zS + 0.75f));
                CreateMarker(markers.transform, floor, y0, $"Oficina_{floor}_S2", RoomType.Oficina, new Vector3(12f, y0, zSMid), new Vector3(12f, y0, zS + 0.75f));
                CreateMarker(markers.transform, floor, y0, $"Oficina_{floor}_N1", RoomType.Oficina, new Vector3(4f, y0, zNMid), new Vector3(4f, y0, zN - 0.75f));
                CreateMarker(markers.transform, floor, y0, $"Oficina_{floor}_N2", RoomType.Oficina, new Vector3(12f, y0, zNMid), new Vector3(12f, y0, zN - 0.75f));
            }

            var type   = (floor == 4) ? RoomType.Lab : RoomType.Aula;
            var prefix = (floor == 4) ? "Lab" : "Aula";
            for (int i = 0; i < 4; i++)
            {
                float x = 24f + 8f * (i + 0.5f);
                CreateMarker(markers.transform, floor, y0, $"{prefix}_{floor}_S{i+1}", type, new Vector3(x, y0, zSMid), new Vector3(x, y0, zS + 0.75f));
                if (!(benchArea && i == 3))
                    CreateMarker(markers.transform, floor, y0, $"{prefix}_{floor}_N{i+1}", type, new Vector3(x, y0, zNMid), new Vector3(x, y0, zN - 0.75f));
            }
            if (benchArea)
                CreateMarker(markers.transform, floor, y0, $"BenchArea_{floor}", RoomType.Hall, new Vector3(52f, y0, zNMid), new Vector3(52f, y0, zN - 0.75f));

            var bxs = new[] { 58.25f, 62.75f };
            var lbl = new[] { "M", "F" };
            for (int i = 0; i < 2; i++)
            {
                CreateMarker(markers.transform, floor, y0, $"Bano_{floor}_S{lbl[i]}", RoomType.Bano, new Vector3(bxs[i], y0, zSMid), new Vector3(bxs[i], y0, zS + 0.75f));
                CreateMarker(markers.transform, floor, y0, $"Bano_{floor}_N{lbl[i]}", RoomType.Bano, new Vector3(bxs[i], y0, zNMid), new Vector3(bxs[i], y0, zN - 0.75f));
            }
        }

        static void CreateMarker(Transform parent, int floor, float y0, string roomId, RoomType type, Vector3 center, Vector3 doorPoint)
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
            m.floor = floor; m.roomId = roomId; m.roomType = type;
            m.inside = inside.transform; m.door = door.transform;
        }
    }
}