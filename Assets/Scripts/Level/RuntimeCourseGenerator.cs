using UnityEngine;

public static class RuntimeCourseGenerator
{
    private const string RuntimeRootName = "Runtime Generated Extra Levels";

    public static void EnsureMinimumLevels(int totalLevels)
    {
        EnsureGameplayLayerCollisions();

        if (totalLevels >= 2 && GameObject.Find("Level 2 Start Platform") == null)
        {
            CreateLevel2();
        }

        if (totalLevels >= 3 && GameObject.Find("Level 3 Start Platform") == null)
        {
            CreateLevel3();
        }
    }

    private static void CreateLevel2()
    {
        Transform root = GetOrCreateRoot();
        Material path = CreateMaterial("Runtime Level Path", new Color(0.24f, 0.29f, 0.32f, 1f), false);
        Material obstacle = CreateMaterial("Runtime Coral Obstacle", new Color(0.95f, 0.28f, 0.2f, 1f), false);
        Material climbable = CreateMaterial("Runtime Green Climbable", new Color(0.18f, 0.72f, 0.42f, 1f), false);
        Material checkpoint = CreateMaterial("Runtime Transparent Checkpoint", new Color(0.1f, 0.8f, 1f, 0.14f), true);
        Material finish = CreateMaterial("Runtime Gold Finish", new Color(1f, 0.76f, 0.18f, 0.78f), true);

        CreateSpawnPoint("Level 2 Start Spawn Point", new Vector3(80f, 1.1f, -2.4f), root);
        CreateSolidCube("Level 2 Start Platform", new Vector3(80f, -0.1f, 0f), new Vector3(8f, 0.2f, 8f), Quaternion.identity, path, "Ground", root);
        CreateCourseStart(2, "Level 2 Start Timer Trigger", new Vector3(80f, 1f, 3.5f), new Vector3(7f, 2f, 0.4f), checkpoint, root);
        CreateCheckpoint("Checkpoint 09 - Level 2 Start", 9, new Vector3(80f, 1f, 4.6f), new Vector3(80f, 1.1f, 1.4f), 0f, checkpoint, root);

        CreateSolidCube("Level 2 Narrow Platform A", new Vector3(80f, 0.25f, 14f), new Vector3(4.5f, 0.5f, 5f), Quaternion.identity, path, "Ground", root);
        CreateSolidCube("Level 2 Narrow Platform B", new Vector3(83.5f, 0.75f, 23f), new Vector3(4f, 0.5f, 5f), Quaternion.identity, path, "Ground", root);
        CreateSolidCube("Level 2 Vault Block", new Vector3(83.5f, 1.45f, 31f), new Vector3(2.8f, 1.1f, 0.8f), Quaternion.identity, obstacle, "Obstacle", root);
        CreateSolidCube("Level 2 Landing Platform", new Vector3(83.5f, 0.9f, 36f), new Vector3(5f, 0.4f, 6f), Quaternion.identity, path, "Ground", root);
        CreateCheckpoint("Checkpoint 10 - Level 2 Gaps", 10, new Vector3(83.5f, 2f, 36f), new Vector3(83.5f, 1.35f, 33.8f), 0f, checkpoint, root);

        CreateSolidCube("Level 2 Climb Ledge", new Vector3(83.5f, 1.65f, 48f), new Vector3(5f, 2.5f, 2.3f), Quaternion.identity, climbable, "Climbable", root);
        CreateSolidCube("Level 2 High Platform", new Vector3(83.5f, 3.0f, 54f), new Vector3(5f, 0.4f, 7f), Quaternion.identity, path, "Ground", root);
        CreateCheckpoint("Checkpoint 11 - Level 2 Ledge", 11, new Vector3(83.5f, 4.25f, 54f), new Vector3(83.5f, 3.55f, 51.5f), 0f, checkpoint, root);

        CreateSolidCube("Level 2 Left Tilted Run", new Vector3(81.4f, 3.25f, 66f), new Vector3(2.5f, 0.32f, 13f), Quaternion.Euler(0f, 0f, -22f), path, "Ground", root);
        CreateSolidCube("Level 2 Right Tilted Run", new Vector3(85.6f, 3.25f, 66f), new Vector3(2.5f, 0.32f, 13f), Quaternion.Euler(0f, 0f, 22f), path, "Ground", root);
        CreateSolidCube("Level 2 Final Beam", new Vector3(83.5f, 3.1f, 77f), new Vector3(0.65f, 0.3f, 11f), Quaternion.identity, path, "Ground", root);
        CreateCheckpoint("Checkpoint 12 - Level 2 Wall Run", 12, new Vector3(83.5f, 4.6f, 73f), new Vector3(83.5f, 3.8f, 70.5f), 0f, checkpoint, root);
        CreateFinishArea(2, "Level 2 Finish Area", new Vector3(83.5f, 4.1f, 84f), new Vector3(7f, 2.3f, 1f), finish, root);
    }

