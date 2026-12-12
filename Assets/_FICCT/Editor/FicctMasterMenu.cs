using UnityEngine;
using UnityEditor;
using FICCT.Building.EditorTools;   // <-- acceso a BuildingBuilder
using FICCT.NPC;

namespace FICCT.EditorTools
{
    public static class FicctMasterMenu
    {
        // ============================================================
        //  FULL SETUP — hace TODO en orden
        // ============================================================
        [MenuItem("Tools/FICCT/▶ Full Setup (everything in order)", priority = 0)]
        public static void FullSetup()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode."); return; }

            Debug.Log("====== FICCT Full Setup ======");
            BuildingBuilder.CleanAllMenu();
            BuildingBuilder.BuildBuildingMenu();
            NavMeshSetup.BuildNavMeshMenu();
            NpcProfilesBuilder.CreateNpcProfiles();
            NpcBuilder.CreateNpcSystem();
            PlayerBuilder.CreatePlayer();
            GameFlowBuilder.CreateGameFlow();
            FireBuilder.CreateFireSystem();
            SmokeBuilder.CreateSmokeSystem();
            ExtinguisherBuilder.CreateExtinguishers();
            MissionsBuilder.CreateMissions();
            ResultsBuilder.CreateResultsScreen();
            HudBuilder.CreateHud();
            BlockedRouteBuilder.CreateBlockedRoute();
            ExitSignBuilder.PlaceExitSigns();
            EmergencyLightingBuilder.CreateEmergencyLighting();
            Debug.Log("====== Full Setup COMPLETO. Guarda la escena (Ctrl+S) y Play ======");
        }

        // ============================================================
        //  EDIFICIO
        // ============================================================
        [MenuItem("Tools/FICCT/1. Edificio/① Clean All", priority = 100)]
        public static void EdificioClean() => BuildingBuilder.CleanAllMenu();

        [MenuItem("Tools/FICCT/1. Edificio/② Build Building (+ escalera exterior)", priority = 101)]
        public static void EdificioBuild() => BuildingBuilder.BuildBuildingMenu();

        [MenuItem("Tools/FICCT/1. Edificio/③ Build NavMesh", priority = 102)]
        public static void EdificioNavMesh() => NavMeshSetup.BuildNavMeshMenu();

        [MenuItem("Tools/FICCT/1. Edificio/④ Diagnose NavMesh", priority = 103)]
        public static void EdificioDiag() => NavMeshDoctor.DiagnoseMenu();

        [MenuItem("Tools/FICCT/1. Edificio/⑤ Fix NavMesh", priority = 104)]
        public static void EdificioFix() => NavMeshDoctor.FixMenu();

        // ============================================================
        //  NPCs
        // ============================================================
        [MenuItem("Tools/FICCT/2. NPCs/① Create Npc Profiles", priority = 200)]
        public static void NpcsProfiles() => NpcProfilesBuilder.CreateNpcProfiles();

        [MenuItem("Tools/FICCT/2. NPCs/② Create Npc System", priority = 201)]
        public static void NpcsCreate() => NpcBuilder.CreateNpcSystem();

        // ============================================================
        //  PLAYER
        // ============================================================
        [MenuItem("Tools/FICCT/3. Player/① Create Player", priority = 300)]
        public static void PlayerCreate() => PlayerBuilder.CreatePlayer();

        // ============================================================
        //  MECÁNICAS
        // ============================================================
        [MenuItem("Tools/FICCT/4. Mecanicas/① Create Game Flow", priority = 400)]
        public static void MecGameFlow() => GameFlowBuilder.CreateGameFlow();

        [MenuItem("Tools/FICCT/4. Mecanicas/② Create Fire System", priority = 401)]
        public static void MecFire() => FireBuilder.CreateFireSystem();

        [MenuItem("Tools/FICCT/4. Mecanicas/③ Create Smoke System", priority = 402)]
        public static void MecSmoke() => SmokeBuilder.CreateSmokeSystem();

        [MenuItem("Tools/FICCT/4. Mecanicas/④ Create Extinguishers", priority = 403)]
        public static void MecExtinguisher() => ExtinguisherBuilder.CreateExtinguishers();

        [MenuItem("Tools/FICCT/4. Mecanicas/⑤ Create Missions", priority = 404)]
        public static void MecMissions() => MissionsBuilder.CreateMissions();

        [MenuItem("Tools/FICCT/4. Mecanicas/⑥ Create Blocked Route", priority = 405)]
        public static void MecBlocked() => BlockedRouteBuilder.CreateBlockedRoute();

        [MenuItem("Tools/FICCT/4. Mecanicas/⑦ Create Results Screen", priority = 406)]
        public static void MecResults() => ResultsBuilder.CreateResultsScreen();

        // ============================================================
        //  LUCES Y SEÑALES
        // ============================================================
        [MenuItem("Tools/FICCT/5. Luces/① Place Exit Signs", priority = 500)]
        public static void LucesSigns() => ExitSignBuilder.PlaceExitSigns();

        [MenuItem("Tools/FICCT/5. Luces/② Create Emergency Lighting", priority = 501)]
        public static void LucesEmergency() => EmergencyLightingBuilder.CreateEmergencyLighting();

        // ============================================================
        //  HUD
        // ============================================================
        [MenuItem("Tools/FICCT/6. HUD/① Create HUD", priority = 600)]
        public static void HudCreate() => HudBuilder.CreateHud();
    }
}