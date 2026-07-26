using UnityEngine;

[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class FallResetZone : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out PlayerMovement player))
        {
            player = other.GetComponentInParent<PlayerMovement>();
        }

        if (player != null && RespawnManager.Instance != null)
        {
            RespawnManager.Instance.RespawnPlayer();
        }
    }
}
