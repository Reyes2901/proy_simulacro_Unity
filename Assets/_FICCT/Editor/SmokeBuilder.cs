using UnityEngine;
using UnityEditor;
using FICCT.Fire;

namespace FICCT.EditorTools
{
    public static class SmokeBuilder
    {
        const string PrefabPath = "Assets/_FICCT/Prefabs/SmokeZone.prefab";

        [MenuItem("Tools/FICCT/Create Smoke System (T5.2)")]
        public static void CreateSmokeSystem()
        {
            if (Application.isPlaying) { Debug.LogError("Detén Play Mode primero."); return; }

            var prefab = CreateSmokePrefab();
            var gameplay = FxAssetUtil.GetOrCreateRoot("--- GAMEPLAY ---");
            var managers = FxAssetUtil.GetOrCreateRoot("--- MANAGERS ---");
            var uiRoot   = FxAssetUtil.GetOrCreateRoot("--- UI ---");

            FxAssetUtil.RecreateChild(gameplay.transform, "SmokeZones");

            // ---------- Manager ----------
            var old = managers.transform.Find("SmokeManager");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var mgrGO = new GameObject("SmokeManager");
            Undo.RegisterCreatedObjectUndo(mgrGO, "Create SmokeManager");
            mgrGO.transform.SetParent(managers.transform, false);
            var mgr = mgrGO.AddComponent<SmokeManager>();
            FxAssetUtil.SetRef(mgr, "smokeZonePrefab", prefab);
            FxAssetUtil.SetRef(mgr, "spread", Object.FindAnyObjectByType<FireSpreadManager>());
            if (Object.FindAnyObjectByType<FireSpreadManager>() == null)
                Debug.LogWarning("No hay FireSpreadManager: ejecuta primero Tools > FICCT > Create Fire System (T5.1).");

            CreateOverlay(uiRoot.transform);

            Selection.activeGameObject = mgrGO;
            Debug.Log("Smoke System creado: SmokeZone.prefab, SmokeManager y UI_Smoke.");
        }

        static GameObject CreateSmokePrefab()
        {
            FxAssetUtil.EnsureFolder("Assets/_FICCT", "Prefabs");
            var matSmoke = FxAssetUtil.GetOrCreateParticleMaterial("FICCT_Smoke", additive: false);

            var root = new GameObject("SmokeZone");
            root.layer = FxAssetUtil.LayerOrDefault("Smoke");

            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(3f, 3.3f, 3f);
            box.center = new Vector3(0f, 1.65f, 0f);

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var pGO = new GameObject("Particles");
            pGO.transform.SetParent(root.transform, false);
            pGO.transform.localPosition = new Vector3(0f, 2.9f, 0f);
            var ps = pGO.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            FxFactory.ConfigureSmoke(ps, matSmoke);

            var zone = root.AddComponent<SmokeZone>();
            FxAssetUtil.SetRef(zone, "box", box);
            FxAssetUtil.SetRef(zone, "particles", ps);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        static void CreateOverlay(Transform uiRoot)
        {
            var old = uiRoot.Find("UI_Smoke");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var canvasGO = new GameObject("UI_Smoke");
            canvasGO.transform.SetParent(uiRoot, false);
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Smoke UI");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            var imgGO = new GameObject("SmokeVignette");
            imgGO.transform.SetParent(canvasGO.transform, false);
            var img = imgGO.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.12f, 0.12f, 0.12f, 0f);
            img.raycastTarget = false;
            var rt = imgGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var overlay = canvasGO.AddComponent<SmokeOverlay>();
            FxAssetUtil.SetRef(overlay, "overlay", img);
        }
    }
}