// =============================================================================
//  TiziriEditor.cs — outils éditeur : à l'ouverture du projet, crée la scène
//  Assets/Scenes/Tiziri.unity, la place dans les Build Settings et règle le
//  lecteur (640x360 agrandi, fenêtre redimensionnable). Menu « Tiziri » :
//   · Lancer le jeu (Play)  · Construire l'exécutable Windows
//   · Exporter les ScriptableObjects (armes, boucliers, armures)
//   · Ouvrir le dossier des sauvegardes / Effacer la sauvegarde
// =============================================================================
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tiziri.EditorTools
{
    [InitializeOnLoad]
    public static class TiziriEditor
    {
        const string ScenePath = "Assets/Scenes/Tiziri.unity";

        static TiziriEditor()
        {
            EditorApplication.delayCall += EnsureSetup;
        }

        [MenuItem("Tiziri/Préparer le projet (scène + réglages)", false, 1)]
        public static void EnsureSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var go = new GameObject("Lisez-moi — le jeu démarre tout seul en mode Play");
                go.AddComponent<SceneNote>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[Tiziri] Scène créée : " + ScenePath);
            }
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 || scenes[0].path != ScenePath)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            if (EditorSceneManager.GetActiveScene().path != ScenePath && !EditorSceneManager.GetActiveScene().isDirty)
                EditorSceneManager.OpenScene(ScenePath);
            PlayerSettings.productName = "Tiziri - Echos du Tamazgha";
            PlayerSettings.companyName = "Tamazgha Studio";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
        }

        [MenuItem("Tiziri/Lancer le jeu (Play) %#t", false, 20)]
        public static void PlayGame()
        {
            EnsureSetup();
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tiziri/Construire l'exécutable Windows", false, 21)]
        public static void BuildWindows()
        {
            EnsureSetup();
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows"));
            Directory.CreateDirectory(dir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(dir, "Tiziri.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Tiziri] Build : " + report.summary.result + " → " + opts.locationPathName + " (" + report.summary.totalSize / (1024 * 1024) + " Mo)");
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(opts.locationPathName);
        }

        [MenuItem("Tiziri/Exporter les ScriptableObjects (armes, armures, créatures)", false, 40)]
        public static void ExportScriptableObjects()
        {
            DB.Load();
            Directory.CreateDirectory("Assets/Data/ScriptableObjects");
            int n = 0;
            foreach (var it in DB.Items.Values)
            {
                ScriptableObject so = it.weapon != null ? (ScriptableObject)it.weapon : it.shield != null ? (ScriptableObject)it.shield : it.armor;
                if (so == null) continue;
                var copy = Object.Instantiate(so);
                AssetDatabase.CreateAsset(copy, "Assets/Data/ScriptableObjects/" + it.id + ".asset");
                n++;
            }
            // fiches des créatures (ennemis et boss)
            Directory.CreateDirectory("Assets/Data/ScriptableObjects/Creatures");
            int c = 0;
            foreach (var en in DB.Enemies.Values)
            {
                AssetDatabase.CreateAsset(CreatureStats.From(en), "Assets/Data/ScriptableObjects/Creatures/" + en.id + ".asset");
                c++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Tiziri] " + n + " objets et " + c + " créatures exportés dans Assets/Data/ScriptableObjects");
        }

        [MenuItem("Tiziri/Ouvrir le dossier des sauvegardes", false, 60)]
        public static void OpenSaves() { EditorUtility.RevealInFinder(Application.persistentDataPath); }

        [MenuItem("Tiziri/Effacer la sauvegarde", false, 61)]
        public static void DeleteSave() { SaveManager.Delete(); Debug.Log("[Tiziri] Sauvegarde effacée."); }
    }
}
#endif
