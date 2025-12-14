using System;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EarthDefenseManager : MonoBehaviourPunCallbacks
{
    public static EarthDefenseManager Instance { get; private set; }

    [Header("Earth State")]
    public int maxEarthIntegrity = 100;
    public Transform earthCenter;
    public Transform shieldAnchor;

    public event Action<int, int, int> StatsChanged;

    public int Integrity { get; private set; }
    public int Wave { get; private set; }
    public int Score { get; private set; }

    public Transform EarthCenter => earthCenter;
    public Transform ShieldAnchor => shieldAnchor != null ? shieldAnchor : earthCenter;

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
            Instance = null;
    }

    void Start()
    {
        SyncFromRoom();
        if (PhotonNetwork.IsMasterClient)
            BootstrapRoomProperties();
    }

    void BootstrapRoomProperties()
    {
        Room room = PhotonNetwork.CurrentRoom;
        if (room == null)
            return;

        var props = room.CustomProperties;
        Hashtable init = new();
        if (props == null || !props.ContainsKey(NetKeys.EARTH_INTEGRITY))
            init[NetKeys.EARTH_INTEGRITY] = maxEarthIntegrity;
        if (props == null || !props.ContainsKey(NetKeys.WAVE))
            init[NetKeys.WAVE] = 1;
        if (props == null || !props.ContainsKey(NetKeys.SCORE))
            init[NetKeys.SCORE] = 0;

        if (init.Count > 0)
            room.SetCustomProperties(init);
        else
            RaiseStatsChanged();
    }

    void SyncFromRoom()
    {
        Room room = PhotonNetwork.CurrentRoom;
        Integrity = ReadInt(room, NetKeys.EARTH_INTEGRITY, maxEarthIntegrity);
        Wave = ReadInt(room, NetKeys.WAVE, 1);
        Score = ReadInt(room, NetKeys.SCORE, 0);
        RaiseStatsChanged();
    }

    int ReadInt(Room room, string key, int fallback)
    {
        if (room == null || room.CustomProperties == null)
            return fallback;

        if (room.CustomProperties.TryGetValue(key, out object raw))
            return ConvertToInt(raw, fallback);
        return fallback;
    }

    int ConvertToInt(object raw, int fallback)
    {
        if (raw == null)
            return fallback;
        if (raw is int i)
            return i;
        if (raw is float f)
            return Mathf.RoundToInt(f);
        if (int.TryParse(raw.ToString(), out int parsed))
            return parsed;
        return fallback;
    }

    void RaiseStatsChanged()
    {
        StatsChanged?.Invoke(Integrity, Wave, Score);
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        bool changed = false;
        if (propertiesThatChanged.ContainsKey(NetKeys.EARTH_INTEGRITY))
        {
            Integrity = ConvertToInt(propertiesThatChanged[NetKeys.EARTH_INTEGRITY], Integrity);
            changed = true;
        }

        if (propertiesThatChanged.ContainsKey(NetKeys.WAVE))
        {
            Wave = ConvertToInt(propertiesThatChanged[NetKeys.WAVE], Wave);
            changed = true;
        }

        if (propertiesThatChanged.ContainsKey(NetKeys.SCORE))
        {
            Score = ConvertToInt(propertiesThatChanged[NetKeys.SCORE], Score);
            changed = true;
        }

        if (changed)
            RaiseStatsChanged();
    }

    public void ApplyEarthDamage(int amount)
    {
        if (!PhotonNetwork.IsMasterClient || amount <= 0)
            return;

        Room room = PhotonNetwork.CurrentRoom;
        if (room == null)
            return;

        int current = ReadInt(room, NetKeys.EARTH_INTEGRITY, maxEarthIntegrity);
        int next = Mathf.Clamp(current - amount, 0, maxEarthIntegrity);
        if (next == current)
            return;

        room.SetCustomProperties(new Hashtable { { NetKeys.EARTH_INTEGRITY, next } });

        if (next <= 0)
            HandleEarthDestroyed();
    }

    public void ApplyEarthRepair(int amount)
    {
        if (!PhotonNetwork.IsMasterClient || amount <= 0)
            return;

        Room room = PhotonNetwork.CurrentRoom;
        if (room == null)
            return;

        int current = ReadInt(room, NetKeys.EARTH_INTEGRITY, maxEarthIntegrity);
        int next = Mathf.Clamp(current + amount, 0, maxEarthIntegrity);
        if (next != current)
            room.SetCustomProperties(new Hashtable { { NetKeys.EARTH_INTEGRITY, next } });
    }

    public void AddScore(int amount)
    {
        if (!PhotonNetwork.IsMasterClient || amount <= 0)
            return;

        Room room = PhotonNetwork.CurrentRoom;
        if (room == null)
            return;

        int current = ReadInt(room, NetKeys.SCORE, 0);
        room.SetCustomProperties(new Hashtable { { NetKeys.SCORE, current + amount } });
    }

    public void SetWaveValue(int waveNumber)
    {
        if (!PhotonNetwork.IsMasterClient || waveNumber < 1)
            return;

        PhotonNetwork.CurrentRoom?.SetCustomProperties(new Hashtable { { NetKeys.WAVE, waveNumber } });
    }

    public void IncrementWave()
    {
        Room room = PhotonNetwork.CurrentRoom;
        if (room == null)
            return;

        int current = ReadInt(room, NetKeys.WAVE, Wave < 1 ? 1 : Wave);
        int next = Mathf.Max(1, current + 1);
        SetWaveValue(next);
    }

    void HandleEarthDestroyed()
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        if (GameLoopManager.Instance == null || GameLoopManager.Instance.photonView == null)
            return;

        string sceneName = SceneManager.GetActiveScene().name;
        float delay = GameLoopManager.Instance.restartDelaySeconds;
        GameLoopManager.Instance.photonView.RPC(
            nameof(GameLoopManager.RPC_RoundOverReload),
            RpcTarget.All,
            sceneName,
            delay);
    }
}
