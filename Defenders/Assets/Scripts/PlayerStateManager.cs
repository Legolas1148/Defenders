using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;

public class PlayerStateManager : MonoBehaviourPunCallbacks
{
    [Header("State Tracking")]
    public Dictionary<int, bool> alivePlayerMap = new(); // ActorNumber -> alive?

    [Header("UI (optional +5 feature)")]
    public TMP_Text playersRemainingText;

    [Header("Game Over Rules")]
    public int minPlayersToContinue = 2; // for co-op: if <2 remain/alive => game over

    void Start()
    {
        InitializeAliveMap();
        UpdateRemainingUI();
    }

    // 1) Initialization: Populate dictionary with all players when game starts
    private void InitializeAliveMap()
    {
        alivePlayerMap.Clear();

        // PhotonNetwork.PlayerList contains the current room's players (key by ActorNumber). :contentReference[oaicite:0]{index=0}
        foreach (var p in PhotonNetwork.PlayerList)
        {
            alivePlayerMap[p.ActorNumber] = true;
        }
    }

    // 2) Synchronization: keep map synced as players enter/leave
    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        // Called when a remote player enters; player is already in the playerlist. :contentReference[oaicite:1]{index=1}
        alivePlayerMap[newPlayer.ActorNumber] = true;
        UpdateRemainingUI();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        // Called when a remote player left or became inactive. :contentReference[oaicite:2]{index=2}
        alivePlayerMap.Remove(otherPlayer.ActorNumber);
        UpdateRemainingUI();

        // 3) Game Over Check: Master Client triggers CheckGameOver when someone leaves
        if (PhotonNetwork.IsMasterClient)
            CheckGameOver(); // Master-only logic pattern :contentReference[oaicite:3]{index=3}
    }

    // Recommended robustness: if the host leaves, a new MasterClient is chosen.
    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        // Photon recommends using this for "start signal"/room-state checks. :contentReference[oaicite:4]{index=4}
        UpdateRemainingUI();
        if (PhotonNetwork.IsMasterClient)
            CheckGameOver();
    }

    // OPTIONAL (nice for your game): call this when a player “dies” but doesn't leave the room
    // (Destroying the ship is not the same as leaving the room.)
    [PunRPC]
    public void RPC_ReportDeath(int actorNumber)
    {
        if (alivePlayerMap.ContainsKey(actorNumber))
        {
            alivePlayerMap[actorNumber] = false;
            UpdateRemainingUI();

            if (PhotonNetwork.IsMasterClient)
                CheckGameOver();
        }
    }

    public void ReportLocalDeathToMaster()
    {
        // send only to master to avoid duplicates; master will evaluate win/lose
        photonView.RPC(nameof(RPC_ReportDeath), RpcTarget.MasterClient, PhotonNetwork.LocalPlayer.ActorNumber);
    }

    // 4) Game Over condition (tune for your class rules)
    private void CheckGameOver()
    {
        int playersInRoom = alivePlayerMap.Count;
        int aliveCount = alivePlayerMap.Values.Count(v => v);

        // For 2-player co-op: game over if fewer than 2 players remain OR fewer than 2 are alive
        bool gameOver = (playersInRoom < minPlayersToContinue) || (aliveCount < minPlayersToContinue);

        if (gameOver)
        {
            Debug.Log("GAME OVER condition met (state tracker).");
            // Optional next step: PhotonNetwork.LoadLevel("RoomScene") or show UI overlay, etc.
        }
    }

    private void UpdateRemainingUI()
    {
        if (playersRemainingText == null) return;

        int aliveCount = alivePlayerMap.Values.Count(v => v);
        int total = alivePlayerMap.Count;
        playersRemainingText.text = $"Players Remaining: {aliveCount}/{total}";
    }
}
