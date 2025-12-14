using Photon.Pun;
using UnityEngine;

public enum AsteroidDeathCause
{
    PlayerDamage,
    Shield,
    Atmosphere,
    Collision
}

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class Asteroid : MonoBehaviourPun, IPunObservable
{
    [Header("Networking")]
    public float remoteSmoothing = 8f;

    Rigidbody body;
    Vector3 velocity;
    Vector3 angularVelocity;
    int sizeIndex;
    float currentHealth = 20f;
    int scoreValue = 10;
    int impactDamage = 10;
    Vector3 networkPos;
    Quaternion networkRot;
    bool initialized;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body != null)
        {
            body.useGravity = false;
            body.isKinematic = true;
        }

        networkPos = transform.position;
        networkRot = transform.rotation;
        ApplyInstantiationData(photonView.InstantiationData);
        initialized = true;
    }

    void ApplyInstantiationData(object[] data)
    {
        if (data == null)
            return;

        if (data.Length > 0)
            velocity = (Vector3)data[0];
        if (data.Length > 1)
            angularVelocity = (Vector3)data[1];
        if (data.Length > 2)
            sizeIndex = (int)data[2];
        if (data.Length > 3)
            transform.localScale = Vector3.one * (float)data[3];
        if (data.Length > 4)
            currentHealth = (float)data[4];
        if (data.Length > 5)
            scoreValue = (int)data[5];
        if (data.Length > 6)
            impactDamage = (int)data[6];
    }

    void Update()
    {
        if (!initialized)
            return;

        if (photonView.IsMine)
        {
            Vector3 nextPos = transform.position + velocity * Time.deltaTime;
            Quaternion nextRot = Quaternion.Euler(angularVelocity * Time.deltaTime) * transform.rotation;

            if (body != null)
            {
                body.MovePosition(nextPos);
                body.MoveRotation(nextRot);
            }
            else
            {
                transform.position = nextPos;
                transform.rotation = nextRot;
            }
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, networkPos, Time.deltaTime * remoteSmoothing);
            transform.rotation = Quaternion.Slerp(transform.rotation, networkRot, Time.deltaTime * remoteSmoothing);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        TryHandleCollision(collision.collider);
    }

    void OnTriggerEnter(Collider other)
    {
        TryHandleCollision(other);
    }

    void TryHandleCollision(Collider other)
    {
        if (!photonView.IsMine)
            return;

        if (other == null)
            return;

        if (other.TryGetComponent(out Bullet bullet))
        {
            TakeDamage(bullet.Damage);
            bullet.RequestDestroy();
        }
    }

    public void TakeDamage(int amount)
    {
        if (!photonView.IsMine || amount <= 0 || currentHealth <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth <= 0f)
            Die(AsteroidDeathCause.PlayerDamage);
    }

    public void DestroyFromShield()
    {
        if (!photonView.IsMine)
            return;

        Die(AsteroidDeathCause.Shield);
    }

    public void HandleEarthImpact()
    {
        if (!photonView.IsMine)
            return;

        EarthDefenseManager.Instance?.ApplyEarthDamage(impactDamage);
        Die(AsteroidDeathCause.Atmosphere);
    }

    void Die(AsteroidDeathCause cause)
    {
        if (!photonView.IsMine)
            return;

        if (cause == AsteroidDeathCause.PlayerDamage || cause == AsteroidDeathCause.Shield)
            EarthDefenseManager.Instance?.AddScore(scoreValue);

        if (cause == AsteroidDeathCause.PlayerDamage && sizeIndex > 0)
            AsteroidSpawner.Instance?.SpawnSplitChildren(this, sizeIndex - 1);

        AsteroidSpawner.Instance?.NotifyAsteroidDestroyed(this);
        PhotonNetwork.Destroy(gameObject);
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(transform.position);
            stream.SendNext(transform.rotation);
        }
        else
        {
            networkPos = (Vector3)stream.ReceiveNext();
            networkRot = (Quaternion)stream.ReceiveNext();
        }
    }
}