    private static void CreateLevel3()
    {
        Transform root = GetOrCreateRoot();
        Material path = CreateMaterial("Runtime Level Path", new Color(0.24f, 0.29f, 0.32f, 1f), false);
        Material obstacle = CreateMaterial("Runtime Coral Obstacle", new Color(0.95f, 0.28f, 0.2f, 1f), false);
        Material climbable = CreateMaterial("Runtime Green Climbable", new Color(0.18f, 0.72f, 0.42f, 1f), false);
        Material checkpoint = CreateMaterial("Runtime Transparent Checkpoint", new Color(0.1f, 0.8f, 1f, 0.14f), true);
        Material finish = CreateMaterial("Runtime Gold Finish", new Color(1f, 0.76f, 0.18f, 0.78f), true);

        CreateSpawnPoint("Level 3 Start Spawn Point", new Vector3(160f, 1.1f, -2.4f), root);
        CreateSolidCube("Level 3 Start Platform", new Vector3(160f, -0.1f, 0f), new Vector3(7f, 0.2f, 7f), Quaternion.identity, path, "Ground", root);
        CreateCourseStart(3, "Level 3 Start Timer Trigger", new Vector3(160f, 1f, 3.4f), new Vector3(6.5f, 2f, 0.4f), checkpoint, root);
        CreateCheckpoint("Checkpoint 13 - Level 3 Start", 13, new Vector3(160f, 1f, 4.3f), new Vector3(160f, 1.1f, 1.2f), 0f, checkpoint, root);

        CreateSolidCube("Level 3 Zig Platform A", new Vector3(164f, 0.45f, 14f), new Vector3(3.5f, 0.45f, 4.5f), Quaternion.identity, path, "Ground", root);
        CreateSolidCube("Level 3 Zig Platform B", new Vector3(157f, 0.85f, 24f), new Vector3(3.2f, 0.45f, 4.2f), Quaternion.identity, path, "Ground", root);
        CreateSolidCube("Level 3 Zig Platform C", new Vector3(164f, 1.15f, 34f), new Vector3(3f, 0.45f, 4f), Quaternion.identity, path, "Ground", root);
        CreateCheckpoint("Checkpoint 14 - Level 3 Zigzag", 14, new Vector3(164f, 2.35f, 34f), new Vector3(162f, 1.5f, 31.5f), 25f, checkpoint, root);

        CreateSolidCube("Level 3 Tall Vault", new Vector3(164f, 1.75f, 43f), new Vector3(2.4f, 1.25f, 0.8f), Quaternion.identity, obstacle, "Obstacle", root);
        CreateSolidCube("Level 3 High Climb Ledge", new Vector3(164f, 2.25f, 52f), new Vector3(4.5f, 3.2f, 2.2f), Quaternion.identity, climbable, "Climbable", root);
        CreateSolidCube("Level 3 Upper Platform", new Vector3(164f, 4f, 59f), new Vector3(4.5f, 0.4f, 7f), Quaternion.identity, path, "Ground", root);
        CreateCheckpoint("Checkpoint 15 - Level 3 High Ledge", 15, new Vector3(164f, 4.9f, 59f), new Vector3(164f, 4.1f, 56.5f), 0f, checkpoint, root);

        CreateSolidCube("Level 3 Thin Beam A", new Vector3(166f, 4.05f, 71f), new Vector3(0.55f, 0.28f, 10f), Quaternion.Euler(0f, 18f, 0f), path, "Ground", root);
        CreateSolidCube("Level 3 Thin Beam B", new Vector3(161f, 4.25f, 83f), new Vector3(0.5f, 0.28f, 10f), Quaternion.Euler(0f, -25f, 0f), path, "Ground", root);
        CreateCheckpoint("Checkpoint 16 - Level 3 Wall Run", 16, new Vector3(161f, 4.95f, 83f), new Vector3(161f, 4.1f, 80.5f), 0f, checkpoint, root);

        CreateSolidCube("Level 3 Final Platform", new Vector3(166f, 4.8f, 96f), new Vector3(5f, 0.4f, 5f), Quaternion.identity, path, "Ground", root);
        CreateCheckpoint("Checkpoint 17 - Level 3 Final", 17, new Vector3(166f, 5.75f, 96f), new Vector3(166f, 4.9f, 93.5f), 315f, checkpoint, root);
        CreateFinishArea(3, "Level 3 Finish Area", new Vector3(166f, 5.9f, 101f), new Vector3(7f, 2.3f, 1f), finish, root);
    }

