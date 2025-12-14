using ExitGames.Client.Photon;
using Photon.Pun;
using UnityEngine;

public class InitPlayerHP : MonoBehaviour
{
    [Min(1)]
    public int maxHp = 100;

    void Start()
    {
        if (!PhotonNetwork.InRoom)
            return;

        var props = PhotonNetwork.LocalPlayer?.CustomProperties;
        if (props == null || !props.ContainsKey(NetKeys.HP))
        {
            var values = new Hashtable { { NetKeys.HP, maxHp } };
            PhotonNetwork.LocalPlayer.SetCustomProperties(values);
        }
    }
}
