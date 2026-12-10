namespace FICCT.Core
{
    // Resultado que consume la pantalla de T6.3.
    public struct EvacResult
    {
        public float time;
        public int saved;
        public int totalToSave;
        public int missionsDone;
        public int missionsTotal;
        public bool success;
        public string reason;
    }
}