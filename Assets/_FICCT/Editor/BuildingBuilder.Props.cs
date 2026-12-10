using UnityEngine;
using FICCT.Core;

namespace FICCT.Building.EditorTools
{
    public static partial class BuildingBuilder
    {
        static void BuildProps(Transform floorRoot, int floor, int layer)
        {
            var propsRoot  = new GameObject("Props");
            propsRoot.transform.SetParent(floorRoot, false);
            var lightsRoot = new GameObject("NormalLights");
            lightsRoot.transform.SetParent(floorRoot, false);

            Material matMadera = GetOrCreateMaterial("FICCT_Madera",    new Color(0.55f, 0.35f, 0.20f), 0.20f, false);
            Material matPC     = GetOrCreateMaterial("FICCT_PC",        new Color(0.20f, 0.20f, 0.25f), 0.50f, false);
            Material matSign   = GetOrCreateMaterial("FICCT_SignVerde", new Color(0.10f, 0.75f, 0.35f), 0.30f, false);

            float y0 = GameConstants.FloorY(floor);

            if (floor == 0)      BuildPBProps     (propsRoot.transform, lightsRoot.transform, y0, matMadera, matPC, matSign, layer);
            else if (floor == 4) BuildP4Props     (propsRoot.transform, lightsRoot.transform, y0, matMadera, matPC, matSign, layer);
            else                 BuildGenericProps(propsRoot.transform, lightsRoot.transform, floor, y0, matMadera, matPC, matSign, layer);
        }

        // ============================================================
        //  PB
        // ============================================================
        static void BuildPBProps(Transform props, Transform lights, float y0,
                                 Material matMadera, Material matPC, Material matSign, int layer)
        {
            // Estanterías en biblioteca (4×3)
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 3; j++)
                    CreateBox(props, $"Estante_{i}_{j}",
                        new Vector3(36f + i * 5f, y0 + 1.25f, 6f + j * 4.5f),
                        new Vector3(0.6f, 2.5f, 2.5f), matMadera, layer);

            // Escritorios en oficinas
            foreach (var x in new[] { 4f, 12f })
                CreateBox(props, $"Escritorio_PB_{x}", new Vector3(x, y0 + 0.4f, 15f),
                    new Vector3(1.5f, 0.75f, 0.7f), matMadera, layer);
            CreateBox(props, "Escritorio_PB_Peq", new Vector3(28f, y0 + 0.4f, 15f),
                new Vector3(1.5f, 0.75f, 0.7f), matMadera, layer);
            CreateBox(props, "Escritorio_PB_E1",  new Vector3(58f, y0 + 0.4f, 12f),
                new Vector3(1.5f, 0.75f, 0.7f), matMadera, layer);
            CreateBox(props, "Escritorio_PB_E2",  new Vector3(63f, y0 + 0.4f, 12f),
                new Vector3(1.5f, 0.75f, 0.7f), matMadera, layer);

            // Luces
            CreateLight(lights, new Vector3(8f,  y0 + 3f, 15f), 8f);
            CreateLight(lights, new Vector3(28f, y0 + 3f, 15f), 8f);
            CreateLight(lights, new Vector3(44f, y0 + 3f, 11f), 10f);
            CreateLight(lights, new Vector3(58f, y0 + 3f, 11f), 8f);
            CreateLight(lights, new Vector3(63f, y0 + 3f, 11f), 8f);

            // Carteles
            CreateSign(props, "BIBLIOTECA", new Vector3(44f,  y0 + 2.6f, 3.35f), matSign, layer);
            CreateSign(props, "OFICINA",    new Vector3(4f,   y0 + 2.6f, 10.35f), matSign, layer);
            CreateSign(props, "OFICINA",    new Vector3(12f,  y0 + 2.6f, 10.35f), matSign, layer);
            CreateSign(props, "VENTANILLA", new Vector3(28f,  y0 + 2.6f, 10.35f), matSign, layer);
            CreateSign(props, "OFICINA",    new Vector3(58f,  y0 + 2.6f, 3.35f), matSign, layer);
            CreateSign(props, "OFICINA",    new Vector3(63f,  y0 + 2.6f, 3.35f), matSign, layer);
            CreateSign(props, "ENTRADA",    new Vector3(0.4f, y0 + 2.6f, 6.5f),  matSign, layer);
        }

