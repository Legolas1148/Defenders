using TMPro;
using UnityEngine;

public class EarthDefenseUI : MonoBehaviour
{
    public TMP_Text integrityText;
    public TMP_Text waveText;
    public TMP_Text scoreText;

    void OnEnable()
    {
        Subscribe();
        RefreshImmediate();
    }

    void OnDisable()
    {
        if (EarthDefenseManager.Instance != null)
            EarthDefenseManager.Instance.StatsChanged -= HandleStatsChanged;
    }

    void Subscribe()
    {
        if (EarthDefenseManager.Instance != null)
            EarthDefenseManager.Instance.StatsChanged += HandleStatsChanged;
    }

    void RefreshImmediate()
    {
        if (EarthDefenseManager.Instance != null)
            HandleStatsChanged(EarthDefenseManager.Instance.Integrity, EarthDefenseManager.Instance.Wave, EarthDefenseManager.Instance.Score);
        else
            HandleStatsChanged(0, 0, 0);
    }

    void HandleStatsChanged(int integrity, int wave, int score)
    {
        if (integrityText != null)
            integrityText.text = $"Earth Integrity: {integrity}%";

        if (waveText != null)
            waveText.text = $"Wave: {Mathf.Max(1, wave)}";

        if (scoreText != null)
            scoreText.text = $"Score: {Mathf.Max(0, score)}";
    }
}
