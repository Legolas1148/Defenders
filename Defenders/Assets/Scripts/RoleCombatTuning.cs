using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class RoleCombatTuning : MonoBehaviourPunCallbacks
{
    [System.Serializable]
    public struct CombatConfig
    {
        public float fireRate;
        public int bulletDamage;
        public string bulletPrefabOverride;
    }

    public PlayerController controller;
    [Header("Role Combat Config")]
    public CombatConfig interceptor = new() { fireRate = 8f, bulletDamage = 16, bulletPrefabOverride = "PhotonBullet" };
    public CombatConfig guardian = new() { fireRate = 3f, bulletDamage = 32, bulletPrefabOverride = "PhotonBullet" };

    void Awake()
    {
        if (controller == null)
            controller = GetComponent<PlayerController>();
    }

    void Start()
    {
        ApplyRole(NetRoleUtility.GetRole(photonView.Owner));
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (targetPlayer != photonView.Owner || changedProps == null || !changedProps.ContainsKey(NetKeys.ROLE))
            return;

        ApplyRole(NetRoleUtility.GetRole(targetPlayer));
    }

    void ApplyRole(string roleCode)
    {
        if (controller == null)
            return;

        CombatConfig config = roleCode == NetRoles.Guardian ? guardian : interceptor;
        controller.fireRate = Mathf.Max(0.1f, config.fireRate);
        controller.bulletDamage = Mathf.Max(1, config.bulletDamage);
        if (!string.IsNullOrWhiteSpace(config.bulletPrefabOverride))
            controller.bulletPrefabName = config.bulletPrefabOverride;
    }
}
