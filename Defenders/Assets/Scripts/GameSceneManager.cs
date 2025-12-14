using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using PhotonHashtable = ExitGames.Client.Photon.Hashtable;

public class GameSceneManager : MonoBehaviourPunCallbacks
{
    public static GameSceneManager Instance;

    [Header("Spawning")]
    public Transform[] spawnPoints;

    [Header("Prefabs (must be in Resources)")]
    public string interceptorPrefabName = "InterceptorShip";
    public string guardianPrefabName = "GuardianShip";
    public string defaultPrefabName = "PlayerShip";

    Coroutine respawnRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void Start()
    {
        if (PhotonNetwork.InRoom)
            SpawnLocalPlayer();
    }

    public void SpawnLocalPlayer()
    {
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning("GameSceneManager: Cannot spawn when not in room.");
            return;
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("GameSceneManager: No spawn points configured.");
            return;
        }

        Player localPlayer = PhotonNetwork.LocalPlayer;
        int idx = Mathf.Abs(localPlayer.ActorNumber) % spawnPoints.Length;
        Transform sp = spawnPoints[idx];

        string prefab = ResolvePrefabForLocalPlayer(localPlayer);
        PhotonNetwork.Instantiate(prefab, sp.position, sp.rotation);
    }

    string ResolvePrefabForLocalPlayer(Player player)
    {
        string role = NetRoleUtility.GetRole(player);
        if (role == NetRoles.Guardian && !string.IsNullOrEmpty(guardianPrefabName))
            return guardianPrefabName;
        if (role == NetRoles.Interceptor && !string.IsNullOrEmpty(interceptorPrefabName))
            return interceptorPrefabName;

        return string.IsNullOrEmpty(defaultPrefabName) ? interceptorPrefabName : defaultPrefabName;
    }

    public void QueueRespawn(float delaySeconds)
    {
        if (!gameObject.activeInHierarchy)
            return;

        if (respawnRoutine != null)
            StopCoroutine(respawnRoutine);

        respawnRoutine = StartCoroutine(RespawnAfter(delaySeconds));
    }

    IEnumerator RespawnAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        SpawnLocalPlayer();
        respawnRoutine = null;
    }
}
