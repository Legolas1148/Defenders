using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    public Slider slider;
    public Image fillImage;      // the bar fill image
    public TMP_Text hpText;      // optional

    public void SetValue(int hp, int maxHp, bool tookDamage)
    {
        float t = (maxHp <= 0) ? 0f : (float)hp / maxHp;
        if (slider != null)
            slider.value = t;

        if (hpText != null)
            hpText.text = $"{hp}/{maxHp}";

        if (tookDamage)
            StartCoroutine(FlashRed());
    }

    private IEnumerator FlashRed()
    {
        if (fillImage == null) yield break;

        var original = fillImage.color;
        fillImage.color = Color.red;
        yield return new WaitForSeconds(0.12f);
        fillImage.color = original;
    }
}
