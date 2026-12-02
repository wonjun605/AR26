using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 메뉴: Tools > Setup 12.GPS Test Scene
// 12.GPS Test 씬의 GenerateObjectsOnGPSPosition에 위도/경도/거리 텍스트, 자동차 프리팹, AR 카메라를 연결한다.
// 사용자가 배치한 XR Origin / AR Session / 버튼은 건드리지 않는다. 여러 번 눌러도 안전하다.
public static class GPSSceneSetup
{
    const string ScenePath = "Assets/10.Scenes/12.GPS Test.unity";
    const string CarPrefabPath = "Assets/31.Prefab/Small Car.prefab";

    [MenuItem("Tools/Setup 12.GPS Test Scene")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[GPSSceneSetup] Canvas가 없습니다.");
            return;
        }

        // 컴포넌트 (예전 GPSManager 오브젝트에 붙어 있음)
        var spawner = Object.FindAnyObjectByType<GenerateObjectsOnGPSPosition>();
        if (spawner == null)
        {
            var host = GameObject.Find("GPSManager") ?? new GameObject("GPSManager");
            spawner = host.AddComponent<GenerateObjectsOnGPSPosition>();
        }

        spawner.latitueText = ButtonText(canvas.transform, "LatitudeButton");
        spawner.longitudeText = ButtonText(canvas.transform, "LongitudeButton");
        spawner.distanceText = FindOrCreateText(canvas.transform, "DistanceText", "Distance: -", -450);

        // AR 카메라 (XR Origin 안의 카메라)
        var origin = Object.FindAnyObjectByType<XROrigin>();
        if (origin != null && origin.Camera != null) spawner.arCamTransform = origin.Camera.transform;
        else if (Camera.main != null) spawner.arCamTransform = Camera.main.transform;

        spawner.carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarPrefabPath);

        // 목표 위치: 전남광주통합특별시 순천시 중앙로 255
        spawner.targetLatitude = 34.969649644411405;
        spawner.targetLongitude = 127.47646669194985;

        EditorUtility.SetDirty(spawner);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"[GPSSceneSetup] 완료 lat={spawner.latitueText != null} lon={spawner.longitudeText != null} " +
                  $"dist={spawner.distanceText != null} cam={spawner.arCamTransform != null} car={spawner.carPrefab != null}");
    }

    static TextMeshProUGUI ButtonText(Transform canvas, string buttonName)
    {
        var t = canvas.Find(buttonName);
        return t != null ? t.GetComponentInChildren<TextMeshProUGUI>(true) : null;
    }

    static TextMeshProUGUI FindOrCreateText(Transform parent, string name, string text, float y)
    {
        var t = parent.Find(name);
        if (t != null && t.TryGetComponent(out TextMeshProUGUI existing)) return existing;

        // 카메라 화면 위에서도 보이도록 반투명 배경 패널 + 텍스트
        var bg = new GameObject(name, typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(parent, false);
        var rt = bg.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(900, 160);
        rt.anchoredPosition = new Vector2(0, y);
        bg.GetComponent<Image>().color = new Color(0, 0, 0, 0.5f);

        var go = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(bg.transform, false);
        var trt = go.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 60;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        return tmp;
    }
}
