using UnityEngine;

[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class SolidObstacle : MonoBehaviour
{
    private void Reset()
    {
        MakeSolid();
    }

    private void OnValidate()
    {
        MakeSolid();
    }

    private void Awake()
    {
        MakeSolid();
    }

    private void MakeSolid()
    {
        Collider[] colliders = GetComponents<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].enabled = true;
                colliders[i].isTrigger = false;
            }
        }

        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0 && gameObject.layer >= 0)
        {
            Physics.IgnoreLayerCollision(playerLayer, gameObject.layer, false);
        }
    }
}
