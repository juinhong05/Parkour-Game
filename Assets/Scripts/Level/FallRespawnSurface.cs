using UnityEngine;

[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class FallRespawnSurface : MonoBehaviour
{
    [SerializeField] private float respawnCooldown = 0.25f;

    private float nextRespawnTime;

    private void Reset()
    {
        Collider surfaceCollider = GetComponent<Collider>();
        surfaceCollider.isTrigger = false;
    }

    private void Awake()
    {
        Collider surfaceCollider = GetComponent<Collider>();
        surfaceCollider.isTrigger = false;
    }

    public void RespawnPlayerFromSurface(PlayerMovement player)
    {
        if (player == null || RespawnManager.Instance == null || Time.unscaledTime < nextRespawnTime)
        {
            return;
        }

        nextRespawnTime = Time.unscaledTime + respawnCooldown;
        RespawnManager.Instance.RespawnPlayer();
    }

    private void OnTriggerEnter(Collider other)
    {
        TryRespawn(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryRespawn(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision != null)
        {
            TryRespawn(collision.collider);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision != null)
        {
            TryRespawn(collision.collider);
        }
    }

    private void TryRespawn(Collider other)
    {
        if (other == null)
        {
            return;
        }

        if (!other.TryGetComponent(out PlayerMovement player))
        {
            player = other.GetComponentInParent<PlayerMovement>();
        }

        RespawnPlayerFromSurface(player);
    }
}