        // ============================================================
        //  P1, P2, P3
        // ============================================================
        static void BuildGenericProps(Transform props, Transform lights, int floor, float y0,
                                      Material matMadera, Material matPC, Material matSign, int layer)
        {
            bool benchArea = (floor == 1 || floor == 2);
            int  norteAulas = benchArea ? 3 : 4;

            // Pupitres sur (4 aulas × 3×3)
            for (int a = 0; a < 4; a++)
            {
                float xa = 24f + a * 8f;
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                        CreateBox(props, $"Pupitre_S_{a}_{i}_{j}",
                            new Vector3(xa + 1.5f + i * 1.8f, y0 + 0.4f, 2f + j * 2f),
                            new Vector3(1.2f, 0.75f, 0.6f), matMadera, layer);
            }
            // Pupitres norte (3 o 4 aulas)
            for (int a = 0; a < norteAulas; a++)
            {
                float xa = 24f + a * 8f;
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                        CreateBox(props, $"Pupitre_N_{a}_{i}_{j}",
                            new Vector3(xa + 1.5f + i * 1.8f, y0 + 0.4f, 13f + j * 2f),
                            new Vector3(1.2f, 0.75f, 0.6f), matMadera, layer);
            }

            // Escritorios
            if (floor == 1)
            {
                CreateBox(props, "Escritorio_P1_S", new Vector3(12f, y0 + 0.4f, 4f),
                    new Vector3(1.5f, 0.75f, 0.7f), matMadera, layer);
                CreateBox(props, "Escritorio_P1_N", new Vector3(12f, y0 + 0.4f, 16f),
                    new Vector3(1.5f, 0.75f, 0.7f), matMadera, layer);
            }
            else
            {
                foreach (var x in new[] { 4f, 12f })
                {
                    CreateBox(props, $"Escritorio_{floor}_S{x}", new Vector3(x, y0 + 0.4f, 15f),
                        new Vector3(1.5f, 0.75f, 0.7f), matMadera, layer);
                    CreateBox(props, $"Escritorio_{floor}_N{x}", new Vector3(x, y0 + 0.4f, 5f),
                        new Vector3(1.5f, 0.75f, 0.7f), matMadera, layer);
                }
            }

            // Luces
            for (int a = 0; a < 4; a++)
            {
                float xa = 24f + a * 8f + 4f;
                CreateLight(lights, new Vector3(xa, y0 + 3f, 4f),  6f);
                if (a < norteAulas)
                    CreateLight(lights, new Vector3(xa, y0 + 3f, 16f), 6f);
            }
            if (floor == 1)
            {
                CreateLight(lights, new Vector3(12f, y0 + 3f, 4f),  5f);
                CreateLight(lights, new Vector3(12f, y0 + 3f, 16f), 5f);
            }
            else
            {
                foreach (var x in new[] { 4f, 12f })
                {
                    CreateLight(lights, new Vector3(x, y0 + 3f, 15f), 5f);
                    CreateLight(lights, new Vector3(x, y0 + 3f, 5f),  5f);
                }
            }
            for (float x = 4f; x < 65f; x += 8f)
                CreateLight(lights, new Vector3(x, y0 + 3f, 10f), 4f);

            // Carteles
            for (int a = 0; a < 4; a++)
            {
                float xa = 24f + a * 8f + 4f;
                CreateSign(props, $"AULA {(a + 1)}", new Vector3(xa, y0 + 2.6f, 8.10f),  matSign, layer);
                if (a < norteAulas)
                    CreateSign(props, $"AULA {(a + 1)}", new Vector3(xa, y0 + 2.6f, 11.90f), matSign, layer);
            }
            if (floor == 1)
            {
                CreateSign(props, "OFICINA", new Vector3(12f, y0 + 2.6f, 8.10f),  matSign, layer);
                CreateSign(props, "OFICINA", new Vector3(12f, y0 + 2.6f, 11.90f), matSign, layer);
                CreateSign(props, "BALCON",  new Vector3(8f,  y0 + 2.6f, 10f),    matSign, layer);
            }
            else
            {
                foreach (var x in new[] { 4f, 12f })
                {
                    CreateSign(props, "OFICINA", new Vector3(x, y0 + 2.6f, 8.10f),  matSign, layer);
                    CreateSign(props, "OFICINA", new Vector3(x, y0 + 2.6f, 11.90f), matSign, layer);
                }
            }
            CreateSign(props, "BANO M", new Vector3(58.25f, y0 + 2.6f, 8.10f),  matSign, layer);
            CreateSign(props, "BANO F", new Vector3(62.75f, y0 + 2.6f, 8.10f),  matSign, layer);
            CreateSign(props, "BANO M", new Vector3(58.25f, y0 + 2.6f, 11.90f), matSign, layer);
            CreateSign(props, "BANO F", new Vector3(62.75f, y0 + 2.6f, 11.90f), matSign, layer);
        }

