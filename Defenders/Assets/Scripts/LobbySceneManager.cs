using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbySceneManager : MonoBehaviourPunCallbacks
{
    [Header("UI")]
    public TMP_InputField roomNameInput;
    public Button createButton;
    public Button joinButton;
    public TMP_Text statusText;
    public TMP_InputField nicknameInput;
    public Button quickJoinButton;

    [Header("Room List UI")]
    public Transform roomListParent;        // ScrollView Content
    public RoomListItem roomListItemPrefab; // Prefab

    // Cache because OnRoomListUpdate is a delta, not a full list
    private readonly Dictionary<string, RoomInfo> cachedRoomList = new();
    private readonly Dictionary<string, RoomListItem> roomListItems = new();

    private const string ROOM_SCENE_NAME = "RoomScene";
    public byte maxPlayers = 2;
    string fallbackNickname;

    void Start()
    {
        statusText.text = "Connecting...";
        PhotonNetwork.AutomaticallySyncScene = true; // master loads -> others follow :contentReference[oaicite:4]{index=4}
        PhotonNetwork.GameVersion = "0.1";

        fallbackNickname = $"Pilot{Random.Range(1000, 9999)}";

        if (nicknameInput != null)
        {
            nicknameInput.onEndEdit.AddListener(OnNicknameEdited);
            if (string.IsNullOrWhiteSpace(nicknameInput.text))
                nicknameInput.text = fallbackNickname;
        }

        ApplyNicknameFromInput();

        quickJoinButton.onClick.AddListener(QuickJoin);
        createButton.onClick.AddListener(CreateRoomFromInput);
        joinButton.onClick.AddListener(JoinRoomFromInput);
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.ConnectUsingSettings(); // recommended for PUN setup :contentReference[oaicite:5]{index=5}
    }

    void OnDestroy()
    {
        if (nicknameInput != null)
            nicknameInput.onEndEdit.RemoveListener(OnNicknameEdited);
    }

    void OnNicknameEdited(string value)
    {
        SetPhotonNickname(value);
    }

    void ApplyNicknameFromInput()
    {
        string value = nicknameInput != null ? nicknameInput.text : null;
        SetPhotonNickname(value);
    }

    void SetPhotonNickname(string value)
    {
        string trimmed = string.IsNullOrWhiteSpace(value) ? fallbackNickname : value.Trim();
        PhotonNetwork.NickName = trimmed;
        if (nicknameInput != null && nicknameInput.text != trimmed)
            nicknameInput.text = trimmed;
    }

    public override void OnConnectedToMaster()
    {
        statusText.text = "Connected. Joining Lobby...";
        PhotonNetwork.JoinLobby(); // required to get room list updates :contentReference[oaicite:6]{index=6}
    }

    public override void OnJoinedLobby()
    {
        statusText.text = "In Lobby. Create or Join a room.";
        RefreshRoomListUI();
    }

    public void CreateRoomFromInput()
    {
        var roomName = roomNameInput.text.Trim();
        if (string.IsNullOrEmpty(roomName))
        {
            statusText.text = "Enter a room name.";
            return;
        }

        var options = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true
        };

        statusText.text = $"Creating room: {roomName}...";
        PhotonNetwork.CreateRoom(roomName, options, TypedLobby.Default);
    }

    public void JoinRoomFromInput()
    {
        var roomName = roomNameInput.text.Trim();
        if (string.IsNullOrEmpty(roomName))
        {
            statusText.text = "Enter a room name.";
            return;
        }

        statusText.text = $"Joining room: {roomName}...";
        PhotonNetwork.JoinRoom(roomName);
    }

    public override void OnCreatedRoom()
    {
        statusText.text = $"Room created: {PhotonNetwork.CurrentRoom.Name}";
    }

    public override void OnJoinedRoom()
    {
        statusText.text = $"Joined room: {PhotonNetwork.CurrentRoom.Name}";
        // Best practice: only MasterClient calls LoadLevel; others sync automatically :contentReference[oaicite:7]{index=7}
        if (PhotonNetwork.IsMasterClient)
            PhotonNetwork.LoadLevel(ROOM_SCENE_NAME);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        statusText.text = $"Create failed: {message} ({returnCode})";
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        statusText.text = $"Join failed: {message} ({returnCode})";
    }

    // Called with updates while you are in a lobby :contentReference[oaicite:8]{index=8}
    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        // Room list updates are incremental changes (not guaranteed “full list” every time). :contentReference[oaicite:9]{index=9}
        foreach (var info in roomList)
        {
            if (info.RemovedFromList || !info.IsOpen || !info.IsVisible)
            {
                cachedRoomList.Remove(info.Name);
            }
            else
            {
                cachedRoomList[info.Name] = info;
            }
        }

        RefreshRoomListUI();
    }

    private void RefreshRoomListUI()
    {
        // Remove UI entries that no longer exist
        var keysToRemove = new List<string>();
        foreach (var kvp in roomListItems)
        {
            if (!cachedRoomList.ContainsKey(kvp.Key))
            {
                Destroy(kvp.Value.gameObject);
                keysToRemove.Add(kvp.Key);
            }
        }
        foreach (var key in keysToRemove) roomListItems.Remove(key);

        // Add/update entries
        foreach (var kvp in cachedRoomList)
        {
            var roomName = kvp.Key;
            var info = kvp.Value;

            if (!roomListItems.TryGetValue(roomName, out var item))
            {
                item = Instantiate(roomListItemPrefab, roomListParent);
                roomListItems[roomName] = item;
            }

            item.SetRoomInfo(info, JoinRoomByName);
        }
    }

    private void JoinRoomByName(string roomName)
    {
        statusText.text = $"Joining room: {roomName}...";
        PhotonNetwork.JoinRoom(roomName);
    }

    private void QuickJoin()
    {
        statusText.text = "Quick Joining...";
        PhotonNetwork.JoinRandomRoom();
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        statusText.text = "No rooms available. Creating a new room...";
        var options = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true
        };
        PhotonNetwork.CreateRoom("Room_" + Random.Range(1000, 9999), options, TypedLobby.Default);
    }
}
