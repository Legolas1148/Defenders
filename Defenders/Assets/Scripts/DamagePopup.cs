using TMPro;
using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    public TMP_Text text;
    public float floatSpeed = 1.5f;
    public float life = 0.75f;

    float t;
    Color baseColor;

    void Awake()
    {
        if (!text) text = GetComponent<TMP_Text>();
        baseColor = text.color;
    }

    public void Init(int amount)
    {
        text.text = $"-{amount}";
    }

    void Update()
    {
        t += Time.deltaTime;
        transform.position += Vector3.up * (floatSpeed * Time.deltaTime);

        float a = Mathf.Clamp01(1f - (t / life));
        var c = baseColor; c.a = a;
        text.color = c;

        if (t >= life) Destroy(gameObject);
    }
}
