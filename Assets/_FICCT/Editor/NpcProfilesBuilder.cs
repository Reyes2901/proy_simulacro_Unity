using UnityEngine;
using UnityEditor;
using FICCT.NPC;

namespace FICCT.EditorTools
{
    public static class NpcProfilesBuilder
    {
        const string Folder = "Assets/_FICCT/Resources/NpcProfiles";

        [MenuItem("Tools/FICCT/Create Npc Profiles")]
        public static void CreateNpcProfiles()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_FICCT/Resources"))
                AssetDatabase.CreateFolder("Assets/_FICCT", "Resources");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_FICCT/Resources", "NpcProfiles");

            CreateIfMissing("Calmado", new NpcProfileData
            {
                displayName = "Calmado",
                speedMin = 1.6f, speedMax = 2.2f,
                reactionDelayMin = 2f, reactionDelayMax = 6f,
                routineType = RoutineType.Walker
            });
            CreateIfMissing("Apresurado", new NpcProfileData
            {
                displayName = "Apresurado",
                speedMin = 3.0f, speedMax = 3.8f,
                reactionDelayMin = 0f, reactionDelayMax = 1f,
                routineType = RoutineType.Walker
            });
            CreateIfMissing("Indeciso", new NpcProfileData
            {
                displayName = "Indeciso",
                speedMin = 2.0f, speedMax = 2.8f,
                reactionDelayMin = 1f, reactionDelayMax = 3f,
                routineType = RoutineType.Pacer,
                panicWanderChance = 0.3f
            });
            CreateIfMissing("Estudiante", new NpcProfileData
            {
                displayName = "Estudiante",
                speedMin = 2.0f, speedMax = 2.5f,
                reactionDelayMin = 2f, reactionDelayMax = 4f,
                routineType = RoutineType.Stationary
            });
            CreateIfMissing("Desorientado", new NpcProfileData
            {
                displayName = "Desorientado",
                speedMin = 1.8f, speedMax = 2.2f,
                reactionDelayMin = 0f, reactionDelayMax = 2f,
                routineType = RoutineType.Walker,
                startsDisoriented = true
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("5 perfiles creados en " + Folder);
        }

        struct NpcProfileData
        {
            public string displayName;
            public float speedMin, speedMax;
            public float reactionDelayMin, reactionDelayMax;
            public RoutineType routineType;
            public float panicWanderChance;
            public bool startsDisoriented;
        }

        static void CreateIfMissing(string name, NpcProfileData d)
        {
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<NpcProfile>(path);
            if (existing != null) return;

            var profile = ScriptableObject.CreateInstance<NpcProfile>();
            profile.displayName = d.displayName;
            profile.speedMin = d.speedMin;
            profile.speedMax = d.speedMax;
            profile.reactionDelayMin = d.reactionDelayMin;
            profile.reactionDelayMax = d.reactionDelayMax;
            profile.routineType = d.routineType;
            profile.panicWanderChance = d.panicWanderChance;
            profile.startsDisoriented = d.startsDisoriented;

            AssetDatabase.CreateAsset(profile, path);
        }
    }
}