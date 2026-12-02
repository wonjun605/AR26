using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif
using TMPro;
using System.Collections;

public class GenerateObjectsOnGPSPosition : MonoBehaviour
{
    public TextMeshProUGUI latitueText;
    public TextMeshProUGUI longitudeText;
    public TextMeshProUGUI distanceText;
    public GameObject carPrefab;
    public Transform arCamTransform;

    // 목표 위치: 전남광주통합특별시 순천시 중앙로 255
    public double targetLatitude = 34.969649644411405;
    public double targetLongitude = 127.47646669194985;

    public float maxWaitTime = 10f;
    public float minDistance = 10f;   // 이 거리(m) 안으로 들어오면 자동차 생성 (GPS 오차가 5~10m라 너무 작으면 안 생김)
    public float groundOffset = 1.4f; // 폰 높이 기준으로 자동차를 바닥 쪽으로 내리는 값

    double latitude = 0;
    double longitude = 0;
    private float waitTime = 0;
    bool isGPSEnabled = false;
    bool isCarSpawned = false;

    void Start()
    {
        StartCoroutine(GPS_On());
    }

    public IEnumerator GPS_On()
    {
#if UNITY_ANDROID
        if(!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);

            while(!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                yield return null;
            }
        }
#endif

        if(!Input.location.isEnabledByUser)
        {
            latitueText.text = "GPS is not enabled";
            longitudeText.text = "GPS is not enabled";
            yield break;
        }

        // 정확도 1m, 1m 움직일 때마다 갱신
        Input.location.Start(1f, 1f);
        Input.compass.enabled = true; // 자동차 방향(북쪽 기준)을 맞추는 데 사용

        while(Input.location.status == LocationServiceStatus.Initializing
              && waitTime < maxWaitTime )
        {
            yield return new WaitForSeconds(1);
            waitTime++;
        }

        if(Input.location.status == LocationServiceStatus.Failed)
        {
            latitueText.text = "Unable to determine device location";
            longitudeText.text = "Unable to determine device location";
            yield break;
        }
        else if(Input.location.status != LocationServiceStatus.Running)
        {
            latitueText.text = "GPS initialization timed out";
            longitudeText.text = "GPS initialization timed out";
        }
        else
        {
            latitude = Input.location.lastData.latitude;
            longitude = Input.location.lastData.longitude;

            latitueText.text = "Latitude: " + latitude.ToString("F6");
            longitudeText.text = "Longitude: " + longitude.ToString("F6");
            isGPSEnabled = true;
        }
    }

    private void Update()
    {
        if (!isGPSEnabled) return;

        latitude = Input.location.lastData.latitude;
        longitude = Input.location.lastData.longitude;

        latitueText.text = "Latitude: " + latitude.ToString("F6");
        longitudeText.text = "Longitude: " + longitude.ToString("F6");

        CarCheckNSpawn();
    }

    void CarCheckNSpawn()
    {
        Vector3 offset = CalculateOffset(latitude, longitude, targetLatitude, targetLongitude);
        float distance = CalculateDistanceMeters(latitude, longitude, targetLatitude, targetLongitude);

        if (distanceText != null)
            distanceText.text = isCarSpawned
                ? "Car spawned!"
                : "Distance: " + distance.ToString("F1") + " m";

        if(isCarSpawned) return;
        if(distance <= minDistance)
        {
            // offset은 (동쪽, 0, 북쪽) 기준이라 AR 월드 방향으로 회전시켜야 함.
            // 카메라가 보는 방향(yaw)과 나침반이 가리키는 방향(북쪽 기준 heading) 차이만큼 돌린다.
            float camYaw = arCamTransform.eulerAngles.y;
            float heading = Input.compass.trueHeading;
            Quaternion northToWorld = Quaternion.Euler(0, camYaw - heading, 0);
            Vector3 worldOffset = northToWorld * offset;

            // 목표 지점이 너무 가까우면(내가 거의 그 위에 서 있으면) 카메라 앞 2m에 생성
            if (worldOffset.magnitude < 2f)
            {
                Vector3 forward = arCamTransform.forward;
                forward.y = 0;
                worldOffset = forward.normalized * 2f;
            }

            Vector3 spawnPos = arCamTransform.position + worldOffset;
            spawnPos.y = arCamTransform.position.y - groundOffset;

            // 자동차가 나를 바라보게
            Vector3 lookDir = arCamTransform.position - spawnPos;
            lookDir.y = 0;
            Quaternion rot = lookDir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(lookDir) : Quaternion.identity;

            Instantiate(carPrefab, spawnPos, rot);
            isCarSpawned = true;
        }
    }

    // 현재 위치 → 목표 위치까지의 오프셋 (X: 동쪽, Z: 북쪽, 단위 m)
    Vector3 CalculateOffset(
        double lat1,
        double lon1,
        double lat2,
        double lon2)
    {
        // 위도 1도 ≈ 111320m
        double latMeter = (lat2 - lat1) * 111320.0;

        // 경도는 위도에 따라 달라짐
        double lonMeter =
            (lon2 - lon1) *
            (111320.0 * System.Math.Cos(lat1 * Mathf.Deg2Rad));

        return new Vector3(
            (float)lonMeter, // X(East-West)
            0,
            (float)latMeter  // Z(North-South)
        );
    }

    // 두 위경도 사이의 실제 거리 (Haversine, 단위 m)
    float CalculateDistanceMeters(
        double lat1,
        double lon1,
        double lat2,
        double lon2)
    {
        double R = 6371000.0;
        double dLat = (lat2 - lat1) * Mathf.Deg2Rad;
        double dLon = (lon2 - lon1) * Mathf.Deg2Rad;

        double a =
            System.Math.Sin(dLat / 2) * System.Math.Sin(dLat / 2) +
            System.Math.Cos(lat1 * Mathf.Deg2Rad) *
            System.Math.Cos(lat2 * Mathf.Deg2Rad) *
            System.Math.Sin(dLon / 2) *
            System.Math.Sin(dLon / 2);

        double c = 2 * System.Math.Atan2(System.Math.Sqrt(a), System.Math.Sqrt(1 - a));
        return (float)(R * c);
    }

    void OnDisable()
    {
        Input.location.Stop();
        Input.compass.enabled = false;
    }
}
