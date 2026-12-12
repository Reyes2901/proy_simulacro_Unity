using UnityEngine;
using FICCT.Core;
using FICCT.Building;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        // Escalera de emergencia exterior (muro ESTE, X=65)
        // X 65-67.4 (2.4m), Z 8.5-15.5 (7m)
        // Doors en P1, P2, P3, P4. Ladder de P1 al suelo.

        const float ESW_WALL_X    = 65f;
        const float ESW_OUTER_X   = 67.4f;
        const float ESW_WIDTH     = ESW_OUTER_X - ESW_WALL_X;   // 2.4m
        const float ESW_DOOR_Z0   = 8.5f;
        const float ESW_DOOR_Z1   = 11.5f;
        const float ESW_MIDZ_0    = 14f;
        const float ESW_MIDZ_1    = 15.5f;
        const float ESW_FLIGHT_W  = 1.1f;
        const float ESW_BEAM_W    = 0.15f;
        const float ESW_BEAM_D    = 0.20f;
        const float ESW_PLAT_T    = 0.08f;
        const float ESW_RAIL_H    = 1.05f;
        const float ESW_RAIL_T    = 0.04f;

        // ============================================================
        //  Entrada principal (llamada desde BuildFloor)
        // ============================================================
        static void BuildEmergencyStairs(Transform floorRoot, int floor, int layer)
        {
            var root = new GameObject($"EmergencyStairs_{floor}");
            root.transform.SetParent(floorRoot, false);

            var matRed  = GetOrCreateMaterial("FICCT_EmergencyRed", new Color(0.75f, 0.05f, 0.05f), 0.40f, false);
            var matDark = GetOrCreateMaterial("FICCT_GratingDark", new Color(0.35f, 0.04f, 0.04f), 0.55f, false);

            if (floor == 0)
                BuildEmergencyColumns(root.transform, matRed, layer);

            if (floor >= 1 && floor <= 4)
                BuildEmergencyLanding(root.transform, floor, matRed, matDark, layer);

            if (floor >= 1 && floor <= 3)
                BuildEmergencyFlight(root.transform, floor, matRed, layer);

            if (floor == 1)
            BuildEmergencyGroundDescent(root.transform, matRed, layer);
        }

        // ============================================================
        //  Columnas I-beam (una sola vez, altura completa)
        // ============================================================
        static void BuildEmergencyColumns(Transform parent, Material matRed, int layer)
        {
            float totalH = GameConstants.FloorY(4) + ESW_RAIL_H;   // 14.4 + 1.05 = 15.45
            Vector3[] positions = {
                new Vector3(ESW_WALL_X  + ESW_BEAM_W * 0.5f, totalH * 0.5f, ESW_DOOR_Z0 + ESW_BEAM_D * 0.5f),
                new Vector3(ESW_WALL_X  + ESW_BEAM_W * 0.5f, totalH * 0.5f, ESW_MIDZ_1  - ESW_BEAM_D * 0.5f),
                new Vector3(ESW_OUTER_X - ESW_BEAM_W * 0.5f, totalH * 0.5f, ESW_DOOR_Z0 + ESW_BEAM_D * 0.5f),
                new Vector3(ESW_OUTER_X - ESW_BEAM_W * 0.5f, totalH * 0.5f, ESW_MIDZ_1  - ESW_BEAM_D * 0.5f),
            };
            for (int i = 0; i < positions.Length; i++)
                CreateBox(parent, $"Col_{i}", positions[i],
                    new Vector3(ESW_BEAM_W, totalH, ESW_BEAM_D), matRed, layer);
        }

        // ============================================================
        //  Landing por piso + puerta
        // ============================================================
        static void BuildEmergencyLanding(Transform parent, int floor, Material matRed, Material matDark, int layer)
        {
            float y = GameConstants.FloorY(floor);
            float zC = (ESW_DOOR_Z0 + ESW_DOOR_Z1) * 0.5f;

            // Plataforma
            CreateBox(parent, "Landing_Platform",
                new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, y - ESW_PLAT_T * 0.5f, zC),
                new Vector3(ESW_WIDTH, ESW_PLAT_T, ESW_DOOR_Z1 - ESW_DOOR_Z0),
                matRed, layer);

            // Grating (slats en la superficie)
            int slats = 14;
            for (int i = 0; i < slats; i++)
            {
                float sx = ESW_WALL_X + 0.1f + i * (ESW_WIDTH - 0.2f) / (slats - 1);
                CreateBox(parent, $"Grating_{i}",
                    new Vector3(sx, y + 0.005f, zC),
                    new Vector3(0.06f, 0.01f, ESW_DOOR_Z1 - ESW_DOOR_Z0 - 0.1f),
                    matDark, layer);
            }

            // Baranda este
            CreateBox(parent, "Rail_East_Top",
                new Vector3(ESW_OUTER_X - ESW_RAIL_T * 0.5f, y + ESW_RAIL_H, zC),
                new Vector3(ESW_RAIL_T, ESW_RAIL_T, ESW_DOOR_Z1 - ESW_DOOR_Z0), matRed, layer);
            CreateBox(parent, "Rail_East_Mid",
                new Vector3(ESW_OUTER_X - ESW_RAIL_T * 0.5f, y + ESW_RAIL_H * 0.5f, zC),
                new Vector3(ESW_RAIL_T, ESW_RAIL_T, ESW_DOOR_Z1 - ESW_DOOR_Z0), matRed, layer);
            for (int i = 0; i < 4; i++)
            {
                float pz = ESW_DOOR_Z0 + 0.1f + i * (ESW_DOOR_Z1 - ESW_DOOR_Z0 - 0.2f) / 3f;
                CreateBox(parent, $"Rail_East_Post{i}",
                    new Vector3(ESW_OUTER_X - ESW_RAIL_T * 0.5f, y + ESW_RAIL_H * 0.5f, pz),
                    new Vector3(ESW_RAIL_T, ESW_RAIL_H, ESW_RAIL_T), matRed, layer);
            }

            // Baranda sur
            CreateBox(parent, "Rail_South_Top",
                new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, y + ESW_RAIL_H, ESW_DOOR_Z0 + ESW_RAIL_T * 0.5f),
                new Vector3(ESW_WIDTH, ESW_RAIL_T, ESW_RAIL_T), matRed, layer);
            CreateBox(parent, "Rail_South_Mid",
                new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, y + ESW_RAIL_H * 0.5f, ESW_DOOR_Z0 + ESW_RAIL_T * 0.5f),
                new Vector3(ESW_WIDTH, ESW_RAIL_T, ESW_RAIL_T), matRed, layer);
            for (int i = 0; i < 3; i++)
            {
                float px = ESW_WALL_X + 0.1f + i * (ESW_WIDTH - 0.2f) / 2f;
                CreateBox(parent, $"Rail_South_Post{i}",
                    new Vector3(px, y + ESW_RAIL_H * 0.5f, ESW_DOOR_Z0 + ESW_RAIL_T * 0.5f),
                    new Vector3(ESW_RAIL_T, ESW_RAIL_H, ESW_RAIL_T), matRed, layer);
            }

            // Umbral (paso al pasillo)
            CreateBox(parent, "Door_Threshold",
                new Vector3(ESW_WALL_X - 0.05f, y + 0.05f, zC),
                new Vector3(0.1f, 0.1f, 2f), matDark, layer);
        }

        // ============================================================
        //  U-shape flight de piso N a N+1
        // ============================================================
        static void BuildEmergencyFlight(Transform parent, int floor, Material matRed, int layer)
        {
            float y0    = GameConstants.FloorY(floor);
            float yHalf = y0 + 1.8f;
            float y1    = y0 + GameConstants.FloorHeight;

            // Flight A: sube de Z=11.5 a Z=14 (Y y0 -> yHalf), lado izquierdo (X 65-66.1)
            Vector3 aBot = new Vector3(ESW_WALL_X + ESW_FLIGHT_W * 0.5f, y0,    ESW_DOOR_Z1);
            Vector3 aTop = new Vector3(ESW_WALL_X + ESW_FLIGHT_W * 0.5f, yHalf, ESW_MIDZ_0);
            CreateRampFlight(parent, aBot, aTop, ESW_FLIGHT_W, matRed, layer, "FlightA");

            // Mid landing
            CreateBox(parent, "Mid_Landing",
                new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, yHalf - ESW_PLAT_T * 0.5f,
                            (ESW_MIDZ_0 + ESW_MIDZ_1) * 0.5f),
                new Vector3(ESW_WIDTH, ESW_PLAT_T, ESW_MIDZ_1 - ESW_MIDZ_0),
                matRed, layer);

            // Flight B: sube de Z=14 a Z=11.5 (Y yHalf -> y1), lado derecho (X 66.3-67.4)
            Vector3 bBot = new Vector3(ESW_OUTER_X - ESW_FLIGHT_W * 0.5f, yHalf, ESW_MIDZ_0);
            Vector3 bTop = new Vector3(ESW_OUTER_X - ESW_FLIGHT_W * 0.5f, y1,    ESW_DOOR_Z1);
            CreateRampFlight(parent, bBot, bTop, ESW_FLIGHT_W, matRed, layer, "FlightB");

            // Baranda oeste del flight A (sloped)
            CreateSlopedRail(parent, aBot, aTop, -ESW_FLIGHT_W * 0.5f, matRed, layer, "RailA_W");
            // Baranda este del flight B (sloped)
            CreateSlopedRail(parent, bBot, bTop, +ESW_FLIGHT_W * 0.5f, matRed, layer, "RailB_E");

            // Baranda norte del mid landing
            CreateBox(parent, "Rail_Mid_North_Top",
                new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, yHalf + ESW_RAIL_H, ESW_MIDZ_1 - ESW_RAIL_T * 0.5f),
                new Vector3(ESW_WIDTH, ESW_RAIL_T, ESW_RAIL_T), matRed, layer);
            CreateBox(parent, "Rail_Mid_North_Mid",
                new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, yHalf + ESW_RAIL_H * 0.5f, ESW_MIDZ_1 - ESW_RAIL_T * 0.5f),
                new Vector3(ESW_WIDTH, ESW_RAIL_T, ESW_RAIL_T), matRed, layer);
            for (int i = 0; i < 3; i++)
            {
                float px = ESW_WALL_X + 0.1f + i * (ESW_WIDTH - 0.2f) / 2f;
                CreateBox(parent, $"Rail_Mid_North_Post{i}",
                    new Vector3(px, yHalf + ESW_RAIL_H * 0.5f, ESW_MIDZ_1 - ESW_RAIL_T * 0.5f),
                    new Vector3(ESW_RAIL_T, ESW_RAIL_H, ESW_RAIL_T), matRed, layer);
            }
        }

        // ============================================================
        //  Escalerilla vertical P1 -> suelo
        // ============================================================
