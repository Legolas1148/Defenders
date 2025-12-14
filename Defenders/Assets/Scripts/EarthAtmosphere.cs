using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EarthAtmosphere : MonoBehaviour
{
    void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        if (other.TryGetComponent(out Asteroid asteroid))
        {
            asteroid.HandleEarthImpact();
            return;
        }

        if (other.TryGetComponent(out AlienShipAI alien))
        {
            alien.HandleEarthImpact();
        }
    }
}
