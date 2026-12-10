using UnityEngine;
using UnityEditor;
using FICCT.Player;

namespace FICCT.EditorTools
{
    public static class PlayerBuilder
    {
        [MenuItem("Tools/FICCT/Create Player")]
        public static void CreatePlayer()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0)
            {
                Debug.LogError("Layer 'Player' no existe. Crealo en Project Settings > Tags and Layers (slot 9).");
                return;
            }

            var existing = Object.FindFirstObjectByType<FirstPersonController>();
            if (existing != null)
            {
                Debug.LogWarning($"Ya existe un Player ('{existing.gameObject.name}'). Borralo primero si quieres recrearlo.");
                Selection.activeGameObject = existing.gameObject;
                return;
            }

            var root = new GameObject("Player");
            root.tag = "Player";
            root.layer = playerLayer;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 45f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var camGO = new GameObject("CameraRoot");
            camGO.transform.SetParent(root.transform, false);
            camGO.transform.localPosition = new Vector3(0f, 1.7f, 0f);

            var cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            camGO.AddComponent<AudioListener>();
            camGO.tag = "MainCamera";

            var fpc = root.AddComponent<FirstPersonController>();
            var so = new SerializedObject(fpc);
            so.FindProperty("cameraRoot").objectReferenceValue = camGO.transform;
            so.ApplyModifiedProperties();

            root.AddComponent<PlayerHealth>();
            // Spawn SOBRE la plaza de entrada (que ahora existe en Patio.cs), mirando al edificio
            root.transform.position = new Vector3(-2f, 0.1f, 6.5f);
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            Selection.activeGameObject = root;
            Debug.Log("Player creado en (-2, 0.1, 6.5) — frente a la entrada principal de PB.");

            
        }
    }
}