static void BuildEmergencyGroundDescent(Transform parent, Material matRed, int layer)
{
    float yP1    = GameConstants.FloorY(1);   // 3.6
    float yMid   = yP1 - 1.8f;                // 1.8
    float yFloor = -0.05f;

    // Flight A: desde P1 (Z=8.5) hacia el SUR (Z=5.5), bajando 1.8m
    Vector3 aTop = new Vector3(ESW_WALL_X  + ESW_FLIGHT_W * 0.5f, yP1,  ESW_DOOR_Z0);
    Vector3 aBot = new Vector3(ESW_WALL_X  + ESW_FLIGHT_W * 0.5f, yMid, ESW_DOOR_Z0 - 3f);
    CreateRampFlight(parent, aBot, aTop, ESW_FLIGHT_W, matRed, layer, "GroundFlightA");

    // Mid landing
    CreateBox(parent, "Ground_Mid_Landing",
        new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, yMid - ESW_PLAT_T * 0.5f, ESW_DOOR_Z0 - 3.75f),
        new Vector3(ESW_WIDTH, ESW_PLAT_T, 1.5f), matRed, layer);

    // Flight B: del mid landing (Z=5.5) hacia el NORTE (Z=8.5), bajando otros 1.8m
    Vector3 bTop = new Vector3(ESW_OUTER_X - ESW_FLIGHT_W * 0.5f, yMid,   ESW_DOOR_Z0 - 3f);
    Vector3 bBot = new Vector3(ESW_OUTER_X - ESW_FLIGHT_W * 0.5f, yFloor, ESW_DOOR_Z0);
    CreateRampFlight(parent, bBot, bTop, ESW_FLIGHT_W, matRed, layer, "GroundFlightB");

    // Plataforma de salida al patio
    CreateBox(parent, "Ground_Bottom_Platform",
        new Vector3(66.2f, -0.02f, ESW_DOOR_Z0 + 1f),
        new Vector3(2.4f, 0.06f, 2f), matRed, layer);

    // Barandas
    CreateSlopedRail(parent, aTop, aBot, -ESW_FLIGHT_W * 0.5f, matRed, layer, "Rail_GA_W");
    CreateSlopedRail(parent, bTop, bBot, +ESW_FLIGHT_W * 0.5f, matRed, layer, "Rail_GB_E");
    CreateBox(parent, "Rail_GL_Top",
        new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, yMid + ESW_RAIL_H, ESW_DOOR_Z0 - 4.5f),
        new Vector3(ESW_WIDTH, ESW_RAIL_T, ESW_RAIL_T), matRed, layer);
    CreateBox(parent, "Rail_GL_Mid",
        new Vector3((ESW_WALL_X + ESW_OUTER_X) * 0.5f, yMid + ESW_RAIL_H * 0.5f, ESW_DOOR_Z0 - 4.5f),
        new Vector3(ESW_WIDTH, ESW_RAIL_T, ESW_RAIL_T), matRed, layer);
}

        // ============================================================
        //  Helpers
        // ============================================================
        static void CreateRampFlight(Transform parent, Vector3 bottom, Vector3 top, float width,
                                     Material mat, int layer, string name)
        {
            Vector3 delta = top - bottom;
            float len = delta.magnitude;
            if (len < 0.01f) return;
            Vector3 center = (bottom + top) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(width, ESW_PLAT_T, len);
            ApplyMaterial(go, mat);
            ApplyLayerAndStatic(go, layer);
        }

        static void CreateSlopedRail(Transform parent, Vector3 bottom, Vector3 top, float sideOffset,
                                     Material mat, int layer, string name)
        {
            Vector3 delta = top - bottom;
            float len = delta.magnitude;
            if (len < 0.01f) return;
            Vector3 perp = Vector3.Cross(delta.normalized, Vector3.up).normalized;
            Vector3 offset = perp * sideOffset;
            Vector3 center = (bottom + top) * 0.5f + offset + Vector3.up * ESW_RAIL_H;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(ESW_RAIL_T, ESW_RAIL_T, len);
            ApplyMaterial(go, mat);
            ApplyLayerAndStatic(go, layer);
        }
    }
}