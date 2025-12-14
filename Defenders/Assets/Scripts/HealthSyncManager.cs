using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class HealthSyncManager : MonoBehaviourPunCallbacks
{
    public static HealthSyncManager Instance { get; private set; }

    private readonly Dictionary<int, PlayerHealth> byActor = new Dictionary<int, PlayerHealth>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        byActor.Clear();
    }

    public void Register(PlayerHealth health)
    {
        if (health == null || health.photonView == null)
            return;

        byActor[health.photonView.OwnerActorNr] = health;

        var owner = health.photonView.Owner;
        if (owner != null && owner.CustomProperties != null && owner.CustomProperties.ContainsKey(NetKeys.HP))
        {
            var raw = owner.CustomProperties[NetKeys.HP];
            int newHp = Convert.ToInt32(raw);
            health.ApplyHPFromNetwork(newHp);
        }
    }

    public void Unregister(PlayerHealth health)
    {
        if (health == null || health.photonView == null)
            return;

        byActor.Remove(health.photonView.OwnerActorNr);
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (targetPlayer == null || changedProps == null || !changedProps.ContainsKey(NetKeys.HP))
            return;

        if (!byActor.TryGetValue(targetPlayer.ActorNumber, out var health))
            return;

        int newHp = Convert.ToInt32(changedProps[NetKeys.HP]);
        health.ApplyHPFromNetwork(newHp);
    }
}
