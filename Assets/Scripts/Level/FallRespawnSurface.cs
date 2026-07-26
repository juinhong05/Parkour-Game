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
        if (player == null || RespawnManager.Instance == null || Time.time < nextRespawnTime)
        {
            return;
        }

        nextRespawnTime = Time.time + respawnCooldown;
        RespawnManager.Instance.RespawnPlayer();
    }
}
