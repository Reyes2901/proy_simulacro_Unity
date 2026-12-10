using System.Collections.Generic;
using UnityEngine;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        static void BuildGroundFloorRooms(Transform floorParent, Material matWall, Material matDoor, int layer)
        {
            var root = new GameObject("Rooms");
            root.transform.SetParent(floorParent, false);
            float y0 = 0f, wallH = GameConstants.WallHeight, t = GameConstants.WallThickness;

            // ---- Zonas de PB con paredes cerradas (oficinas reales) ----
            // PB tiene lobby ABIERTO: sin pared entre bancas y pasillo, sin pared a la biblioteca
            // del frente, sin pared derecha de la oficina pequeña.

                        // ---- Muros transversales de oficinas ----
            CreateTransversal(root.transform, 8f, 10f, BuildingLayout.Width, y0, wallH, t, "T_Oficinas_Division", matWall, layer);
            CreateTransversal(root.transform, 16f, 10f, BuildingLayout.Width, y0, wallH, t, "T_Oeste_Core", matWall, layer);
            CreateTransversal(root.transform, 24f, 10f, BuildingLayout.Width, y0, wallH, t, "T_Core_OfiPequena", matWall, layer);

            // ---- Frentes de oficinas (Z=10) con puertas ----
            // Oficinas oeste (X 0-16): 2 puertas
            CreateWall(root.transform, new Vector3(0, 0, 10), new Vector3(16, 0, 10),
                y0, wallH, t,
                new List<Opening> {
                    new Opening { position = 4f,  width = 1.2f, height = 2.2f, thresholdHeight = 0f },
                    new Opening { position = 12f, width = 1.2f, height = 2.2f, thresholdHeight = 0f }
                },
                "Wall_Lobby_OficinasNorte", matWall, null, layer, false);
            // Oficina pequeña (X 24-32): 1 puerta
            CreateWall(root.transform, new Vector3(24, 0, 10), new Vector3(32, 0, 10),
                y0, wallH, t,
                new List<Opening> {
                    new Opening { position = 4f, width = 1.2f, height = 2.2f, thresholdHeight = 0f }
                },
                "Wall_Lobby_OfiPequena", matWall, null, layer, false);
            // Fondo de las oficinas oeste (Z=10) — solo donde NO es lobby abierto:
            // el segmento X 0-16 queda abierto (antes era Wall_Lobby_OficinasNorte).
            // El segmento X 24-32 queda abierto (antes era Wall_Lobby_OfiPequena).

            // ---- Ventanilla atención (X 24-32, Z 3-10): muro oeste en X=32 ----
            CreateTransversal(root.transform, 32f, 3f, 10f, y0, wallH, t, "T_Ventanilla_Biblio", matWall, layer);

            // ---- Biblioteca: muros X=32 (fondo), X=56 (este) ----
            // El muro X=32, Z 10-20 separa oficina pequeña de biblioteca
            CreateTransversal(root.transform, 32f, 10f, BuildingLayout.Width, y0, wallH, t, "T_Ventanilla_Biblio_Sur", matWall, layer);
            // Muro este de biblioteca en X=56
            CreateTransversal(root.transform, 56f, 3f, BuildingLayout.Width, y0, wallH, t, "T_Biblio_OfiSur", matWall, layer);

            // NOTA: Wall_Biblio_Frente (X 32-56, Z=3) ELIMINADO → biblioteca abierta al pasillo.
// Muro frente de la biblioteca (X 32-56, Z=3) con doble puerta de acceso
            CreateWall(root.transform, new Vector3(32, 0, 3), new Vector3(56, 0, 3),
                y0, wallH, t,
                new List<Opening> {
                    new Opening { position = 10.8f, width = 1.4f, height = 2.2f, thresholdHeight = 0f },
                    new Opening { position = 13.2f, width = 1.4f, height = 2.2f, thresholdHeight = 0f }
                },
                "Wall_Biblio_Frente", matWall, null, layer, false);
            // ---- Bloque este (X 56-65): 2 oficinas + pasillo interno X=60-61 ----
            CreateTransversal(root.transform, 60f, 3f, BuildingLayout.Width, y0, wallH, t, "T_OfiSur_W_Pas", matWall, layer);
            CreateTransversal(root.transform, 61f, 3f, BuildingLayout.Width, y0, wallH, t, "T_OfiSur_E_Pas", matWall, layer);
            CreateWall(root.transform, new Vector3(56, 0, 3), new Vector3(60, 0, 3),
                y0, wallH, t,
                new List<Opening> { new Opening { position = 2f, width = 1.2f, height = 2.2f, thresholdHeight = 0f } },
                "Wall_OfiSur_W_Frente", matWall, null, layer, false);
            CreateWall(root.transform, new Vector3(61, 0, 3), new Vector3(65, 0, 3),
                y0, wallH, t,
                new List<Opening> { new Opening { position = 2f, width = 1.2f, height = 2.2f, thresholdHeight = 0f } },
                "Wall_OfiSur_E_Frente", matWall, null, layer, false);

            // ---- Puertas (solo de oficinas que están cerradas) ----
            var doorPrefab = GetOrCreateDoorPrefab(matDoor, layer);
            if (doorPrefab != null)
            {
                InstantiateDoor(root.transform, new Vector3(4f, y0, 10f),  Quaternion.Euler(0, 180, 0), doorPrefab, "Door_PB_Ofi1");
                InstantiateDoor(root.transform, new Vector3(12f, y0, 10f), Quaternion.Euler(0, 180, 0), doorPrefab, "Door_PB_Ofi2");
                InstantiateDoor(root.transform, new Vector3(28f, y0, 10f), Quaternion.Euler(0, 180, 0), doorPrefab, "Door_PB_OfiPequena");
                InstantiateDoor(root.transform, new Vector3(42.8f, y0, 3f), Quaternion.identity, doorPrefab, "Door_PB_Biblioteca_Izq");
                InstantiateDoor(root.transform, new Vector3(45.2f, y0, 3f), Quaternion.identity, doorPrefab, "Door_PB_Biblioteca_Der");
                InstantiateDoor(root.transform, new Vector3(58f, y0, 3f),  Quaternion.identity,       doorPrefab, "Door_PB_OfiSurW");
                InstantiateDoor(root.transform, new Vector3(63f, y0, 3f),  Quaternion.identity,       doorPrefab, "Door_PB_OfiSurE");
            }

            // ---- Columnas del lobby (pasillo + bancas abiertas) ----
            var matCol = GetOrCreateMaterial("FICCT_Columna", new Color(0.85f, 0.85f, 0.82f), 0.20f, false);
            // Columnas al borde X=24 (frente al núcleo)
            foreach (var z in new[] { 3f, 6.5f, 10f })
                CreateBox(root.transform, $"Columna_{24f}_{z}",
                    new Vector3(24f, y0 + wallH * 0.5f, z), new Vector3(0.4f, wallH, 0.4f), matCol, layer);
            // Columnas al borde X=32 (frente a la biblioteca)
            foreach (var z in new[] { 3f, 6.5f, 10f })
                CreateBox(root.transform, $"Columna_{32f}_{z}",
                    new Vector3(32f, y0 + wallH * 0.5f, z), new Vector3(0.4f, wallH, 0.4f), matCol, layer);
            // Columnas de la entrada principal
            foreach (var z in new[] { 3f, 6.5f, 10f })
                CreateBox(root.transform, $"Columna_Entrada_{z}",
                    new Vector3(0.3f, y0 + wallH * 0.5f, z), new Vector3(0.5f, wallH, 0.5f), matCol, layer);
            // Dintel de entrada
            CreateBox(root.transform, "Dintel_Entrada",
                new Vector3(0.3f, y0 + wallH - 0.3f, 6.5f), new Vector3(0.5f, 0.6f, 8f), matCol, layer);
            // Columnas del corredor abierto (Z=0.3), cada 6m a lo largo de X 0-65
            for (int i = 0; i < 11; i++)
            {
                float cx = 2f + i * 6f;
                CreateBox(root.transform, $"Columna_Corredor_{i}",
                    new Vector3(cx, y0 + wallH * 0.5f, 0.3f),
                    new Vector3(0.5f, wallH, 0.5f), matCol, layer);
            }
            // ---- Bancas (muebles, área abierta X 0-16, Z 3-10) ----
            var matBench = GetOrCreateMaterial("FICCT_Banca", new Color(0.45f, 0.30f, 0.15f), 0.20f, false);
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 2; j++)
                    CreateBox(root.transform, $"Banca_{i}_{j}",
                        new Vector3(2f + i * 3f, y0 + 0.25f, 4.5f + j * 2f),
                        new Vector3(2.5f, 0.5f, 0.6f), matBench, layer);

            // ---- RoomMarkers ----
            var markers = new GameObject("RoomMarkers");
            markers.transform.SetParent(root.transform, false);

            CreateMarker(markers.transform, 0, y0, "Hall_Entrada", RoomType.Hall,
                new Vector3(4f, y0, 6.5f), new Vector3(0f, y0, 6.5f));
            CreateMarker(markers.transform, 0, y0, "Bancas", RoomType.Hall,
                new Vector3(8f, y0, 6.5f), new Vector3(8f, y0, 3f));
            CreateMarker(markers.transform, 0, y0, "Oficina_1", RoomType.Oficina,
                new Vector3(4f, y0, 15f), new Vector3(4f, y0, 10f));
            CreateMarker(markers.transform, 0, y0, "Oficina_2", RoomType.Oficina,
                new Vector3(12f, y0, 15f), new Vector3(12f, y0, 10f));
            CreateMarker(markers.transform, 0, y0, "Ventanilla", RoomType.Atencion,
                new Vector3(28f, y0, 6.5f), new Vector3(28f, y0, 3f));
            CreateMarker(markers.transform, 0, y0, "Oficina_Pequena", RoomType.Oficina,
                new Vector3(28f, y0, 15f), new Vector3(28f, y0, 10f));
            CreateMarker(markers.transform, 0, y0, "Biblioteca", RoomType.Biblioteca,
                new Vector3(44f, y0, 11f), new Vector3(44f, y0, 4f));
            CreateMarker(markers.transform, 0, y0, "OfiSur_W", RoomType.Oficina,
                new Vector3(58f, y0, 11f), new Vector3(58f, y0, 3f));
            CreateMarker(markers.transform, 0, y0, "OfiSur_E", RoomType.Oficina,
                new Vector3(63f, y0, 11f), new Vector3(63f, y0, 3f));
        }
    }
}