using UnityEngine;

[DisallowMultipleComponent]
public class FirstPersonBodyAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private Camera viewCamera;

    [Header("Generated Rig")]
    [SerializeField] private bool createRigOnStart = true;
    [SerializeField] private bool hidePlayerRootRenderer = true;
    [SerializeField] private Material skinMaterial;
    [SerializeField] private Material sleeveMaterial;
    [SerializeField] private Material shoeMaterial;

    [Header("Animation")]
    [SerializeField] private float handSwingAmount = 0.09f;
    [SerializeField] private float handBobAmount = 0.045f;
    [SerializeField] private float legSwingAngle = 28f;
    [SerializeField] private float sprintMultiplier = 1.35f;
    [SerializeField] private float animationSharpness = 18f;

    private Transform viewRig;
    private Transform lowerBodyRig;
    private Transform leftHand;
    private Transform rightHand;
    private Transform leftForearm;
    private Transform rightForearm;
    private Transform leftThigh;
    private Transform rightThigh;
    private Transform leftShin;
    private Transform rightShin;
    private Transform leftFoot;
    private Transform rightFoot;

    private Vector3 leftHandBase;
    private Vector3 rightHandBase;
    private Vector3 leftForearmBase;
    private Vector3 rightForearmBase;
    private Quaternion leftHandBaseRotation;
    private Quaternion rightHandBaseRotation;
    private Quaternion leftForearmBaseRotation;
    private Quaternion rightForearmBaseRotation;
    private Quaternion leftThighBaseRotation;
    private Quaternion rightThighBaseRotation;
    private Quaternion leftShinBaseRotation;
    private Quaternion rightShinBaseRotation;
    private Vector3 leftFootBase;
    private Vector3 rightFootBase;
    private Quaternion leftFootBaseRotation;
    private Quaternion rightFootBaseRotation;
    private float phase;

    private void Reset()
    {
        movement = GetComponent<PlayerMovement>();
        viewCamera = Camera.main;
    }

    private void Awake()
    {
        if (movement == null)
        {
            movement = GetComponent<PlayerMovement>();
        }

        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        if (hidePlayerRootRenderer)
        {
            HideRootRenderer();
        }

        if (createRigOnStart && Application.isPlaying)
        {
            CreateOrRefreshRig();
        }
    }

    private void LateUpdate()
    {
        if (leftHand == null || rightHand == null || leftThigh == null)
        {
            return;
        }

        TickProceduralAnimation();
    }

    public void CreateOrRefreshRig()
    {
        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        if (viewCamera == null)
        {
            return;
        }

        Material skin = skinMaterial != null ? skinMaterial : CreateRuntimeMaterial("Runtime Skin", new Color(0.92f, 0.72f, 0.55f));
        Material sleeve = sleeveMaterial != null ? sleeveMaterial : CreateRuntimeMaterial("Runtime Sleeve", new Color(0.1f, 0.2f, 0.28f));
        Material shoe = shoeMaterial != null ? shoeMaterial : CreateRuntimeMaterial("Runtime Shoe", new Color(0.04f, 0.05f, 0.06f));

        DestroyExistingRig();

        viewRig = new GameObject("Generated First Person Hands").transform;
        viewRig.SetParent(viewCamera.transform);
        viewRig.localPosition = Vector3.zero;
        viewRig.localRotation = Quaternion.identity;
        viewRig.localScale = Vector3.one;

        lowerBodyRig = new GameObject("Generated First Person Legs").transform;
        lowerBodyRig.SetParent(transform);
        lowerBodyRig.localPosition = Vector3.zero;
        lowerBodyRig.localRotation = Quaternion.identity;
        lowerBodyRig.localScale = Vector3.one;

        leftForearm = CreatePart("Left Forearm", PrimitiveType.Cube, viewRig, new Vector3(-0.32f, -0.34f, 0.54f), Quaternion.Euler(18f, -8f, -9f), new Vector3(0.13f, 0.13f, 0.45f), sleeve).transform;
        rightForearm = CreatePart("Right Forearm", PrimitiveType.Cube, viewRig, new Vector3(0.32f, -0.34f, 0.54f), Quaternion.Euler(18f, 8f, 9f), new Vector3(0.13f, 0.13f, 0.45f), sleeve).transform;
        leftHand = CreatePart("Left Hand", PrimitiveType.Sphere, viewRig, new Vector3(-0.36f, -0.36f, 0.82f), Quaternion.Euler(10f, -5f, -8f), new Vector3(0.16f, 0.11f, 0.18f), skin).transform;
        rightHand = CreatePart("Right Hand", PrimitiveType.Sphere, viewRig, new Vector3(0.36f, -0.36f, 0.82f), Quaternion.Euler(10f, 5f, 8f), new Vector3(0.16f, 0.11f, 0.18f), skin).transform;

        CreatePart("Hips", PrimitiveType.Cube, lowerBodyRig, new Vector3(0f, 0.83f, 0.04f), Quaternion.identity, new Vector3(0.48f, 0.18f, 0.24f), sleeve);
        leftThigh = CreatePart("Left Thigh", PrimitiveType.Capsule, lowerBodyRig, new Vector3(-0.17f, 0.56f, 0.05f), Quaternion.Euler(0f, 0f, 0f), new Vector3(0.12f, 0.28f, 0.12f), sleeve).transform;
        rightThigh = CreatePart("Right Thigh", PrimitiveType.Capsule, lowerBodyRig, new Vector3(0.17f, 0.56f, 0.05f), Quaternion.Euler(0f, 0f, 0f), new Vector3(0.12f, 0.28f, 0.12f), sleeve).transform;
        leftShin = CreatePart("Left Shin", PrimitiveType.Capsule, lowerBodyRig, new Vector3(-0.17f, 0.27f, 0.08f), Quaternion.Euler(0f, 0f, 0f), new Vector3(0.1f, 0.27f, 0.1f), skin).transform;
        rightShin = CreatePart("Right Shin", PrimitiveType.Capsule, lowerBodyRig, new Vector3(0.17f, 0.27f, 0.08f), Quaternion.Euler(0f, 0f, 0f), new Vector3(0.1f, 0.27f, 0.1f), skin).transform;
        leftFoot = CreatePart("Left Foot", PrimitiveType.Cube, lowerBodyRig, new Vector3(-0.17f, 0.08f, 0.22f), Quaternion.identity, new Vector3(0.16f, 0.1f, 0.32f), shoe).transform;
        rightFoot = CreatePart("Right Foot", PrimitiveType.Cube, lowerBodyRig, new Vector3(0.17f, 0.08f, 0.22f), Quaternion.identity, new Vector3(0.16f, 0.1f, 0.32f), shoe).transform;

        CacheBaseTransforms();
    }

    public void ApplyRuntimeColors(Color skinColor, Color sleeveColor, Color shoeColor)
    {
        skinMaterial = CreateRuntimeMaterial("Runtime Skin Choice", skinColor);
        sleeveMaterial = CreateRuntimeMaterial("Runtime Sleeve Choice", sleeveColor);
        shoeMaterial = CreateRuntimeMaterial("Runtime Shoe Choice", shoeColor);
        CreateOrRefreshRig();
    }

    private void TickProceduralAnimation()
    {
        float speed = movement != null ? movement.CurrentPlanarSpeed : 0f;
        bool moving = movement != null && movement.HasMoveInput && movement.IsGrounded;
        bool sprinting = movement != null && movement.IsSprinting;
        bool sliding = movement != null && movement.IsSliding;
        bool crouching = movement != null && movement.IsCrouching;
        float speed01 = Mathf.Clamp01(speed / 8.25f);
        float frequency = Mathf.Lerp(5f, 9.5f, speed01) * (sprinting ? sprintMultiplier : 1f);

        if (moving && !sliding)
        {
            phase += Time.deltaTime * frequency;
        }
        else
        {
            phase = Mathf.MoveTowards(phase, 0f, Time.deltaTime * frequency);
        }

        float swing = moving && !sliding ? Mathf.Sin(phase) : 0f;
        float oppositeSwing = -swing;
        float bob = moving && !sliding ? Mathf.Abs(Mathf.Cos(phase)) : 0f;
        float slideOffset = sliding ? 0.22f : 0f;
        float crouchOffset = crouching ? 0.08f : 0f;

        Vector3 leftHandTarget = leftHandBase + new Vector3(swing * handSwingAmount, -bob * handBobAmount - slideOffset - crouchOffset, 0f);
        Vector3 rightHandTarget = rightHandBase + new Vector3(oppositeSwing * handSwingAmount, -bob * handBobAmount - slideOffset - crouchOffset, 0f);
        Vector3 leftForearmTarget = leftForearmBase + new Vector3(swing * handSwingAmount * 0.8f, -bob * handBobAmount - slideOffset - crouchOffset, 0f);
        Vector3 rightForearmTarget = rightForearmBase + new Vector3(oppositeSwing * handSwingAmount * 0.8f, -bob * handBobAmount - slideOffset - crouchOffset, 0f);

        leftHand.localPosition = SmoothPosition(leftHand.localPosition, leftHandTarget);
        rightHand.localPosition = SmoothPosition(rightHand.localPosition, rightHandTarget);
        leftForearm.localPosition = SmoothPosition(leftForearm.localPosition, leftForearmTarget);
        rightForearm.localPosition = SmoothPosition(rightForearm.localPosition, rightForearmTarget);

        float armAngle = swing * 8f;
        leftHand.localRotation = SmoothRotation(leftHand.localRotation, leftHandBaseRotation * Quaternion.Euler(armAngle, 0f, -armAngle));
        rightHand.localRotation = SmoothRotation(rightHand.localRotation, rightHandBaseRotation * Quaternion.Euler(-armAngle, 0f, -armAngle));
        leftForearm.localRotation = SmoothRotation(leftForearm.localRotation, leftForearmBaseRotation * Quaternion.Euler(armAngle, 0f, 0f));
        rightForearm.localRotation = SmoothRotation(rightForearm.localRotation, rightForearmBaseRotation * Quaternion.Euler(-armAngle, 0f, 0f));

        float legAngle = moving && !sliding ? swing * legSwingAngle * Mathf.Lerp(0.6f, 1f, speed01) : 0f;
        float crouchLegBend = crouching ? 12f : 0f;
        float slideLegBend = sliding ? 34f : 0f;

        leftThigh.localRotation = SmoothRotation(leftThigh.localRotation, leftThighBaseRotation * Quaternion.Euler(legAngle + crouchLegBend + slideLegBend, 0f, 0f));
        rightThigh.localRotation = SmoothRotation(rightThigh.localRotation, rightThighBaseRotation * Quaternion.Euler(-legAngle + crouchLegBend + slideLegBend, 0f, 0f));
        leftShin.localRotation = SmoothRotation(leftShin.localRotation, leftShinBaseRotation * Quaternion.Euler(-legAngle * 0.55f - crouchLegBend, 0f, 0f));
        rightShin.localRotation = SmoothRotation(rightShin.localRotation, rightShinBaseRotation * Quaternion.Euler(legAngle * 0.55f - crouchLegBend, 0f, 0f));

        Vector3 leftFootTarget = leftFootBase + new Vector3(0f, moving ? bob * 0.025f : 0f, swing * 0.06f);
        Vector3 rightFootTarget = rightFootBase + new Vector3(0f, moving ? (1f - bob) * 0.025f : 0f, oppositeSwing * 0.06f);
        leftFoot.localPosition = SmoothPosition(leftFoot.localPosition, leftFootTarget);
        rightFoot.localPosition = SmoothPosition(rightFoot.localPosition, rightFootTarget);
        leftFoot.localRotation = SmoothRotation(leftFoot.localRotation, leftFootBaseRotation * Quaternion.Euler(legAngle * 0.35f, 0f, 0f));
        rightFoot.localRotation = SmoothRotation(rightFoot.localRotation, rightFootBaseRotation * Quaternion.Euler(-legAngle * 0.35f, 0f, 0f));
    }

    private void CacheBaseTransforms()
    {
        leftHandBase = leftHand.localPosition;
        rightHandBase = rightHand.localPosition;
        leftForearmBase = leftForearm.localPosition;
        rightForearmBase = rightForearm.localPosition;
        leftHandBaseRotation = leftHand.localRotation;
        rightHandBaseRotation = rightHand.localRotation;
        leftForearmBaseRotation = leftForearm.localRotation;
        rightForearmBaseRotation = rightForearm.localRotation;
        leftThighBaseRotation = leftThigh.localRotation;
        rightThighBaseRotation = rightThigh.localRotation;
        leftShinBaseRotation = leftShin.localRotation;
        rightShinBaseRotation = rightShin.localRotation;
        leftFootBase = leftFoot.localPosition;
        rightFootBase = rightFoot.localPosition;
        leftFootBaseRotation = leftFoot.localRotation;
        rightFootBaseRotation = rightFoot.localRotation;
    }

    private GameObject CreatePart(string partName, PrimitiveType primitiveType, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(primitiveType);
        part.name = partName;
        part.transform.SetParent(parent);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = localRotation;
        part.transform.localScale = localScale;

        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null)
        {
            DestroyGeneratedObject(partCollider);
        }

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        return part;
    }

    private void DestroyExistingRig()
    {
        Transform existingHands = viewCamera.transform.Find("Generated First Person Hands");
        if (existingHands != null)
        {
            DestroyGeneratedObject(existingHands.gameObject);
        }

        Transform existingLegs = transform.Find("Generated First Person Legs");
        if (existingLegs != null)
        {
            DestroyGeneratedObject(existingLegs.gameObject);
        }
    }

    private void HideRootRenderer()
    {
        Renderer rootRenderer = GetComponent<Renderer>();
        if (rootRenderer != null)
        {
            rootRenderer.enabled = false;
        }
    }

    private Vector3 SmoothPosition(Vector3 current, Vector3 target)
    {
        return Vector3.Lerp(current, target, 1f - Mathf.Exp(-animationSharpness * Time.deltaTime));
    }

    private Quaternion SmoothRotation(Quaternion current, Quaternion target)
    {
        return Quaternion.Slerp(current, target, 1f - Mathf.Exp(-animationSharpness * Time.deltaTime));
    }

    private static Material CreateRuntimeMaterial(string materialName, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.name = materialName;
        material.color = color;

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        return material;
    }

    private static void DestroyGeneratedObject(Object target)
    {
        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }
}
