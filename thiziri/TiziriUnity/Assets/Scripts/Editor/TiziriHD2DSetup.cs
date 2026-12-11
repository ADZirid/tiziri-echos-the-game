// =============================================================================
//  TiziriHD2DSetup.cs — mise en place du rendu HD-2D (URP + 2D), en trois étapes
//  depuis le menu Tiziri > HD-2D. Ce script ne référence aucun type URP : il
//  compile même avant l'installation des paquets.
//   1. Installer URP et les paquets 2D (Package Manager choisit les versions
//      compatibles avec l'éditeur).
//   2. Créer le pipeline URP avec le 2D Renderer (menu standard d'URP).
//   3. Activer le pipeline : Graphics + Quality, HDR, texture de calque de tri
//      (pour la distorsion de chaleur), et symbole TIZIRI_URP qui réveille le
//      code du jeu dépendant d'URP (lumières 2D, post-processing, Pixel Perfect).
// =============================================================================
#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tiziri.EditorTools
{
    public static class TiziriHD2DSetup
    {
        static readonly string[] Packages = {
            "com.unity.render-pipelines.universal",
            "com.unity.2d.sprite",
            "com.unity.2d.tilemap",
            "com.unity.2d.tilemap.extras"
        };

        static AddAndRemoveRequest request;

        [MenuItem("Tiziri/HD-2D/1. Installer URP et les paquets 2D", false, 100)]
        public static void InstallPackages()
        {
            request = Client.AddAndRemove(Packages, null);
            EditorApplication.update += WatchRequest;
            Debug.Log("[Tiziri] Installation de : " + string.Join(", ", Packages) + "…");
        }

        static void WatchRequest()
        {
            if (request == null || !request.IsCompleted) return;
            EditorApplication.update -= WatchRequest;
            if (request.Status == StatusCode.Success)
                Debug.Log("[Tiziri] Paquets installés : " + string.Join(", ", request.Result.Select(p => p.name + " " + p.version)));
            else
                Debug.LogError("[Tiziri] Échec de l'installation : " + (request.Error != null ? request.Error.message : "?"));
            request = null;
        }

        [MenuItem("Tiziri/HD-2D/2. Créer le pipeline URP (2D Renderer)", false, 101)]
        public static void CreatePipelineAsset()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>("Assets/Settings");
            EditorUtility.FocusProjectWindow();
            // Menu standard d'URP : crée l'asset du pipeline et son 2D Renderer (validez le nom avec Entrée)
            bool ok = EditorApplication.ExecuteMenuItem("Assets/Create/Rendering/URP Asset (with 2D Renderer)");
            if (!ok) Debug.LogError("[Tiziri] Menu « URP Asset (with 2D Renderer) » introuvable : URP est-il installé ?");
            else Debug.Log("[Tiziri] Validez le nom proposé dans la fenêtre Project (Entrée), puis lancez l'étape 3.");
        }

        [MenuItem("Tiziri/HD-2D/3. Activer le pipeline URP", false, 102)]
        public static void ActivatePipeline()
        {
            var guid = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset").FirstOrDefault();
            if (guid == null) { Debug.LogError("[Tiziri] Aucun asset URP trouvé : lancez l'étape 2."); return; }
            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));

            // HDR (nécessaire au bloom des éléments lumineux) et post-processing
            var so = new SerializedObject(asset);
            SetBool(so, "m_SupportsHDR", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            // 2D Renderer : texture des calques de tri, utilisée par le shader de chaleur
            foreach (var g in AssetDatabase.FindAssets("t:Renderer2DData"))
            {
                var rd = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(g));
                var rso = new SerializedObject(rd);
                var p = rso.FindProperty("m_CameraSortingLayersTextureBound");
                if (p != null) p.intValue = -1;   // « tous les calques »
                SetBool(rso, "m_PostProcessingEnabled", true);
                rso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rd);
            }

            GraphicsSettings.defaultRenderPipeline = asset;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(cur, false);

            AddDefine("TIZIRI_URP");
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[Tiziri] Pipeline URP actif : " + asset.name + " (HDR, 2D Renderer, symbole TIZIRI_URP).");
        }

        [MenuItem("Tiziri/HD-2D/Désactiver URP (revenir au rendu intégré)", false, 120)]
        public static void DeactivatePipeline()
        {
            GraphicsSettings.defaultRenderPipeline = null;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = null; }
            QualitySettings.SetQualityLevel(cur, false);
            RemoveDefine("TIZIRI_URP");
            AssetDatabase.SaveAssets();
            Debug.Log("[Tiziri] Rendu intégré rétabli.");
        }

        static void SetBool(SerializedObject so, string name, bool v)
        {
            var p = so.FindProperty(name);
            if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v;
        }

        static void AddDefine(string d)
        {
            var t = NamedBuildTarget.Standalone;
            var defs = PlayerSettings.GetScriptingDefineSymbols(t);
            if (!defs.Split(';').Contains(d)) PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(defs) ? d : defs + ";" + d);
        }

        static void RemoveDefine(string d)
        {
            var t = NamedBuildTarget.Standalone;
            var defs = PlayerSettings.GetScriptingDefineSymbols(t).Split(';').Where(x => x != d && x != "");
            PlayerSettings.SetScriptingDefineSymbols(t, string.Join(";", defs));
        }
    }
}
#endif
