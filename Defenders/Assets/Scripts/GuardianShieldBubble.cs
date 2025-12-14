using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class GuardianShieldBubble : MonoBehaviourPun
{
    public float defaultLifetime = 6f;

    float deathTime;

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    void Start()
    {
        float duration = defaultLifetime;
        if (photonView.InstantiationData != null && photonView.InstantiationData.Length > 0)
            duration = (float)photonView.InstantiationData[0];

        deathTime = Time.time + Mathf.Max(1f, duration);
    }

    void Update()
    {
        if (!photonView.IsMine)
            return;

        if (Time.time >= deathTime)
            PhotonNetwork.Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        if (other.TryGetComponent(out Asteroid asteroid))
            asteroid.DestroyFromShield();
    }
}
