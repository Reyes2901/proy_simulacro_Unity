using UnityEngine;

namespace FICCT.NPC
{
    public enum RoutineType { Walker, Pacer, Stationary }

    [CreateAssetMenu(fileName = "NpcProfile", menuName = "FICCT/NpcProfile")]
    public class NpcProfile : ScriptableObject
    {
        [Header("Identidad")]
        public string displayName = "NPC";

        [Header("Velocidad")]
        public float speedMin = 1.6f;
        public float speedMax = 3.8f;

        [Header("Reaccion a la alarma")]
        public float reactionDelayMin = 0f;
        public float reactionDelayMax = 4f;

        [Header("Rutina pre-alarma")]
        public RoutineType routineType = RoutineType.Walker;

        [Header("Variedad de ruta (T3.4 usara esto)")]
        [Range(0f, 1f)] public float panicWanderChance = 0.2f;

        [Header("Estados iniciales")]
        public bool startsDisoriented = false;
        public bool startsTrapped = false;

        public float RollSpeed() => Random.Range(speedMin, speedMax);
        public float RollReactionDelay() => Random.Range(reactionDelayMin, reactionDelayMax);
    }
}