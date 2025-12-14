using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameLoopManager : MonoBehaviourPunCallbacks
{
    public static GameLoopManager Instance { get; private set; }

    [Header("State")]
    public Dictionary<int, bool> alivePlayerMap = new();
    bool roundEnding;

    [Header("Rules")]
    [Tooltip("Set to 1 for 'last player alive wins'. Set to 2 for 2-player co-op where either death ends round.")]
    public int minAliveToContinue = 2;

    [Header("UI (optional)")]
    public TMP_Text roundStatusText;

    [Header("Restart")]
    public float restartDelaySeconds = 3f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("GameLoopManager: Duplicate instance detected, destroying newest one.", this);
            Destroy(this);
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
        InitializeAliveMap();
    }

    void InitializeAliveMap()
    {
        alivePlayerMap.Clear();
        if (!PhotonNetwork.InRoom)
            return;

        foreach (var p in PhotonNetwork.PlayerList)
            alivePlayerMap[p.ActorNumber] = true;
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        alivePlayerMap[newPlayer.ActorNumber] = true;
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        alivePlayerMap.Remove(otherPlayer.ActorNumber);

        if (PhotonNetwork.IsMasterClient)
            CheckGameOver();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (PhotonNetwork.IsMasterClient)
            CheckGameOver();
    }

    [PunRPC]
    public void RPC_ReportDeathToMaster(int deadActorNumber)
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        if (alivePlayerMap.ContainsKey(deadActorNumber))
            alivePlayerMap[deadActorNumber] = false;

        CheckGameOver();
    }

    void CheckGameOver()
    {
        if (!PhotonNetwork.IsMasterClient || roundEnding)
            return;

        int aliveCount = alivePlayerMap.Values.Count(v => v);
        bool gameOver = aliveCount < minAliveToContinue;
        if (!gameOver)
            return;

        string sceneName = SceneManager.GetActiveScene().name;
        roundEnding = true;

        photonView.RPC(
            nameof(RPC_RoundOverReload),
            RpcTarget.All,
            sceneName,
            restartDelaySeconds);
    }

    [PunRPC]
    public void RPC_RoundOverReload(string sceneName, float delay)
    {
        roundEnding = true;
        StartCoroutine(ReloadRoutine(sceneName, delay));
    }

    IEnumerator ReloadRoutine(string sceneName, float delay)
    {
        if (roundStatusText != null)
            roundStatusText.text = $"Game Over! Restarting in {delay:0}...";

        float t = delay;
        while (t > 0f)
        {
            if (roundStatusText != null)
                roundStatusText.text = $"Game Over! Restarting in {t:0}...";
            yield return new WaitForSeconds(1f);
            t -= 1f;
        }

        if (PhotonNetwork.IsMasterClient)
            PhotonNetwork.LoadLevel(sceneName);
    }
}
