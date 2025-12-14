using Photon.Realtime;
using TMPro;
using UnityEngine;

public class PlayerListItem : MonoBehaviour
{
    public TMP_Text playerNameText;
    public TMP_Text hostTagText; // optional

    public void SetPlayer(Player p, Player masterClient)
    {
        playerNameText.text = string.IsNullOrEmpty(p.NickName) ? $"Player {p.ActorNumber}" : p.NickName;

        string nick = string.IsNullOrEmpty(p.NickName) ? $"Player {p.ActorNumber}" : p.NickName;

        string role = "(No Role)";
        if (p.CustomProperties != null && p.CustomProperties.TryGetValue(NetKeys.ROLE, out object r))
            role = r.ToString();

        playerNameText.text = $"{nick} - {role}";
        hostTagText.text = (masterClient != null && p.ActorNumber == masterClient.ActorNumber) ? "(Host)" : "";
    }
}