    private static Transform GetOrCreateRoot()
    {
        GameObject root = GameObject.Find(RuntimeRootName);
        if (root == null)
        {
            root = new GameObject(RuntimeRootName);
        }

        return root.transform;
    }

    private static Transform CreateSpawnPoint(string name, Vector3 position, Transform parent)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null)
        {
            return existing.transform;
        }

        GameObject spawn = new GameObject(name);
        spawn.transform.SetParent(parent);
        spawn.transform.SetPositionAndRotation(position, Quaternion.identity);
        return spawn.transform;
    }

    private static GameObject CreateSolidCube(string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material, string layerName, Transform parent)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent);
        cube.transform.SetPositionAndRotation(position, rotation);
        cube.transform.localScale = scale;
        cube.layer = GetLayer(layerName);

        Renderer renderer = cube.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        Collider collider = cube.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = true;
            collider.isTrigger = false;
        }

        if (cube.GetComponent<SolidObstacle>() == null)
        {
            cube.AddComponent<SolidObstacle>();
        }

        return cube;
    }

    private static CourseStart CreateCourseStart(int levelNumber, string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        CourseStart start = CreateTrigger<CourseStart>(name, position, scale, material, parent);
        start.Configure(GameManager.Instance, levelNumber, false);
        return start;
    }

    private static FinishArea CreateFinishArea(int levelNumber, string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        FinishArea finish = CreateTrigger<FinishArea>(name, position, scale, material, parent);
        finish.Configure(GameManager.Instance, levelNumber);
        return finish;
    }

    private static Checkpoint CreateCheckpoint(string name, int index, Vector3 triggerPosition, Vector3 spawnPosition, float spawnYaw, Material material, Transform parent)
    {
        Checkpoint checkpoint = CreateTrigger<Checkpoint>(name, triggerPosition, new Vector3(6.5f, 3f, 3f), material, parent);
        Transform spawn = new GameObject("Spawn Point").transform;
        spawn.SetParent(checkpoint.transform);
        spawn.SetPositionAndRotation(spawnPosition, Quaternion.Euler(0f, spawnYaw, 0f));
        checkpoint.Configure(index, $"Checkpoint {index:00}", spawn, checkpoint.GetComponentsInChildren<Renderer>());
        return checkpoint;
    }

    private static T CreateTrigger<T>(string name, Vector3 position, Vector3 scale, Material material, Transform parent) where T : Component
    {
        GameObject trigger = GameObject.CreatePrimitive(PrimitiveType.Cube);
        trigger.name = name;
        trigger.transform.SetParent(parent);
        trigger.transform.SetPositionAndRotation(position, Quaternion.identity);
        trigger.transform.localScale = scale;
        trigger.layer = GetLayer("Checkpoint");

        Renderer renderer = trigger.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        Collider collider = trigger.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = true;
            collider.isTrigger = true;
        }

        Rigidbody body = trigger.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        return trigger.AddComponent<T>();
    }

    private static Material CreateMaterial(string name, Color color, bool transparent)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.name = name;
        material.color = color;

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        return material;
    }

    private static int GetLayer(string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName);
        return layer >= 0 ? layer : 0;
    }

    private static void EnsureGameplayLayerCollisions()
    {
        int playerLayer = LayerMask.NameToLayer("Player");
        int checkpointLayer = LayerMask.NameToLayer("Checkpoint");
        int groundLayer = LayerMask.NameToLayer("Ground");
        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        int climbableLayer = LayerMask.NameToLayer("Climbable");
        int movingLayer = LayerMask.NameToLayer("MovingPlatform");

        if (playerLayer < 0)
        {
            return;
        }

        SetCollision(playerLayer, checkpointLayer, false);
        SetCollision(playerLayer, groundLayer, false);
        SetCollision(playerLayer, obstacleLayer, false);
        SetCollision(playerLayer, climbableLayer, false);
        SetCollision(playerLayer, movingLayer, false);
    }

    private static void SetCollision(int layerA, int layerB, bool ignored)
    {
        if (layerA >= 0 && layerB >= 0)
        {
            Physics.IgnoreLayerCollision(layerA, layerB, ignored);
        }
    }
}
