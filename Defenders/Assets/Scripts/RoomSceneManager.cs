using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RoomSceneManager : MonoBehaviourPunCallbacks
{
    [Header("UI")]
    public TMP_Text roomNameText;
    public Button leaveRoomButton;
    public Button startGameButton;
    private const string PROP_READY = "Ready";
    public const string ROLE_KEY = "role";
    public Button readyButton;
    public TMP_Text readyStateText; // optional
    private const string PROP_START_TIME = "StartTime";
    public TMP_Text countdownText;
    public float countdownSeconds = 5f;

    private double startTime = -1;
    private bool countdownRunning;

    public TMP_Text statusText; // optional (e.g. “Waiting for players…”)

    [Header("Player List UI")]
    public Transform playerListParent;          // ScrollView Content
    public PlayerListItem playerListItemPrefab; // prefab

    [Header("Scenes")]
    public string lobbySceneName = "LobbyScene";
    public string gameSceneName = "GameScene";

    private readonly Dictionary<int, PlayerListItem> itemsByActorNumber = new();

    void Awake()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
    }

    void Start()
    {
        // Wire up buttons either here or via Inspector onClick (both are acceptable). :contentReference[oaicite:5]{index=5}
        leaveRoomButton.onClick.AddListener(LeaveRoom);
        startGameButton.onClick.AddListener(StartGame);
        readyButton.onClick.AddListener(ToggleReady);

        // Ensure the local player has a Ready property set (default false)
        SetLocalReady(false);
        RefreshUI();


        RefreshRoomHeader();
        RebuildPlayerList();
        RefreshStartButtonState();
    }

    private void RefreshRoomHeader()
    {
        if (PhotonNetwork.InRoom)
        {
            roomNameText.text = $"Room: {PhotonNetwork.CurrentRoom.Name}";
        }
        else
        {
            roomNameText.text = "Room: (not in room)";
        }
    }

    private void RebuildPlayerList()
    {
        // Clear old UI
        foreach (Transform child in playerListParent)
            Destroy(child.gameObject);

        itemsByActorNumber.Clear();

        // Build from current room members
        foreach (var p in PhotonNetwork.PlayerList) // standard way to list current room players :contentReference[oaicite:6]{index=6}
        {
            var item = Instantiate(playerListItemPrefab, playerListParent);
            item.SetPlayer(p, PhotonNetwork.MasterClient);
            itemsByActorNumber[p.ActorNumber] = item;
        }

        if (statusText != null && PhotonNetwork.CurrentRoom != null)
        {
            statusText.text = $"Players: {PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}";
        }
    }

    private void RefreshStartButtonState()
    {
        bool inRoom = PhotonNetwork.InRoom;
        bool isHost = PhotonNetwork.IsMasterClient;
        bool everyoneReady = inRoom && AreAllPlayersReady();
        bool rolesChosen = inRoom && AllPlayersHaveRole();

        startGameButton.interactable = isHost && everyoneReady && rolesChosen;

        if (statusText == null) return;

        if (!inRoom)
        {
            statusText.text = "Not in a room.";
        }
        else if (!isHost)
        {
            statusText.text = "Waiting for Host to start the game...";
        }
        else if (!everyoneReady)
        {
            statusText.text = "Waiting for players to ready up...";
        }
        else if (!rolesChosen)
        {
            statusText.text = "Waiting for everyone to pick a role...";
        }
        else
        {
            statusText.text = "You are Host. You can start the game.";
        }
    }

    public void LeaveRoom()
    {
        PhotonNetwork.LeaveRoom();
    }

    public void StartGame()
    {
        // Hard guard (don’t rely only on interactable)
        if (!PhotonNetwork.IsMasterClient) return;
        if (!AreAllPlayersReady()) return;
        if (!AllPlayersHaveRole()) return;

        // Master loads; others follow because AutomaticallySyncScene is enabled. :contentReference[oaicite:8]{index=8}
        PhotonNetwork.LoadLevel(gameSceneName);
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        // Called for players already in room when someone joins :contentReference[oaicite:9]{index=9}
        RebuildPlayerList();
        RefreshStartButtonState();
        TryStartCountdownIfFull();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        // Called when a remote player leaves :contentReference[oaicite:10]{index=10}
        RebuildPlayerList();
        RefreshStartButtonState();
        CancelCountdownIfNotFull();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        // Required so Start button updates if host leaves :contentReference[oaicite:11]{index=11}
        RebuildPlayerList();
        RefreshStartButtonState();
        TryStartCountdownIfFull();
    }

    public override void OnLeftRoom()
    {
        SceneManager.LoadScene(lobbySceneName);
    }
    private void SetLocalReady(bool isReady)
    {
        var props = new Hashtable { { PROP_READY, isReady } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props); // synced update :contentReference[oaicite:2]{index=2}
    }

    private bool GetReady(Player p)
    {
        if (p.CustomProperties != null &&
            p.CustomProperties.TryGetValue(PROP_READY, out var value) &&
            value is bool b)
        {
            return b;
        }
        return false; // treat missing as not ready
    }

    private void ToggleReady()
    {
        bool current = GetReady(PhotonNetwork.LocalPlayer);
        SetLocalReady(!current);
    }

    public void SetRole(string roleName)
    {
        var props = new Hashtable { { ROLE_KEY, roleName } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }

    public override void OnPlayerPropertiesUpdate(Photon.Realtime.Player targetPlayer,
    ExitGames.Client.Photon.Hashtable changedProps)
    {
        RebuildPlayerList();
        if (changedProps == null || changedProps.Count == 0) return;

        bool readyChanged = changedProps.ContainsKey(PROP_READY);
        bool roleChanged = changedProps.ContainsKey(ROLE_KEY);

        if (readyChanged)
            RefreshUI();

        if (roleChanged && !readyChanged)
            RefreshStartButtonState();
    }

    private bool AreAllPlayersReady()
    {
        foreach (var p in PhotonNetwork.PlayerList)
            if (!GetReady(p)) return false;
        return true;
    }

    private bool AllPlayersHaveRole()
    {
        if (!PhotonNetwork.InRoom) return false;

        foreach (var p in PhotonNetwork.PlayerList)
        {
            if (p.CustomProperties == null) return false;

            if (!p.CustomProperties.TryGetValue(ROLE_KEY, out var roleObj))
                return false;

            var role = roleObj as string ?? roleObj?.ToString();
            if (string.IsNullOrWhiteSpace(role))
                return false;
        }

        return true;
    }

    private void RefreshUI()
    {
        // Update player list
        // (A) If you use a TMP_Text list:
        // playerListText.text = string.Join("\n", PhotonNetwork.PlayerList.Select(p => $"{p.NickName} {(GetReady(p) ? "[READY]" : "[NOT READY]")}"));
 
        if (readyStateText != null)
            readyStateText.text = GetReady(PhotonNetwork.LocalPlayer) ? "You: READY" : "You: NOT READY";
 
        // Start button: ONLY Master AND only when all ready and have roles
        RefreshStartButtonState();
    }

    private void TryStartCountdownIfFull()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (PhotonNetwork.CurrentRoom == null) return;

        // Only start if full and not already started
        if (PhotonNetwork.CurrentRoom.PlayerCount == PhotonNetwork.CurrentRoom.MaxPlayers &&
            !PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(PROP_START_TIME))
        {
            var props = new Hashtable { { PROP_START_TIME, PhotonNetwork.Time } }; // best practice for sync :contentReference[oaicite:7]{index=7}
            PhotonNetwork.CurrentRoom.SetCustomProperties(props); // room synced property :contentReference[oaicite:8]{index=8}
        }
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey(PROP_START_TIME))
        {
            startTime = (double)PhotonNetwork.CurrentRoom.CustomProperties[PROP_START_TIME];
            countdownRunning = true;
        }
    }

    void Update()
    {
        if (!countdownRunning || startTime < 0) return;

        double elapsed = PhotonNetwork.Time - startTime;
        double remaining = countdownSeconds - elapsed;

        if (countdownText != null)
            countdownText.text = remaining > 0 ? $"Starting in: {remaining:0.0}" : "Starting...";

        if (remaining <= 0)
        {
            countdownRunning = false;

            // Only Master should LoadLevel; others will follow via AutomaticallySyncScene :contentReference[oaicite:10]{index=10}
            if (PhotonNetwork.IsMasterClient)
                PhotonNetwork.LoadLevel(gameSceneName);
        }
    }

    private void CancelCountdownIfNotFull()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (PhotonNetwork.CurrentRoom.PlayerCount < PhotonNetwork.CurrentRoom.MaxPlayers &&
            PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(PROP_START_TIME))
        {
            var props = new Hashtable { { PROP_START_TIME, null } };
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        }
    }
}
