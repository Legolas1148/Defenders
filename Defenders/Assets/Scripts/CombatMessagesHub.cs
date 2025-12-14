using System;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatMessageHub : MonoBehaviourPun
{
    public static CombatMessageHub Instance { get; private set; }

    [Header("UI")]
    public TMP_Text logText;     // TMP text in your ScrollView Content
    public ScrollRect scrollRect; // optional but recommended

    [Header("Log Settings")]
    public int maxLines = 10;
    public float ttlSeconds = 8f; // <-- EXTRA FEATURE: auto-expire old messages

    private readonly List<(string msg, float time)> lines = new();

    void Awake()
    {
        Instance = this;
    }

    // Call this from gameplay code
    public void SendCombatMessage(string message)
    {
        // RPCs require a PhotonView and should target all clients :contentReference[oaicite:4]{index=4}
        photonView.RPC(nameof(RPC_AddCombatMessage), RpcTarget.All, message);
    }

    [PunRPC]
    public void RPC_AddCombatMessage(string message)
    {
        lines.Add((Timestamp() + message, Time.time));

        // Trim by count
        while (lines.Count > maxLines)
            lines.RemoveAt(0);

        RebuildText();
    }

    void Update()
    {
        // EXTRA FEATURE: expire old lines automatically
        bool removed = false;
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            if (Time.time - lines[i].time > ttlSeconds)
            {
                lines.RemoveAt(i);
                removed = true;
            }
        }
        if (removed) RebuildText();
    }

    private void RebuildText()
    {
        if (logText == null) return;

        logText.text = string.Join("\n", lines.ConvertAll(l => l.msg));

        // Auto-scroll to bottom after update (nice UX)
        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 0f;
        }
    }

    private string Timestamp()
    {
        return $"[{DateTime.Now:HH:mm:ss}] ";
    }
}
