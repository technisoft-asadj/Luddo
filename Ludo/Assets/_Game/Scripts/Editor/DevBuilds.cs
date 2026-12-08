using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ludo.EditorTools
{
    /// <summary>
    /// A Windows "test client" build, only for testing online matches on one computer (the Editor hosts, this build
    /// joins). It is a Development build, so it contains the test helpers; it is never shipped. The project is switched
    /// back to Android when the build is done.
    /// </summary>
    public static class DevBuilds
    {
        public const string WindowsOutput = "Builds/WinTest/LudoFight.exe";

        public const string AndroidOutput = "Builds/AndroidTest/LudoFightTest.apk";

        /// <summary>
        /// An Android test copy with its own package name, so it installs NEXT TO the Play Store game and leaves its data alone.
        /// Debug signed, test ads, never shipped. Google sign-in does not work in it (it is registered for the real name).
        /// Every project setting it changes is put back.
        /// </summary>
        [MenuItem("Ludo/Build Android Test Copy")]
        public static void BuildAndroidTestCopy()
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            string id = PlayerSettings.GetApplicationIdentifier(android);
            string product = PlayerSettings.productName;
            bool keystore = PlayerSettings.Android.useCustomKeystore;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, id + ".test");
                PlayerSettings.productName = product + " TEST";
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
                Directory.CreateDirectory(Path.GetDirectoryName(AndroidOutput));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/_Game/Scenes/Menu.unity", "Assets/_Game/Scenes/Game.unity" },
                    locationPathName = AndroidOutput,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android
                });
                File.WriteAllText("Builds/AndroidTest/result.txt", report.summary.result + " " + report.summary.totalErrors);
                Debug.Log("[Ludo] Android test copy: " + report.summary.result + " -> " + AndroidOutput);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android, id);
                PlayerSettings.productName = product;
                PlayerSettings.Android.useCustomKeystore = keystore;
                EditorUserBuildSettings.buildAppBundle = bundle;
                // without SetDirty the file on disk can keep the test names after the build
                foreach (var settings in AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")) EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Ludo/Build Windows Test Client")]
        public static void BuildWindowsTestClient()
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();      // otherwise Unity asks "save the scenes?" and waits for a click
            string[] scenes = { "Assets/_Game/Scenes/Menu.unity", "Assets/_Game/Scenes/Game.unity" };
            Directory.CreateDirectory(Path.GetDirectoryName(WindowsOutput));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = WindowsOutput,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.Development
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[Ludo] Windows test client: " + report.summary.result + " (" + report.summary.totalErrors + " errors) -> " + WindowsOutput);
            File.WriteAllText("Builds/WinTest/result.txt", report.summary.result.ToString());
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }
    }

    /// <summary>
    /// Android lets only one installed app own a content provider name. The test copy therefore gets its own Facebook
    /// provider name in the generated Gradle project (the project's manifest is not touched). Every other build gets the
    /// real name back, in case the generated file is still there from a test build.
    /// </summary>
    sealed class TestCopyProviderName : UnityEditor.Android.IPostGenerateGradleAndroidProject
    {
        const string Suffix = ".test";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            bool test = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android).EndsWith(Suffix);
            foreach (var file in Directory.GetFiles(Path.GetDirectoryName(path), "AndroidManifest.xml", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                string wanted = System.Text.RegularExpressions.Regex.Replace(text,
                    @"(com\.facebook\.app\.FacebookContentProvider\d+)(\.test)?", test ? "$1" + Suffix : "$1");
                if (wanted != text) File.WriteAllText(file, wanted);
            }
        }
    }
}
