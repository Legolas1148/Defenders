using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;

public class RoleSelectUI : MonoBehaviourPunCallbacks
{
    public TMP_Text myRoleText;
    [SerializeField]
    private string interceptorDisplayName = "Interceptor";
    [SerializeField]
    private string guardianDisplayName = "Guardian";

    public void SelectInterceptor() => SetRole(NetRoles.Interceptor);
    public void SelectGuardian() => SetRole(NetRoles.Guardian);

    void Start()
    {
        if (PhotonNetwork.InRoom)
        {
            UpdateLabel(NetRoleUtility.GetRole(PhotonNetwork.LocalPlayer));
        }
    }

    private void SetRole(string roleCode)
    {
        if (!PhotonNetwork.InRoom) return;

        var props = new Hashtable { { NetKeys.ROLE, roleCode } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        UpdateLabel(roleCode);
    }

    void UpdateLabel(string roleCode)
    {
        if (myRoleText == null)
            return;

        string label = roleCode == NetRoles.Guardian ? guardianDisplayName : interceptorDisplayName;
        myRoleText.text = $"Selected: {label}";
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (!photonView.IsMine || targetPlayer != PhotonNetwork.LocalPlayer)
            return;

        if (changedProps != null && changedProps.ContainsKey(NetKeys.ROLE))
        {
            string roleCode = changedProps[NetKeys.ROLE] as string ?? NetRoles.Interceptor;
            UpdateLabel(roleCode);
        }
    }
}
