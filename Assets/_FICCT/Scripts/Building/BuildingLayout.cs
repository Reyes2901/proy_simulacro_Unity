using UnityEngine;

namespace FICCT.Building
{
    // Zonas y helpers de medidas del edificio FICCT (eje X = oeste->este, Z = sur->norte).
    // Consumido por BuildingBuilder (T1.1) y por las tareas de aulas/escaleras/planta baja.
    public static class BuildingLayout
    {
        // Zonas en X (oeste -> este).
        public const float WestStart   = 0f;
        public const float CoreStart   = 16f;
        public const float ClassStart  = 24f;
        public const float ClassEnd    = 56f;
        public const float EastStart   = 56f;
        public const float Length      = 65f;

        // Zonas en Z (sur -> norte).
        public const float SouthEnd      = 8.25f;
        public const float CorridorStart = 8.25f;
        public const float CorridorEnd   = 11.75f;
        public const float NorthStart    = 11.75f;
        public const float Width         = 20f;

        // Aulas.
        public const float AulaWidth  = 8f;
        public const float AulaLength = 8.25f;

        // Centro en XZ (y = 0).
        public static Vector3 CenterXZ(float x0, float x1, float z0, float z1)
            => new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);

        // Centro en XYZ.
        public static Vector3 Center(float x0, float x1, float z0, float z1, float y0, float y1)
            => new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
    }
}