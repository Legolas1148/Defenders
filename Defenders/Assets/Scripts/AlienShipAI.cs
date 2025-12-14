using System.Collections;
using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class AlienShipAI : MonoBehaviourPun, IPunObservable
{
    [Header("Movement")]
    public float moveSpeed = 16f;
    public float turnSpeed = 4f;
    public float retargetInterval = 2f;

    [Header("Combat")]
    public Transform firePoint;
    public string bulletPrefabName = "PhotonBullet";
    public float fireCooldown = 3f;
    public int burstCount = 3;
    public float burstSpacingSeconds = 0.15f;
    public int bulletDamage = 10;

    [Header("Durability")]
    public int maxHealth = 40;
    public int scoreValue = 20;
    public int earthImpactDamage = 15;

    float nextTargetTime;
    float nextFireTime;
    int currentHealth;
    PlayerController currentTarget;
    AlienWaveSpawner ownerSpawner;
    Vector3 networkPos;
    Quaternion networkRot;

    void Awake()
    {
        currentHealth = maxHealth;
        networkPos = transform.position;
        networkRot = transform.rotation;

        var col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = false;
    }

    void Update()
    {
        if (photonView.IsMine)
        {
            Simulate();
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, networkPos, Time.deltaTime * 8f);
            transform.rotation = Quaternion.Slerp(transform.rotation, networkRot, Time.deltaTime * 8f);
        }
    }

    void Simulate()
    {
        if (Time.time >= nextTargetTime)
        {
            currentTarget = FindTarget();
            nextTargetTime = Time.time + retargetInterval;
        }

        Vector3 desiredDir = currentTarget != null ? (currentTarget.transform.position - transform.position).normalized : transform.forward;
        if (desiredDir.sqrMagnitude > 0.01f)
        {
            Quaternion desiredRot = Quaternion.LookRotation(desiredDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, turnSpeed * Time.deltaTime);
        }

        transform.position += transform.forward * moveSpeed * Time.deltaTime;

        if (currentTarget != null && Time.time >= nextFireTime)
        {
            StartCoroutine(FireBurst());
            nextFireTime = Time.time + fireCooldown;
        }
    }

    PlayerController FindTarget()
    {
        PlayerController[] players = FindObjectsOfType<PlayerController>();
        PlayerController closest = null;
        float closestDist = float.MaxValue;
        foreach (var controller in players)
        {
            if (controller == null || controller.photonView == null)
                continue;

            float sqr = (controller.transform.position - transform.position).sqrMagnitude;
            if (sqr < closestDist)
            {
                closestDist = sqr;
                closest = controller;
            }
        }

        return closest;
    }

    IEnumerator FireBurst()
    {
        if (string.IsNullOrEmpty(bulletPrefabName) || firePoint == null)
            yield break;

        for (int i = 0; i < burstCount; i++)
        {
            PhotonNetwork.Instantiate(
                bulletPrefabName,
                firePoint.position,
                firePoint.rotation,
                0,
                new object[] { -1, bulletDamage });
            yield return new WaitForSeconds(burstSpacingSeconds);
        }
    }

    public void TakeDamage(int damage)
    {
        if (!photonView.IsMine || damage <= 0 || currentHealth <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);
        if (currentHealth == 0)
            Die();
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

        if (other.TryGetComponent(out Bullet bullet))
        {
            TakeDamage(bullet.Damage);
            bullet.RequestDestroy();
        }
    }

    void Die()
    {
        if (!photonView.IsMine)
            return;

        EarthDefenseManager.Instance?.AddScore(scoreValue);
        ownerSpawner?.NotifyAlienDestroyed(this);
        ownerSpawner = null;
        PhotonNetwork.Destroy(gameObject);
    }

    public void HandleEarthImpact()
    {
        if (!photonView.IsMine)
            return;

        EarthDefenseManager.Instance?.ApplyEarthDamage(earthImpactDamage);
        ownerSpawner?.NotifyAlienDestroyed(this);
        ownerSpawner = null;
        PhotonNetwork.Destroy(gameObject);
    }

    public void SetSpawnerReference(AlienWaveSpawner spawner)
    {
        ownerSpawner = spawner;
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

    void OnDestroy()
    {
        if (PhotonNetwork.IsMasterClient && ownerSpawner != null)
            ownerSpawner.NotifyAlienDestroyed(this);
    }
}
