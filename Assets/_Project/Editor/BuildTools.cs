using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WoodWorkshop.EditorTools
{
    /// <summary>
    /// The build, from the command line, so a release is one command and not a click path
    /// through the editor.
    ///
    /// Unity.exe -batchmode -quit -projectPath . -executeMethod
    ///   WoodWorkshop.EditorTools.BuildTools.Windows -wwVersion 0.2.0 -wwOut F:\...\dist\win64
    /// </summary>
    public static class BuildTools
    {
        public static void Windows()
        {
            string version = Argument("-wwVersion");
            string output = Argument("-wwOut");

            if (string.IsNullOrEmpty(output))
                output = Path.Combine(Directory.GetCurrentDirectory(), "dist/win64");

            if (!string.IsNullOrEmpty(version))
            {
                PlayerSettings.bundleVersion = version;
                Debug.Log("[Build] Version " + version);
            }

            Mark();
            Directory.CreateDirectory(output);

            var options = new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = Path.Combine(output, "WoodWorkshop.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            Debug.Log("[Build] " + summary.result + ", " + summary.totalSize / (1024 * 1024) + " MB, " +
                      summary.totalTime);

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Build] fehlgeschlagen");
                EditorApplication.Exit(1);
                return;
            }

            // What the launcher compares against, written next to the game.
            File.WriteAllText(Path.Combine(output, "version.txt"),
                              string.IsNullOrEmpty(version) ? PlayerSettings.bundleVersion : version);

            EditorApplication.Exit(0);
        }

        /// <summary>
        /// The picture on the exe, which is also the one in the task bar. Without it Windows
        /// shows Unity's own and the game looks like somebody else's.
        /// </summary>
        static void Mark()
        {
            const string path = "Assets/_Project/Art/icon.png";

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (icon == null)
            {
                Debug.LogWarning("[Build] Kein Symbol unter " + path);
                return;
            }

            var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = icon;

            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Any);
            AssetDatabase.SaveAssets();

            Debug.Log("[Build] Symbol gesetzt, " + icons.Length + " Groessen");
        }

        static string[] Scenes()
        {
            var scenes = new System.Collections.Generic.List<string>();

            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled) scenes.Add(scene.path);

            if (scenes.Count == 0) scenes.Add("Assets/_Project/Scenes/Workshop.unity");
            return scenes.ToArray();
        }

        static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];

            return null;
        }
    }
}
