using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(PhotonView), typeof(Rigidbody), typeof(Collider))]
public class Bullet : MonoBehaviourPun
{
    public float speed = 18f;
    public float lifeTime = 2.0f;

    private Rigidbody rb;
    public int OwnerActorNumber { get; private set; } = -1;
    public int Damage { get; private set; } = 20;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        // Read instantiation data (who fired)
        if (photonView.InstantiationData != null && photonView.InstantiationData.Length > 0)
        {
            OwnerActorNumber = (int)photonView.InstantiationData[0];
            if (photonView.InstantiationData.Length > 1)
                Damage = (int)photonView.InstantiationData[1];
        }

        // Only the owner sets initial velocity (prevents "double push")
        if (photonView.IsMine)
        {
            rb.linearVelocity = transform.forward * speed;
            Invoke(nameof(DestroySelfNetworked), lifeTime);
        }
    }

    public void RequestDestroy()
    {
        // Allow other clients to request the bullet owner to destroy the projectile immediately on hit
        if (photonView.IsMine)
        {
            DestroySelfNetworked();
        }
        else if (photonView.Owner != null)
        {
            photonView.RPC(nameof(RpcDestroyBullet), photonView.Owner);
        }
    }

    [PunRPC]
    void RpcDestroyBullet()
    {
        DestroySelfNetworked();
    }

    void DestroySelfNetworked()
    {
        // Use PhotonNetwork.Destroy so everyone removes it (not Unity Destroy)
        if (photonView.IsMine)
            PhotonNetwork.Destroy(gameObject);
    }
}
