using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DriftPulse {
[InitializeOnLoad]
public sealed class DriftPulseAdBuildCheck : IPreprocessBuildWithReport {
    public int callbackOrder => -10000;
    const string SettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
    static DriftPulseAdBuildCheck() { EditorApplication.delayCall += ConfigureOnImport; }
    static void ConfigureOnImport() {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += ConfigureOnImport; return; }
        try { ConfigureTest(); } catch(Exception e) { Debug.LogWarning("Drift Pulse configuration: " + e.Message); }
    }
    static SerializedObject Settings() {
        var asset = AssetDatabase.LoadMainAssetAtPath(SettingsPath);
        if (asset == null) {
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings",false)).FirstOrDefault(x => x != null);
            if (t == null) throw new BuildFailedException("Google Mobile Ads SDK editor type missing. Check UPM import log.");
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            asset = ScriptableObject.CreateInstance(t);
            AssetDatabase.CreateAsset(asset,SettingsPath);
        }
        return new SerializedObject(asset);
    }
    static SerializedProperty Field(SerializedObject s, string name) {
        var p = s.FindProperty(name);
        if (p == null || p.propertyType != SerializedPropertyType.String) throw new BuildFailedException("Unsupported SDK settings layout: " + name);
        return p;
    }
    [MenuItem("Drift Pulse/Configure A4 test settings")]
    public static void ConfigureTest() {
        var s = Settings();
        Field(s,"adMobAndroidAppId").stringValue = DriftPulseAdConfig.AndroidTestApp;
        Field(s,"adMobIOSAppId").stringValue = DriftPulseAdConfig.IosTestApp;
        s.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        PlayerSettings.productName = "Drift Pulse";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.driftpulse.game");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS,"com.driftpulse.game");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
#if UNITY_ANDROID
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
        EditorUserBuildSettings.buildAppBundle = false;
#endif
        AssetDatabase.SaveAssets();
    }
    public void OnPreprocessBuild(BuildReport report) {
        if (report.summary.platform != BuildTarget.Android && report.summary.platform != BuildTarget.iOS) return;
        ConfigureTest();
        if (!File.Exists("Assets/StreamingAssets/index.html")) throw new BuildFailedException("Game HTML missing.");
        if (!EditorBuildSettings.scenes.Any(x => x.enabled && x.path == "Assets/Scenes/DriftPulse.unity")) throw new BuildFailedException("Drift Pulse scene not enabled.");
        Debug.Log("Drift Pulse A4: Google demo ad IDs only.");
    }
}
}
