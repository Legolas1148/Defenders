using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class AsteroidSpawner : MonoBehaviourPunCallbacks
{
    public static AsteroidSpawner Instance { get; private set; }

    [Header("Prefabs")] 
    public string asteroidPrefabName = "Asteroid";

    [Header("Spawn Shape")]
    public float spawnRadius = 130f;
    public float minSpeed = 6f;
    public float maxSpeed = 14f;
    public float minSpinSpeed = 5f;
    public float maxSpinSpeed = 35f;

    [Header("Wave Settings")]
    public int baseAsteroidsPerWave = 6;
    public int asteroidsPerWaveGrowth = 2;
    public float waveDelaySeconds = 4f;
    public int largestSizeIndex = 2;

    [Header("Per Size Stats (Small -> Large)")]
    [SerializeField]
    private float[] scaleBySize = new[] { 0.6f, 0.9f, 1.3f };
    [SerializeField]
    private float[] healthBySize = new[] { 15f, 25f, 40f };
    [SerializeField]
    private int[] scoreBySize = new[] { 5, 10, 15 };
    [SerializeField]
    private int[] impactDamageBySize = new[] { 8, 12, 18 };

    Transform earthCenter;
    int liveAsteroids;
    Coroutine pendingWaveRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    IEnumerator Start()
    {
        yield return null;

        if (earthCenter == null && EarthDefenseManager.Instance != null)
            earthCenter = EarthDefenseManager.Instance.EarthCenter;

        if (PhotonNetwork.IsMasterClient)
        {
            int wave = Mathf.Max(1, EarthDefenseManager.Instance != null ? EarthDefenseManager.Instance.Wave : 1);
            BeginWave(wave);
        }
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            if (pendingWaveRoutine == null && liveAsteroids == 0)
                pendingWaveRoutine = StartCoroutine(BeginNextWaveAfterDelay());
        }
        else if (pendingWaveRoutine != null)
        {
            StopCoroutine(pendingWaveRoutine);
            pendingWaveRoutine = null;
        }
    }

    public void NotifyAsteroidDestroyed(Asteroid asteroid)
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        liveAsteroids = Mathf.Max(0, liveAsteroids - 1);
        if (liveAsteroids == 0 && pendingWaveRoutine == null)
            pendingWaveRoutine = StartCoroutine(BeginNextWaveAfterDelay());
    }

    public void SpawnSplitChildren(Asteroid parent, int childSizeIndex)
    {
        if (!PhotonNetwork.IsMasterClient || parent == null)
            return;

        int sizeIndex = Mathf.Clamp(childSizeIndex, 0, largestSizeIndex);
        for (int i = 0; i < 2; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, i == 0 ? -30f : 30f, 0f) * parent.transform.forward;
            SpawnAsteroid(sizeIndex, parent.transform.position + dir * 2f, dir.normalized);
        }
    }

    void BeginWave(int waveNumber)
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        liveAsteroids = 0;
        pendingWaveRoutine = null;

        var manager = EarthDefenseManager.Instance;
        if (manager != null)
            manager.SetWaveValue(Mathf.Max(1, waveNumber));

        int count = Mathf.Max(1, baseAsteroidsPerWave + (Mathf.Max(1, waveNumber) - 1) * asteroidsPerWaveGrowth);
        for (int i = 0; i < count; i++)
            SpawnAsteroid(largestSizeIndex);
    }

    IEnumerator BeginNextWaveAfterDelay()
    {
        yield return new WaitForSeconds(waveDelaySeconds);
        pendingWaveRoutine = null;

        var manager = EarthDefenseManager.Instance;
        int currentWave = manager != null ? manager.Wave : 1;
        int nextWave = currentWave + 1;
        manager?.SetWaveValue(nextWave);
        BeginWave(nextWave);
    }

    void SpawnAsteroid(int sizeIndex, Vector3? forcedPosition = null, Vector3? forcedDirection = null)
    {
        if (string.IsNullOrEmpty(asteroidPrefabName))
            return;

        int clampedIndex = Mathf.Clamp(sizeIndex, 0, largestSizeIndex);
        Vector3 origin = earthCenter != null ? earthCenter.position : Vector3.zero;
        Vector3 spawnPos = forcedPosition ?? (origin + Random.onUnitSphere * spawnRadius);
        spawnPos.y = origin.y;

        Vector3 direction = forcedDirection ?? (origin - spawnPos);
        if (direction.sqrMagnitude < 0.01f)
            direction = Random.onUnitSphere;
        direction.Normalize();

        float scale = GetFloat(scaleBySize, clampedIndex, 1f);
        float health = GetFloat(healthBySize, clampedIndex, 20f);
        int score = GetInt(scoreBySize, clampedIndex, 10);
        int impactDamage = GetInt(impactDamageBySize, clampedIndex, 10);

        float speed = Random.Range(minSpeed, maxSpeed);
        float speedScale = Mathf.Lerp(1.1f, 0.65f, clampedIndex / (float)Mathf.Max(1, largestSizeIndex));
        Vector3 velocity = direction * speed * speedScale;
        Vector3 spin = Random.insideUnitSphere * Random.Range(minSpinSpeed, maxSpinSpeed);

        object[] data = { velocity, spin, clampedIndex, scale, health, score, impactDamage };
        PhotonNetwork.InstantiateRoomObject(asteroidPrefabName, spawnPos, Random.rotation, 0, data);
        liveAsteroids++;
    }

    float GetFloat(float[] array, int index, float fallback)
    {
        if (array == null || array.Length == 0)
            return fallback;
        return array[Mathf.Clamp(index, 0, array.Length - 1)];
    }

    int GetInt(int[] array, int index, int fallback)
    {
        if (array == null || array.Length == 0)
            return fallback;
        return array[Mathf.Clamp(index, 0, array.Length - 1)];
    }
}
