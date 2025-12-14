using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class PlayerHealth : MonoBehaviourPun
{
    [Min(1)]
    public int maxHp = 100;

    public int CurrentHp { get; private set; }

    [Header("UI")]
    public HealthBarUI healthBar;

    [Header("Death Handling")]
    public float respawnDelay = 3f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        CurrentHp = maxHp;
        if (healthBar != null)
        {
            healthBar.SetValue(CurrentHp, maxHp, tookDamage: false);
        }

        if (HealthSyncManager.Instance != null)
        {
            HealthSyncManager.Instance.Register(this);
        }
        else
        {
            Debug.LogWarning("PlayerHealth: Missing HealthSyncManager in scene.");
        }

        if (photonView.IsMine && PhotonNetwork.InRoom)
        {
            var props = PhotonNetwork.LocalPlayer?.CustomProperties;
            if (props == null || !props.ContainsKey(NetKeys.HP))
            {
                PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { NetKeys.HP, maxHp } });
            }
        }
    }

    void OnDestroy()
    {
        if (HealthSyncManager.Instance != null)
        {
            HealthSyncManager.Instance.Unregister(this);
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void TakeDamage(int damage)
    {
        if (!photonView.IsMine || damage <= 0 || CurrentHp <= 0)
            return;

        int newHp = Mathf.Clamp(CurrentHp - damage, 0, maxHp);
        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { NetKeys.HP, newHp } });

        if (newHp <= 0)
        {
            var controller = GetComponent<PlayerController>();
            controller?.Die();

            GameSceneManager.Instance?.QueueRespawn(respawnDelay);
            PhotonNetwork.Destroy(gameObject);
        }
    }

    public void ApplyHPFromNetwork(int newHp)
    {
        int oldHp = CurrentHp;
        CurrentHp = Mathf.Clamp(newHp, 0, maxHp);

        if (healthBar != null)
        {
            healthBar.SetValue(CurrentHp, maxHp, CurrentHp < oldHp);
        }
    }

    public void OnHitByBullet(int attackerActorNumber, int damage, bool killed)
    {
        if (!photonView.IsMine || CombatMessageHub.Instance == null || PhotonNetwork.CurrentRoom == null)
            return;

        Player attacker = PhotonNetwork.CurrentRoom.GetPlayer(attackerActorNumber);
        Player victim = photonView.Owner;

        string attackerName = SafeName(attacker);
        string victimName = SafeName(victim);

        string msg = killed
            ? $"{attackerName} eliminated {victimName}!"
            : $"{attackerName} hit {victimName} (-{damage} HP)";

        CombatMessageHub.Instance.SendCombatMessage(msg);
    }

    private string SafeName(Player p)
    {
        if (p == null) return "Unknown";
        return string.IsNullOrWhiteSpace(p.NickName) ? $"Player {p.ActorNumber}" : p.NickName;
    }
}
