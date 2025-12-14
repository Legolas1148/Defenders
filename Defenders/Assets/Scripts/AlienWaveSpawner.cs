using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class AlienWaveSpawner : MonoBehaviourPunCallbacks
{
    public static AlienWaveSpawner Instance { get; private set; }

    [Header("Prefabs")]
    public string alienPrefabName = "AlienShip";

    [Header("Spawn")] 
    public float spawnRadius = 110f;
    public Vector2 spawnIntervalRange = new(18f, 26f);
    public int maxConcurrentAliens = 2;

    Transform earthCenter;
    readonly HashSet<int> activeAlienViewIds = new();
    Coroutine loop;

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

    void Start()
    {
        if (earthCenter == null && EarthDefenseManager.Instance != null)
            earthCenter = EarthDefenseManager.Instance.EarthCenter;

        StartSpawnLoopIfNeeded();
    }

    void StartSpawnLoopIfNeeded()
    {
        if (loop != null)
            StopCoroutine(loop);

        if (PhotonNetwork.IsMasterClient)
            loop = StartCoroutine(SpawnLoop());
    }

    IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(Random.Range(5f, 10f));

        while (PhotonNetwork.IsMasterClient)
        {
            if (activeAlienViewIds.Count < maxConcurrentAliens)
                SpawnAlien();

            float wait = Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
            yield return new WaitForSeconds(Mathf.Max(5f, wait));
        }

        loop = null;
    }

    void SpawnAlien()
    {
        if (string.IsNullOrEmpty(alienPrefabName))
            return;

        Vector3 origin = earthCenter != null ? earthCenter.position : Vector3.zero;
        Vector3 spawnPos = origin + Random.onUnitSphere * spawnRadius;
        spawnPos.y = origin.y + Random.Range(-20f, 20f);
        Quaternion rotation = Quaternion.LookRotation((origin - spawnPos).normalized, Vector3.up);

        GameObject go = PhotonNetwork.InstantiateRoomObject(alienPrefabName, spawnPos, rotation, 0, null);
        if (go.TryGetComponent(out AlienShipAI ai))
        {
            ai.SetSpawnerReference(this);
            activeAlienViewIds.Add(ai.photonView.ViewID);
        }
    }

    public void NotifyAlienDestroyed(AlienShipAI alien)
    {
        if (alien == null)
            return;

        activeAlienViewIds.Remove(alien.photonView.ViewID);
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        StartSpawnLoopIfNeeded();
    }
}
