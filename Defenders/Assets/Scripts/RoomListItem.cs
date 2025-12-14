using System;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomListItem : MonoBehaviour
{
    public TMP_Text label;
    public Button button;

    private string roomName;
    private Action<string> onClickJoin;

    public void SetRoomInfo(RoomInfo info, Action<string> onClickJoinCallback)
    {
        roomName = info.Name;
        onClickJoin = onClickJoinCallback;

        label.text = $"{info.Name} ({info.PlayerCount}/{info.MaxPlayers})";

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClickJoin?.Invoke(roomName));
    }
}
