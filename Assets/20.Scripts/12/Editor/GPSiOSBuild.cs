using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;

// 메뉴: Tools > Build iOS (12.GPS Test)
// 12.GPS Test 씬만 넣어서 iOS Xcode 프로젝트를 build/iOS_GPS 에 만든다.
public static class GPSiOSBuild
{
    const string ScenePath = "Assets/10.Scenes/12.GPS Test.unity";
    const string OutputPath = "build/iOS_GPS";
    const string TeamId = "DLX9GJ5525"; // Personal Team
    const string ARKitLoaderType = "UnityEngine.XR.ARKit.ARKitLoader";

    [MenuItem("Tools/Build iOS (12.GPS Test)")]
    public static void Build()
    {
        PlayerSettings.iOS.appleDeveloperTeamID = TeamId;
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;

        if (!EnableARKitForiOS()) return;
        if (!EnsureARBackgroundFeature()) return;

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutputPath,
            target = BuildTarget.iOS,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[GPSiOSBuild] result={report.summary.result} errors={report.summary.totalErrors} path={OutputPath}");
    }

    // URP 렌더러에 AR Background Renderer Feature 추가 (없으면 AR 카메라 화면이 검게 나옴)
    // Mobile_Renderer > Add Renderer Feature > AR Background Renderer Feature 와 같음
    const string MobileRendererPath = "Assets/Settings/Mobile_Renderer.asset";

    [MenuItem("Tools/Add AR Background to Mobile Renderer")]
    public static bool EnsureARBackgroundFeature()
    {
        var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(MobileRendererPath);
        if (data == null)
        {
            Debug.LogError($"[GPSiOSBuild] {MobileRendererPath} 를 찾을 수 없습니다.");
            return false;
        }

        foreach (var f in data.rendererFeatures)
        {
            if (f is ARBackgroundRendererFeature)
            {
                Debug.Log("[GPSiOSBuild] AR Background Renderer Feature 이미 있음");
                return true;
            }
        }

        var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
        feature.name = "ARBackgroundRendererFeature";
        AssetDatabase.AddObjectToAsset(feature, data);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

        var so = new SerializedObject(data);
        var features = so.FindProperty("m_RendererFeatures");
        var map = so.FindProperty("m_RendererFeatureMap");
        features.arraySize++;
        features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
        map.arraySize++;
        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log("[GPSiOSBuild] AR Background Renderer Feature 추가 완료");
        return true;
    }

    // Project Settings > XR Plug-in Management > iOS 탭에서 ARKit 체크하는 것과 같음
    [MenuItem("Tools/Enable ARKit for iOS")]
    public static bool EnableARKitForiOS()
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,
                out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
        {
            Debug.LogError("[GPSiOSBuild] XR Plug-in Management 설정을 찾을 수 없습니다.");
            return false;
        }

        var group = BuildTargetGroup.iOS;
        if (!perTarget.HasSettingsForBuildTarget(group))
            perTarget.CreateDefaultSettingsForBuildTarget(group);
        if (!perTarget.HasManagerSettingsForBuildTarget(group))
            perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

        var settings = perTarget.SettingsForBuildTarget(group);
        settings.InitManagerOnStart = true;

        bool ok = XRPackageMetadataStore.IsLoaderAssigned(ARKitLoaderType, group)
                  || XRPackageMetadataStore.AssignLoader(settings.Manager, ARKitLoaderType, group);

        EditorUtility.SetDirty(perTarget);
        EditorUtility.SetDirty(settings);
        if (settings.Manager != null) EditorUtility.SetDirty(settings.Manager);
        AssetDatabase.SaveAssets();

        Debug.Log($"[GPSiOSBuild] ARKit for iOS enabled={ok}");
        return ok;
    }
}
