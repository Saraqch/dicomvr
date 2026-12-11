using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.Management;

namespace DicomVR.Unity.Editor
{
    /// <summary>Prepares the project and builds the desktop application for Windows.</summary>
    public static class WindowsBuild
    {
        private const string PanelPath = "Assets/DicomVR/Resources/DicomVrPanel.asset";
        private const string ThemePath = "Assets/DicomVR/Resources/DicomVrTheme.tss";
        private const string ScenePath = "Assets/DicomVR/Scenes/Main.unity";

        [MenuItem("DicomVR/Generar aplicación de Windows")]
        public static void Build()
        {
            Prepare();
            PrepareHeadset();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/DicomVR/DicomVR.exe",
                target = BuildTarget.StandaloneWindows64,
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("The build failed: " + report.summary.totalErrors + " errors.");
            }
        }

        // OpenXR starts only when the user opens the virtual reality screen.
        private static void PrepareHeadset()
        {
            const string path = "Assets/DicomVR/Settings/XRGeneralSettings.asset";
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(all, path);
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true);
            }

            var group = BuildTargetGroup.Standalone;
            if (!all.HasManagerSettingsForBuildTarget(group))
            {
                all.CreateDefaultManagerSettingsForBuildTarget(group);
            }

            all.SettingsForBuildTarget(group).InitManagerOnStart = false;
            XRPackageMetadataStore.AssignLoader(
                all.ManagerSettingsForBuildTarget(group), "UnityEngine.XR.OpenXR.OpenXRLoader", group);
            EditorUtility.SetDirty(all);
            AssetDatabase.SaveAssets();
        }

        private static void Prepare()
        {
            PlayerSettings.companyName = "Grupo 3 UMSS";
            PlayerSettings.productName = "DicomVR";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.SplashScreen.show = false;

            if (!File.Exists(PanelPath))
            {
                var panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1366, 768);
                panel.match = 0.5f;
                AssetDatabase.CreateAsset(panel, PanelPath);
            }

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            AssetDatabase.SaveAssets();
        }
    }
}
