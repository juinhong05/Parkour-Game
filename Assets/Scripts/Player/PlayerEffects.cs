using UnityEngine;

[DisallowMultipleComponent]
public class PlayerEffects : MonoBehaviour
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerParkour parkour;
    [SerializeField] private ParticleSystem landingEffectPrefab;
    [SerializeField] private ParticleSystem slideEffectPrefab;
    [SerializeField] private ParticleSystem vaultEffectPrefab;
    [SerializeField] private ParticleSystem climbEffectPrefab;
    [SerializeField] private Transform effectOrigin;

    private ParticleSystem activeSlideEffect;

    private void Reset()
    {
        movement = GetComponent<PlayerMovement>();
        parkour = GetComponent<PlayerParkour>();
        effectOrigin = transform;
    }

    private void Awake()
    {
        if (movement == null)
        {
            movement = GetComponent<PlayerMovement>();
        }

        if (parkour == null)
        {
            parkour = GetComponent<PlayerParkour>();
        }
    }

    private void OnEnable()
    {
        if (movement != null)
        {
            movement.Landed += HandleLanded;
            movement.SlideStarted += HandleSlideStarted;
            movement.SlideEnded += HandleSlideEnded;
        }

        if (parkour != null)
        {
            parkour.ActionStarted += HandleParkourActionStarted;
        }
    }

    private void OnDisable()
    {
        if (movement != null)
        {
            movement.Landed -= HandleLanded;
            movement.SlideStarted -= HandleSlideStarted;
            movement.SlideEnded -= HandleSlideEnded;
        }

        if (parkour != null)
        {
            parkour.ActionStarted -= HandleParkourActionStarted;
        }
    }

    private void HandleLanded(float impactSpeed)
    {
        Spawn(landingEffectPrefab, transform.position);
    }

    private void HandleSlideStarted()
    {
        if (slideEffectPrefab == null)
        {
            return;
        }

        activeSlideEffect = Instantiate(slideEffectPrefab, GetEffectPosition(), Quaternion.identity, transform);
    }

    private void HandleSlideEnded()
    {
        if (activeSlideEffect == null)
        {
            return;
        }

        activeSlideEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        Destroy(activeSlideEffect.gameObject, 2f);
        activeSlideEffect = null;
    }

    private void HandleParkourActionStarted(PlayerParkour.ParkourAction action)
    {
        if (action == PlayerParkour.ParkourAction.Vault)
        {
            Spawn(vaultEffectPrefab, GetEffectPosition());
        }
        else if (action == PlayerParkour.ParkourAction.Climb)
        {
            Spawn(climbEffectPrefab, GetEffectPosition());
        }
    }

    private Vector3 GetEffectPosition()
    {
        return effectOrigin != null ? effectOrigin.position : transform.position;
    }

    private static void Spawn(ParticleSystem prefab, Vector3 position)
    {
        if (prefab == null)
        {
            return;
        }

        ParticleSystem instance = Instantiate(prefab, position, Quaternion.identity);
        Destroy(instance.gameObject, 3f);
    }
}
