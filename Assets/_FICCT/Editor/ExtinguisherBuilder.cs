using UnityEngine;
using UnityEditor;
using FICCT.Core;
using FICCT.Fire;
using FICCT.Player;

namespace FICCT.EditorTools
{
    public static class ExtinguisherBuilder
    {
        // ASUNCION: pared norte del pasillo (Z=11.75). X evita los huecos de puertas de aulas (28/36/44/52 ±0.6).
        // (piso, x, z, nombre)
        static readonly (int floor, float x, float z, string name)[] Spots =
        {
            (0, 26f, 11.5f, "PB_Hall"),
            (1, 30f, 11.5f, "P1_Pasillo"),
            (2, 25.5f, 11.5f, "P2_Nucleo"),
            (3, 30f, 11.5f, "P3_Pasillo"),
        };

        [MenuItem("Tools/FICCT/Create Extinguishers (T5.3)")]
        public static void CreateExtinguishers()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            // ---------- Componente en el Player ----------
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            if (player == null)
            {
                Debug.LogError("No hay Player. Usa Tools > FICCT > Create Player primero.");
                return;
            }

            var ext = player.GetComponent<Extinguisher>();
            if (ext == null) ext = Undo.AddComponent<Extinguisher>(player.gameObject);

            var foamMat = FxAssetUtil.GetOrCreateParticleMaterial("FICCT_Foam", additive: false);
            FxAssetUtil.SetRef(ext, "foamMaterial", foamMat);
            FxAssetUtil.SetRef(ext, "viewCamera", player.GetComponentInChildren<Camera>(true));

            // ---------- Extintores en las paredes ----------
            var gameplay = FxAssetUtil.GetOrCreateRoot("--- GAMEPLAY ---");
            var root = FxAssetUtil.RecreateChild(gameplay.transform, "Extinguishers");
            int interactable = FxAssetUtil.LayerOrDefault("Interactable");

            var red = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.8f, 0.05f, 0.05f) };
            red.SetColor("_BaseColor", new Color(0.8f, 0.05f, 0.05f));
            var dark = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.1f, 0.1f, 0.1f) };
            dark.SetColor("_BaseColor", new Color(0.1f, 0.1f, 0.1f));

            foreach (var s in Spots)
            {
                var go = new GameObject($"Extinguisher_{s.name}");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(s.x, GameConstants.FloorY(s.floor) + 1f, s.z);
                go.layer = interactable;

                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(0.45f, 0.8f, 0.45f);

                CreatePart(go.transform, PrimitiveType.Cylinder, "Body", new Vector3(0f, 0f, 0f),
                           new Vector3(0.16f, 0.28f, 0.16f), red, interactable);
                CreatePart(go.transform, PrimitiveType.Cube, "Valve", new Vector3(0f, 0.32f, 0f),
                           new Vector3(0.06f, 0.08f, 0.14f), dark, interactable);

                go.AddComponent<ExtinguisherPickup>();
            }

            Selection.activeGameObject = root.gameObject;
            Debug.Log($"{Spots.Length} extintores creados y componente Extinguisher agregado al Player.");
        }

        static void CreatePart(Transform parent, PrimitiveType type, string name, Vector3 localPos,
                               Vector3 scale, Material mat, int layer)
        {
            var p = GameObject.CreatePrimitive(type);
            p.name = name;
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = localPos;
            p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = mat;
            p.layer = layer;
        }
    }
}