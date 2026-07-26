using UnityEngine;

[DefaultExecutionOrder(-20)]
[DisallowMultipleComponent]
public class MovingPlatform : MonoBehaviour
{
    [Header("Path")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private Vector3 fallbackLocalOffset = new Vector3(0f, 0f, 5f);
    [SerializeField] private float speed = 2.25f;
    [SerializeField] private float waitAtPoint = 0.35f;
    [SerializeField] private bool playOnStart = true;

    private Vector3 startPosition;
    private Vector3 fallbackTarget;
    private int targetIndex = 1;
    private int direction = 1;
    private float waitTimer;
    private bool moving;

    public Vector3 DeltaPosition { get; private set; }

    private void Awake()
    {
        startPosition = transform.position;
        fallbackTarget = transform.TransformPoint(fallbackLocalOffset);
        moving = playOnStart;
    }

    private void Update()
    {
        Vector3 beforeMove = transform.position;

        if (moving)
        {
            TickMovement();
        }

        DeltaPosition = transform.position - beforeMove;
    }

    public void SetMoving(bool value)
    {
        moving = value;
    }

    private void TickMovement()
    {
        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        Vector3 target = GetCurrentTarget();
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target) > 0.01f)
        {
            return;
        }

        waitTimer = waitAtPoint;
        AdvanceTarget();
    }

    private Vector3 GetCurrentTarget()
    {
        if (waypoints != null && waypoints.Length > 0)
        {
            targetIndex = Mathf.Clamp(targetIndex, 0, waypoints.Length - 1);
            return waypoints[targetIndex] != null ? waypoints[targetIndex].position : transform.position;
        }

        return targetIndex == 0 ? startPosition : fallbackTarget;
    }

    private void AdvanceTarget()
    {
        if (waypoints != null && waypoints.Length > 1)
        {
            targetIndex += direction;
            if (targetIndex >= waypoints.Length)
            {
                direction = -1;
                targetIndex = waypoints.Length - 2;
            }
            else if (targetIndex < 0)
            {
                direction = 1;
                targetIndex = 1;
            }

            return;
        }

        targetIndex = targetIndex == 0 ? 1 : 0;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out PlayerMovement player))
        {
            player = other.GetComponentInParent<PlayerMovement>();
        }

        if (player != null)
        {
            player.SetCurrentPlatform(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.TryGetComponent(out PlayerMovement player))
        {
            player = other.GetComponentInParent<PlayerMovement>();
        }

        if (player != null)
        {
            player.SetCurrentPlatform(null);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        if (waypoints != null && waypoints.Length > 0)
        {
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null)
                {
                    continue;
                }

                Gizmos.DrawWireSphere(waypoints[i].position, 0.25f);
                if (i + 1 < waypoints.Length && waypoints[i + 1] != null)
                {
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
                }
            }

            return;
        }

        Vector3 start = Application.isPlaying ? startPosition : transform.position;
        Vector3 end = Application.isPlaying ? fallbackTarget : transform.TransformPoint(fallbackLocalOffset);
        Gizmos.DrawWireSphere(start, 0.25f);
        Gizmos.DrawWireSphere(end, 0.25f);
        Gizmos.DrawLine(start, end);
    }
}