        // ============================================================
        //  P4
        // ============================================================
        static void BuildP4Props(Transform props, Transform lights, float y0,
                                 Material matMadera, Material matPC, Material matSign, int layer)
        {
            // Gradas aula magna
            for (int f = 0; f < 5; f++)
                for (int c = 0; c < 3; c++)
                    CreateBox(props, $"Grada_{f}_{c}",
                        new Vector3(3f + f * 2f, y0 + 0.25f, 4f + c * 4f),
                        new Vector3(1.5f, 0.5f, 2.5f), matMadera, layer);

            // 4 labs × 3×3 PCs (sur + norte)
            for (int a = 0; a < 4; a++)
            {
                float xa = 24f + a * 8f;
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        CreateBox(props, $"PC_S_{a}_{i}_{j}",
                            new Vector3(xa + 1.5f + i * 1.8f, y0 + 0.5f, 2f + j * 2f),
                            new Vector3(0.8f, 0.4f, 0.6f), matPC, layer);
                        CreateBox(props, $"PC_N_{a}_{i}_{j}",
                            new Vector3(xa + 1.5f + i * 1.8f, y0 + 0.5f, 13f + j * 2f),
                            new Vector3(0.8f, 0.4f, 0.6f), matPC, layer);
                    }
            }

            // Luces
            CreateLight(lights, new Vector3(8f, y0 + 3f, 10f), 10f);
            for (int a = 0; a < 4; a++)
            {
                float xa = 24f + a * 8f + 4f;
                CreateLight(lights, new Vector3(xa, y0 + 3f, 4f),  6f);
                CreateLight(lights, new Vector3(xa, y0 + 3f, 16f), 6f);
            }
            for (float x = 4f; x < 65f; x += 8f)
                CreateLight(lights, new Vector3(x, y0 + 3f, 10f), 4f);

            // Carteles
            CreateSign(props, "AULA MAGNA", new Vector3(8f, y0 + 2.6f, 10f), matSign, layer);
            for (int a = 0; a < 4; a++)
            {
                float xa = 24f + a * 8f + 4f;
                CreateSign(props, $"LAB {(a + 1)}", new Vector3(xa, y0 + 2.6f, 8.10f),  matSign, layer);
                CreateSign(props, $"LAB {(a + 1)}", new Vector3(xa, y0 + 2.6f, 11.90f), matSign, layer);
            }
            CreateSign(props, "BANO M", new Vector3(58.25f, y0 + 2.6f, 8.10f),  matSign, layer);
            CreateSign(props, "BANO F", new Vector3(62.75f, y0 + 2.6f, 8.10f),  matSign, layer);
            CreateSign(props, "BANO M", new Vector3(58.25f, y0 + 2.6f, 11.90f), matSign, layer);
            CreateSign(props, "BANO F", new Vector3(62.75f, y0 + 2.6f, 11.90f), matSign, layer);
        }

        // ============================================================
        //  Helpers
        // ============================================================
        static Light CreateLight(Transform parent, Vector3 position, float range)
        {
            var go = new GameObject($"Luz_{parent.childCount}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = 1.2f;
            light.color = new Color(1f, 0.97f, 0.90f);
            light.shadows = LightShadows.None;

            try { go.tag = "NormalLight"; } catch { /* tag no existe */ }
            return light;
        }

        static void CreateSign(Transform parent, string text, Vector3 position, Material matSign, int layer)
        {
            var root = new GameObject($"Cartel_{text.Replace(' ', '_')}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.layer = layer;

            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.transform.SetParent(root.transform, false);
            panel.transform.localPosition = Vector3.zero;
            panel.transform.localScale = new Vector3(1.8f, 0.5f, 0.08f);
            panel.GetComponent<Renderer>().sharedMaterial = matSign;
            var col = panel.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            var textGo = new GameObject("Texto");
            textGo.transform.SetParent(root.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, -0.06f);
            textGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var tmp = textGo.AddComponent<TMPro.TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 0.3f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(1.7f, 0.45f);
        }
    }
}