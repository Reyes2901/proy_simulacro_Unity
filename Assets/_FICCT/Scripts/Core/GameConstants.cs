namespace FICCT.Core
{
    // Medidas y valores compartidos del edificio y del jugador.
    public static class GameConstants
    {
        public const float FloorHeight = 3.6f;
        public const float SlabThickness = 0.3f;
        public const float WallHeight = 3.3f;
        public const float WallThickness = 0.25f;
        public const float BuildingLength = 65f;
        public const float BuildingWidth = 20f;
        public const float CorridorWidth = 3.5f;
        public const float DoorWidth = 1.2f;
        public const float DoorHeight = 2.2f;

        public const float PlayerWalkSpeed = 3.5f;
        public const float PlayerCrouchSpeed = 1.8f;
        public const float PlayerEyeHeightStand = 1.7f;
        public const float PlayerEyeHeightCrouch = 1.0f;

        // Y del piso (0 = PB, 1 = P1, ... 4 = P4).
        public static float FloorY(int floor) => floor * FloorHeight;
    }
}