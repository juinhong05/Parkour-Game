using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class ParkourCourseBuilder
{
    private const string RootName = "Generated Beginner Parkour Course";

    [MenuItem("Tools/Parkour Game/Create Beginner Course")]
    public static void CreateBeginnerCourse()
    {
        EnsureTagsAndLayers();
        EnsureGameplayLayerCollisions();

        GameObject existingRoot = GameObject.Find(RootName);
        if (existingRoot != null)
        {
            bool replace = EditorUtility.DisplayDialog(
                "Replace generated course?",
                "A generated course already exists in this scene. Replace it?",
                "Replace",
                "Cancel");

            if (!replace)
            {
                return;
            }

            Object.DestroyImmediate(existingRoot);
        }

        Material ground = GetOrCreateMaterial("M_Ground_Graphite", new Color(0.18f, 0.2f, 0.22f));
        Material path = GetOrCreateMaterial("M_Path_Slate", new Color(0.25f, 0.3f, 0.33f));
        Material obstacle = GetOrCreateMaterial("M_Obstacle_Coral", new Color(0.95f, 0.28f, 0.2f));
        Material climbable = GetOrCreateMaterial("M_Climbable_Green", new Color(0.18f, 0.72f, 0.42f));
        Material wallRun = GetOrCreateMaterial("M_WallRun_Blue", new Color(0.1f, 0.45f, 0.95f));
        Material checkpoint = GetOrCreateMaterial("M_Checkpoint_Cyan", new Color(0.1f, 0.8f, 1f, 0.16f));
        Material finish = GetOrCreateMaterial("M_Finish_Gold", new Color(1f, 0.76f, 0.18f));
        Material arrow = GetOrCreateMaterial("M_Path_Arrow", new Color(1f, 0.93f, 0.22f));
        Material fallReset = GetOrCreateMaterial("M_Fall_Reset_Red", new Color(1f, 0.08f, 0.06f, 0.35f));
        Material skin = GetOrCreateMaterial("M_Player_Skin", new Color(0.92f, 0.72f, 0.55f));
        Material sleeve = GetOrCreateMaterial("M_Player_Dark_Sleeves", new Color(0.1f, 0.2f, 0.28f));
        Material shoe = GetOrCreateMaterial("M_Player_Shoes", new Color(0.04f, 0.05f, 0.06f));

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Create beginner parkour course");

        CreateLighting(root.transform);
        PlayerMovement player = CreatePlayer(root.transform, skin, sleeve, shoe);
        FirstPersonCamera cameraController = CreateCamera(root.transform, player);
        CreateGameSystems(root.transform, player, cameraController);

        CreateCube("Start Platform", new Vector3(0f, -0.1f, 0f), new Vector3(8f, 0.2f, 8f), Quaternion.identity, path, "Ground", root.transform);
        CreateCourseStart(1, "Level 1 Start Timer Trigger", new Vector3(0f, 1f, 3.5f), new Vector3(7f, 2f, 0.4f), checkpoint, root.transform);
        CreateCheckpoint("Checkpoint 01 - Start", 1, new Vector3(0f, 1f, 4.5f), new Vector3(0f, 1.1f, 1.5f), root.transform, checkpoint);

        CreateCube("Vault Runway", new Vector3(0f, -0.1f, 10f), new Vector3(7f, 0.2f, 14f), Quaternion.identity, path, "Ground", root.transform);
        CreateCube("Vault Block A", new Vector3(0f, 0.45f, 9f), new Vector3(3.2f, 0.9f, 0.8f), Quaternion.identity, obstacle, "Obstacle", root.transform);
        CreateCube("Vault Block B", new Vector3(-1.5f, 0.35f, 13f), new Vector3(2.2f, 0.7f, 0.8f), Quaternion.identity, obstacle, "Obstacle", root.transform);
        CreateCube("Platform After Vaults", new Vector3(0f, -0.1f, 15.5f), new Vector3(7f, 0.2f, 8f), Quaternion.identity, path, "Ground", root.transform);
        CreateArrow(new Vector3(0f, 0.04f, 6.5f), 0f, root.transform, arrow);

        CreateCube("Gap Platform 1", new Vector3(0f, 0.25f, 24f), new Vector3(6f, 0.5f, 5f), Quaternion.identity, path, "Ground", root.transform);
        CreateCube("Gap Platform 2", new Vector3(0f, 0.65f, 31f), new Vector3(6f, 0.5f, 5f), Quaternion.identity, path, "Ground", root.transform);
        CreateCheckpoint("Checkpoint 02 - First Gaps", 2, new Vector3(0f, 1.75f, 31f), new Vector3(0f, 1.75f, 28.5f), root.transform, checkpoint);
        CreateArrow(new Vector3(0f, 0.57f, 23f), 0f, root.transform, arrow);

        CreateCube("Ramp", new Vector3(0f, 0.91f, 38f), new Vector3(5.5f, 0.35f, 7.5f), Quaternion.Euler(-3f, 0f, 0f), path, "Ground", root.transform);
        CreateCube("Climb Approach Platform", new Vector3(0f, 1.15f, 43.05f), new Vector3(5.5f, 0.35f, 3.1f), Quaternion.identity, path, "Ground", root.transform);
        CreateCube("Climb Ledge", new Vector3(0f, 1.2f, 46f), new Vector3(5.5f, 2.4f, 2.4f), Quaternion.identity, climbable, "Climbable", root.transform);
        CreateCube("Top Of Ledge", new Vector3(0f, 2.5f, 51f), new Vector3(5.5f, 0.35f, 7f), Quaternion.identity, path, "Ground", root.transform);
        CreateCheckpoint("Checkpoint 03 - Ledge", 3, new Vector3(0f, 3.3f, 51f), new Vector3(0f, 3.1f, 49f), root.transform, checkpoint);
        CreateArrow(new Vector3(0f, 2.72f, 52f), 0f, root.transform, arrow);

        CreateCube("Balance Beam", new Vector3(0f, 2.75f, 61f), new Vector3(0.75f, 0.28f, 11f), Quaternion.identity, path, "Ground", root.transform);
        CreateCube("Beam Exit Platform", new Vector3(0f, 2.75f, 68f), new Vector3(5.5f, 0.35f, 4.5f), Quaternion.identity, path, "Ground", root.transform);

        CreateCube("Left Tilted Blue Run Wall", new Vector3(-2.25f, 3.05f, 77f), new Vector3(3.2f, 0.35f, 14f), Quaternion.Euler(0f, 0f, -24f), wallRun, "Ground", root.transform);
        CreateCube("Right Tilted Blue Run Wall", new Vector3(2.25f, 3.05f, 77f), new Vector3(3.2f, 0.35f, 14f), Quaternion.Euler(0f, 0f, 24f), wallRun, "Ground", root.transform);
        CreateCube("Wall Run Landing", new Vector3(0f, 2.75f, 85.5f), new Vector3(6f, 0.35f, 5f), Quaternion.identity, path, "Ground", root.transform);
        CreateCheckpoint("Checkpoint 04 - Wall Run", 4, new Vector3(0f, 3.5f, 85.5f), new Vector3(0f, 3.1f, 83.5f), root.transform, checkpoint);
        CreateArrow(new Vector3(0f, 2.98f, 69f), 0f, root.transform, arrow);

        CreateMovingPlatformSection(root.transform, path);
        CreateExtendedCourse(root.transform, path, obstacle, climbable, checkpoint, finish, arrow);
        CreateAdditionalLevels(root.transform, path, obstacle, climbable, wallRun, checkpoint, finish, arrow);

        CreateTrigger<FallResetZone>("Fall Reset Zone", new Vector3(80f, -2.5f, 68f), new Vector3(230f, 1f, 152f), fallReset, "Checkpoint", root.transform);
        CreateFallRecoveryFloor(root.transform, fallReset);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Parkour course created", "Press Play to test the first-person parkour course. Hands and legs animate procedurally, obstacles are solid, and falling respawns at the latest checkpoint.", "Nice");
    }

    [MenuItem("Tools/Parkour Game/Repair Current Course Solids And Respawn")]
    public static void RepairCurrentCourseSolidsAndRespawn()
    {
        EnsureTagsAndLayers();
        EnsureGameplayLayerCollisions();

        int repairedColliders = 0;
        Collider[] colliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider collider = colliders[i];
            if (collider == null)
            {
                continue;
            }

            string layerName = LayerMask.LayerToName(collider.gameObject.layer);
            bool shouldBeSolid = layerName == "Ground" || layerName == "Obstacle" || layerName == "Climbable" || layerName == "WallRun";
            if (!shouldBeSolid || IsPathArrow(collider.gameObject))
            {
                continue;
            }

            collider.enabled = true;
            collider.isTrigger = false;
            if (collider.GetComponent<SolidObstacle>() == null)
            {
                collider.gameObject.AddComponent<SolidObstacle>();
            }

            repairedColliders++;
        }

        RepairTiltedBlueWall("Left Wall Run Wall", "Left Tilted Blue Run Wall", new Vector3(-2.25f, 3.05f, 77f), new Vector3(3.2f, 0.35f, 14f), Quaternion.Euler(0f, 0f, -24f));
        RepairTiltedBlueWall("Right Wall Run Wall", "Right Tilted Blue Run Wall", new Vector3(2.25f, 3.05f, 77f), new Vector3(3.2f, 0.35f, 14f), Quaternion.Euler(0f, 0f, 24f));
        RepairRampAndClimbApproach();
        RepairRespawnSettings();
        RepairFallRecoveryFloor();
        RepairCheckpoints();
        RepairPathArrows();
        ExtendExistingCourseIfNeeded();
        CreateAdditionalLevelsIfNeeded();
        RepairLevelSystemSettings();
        RepairLevelTriggers();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Course repaired", $"Repaired {repairedColliders} solid colliders, fixed checkpoints, added level starts, added harder Level 2 and Level 3 sections, and updated the finish popup flow.", "Done");
    }

    private static PlayerMovement CreatePlayer(Transform parent, Material skin, Material sleeve, Material shoe)
    {
        GameObject player = new GameObject("Player");
        player.name = "Player";
        player.tag = "Player";
        player.layer = LayerMask.NameToLayer("Player");
        player.transform.SetParent(parent);
        player.transform.position = new Vector3(0f, 1.1f, -2.4f);

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.stepOffset = 0.35f;
        controller.slopeLimit = 55f;
        controller.skinWidth = 0.04f;
        controller.detectCollisions = true;

        Transform groundCheck = new GameObject("Ground Check").transform;
        groundCheck.SetParent(player.transform);
        groundCheck.localPosition = new Vector3(0f, 0.08f, 0f);

        PlayerMovement movement = player.AddComponent<PlayerMovement>();
        PlayerParkour parkour = player.AddComponent<PlayerParkour>();
        player.AddComponent<PlayerAudio>();
        player.AddComponent<PlayerEffects>();
        FirstPersonBodyAnimator body = player.AddComponent<FirstPersonBodyAnimator>();

        SetObjectReference(movement, "groundCheck", groundCheck);
        SetObjectReference(movement, "parkour", parkour);
        SetLayerMask(movement, "groundLayers", LayerMask.GetMask("Ground", "Obstacle", "Climbable", "MovingPlatform"));
        SetLayerMask(movement, "standBlockingLayers", LayerMask.GetMask("Ground", "Obstacle", "Climbable", "WallRun", "MovingPlatform"));
        SetBool(movement, "rotateTowardsMoveDirection", false);

        SetLayerMask(parkour, "vaultObstacleLayers", LayerMask.GetMask("Obstacle"));
        SetLayerMask(parkour, "landingLayers", LayerMask.GetMask("Ground", "Obstacle", "Climbable", "MovingPlatform"));
        SetLayerMask(parkour, "climbableLayers", LayerMask.GetMask("Climbable"));
        SetLayerMask(parkour, "wallRunLayers", LayerMask.GetMask("WallRun"));

        SetObjectReference(body, "movement", movement);
        SetObjectReference(body, "skinMaterial", skin);
        SetObjectReference(body, "sleeveMaterial", sleeve);
        SetObjectReference(body, "shoeMaterial", shoe);

        return movement;
    }

    private static FirstPersonCamera CreateCamera(Transform parent, PlayerMovement player)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(parent);
        cameraObject.transform.position = player.transform.position + Vector3.up * 1.62f;
        cameraObject.transform.rotation = Quaternion.identity;
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.nearClipPlane = 0.03f;
        cameraObject.AddComponent<AudioListener>();
        FirstPersonCamera cameraController = cameraObject.AddComponent<FirstPersonCamera>();

        SetObjectReference(cameraController, "targetRoot", player.transform);
        SetObjectReference(cameraController, "playerMovement", player);
        SetObjectReference(cameraController, "playerParkour", player.GetComponent<PlayerParkour>());
        SetObjectReference(player, "cameraTransform", cameraObject.transform);

        FirstPersonBodyAnimator body = player.GetComponent<FirstPersonBodyAnimator>();
        if (body != null)
        {
            SetObjectReference(body, "viewCamera", camera);
            body.CreateOrRefreshRig();
        }

        return cameraController;
    }

    private static void CreateGameSystems(Transform parent, PlayerMovement player, FirstPersonCamera cameraController)
    {
        GameObject systems = new GameObject("Game Systems");
        systems.transform.SetParent(parent);

        Transform[] levelStarts = EnsureLevelStartPoints(systems.transform);

        RespawnManager respawnManager = systems.gameObject.AddComponent<RespawnManager>();
        SetObjectReference(respawnManager, "player", player);
        SetObjectReference(respawnManager, "startSpawnPoint", levelStarts[0]);
        SetFloat(respawnManager, "fallY", -2.5f);
        SetFloat(respawnManager, "respawnCooldown", 0.45f);
        SetFloat(respawnManager, "levelRestartCooldown", 0.9f);
        SetFloat(respawnManager, "checkpointCatchupDistance", 4f);

        GameTimer timer = systems.gameObject.AddComponent<GameTimer>();
        GameManager gameManager = systems.gameObject.AddComponent<GameManager>();
        SetObjectReference(gameManager, "timer", timer);
        SetObjectReference(gameManager, "cameraController", cameraController);
        SetObjectReference(gameManager, "player", player);
        SetObjectReference(gameManager, "respawnManager", respawnManager);
        SetTransformArray(gameManager, "levelStartPoints", levelStarts);
        SetInt(gameManager, "totalLevels", 3);
        SetInt(gameManager, "maxLivesPerLevel", 3);
        SetBool(gameManager, "showMainMenuOnStart", true);
        ClearGeneratedPopupReferences(gameManager);
    }

    private static void ClearGeneratedPopupReferences(GameManager gameManager)
    {
        SerializedObject serializedObject = new SerializedObject(gameManager);
        string[] popupProperties =
        {
            "completionPanel",
            "completionMessageText",
            "finalTimeText",
            "finalBestTimeText",
            "newBestText",
            "nextLevelButton",
            "nextLevelButtonText"
        };

        for (int i = 0; i < popupProperties.Length; i++)
        {
            SerializedProperty property = serializedObject.FindProperty(popupProperties[i]);
            if (property != null)
            {
                property.objectReferenceValue = null;
            }
        }

        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateMovingPlatformSection(Transform parent, Material platformMaterial)
    {
        GameObject platform = CreateCube("Moving Platform", new Vector3(-3f, 2.75f, 94f), new Vector3(4f, 0.35f, 4f), Quaternion.identity, platformMaterial, "MovingPlatform", parent);
        platform.AddComponent<Rigidbody>().isKinematic = true;
        BoxCollider trigger = platform.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.2f, 0f);
        trigger.size = new Vector3(1.1f, 2.5f, 1.1f);

        Transform pointA = new GameObject("Moving Platform Point A").transform;
        pointA.SetParent(parent);
        pointA.position = new Vector3(-3f, 2.75f, 94f);

        Transform pointB = new GameObject("Moving Platform Point B").transform;
        pointB.SetParent(parent);
        pointB.position = new Vector3(3f, 2.75f, 98f);

        MovingPlatform movingPlatform = platform.AddComponent<MovingPlatform>();
        SerializedObject serializedObject = new SerializedObject(movingPlatform);
        SerializedProperty waypoints = serializedObject.FindProperty("waypoints");
        waypoints.arraySize = 2;
        waypoints.GetArrayElementAtIndex(0).objectReferenceValue = pointA;
        waypoints.GetArrayElementAtIndex(1).objectReferenceValue = pointB;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static MovingPlatform CreateMovingPlatform(string name, Vector3 position, Vector3 scale, Vector3 pointA, Vector3 pointB, float speed, Transform parent, Material platformMaterial)
    {
        GameObject platform = CreateCube(name, position, scale, Quaternion.identity, platformMaterial, "MovingPlatform", parent);
        Rigidbody rigidbody = platform.GetComponent<Rigidbody>();
        if (rigidbody == null)
        {
            rigidbody = platform.AddComponent<Rigidbody>();
        }

        rigidbody.isKinematic = true;
        rigidbody.useGravity = false;

        BoxCollider trigger = platform.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.2f, 0f);
        trigger.size = new Vector3(1.1f, 2.5f, 1.1f);

        Transform waypointA = new GameObject($"{name} Point A").transform;
        waypointA.SetParent(parent);
        waypointA.position = pointA;

        Transform waypointB = new GameObject($"{name} Point B").transform;
        waypointB.SetParent(parent);
        waypointB.position = pointB;

        MovingPlatform movingPlatform = platform.AddComponent<MovingPlatform>();
        SerializedObject serializedObject = new SerializedObject(movingPlatform);
        SerializedProperty waypoints = serializedObject.FindProperty("waypoints");
        SerializedProperty speedProperty = serializedObject.FindProperty("speed");
        waypoints.arraySize = 2;
        waypoints.GetArrayElementAtIndex(0).objectReferenceValue = waypointA;
        waypoints.GetArrayElementAtIndex(1).objectReferenceValue = waypointB;
        speedProperty.floatValue = speed;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
        return movingPlatform;
    }

    private static void CreateExtendedCourse(Transform parent, Material path, Material obstacle, Material climbable, Material checkpointMaterial, Material finish, Material arrow)
    {
        CreateCube("Turn Hub Platform", new Vector3(0f, 2.75f, 104f), new Vector3(8f, 0.35f, 8f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Right Turn Platform", new Vector3(8f, 2.9f, 104f), new Vector3(12f, 0.35f, 4f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 05 - Right Turn", 5, new Vector3(10f, 4.1f, 104f), new Vector3(6f, 3.25f, 104f), parent, checkpointMaterial, 90f);
        CreateArrow(new Vector3(2.5f, 2.98f, 104f), 90f, parent, arrow);

        CreateCube("Hard Balance Beam East", new Vector3(17f, 3.05f, 104f), new Vector3(7f, 0.25f, 0.65f), Quaternion.identity, path, "Ground", parent);
        CreateCube("East Obstacle Platform", new Vector3(22.5f, 3.1f, 104f), new Vector3(4f, 0.35f, 5f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Hard Vault Gate", new Vector3(24.2f, 3.65f, 104f), new Vector3(0.75f, 1.1f, 3f), Quaternion.identity, obstacle, "Obstacle", parent);
        CreateCube("North Turn Platform", new Vector3(27f, 3.1f, 104f), new Vector3(5f, 0.35f, 5f), Quaternion.identity, path, "Ground", parent);
        CreateArrow(new Vector3(24.5f, 3.32f, 104f), 0f, parent, arrow);

        CreateCube("North Runway", new Vector3(27f, 3.1f, 112f), new Vector3(5f, 0.35f, 12f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 06 - North Run", 6, new Vector3(27f, 4.3f, 112f), new Vector3(27f, 3.45f, 109f), parent, checkpointMaterial, 0f);
        CreateCube("Second Climb Ledge", new Vector3(27f, 4.2f, 119f), new Vector3(5f, 2.2f, 2f), Quaternion.identity, climbable, "Climbable", parent);
        CreateCube("High Landing Platform", new Vector3(27f, 5.4f, 124f), new Vector3(5f, 0.35f, 8f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 07 - High Ledge", 7, new Vector3(27f, 6.6f, 124f), new Vector3(27f, 5.75f, 121f), parent, checkpointMaterial, 270f);
        CreateArrow(new Vector3(27f, 5.62f, 125f), 270f, parent, arrow);

        CreateCube("Left Turn Platform", new Vector3(18f, 5.4f, 124f), new Vector3(16f, 0.35f, 5f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Hard Balance Beam West", new Vector3(7f, 5.55f, 124f), new Vector3(8f, 0.25f, 0.65f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Zig Platform A", new Vector3(0f, 5.8f, 129f), new Vector3(4f, 0.35f, 4f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Zig Platform B", new Vector3(-5f, 6.05f, 123f), new Vector3(4f, 0.35f, 4f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 08 - Zigzag", 8, new Vector3(-5f, 7.25f, 123f), new Vector3(-2f, 6.4f, 126f), parent, checkpointMaterial, 315f);
        CreateArrow(new Vector3(13f, 5.62f, 124f), 270f, parent, arrow);

        CreateCube("Final Platform", new Vector3(-11f, 6.25f, 130f), new Vector3(8f, 0.35f, 8f), Quaternion.identity, path, "Ground", parent);
        CreateFinishArea(1, "Finish Area", new Vector3(-11f, 7.6f, 132f), new Vector3(7f, 2.4f, 1f), finish, parent);
        CreateArrow(new Vector3(-8f, 6.48f, 128f), 315f, parent, arrow);
    }

    private static void CreateAdditionalLevels(Transform parent, Material path, Material obstacle, Material climbable, Material wallRun, Material checkpoint, Material finish, Material arrow)
    {
        CreateLevel2Course(parent, path, obstacle, climbable, wallRun, checkpoint, finish, arrow);
        CreateLevel3Course(parent, path, obstacle, climbable, wallRun, checkpoint, finish, arrow);
    }

    private static void CreateLevel2Course(Transform parent, Material path, Material obstacle, Material climbable, Material wallRun, Material checkpoint, Material finish, Material arrow)
    {
        CreateCube("Level 2 Start Platform", new Vector3(80f, -0.1f, 0f), new Vector3(7f, 0.2f, 7f), Quaternion.identity, path, "Ground", parent);
        CreateCourseStart(2, "Level 2 Start Timer Trigger", new Vector3(80f, 1f, 3.4f), new Vector3(6.2f, 2f, 0.4f), checkpoint, parent);
        CreateCheckpoint("Checkpoint 09 - Level 2 Start", 9, new Vector3(80f, 1f, 4.6f), new Vector3(80f, 1.1f, 1.4f), parent, checkpoint);
        CreateArrow(new Vector3(80f, 0.04f, 5.8f), 0f, parent, arrow);

        CreateCube("Level 2 Vault Runway", new Vector3(80f, -0.1f, 11f), new Vector3(5.5f, 0.2f, 13f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Level 2 Offset Vault A", new Vector3(78.9f, 0.5f, 9f), new Vector3(2.1f, 1f, 0.8f), Quaternion.identity, obstacle, "Obstacle", parent);
        CreateCube("Level 2 Offset Vault B", new Vector3(81.2f, 0.55f, 14.5f), new Vector3(2f, 1.1f, 0.75f), Quaternion.identity, obstacle, "Obstacle", parent);
        CreateCube("Level 2 Gap Platform A", new Vector3(80f, 0.45f, 24f), new Vector3(4.8f, 0.35f, 4.5f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Level 2 Gap Platform B", new Vector3(83.5f, 0.9f, 32f), new Vector3(4.5f, 0.35f, 4.2f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 10 - Level 2 Gaps", 10, new Vector3(83.5f, 2f, 32f), new Vector3(83.5f, 1.35f, 29.8f), parent, checkpoint);

        CreateCube("Level 2 Ramp", new Vector3(83.5f, 1.22f, 41f), new Vector3(4.5f, 0.32f, 8f), Quaternion.Euler(-5f, 0f, 0f), path, "Ground", parent);
        CreateCube("Level 2 Climb Ledge", new Vector3(83.5f, 1.8f, 49f), new Vector3(4.5f, 2.7f, 2.1f), Quaternion.identity, climbable, "Climbable", parent);
        CreateCube("Level 2 Upper Platform", new Vector3(83.5f, 3.2f, 55f), new Vector3(5f, 0.35f, 7f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 11 - Level 2 Ledge", 11, new Vector3(83.5f, 4.25f, 55f), new Vector3(83.5f, 3.55f, 52.5f), parent, checkpoint);

        CreateCube("Level 2 Narrow Beam", new Vector3(83.5f, 3.45f, 66f), new Vector3(0.55f, 0.25f, 11f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Level 2 Beam Landing", new Vector3(83.5f, 3.45f, 73f), new Vector3(4.8f, 0.35f, 4.2f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Level 2 Left Tilt Run", new Vector3(81.2f, 3.78f, 84f), new Vector3(3f, 0.32f, 15f), Quaternion.Euler(0f, 0f, -26f), wallRun, "Ground", parent);
        CreateCube("Level 2 Right Tilt Run", new Vector3(85.8f, 3.78f, 84f), new Vector3(3f, 0.32f, 15f), Quaternion.Euler(0f, 0f, 26f), wallRun, "Ground", parent);
        CreateCube("Level 2 Wall Run Landing", new Vector3(83.5f, 3.45f, 94f), new Vector3(5f, 0.35f, 4.2f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 12 - Level 2 Wall Run", 12, new Vector3(83.5f, 4.6f, 94f), new Vector3(83.5f, 3.8f, 91.5f), parent, checkpoint);

        CreateMovingPlatform("Level 2 Moving Platform", new Vector3(80f, 3.45f, 104f), new Vector3(3.4f, 0.32f, 3.4f), new Vector3(80f, 3.45f, 104f), new Vector3(88f, 3.45f, 110f), 2.8f, parent, path);
        CreateCube("Level 2 Final Beam", new Vector3(92f, 3.7f, 116f), new Vector3(0.55f, 0.25f, 10f), Quaternion.Euler(0f, 18f, 0f), path, "Ground", parent);
        CreateCube("Level 2 Final Platform", new Vector3(95f, 3.85f, 123f), new Vector3(7f, 0.35f, 7f), Quaternion.identity, path, "Ground", parent);
        CreateFinishArea(2, "Level 2 Finish Area", new Vector3(95f, 5.1f, 125f), new Vector3(6.5f, 2.4f, 1f), finish, parent);
        CreateArrow(new Vector3(91.5f, 3.95f, 119f), 18f, parent, arrow);
    }

    private static void CreateLevel3Course(Transform parent, Material path, Material obstacle, Material climbable, Material wallRun, Material checkpoint, Material finish, Material arrow)
    {
        CreateCube("Level 3 Start Platform", new Vector3(160f, -0.1f, 0f), new Vector3(6f, 0.2f, 6f), Quaternion.identity, path, "Ground", parent);
        CreateCourseStart(3, "Level 3 Start Timer Trigger", new Vector3(160f, 1f, 3f), new Vector3(5.5f, 2f, 0.4f), checkpoint, parent);
        CreateCheckpoint("Checkpoint 13 - Level 3 Start", 13, new Vector3(160f, 1f, 4.3f), new Vector3(160f, 1.1f, 1.2f), parent, checkpoint);

        CreateCube("Level 3 Zig Platform A", new Vector3(164f, 0.35f, 13f), new Vector3(3.6f, 0.32f, 3.6f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Level 3 Zig Platform B", new Vector3(156f, 0.75f, 23f), new Vector3(3.4f, 0.32f, 3.4f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Level 3 Zig Platform C", new Vector3(164f, 1.15f, 33f), new Vector3(3.2f, 0.32f, 3.2f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 14 - Level 3 Zigzag", 14, new Vector3(164f, 2.35f, 33f), new Vector3(162f, 1.5f, 30.5f), parent, checkpoint, 25f);
        CreateArrow(new Vector3(160f, 0.04f, 5.2f), 25f, parent, arrow);

        CreateCube("Level 3 Thin Runway", new Vector3(164f, 1.15f, 43f), new Vector3(3.2f, 0.28f, 10f), Quaternion.identity, path, "Ground", parent);
        CreateCube("Level 3 Tall Vault A", new Vector3(164f, 1.8f, 40f), new Vector3(2f, 1.25f, 0.75f), Quaternion.identity, obstacle, "Obstacle", parent);
        CreateCube("Level 3 Tall Vault B", new Vector3(164f, 1.75f, 46f), new Vector3(1.7f, 1.2f, 0.75f), Quaternion.identity, obstacle, "Obstacle", parent);
        CreateCube("Level 3 Climb Ledge", new Vector3(164f, 2.1f, 55f), new Vector3(4f, 3.05f, 2f), Quaternion.identity, climbable, "Climbable", parent);
        CreateCube("Level 3 High Platform", new Vector3(164f, 3.75f, 61f), new Vector3(4.6f, 0.35f, 6f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 15 - Level 3 High Ledge", 15, new Vector3(164f, 4.9f, 61f), new Vector3(164f, 4.1f, 58.5f), parent, checkpoint);

        CreateCube("Level 3 Left Tilt Run", new Vector3(161.7f, 4.08f, 73f), new Vector3(2.7f, 0.3f, 16f), Quaternion.Euler(0f, 0f, -28f), wallRun, "Ground", parent);
        CreateCube("Level 3 Right Tilt Run", new Vector3(166.3f, 4.08f, 73f), new Vector3(2.7f, 0.3f, 16f), Quaternion.Euler(0f, 0f, 28f), wallRun, "Ground", parent);
        CreateCube("Level 3 Wall Landing", new Vector3(164f, 3.75f, 84f), new Vector3(4.2f, 0.35f, 4.2f), Quaternion.identity, path, "Ground", parent);
        CreateCheckpoint("Checkpoint 16 - Level 3 Wall Run", 16, new Vector3(164f, 4.95f, 84f), new Vector3(164f, 4.1f, 81.5f), parent, checkpoint);

        CreateMovingPlatform("Level 3 Moving Platform A", new Vector3(160f, 3.75f, 94f), new Vector3(3f, 0.3f, 3f), new Vector3(160f, 3.75f, 94f), new Vector3(168f, 4.25f, 101f), 3.1f, parent, path);
        CreateCube("Level 3 Small Landing", new Vector3(171f, 4.25f, 106f), new Vector3(3.2f, 0.32f, 3.2f), Quaternion.identity, path, "Ground", parent);
        CreateMovingPlatform("Level 3 Moving Platform B", new Vector3(166f, 4.55f, 115f), new Vector3(2.8f, 0.3f, 2.8f), new Vector3(166f, 4.55f, 115f), new Vector3(156f, 5.05f, 122f), 3.4f, parent, path);
        CreateCheckpoint("Checkpoint 17 - Level 3 Moving Platforms", 17, new Vector3(166f, 5.75f, 115f), new Vector3(166f, 4.9f, 112.5f), parent, checkpoint, 315f);

        CreateCube("Level 3 Final Needle Beam", new Vector3(153f, 5.15f, 128f), new Vector3(0.42f, 0.24f, 11f), Quaternion.Euler(0f, -22f, 0f), path, "Ground", parent);
        CreateCube("Level 3 Final Platform", new Vector3(148f, 5.35f, 136f), new Vector3(6f, 0.35f, 6f), Quaternion.identity, path, "Ground", parent);
        CreateFinishArea(3, "Level 3 Finish Area", new Vector3(148f, 6.6f, 138f), new Vector3(5.8f, 2.4f, 1f), finish, parent);
        CreateArrow(new Vector3(153.5f, 5.38f, 130f), 338f, parent, arrow);
    }

    private static GameObject CreateFallRecoveryFloor(Transform parent, Material material)
    {
        GameObject floor = CreateCube("Fall Recovery Floor", new Vector3(80f, -4f, 68f), new Vector3(230f, 0.35f, 154f), Quaternion.identity, material, "Checkpoint", parent);
        Collider collider = floor.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = true;
            collider.isTrigger = false;
        }

        if (floor.GetComponent<FallRespawnSurface>() == null)
        {
            floor.AddComponent<FallRespawnSurface>();
        }

        return floor;
    }

    private static Checkpoint CreateCheckpoint(string name, int index, Vector3 triggerPosition, Vector3 spawnPosition, Transform parent, Material material)
    {
        return CreateCheckpoint(name, index, triggerPosition, spawnPosition, parent, material, 0f);
    }

    private static Checkpoint CreateCheckpoint(string name, int index, Vector3 triggerPosition, Vector3 spawnPosition, Transform parent, Material material, float spawnYaw)
    {
        GameObject checkpointObject = CreateTrigger<Checkpoint>(name, triggerPosition, new Vector3(6.5f, 3f, 3f), material, "Checkpoint", parent).gameObject;
        Transform spawn = new GameObject("Spawn Point").transform;
        spawn.SetParent(checkpointObject.transform);
        spawn.position = spawnPosition;
        spawn.rotation = Quaternion.Euler(0f, spawnYaw, 0f);

        Checkpoint checkpoint = checkpointObject.GetComponent<Checkpoint>();
        SetInt(checkpoint, "checkpointIndex", index);
        SetString(checkpoint, "checkpointName", $"Checkpoint {index:00}");
        SetObjectReference(checkpoint, "spawnPoint", spawn);
        SetRendererArray(checkpoint, "visualRenderers", checkpointObject.GetComponentsInChildren<Renderer>());

        Light light = checkpointObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.2f, 0.9f, 1f);
        light.range = 7f;
        light.intensity = 1.2f;

        return checkpoint;
    }

    private static CourseStart CreateCourseStart(int levelNumber, string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        CourseStart start = CreateTrigger<CourseStart>(name, position, scale, material, "Checkpoint", parent);
        SetInt(start, "levelNumber", levelNumber);
        SetBool(start, "startOnlyOnce", false);
        return start;
    }

    private static FinishArea CreateFinishArea(int levelNumber, string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        FinishArea finishArea = CreateTrigger<FinishArea>(name, position, scale, material, "Checkpoint", parent);
        SetInt(finishArea, "levelNumber", levelNumber);
        return finishArea;
    }

    private static T CreateTrigger<T>(string name, Vector3 position, Vector3 scale, Material material, string layer, Transform parent) where T : Component
    {
        GameObject triggerObject = CreateCube(name, position, scale, Quaternion.identity, material, layer, parent);
        Collider collider = triggerObject.GetComponent<Collider>();
        collider.isTrigger = true;
        Rigidbody rigidbody = triggerObject.GetComponent<Rigidbody>();
        if (rigidbody == null)
        {
            rigidbody = triggerObject.AddComponent<Rigidbody>();
        }

        rigidbody.isKinematic = true;
        rigidbody.useGravity = false;
        T component = triggerObject.AddComponent<T>();
        return component;
    }

    private static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material, string layer, Transform parent)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent);
        cube.transform.SetPositionAndRotation(position, rotation);
        cube.transform.localScale = scale;
        cube.layer = LayerMask.NameToLayer(layer);

        Renderer renderer = cube.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        AddSolidColliderGuardIfNeeded(cube, layer);
        return cube;
    }

    private static GameObject CreateVisualCube(string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material, string layer, Transform parent)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent);
        cube.transform.SetPositionAndRotation(position, rotation);
        cube.transform.localScale = scale;
        cube.layer = LayerMask.NameToLayer(layer);

        Collider collider = cube.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        Renderer renderer = cube.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        return cube;
    }

    private static void CreateArrow(Vector3 position, float yaw, Transform parent, Material material)
    {
        GameObject arrowRoot = new GameObject("Path Arrow");
        arrowRoot.transform.SetParent(parent);
        arrowRoot.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

        CreateVisualCube("Arrow Shaft", position, new Vector3(0.35f, 0.08f, 1.6f), Quaternion.Euler(0f, yaw, 0f), material, "Checkpoint", arrowRoot.transform);
        CreateVisualCube("Arrow Head L", position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-0.28f, 0f, 0.68f), new Vector3(0.28f, 0.08f, 0.85f), Quaternion.Euler(0f, yaw + 35f, 0f), material, "Checkpoint", arrowRoot.transform);
        CreateVisualCube("Arrow Head R", position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.28f, 0f, 0.68f), new Vector3(0.28f, 0.08f, 0.85f), Quaternion.Euler(0f, yaw - 35f, 0f), material, "Checkpoint", arrowRoot.transform);
    }

    private static void CreateLighting(Transform parent)
    {
        if (Object.FindAnyObjectByType<Light>() == null)
        {
            GameObject lightObject = new GameObject("Directional Light");
            lightObject.transform.SetParent(parent);
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
        }
    }

    private static Transform[] EnsureLevelStartPoints(Transform parent)
    {
        return new[]
        {
            EnsureLevelStartPoint(parent, "Level 1 Start Spawn Point", "Start Spawn Point", new Vector3(0f, 1.1f, -2.4f), 0f),
            EnsureLevelStartPoint(parent, "Level 2 Start Spawn Point", null, new Vector3(80f, 1.1f, -2.4f), 0f),
            EnsureLevelStartPoint(parent, "Level 3 Start Spawn Point", null, new Vector3(160f, 1.1f, -2.4f), 0f)
        };
    }

    private static Transform EnsureLevelStartPoint(Transform parent, string name, string fallbackName, Vector3 position, float yaw)
    {
        GameObject spawnObject = GameObject.Find(name);
        if (spawnObject == null && !string.IsNullOrWhiteSpace(fallbackName))
        {
            spawnObject = GameObject.Find(fallbackName);
            if (spawnObject != null)
            {
                spawnObject.name = name;
            }
        }

        if (spawnObject == null)
        {
            spawnObject = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(spawnObject, "Create level spawn point");
        }

        spawnObject.transform.SetParent(parent);
        spawnObject.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return spawnObject.transform;
    }

    private static Material GetOrCreateMaterial(string materialName, Color color)
    {
        const string folder = "Assets/Materials";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        string path = $"{folder}/{materialName}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
        {
            ConfigureMaterial(material, color);
            return material;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        material = new Material(shader);
        ConfigureMaterial(material, color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void ConfigureMaterial(Material material, Color color)
    {
        material.color = color;

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (color.a >= 0.99f)
        {
            material.renderQueue = -1;
            material.SetOverrideTag("RenderType", "");
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 0f);
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", 1f);
            }

            return;
        }

        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
        }

        if (material.HasProperty("_Blend"))
        {
            material.SetFloat("_Blend", 0f);
        }

        if (material.HasProperty("_SrcBlend"))
        {
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        }

        if (material.HasProperty("_DstBlend"))
        {
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        }

        if (material.HasProperty("_ZWrite"))
        {
            material.SetFloat("_ZWrite", 0f);
        }

        EditorUtility.SetDirty(material);
    }

    private static void EnsureTagsAndLayers()
    {
        EnsureTag("Player");
        EnsureLayer("Player");
        EnsureLayer("Ground");
        EnsureLayer("Obstacle");
        EnsureLayer("Climbable");
        EnsureLayer("WallRun");
        EnsureLayer("Checkpoint");
        EnsureLayer("MovingPlatform");
    }

    private static void EnsureGameplayLayerCollisions()
    {
        int player = LayerMask.NameToLayer("Player");
        if (player < 0)
        {
            return;
        }

        string[] interactionLayers = { "Ground", "Obstacle", "Climbable", "WallRun", "MovingPlatform", "Checkpoint" };
        for (int i = 0; i < interactionLayers.Length; i++)
        {
            int layer = LayerMask.NameToLayer(interactionLayers[i]);
            if (layer >= 0)
            {
                Physics.IgnoreLayerCollision(player, layer, false);
            }
        }
    }

    private static void EnsureTag(string tag)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
            {
                return;
            }
        }

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureLayer(string layer)
    {
        if (LayerMask.NameToLayer(layer) >= 0)
        {
            return;
        }

        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layerProperty = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(layerProperty.stringValue))
            {
                continue;
            }

            layerProperty.stringValue = layer;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return;
        }

        Debug.LogWarning($"Could not create layer '{layer}' because all user layer slots are full.");
    }

    private static void SetObjectReference(Object target, string propertyName, Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetLayerMask(Object target, string propertyName, int value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.intValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(Object target, string propertyName, bool value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.boolValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(Object target, string propertyName, float value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.floatValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetInt(Object target, string propertyName, int value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.intValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(Object target, string propertyName, string value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.stringValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetTransformArray(Object target, string propertyName, Transform[] transforms)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.arraySize = transforms.Length;

        for (int i = 0; i < transforms.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = transforms[i];
        }

        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRendererArray(Object target, string propertyName, Renderer[] renderers)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.arraySize = renderers.Length;

        for (int i = 0; i < renderers.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
        }

        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddSolidColliderGuardIfNeeded(GameObject target, string layer)
    {
        if (layer != "Ground" && layer != "Obstacle" && layer != "Climbable" && layer != "WallRun")
        {
            return;
        }

        Collider collider = target.GetComponent<Collider>();
        if (collider != null)
        {
            collider.isTrigger = false;
        }

        if (target.GetComponent<SolidObstacle>() == null)
        {
            target.AddComponent<SolidObstacle>();
        }
    }

    private static bool IsPathArrow(GameObject target)
    {
        return target.name == "Arrow Shaft" || target.name == "Arrow Head L" || target.name == "Arrow Head R";
    }

    private static void RepairPathArrows()
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform current = transforms[i];
            if (current == null || !IsPathArrow(current.gameObject))
            {
                continue;
            }

            Collider collider = current.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            current.gameObject.layer = LayerMask.NameToLayer("Checkpoint");
            SolidObstacle solidObstacle = current.GetComponent<SolidObstacle>();
            if (solidObstacle != null)
            {
                Object.DestroyImmediate(solidObstacle);
            }
        }
    }

    private static void RepairCheckpoints()
    {
        Material checkpointMaterial = GetOrCreateMaterial("M_Checkpoint_Cyan", new Color(0.1f, 0.8f, 1f, 0.16f));
        Checkpoint[] checkpoints = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include);
        Array.Sort(checkpoints, CompareCheckpointsForRepair);

        for (int i = 0; i < checkpoints.Length; i++)
        {
            Checkpoint checkpoint = checkpoints[i];
            if (checkpoint == null)
            {
                continue;
            }

            int repairedIndex = GetCheckpointRepairIndex(checkpoint);
            if (repairedIndex <= 0)
            {
                repairedIndex = i + 1;
            }

            checkpoint.gameObject.layer = LayerMask.NameToLayer("Checkpoint");
            Collider collider = checkpoint.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = true;
                collider.isTrigger = true;
                checkpoint.transform.localScale = new Vector3(
                    Mathf.Max(checkpoint.transform.localScale.x, 6.5f),
                    Mathf.Max(checkpoint.transform.localScale.y, 3f),
                    Mathf.Max(checkpoint.transform.localScale.z, 3f));
            }

            Rigidbody rigidbody = checkpoint.GetComponent<Rigidbody>();
            if (rigidbody == null)
            {
                rigidbody = checkpoint.gameObject.AddComponent<Rigidbody>();
            }

            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;

            Renderer[] renderers = checkpoint.GetComponentsInChildren<Renderer>();
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                if (renderers[rendererIndex] != null)
                {
                    renderers[rendererIndex].sharedMaterial = checkpointMaterial;
                }
            }

            Transform spawn = EnsureCheckpointSpawnPoint(checkpoint.transform, repairedIndex);
            SerializedObject serializedObject = new SerializedObject(checkpoint);
            SerializedProperty checkpointIndex = serializedObject.FindProperty("checkpointIndex");
            SerializedProperty checkpointName = serializedObject.FindProperty("checkpointName");
            SerializedProperty spawnPoint = serializedObject.FindProperty("spawnPoint");
            SerializedProperty inactiveColor = serializedObject.FindProperty("inactiveColor");
            SerializedProperty activeColor = serializedObject.FindProperty("activeColor");
            SerializedProperty useProximityFallback = serializedObject.FindProperty("useProximityFallback");
            SerializedProperty visualRenderers = serializedObject.FindProperty("visualRenderers");

            checkpointIndex.intValue = repairedIndex;
            checkpointName.stringValue = $"Checkpoint {repairedIndex:00}";
            spawnPoint.objectReferenceValue = spawn;
            inactiveColor.colorValue = new Color(0.15f, 0.55f, 1f, 0.12f);
            activeColor.colorValue = new Color(0.2f, 1f, 0.45f, 0.25f);
            useProximityFallback.boolValue = true;
            visualRenderers.arraySize = renderers.Length;

            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                visualRenderers.GetArrayElementAtIndex(rendererIndex).objectReferenceValue = renderers[rendererIndex];
            }

            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            checkpoint.SetActiveVisual(false);
        }
    }

    private static int CompareCheckpointsForRepair(Checkpoint left, Checkpoint right)
    {
        int leftIndex = GetCheckpointRepairIndex(left);
        int rightIndex = GetCheckpointRepairIndex(right);

        if (leftIndex > 0 && rightIndex > 0 && leftIndex != rightIndex)
        {
            return leftIndex.CompareTo(rightIndex);
        }

        Vector3 leftPosition = left != null ? left.transform.position : Vector3.zero;
        Vector3 rightPosition = right != null ? right.transform.position : Vector3.zero;
        int zComparison = leftPosition.z.CompareTo(rightPosition.z);
        return zComparison != 0 ? zComparison : leftPosition.x.CompareTo(rightPosition.x);
    }

    private static int GetCheckpointRepairIndex(Checkpoint checkpoint)
    {
        if (checkpoint == null)
        {
            return 0;
        }

        int progressIndex = checkpoint.ProgressIndex;
        if (progressIndex > 0)
        {
            return progressIndex;
        }

        return ReadFirstPositiveInteger(checkpoint.gameObject.name);
    }

    private static int ReadFirstPositiveInteger(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        int value = 0;
        bool readingNumber = false;

        for (int i = 0; i < text.Length; i++)
        {
            char current = text[i];
            if (current >= '0' && current <= '9')
            {
                readingNumber = true;
                value = value * 10 + current - '0';
                continue;
            }

            if (readingNumber)
            {
                break;
            }
        }

        return value;
    }

    private static Transform EnsureCheckpointSpawnPoint(Transform checkpoint, int checkpointIndex)
    {
        Transform spawn = checkpoint.Find("Spawn Point");
        if (spawn == null)
        {
            GameObject spawnObject = new GameObject("Spawn Point");
            Undo.RegisterCreatedObjectUndo(spawnObject, "Create checkpoint spawn point");
            spawn = spawnObject.transform;
            spawn.SetParent(checkpoint);
        }

        spawn.SetPositionAndRotation(GetCheckpointSpawnPosition(checkpointIndex, checkpoint), Quaternion.Euler(0f, GetCheckpointSpawnYaw(checkpointIndex), 0f));
        return spawn;
    }

    private static Vector3 GetCheckpointSpawnPosition(int checkpointIndex, Transform checkpoint)
    {
        switch (checkpointIndex)
        {
            case 1:
                return new Vector3(0f, 1.1f, 1.5f);
            case 2:
                return new Vector3(0f, 1.75f, 28.5f);
            case 3:
                return new Vector3(0f, 3.1f, 49f);
            case 4:
                return new Vector3(0f, 3.1f, 83.5f);
            case 5:
                return new Vector3(6f, 3.25f, 104f);
            case 6:
                return new Vector3(27f, 3.45f, 109f);
            case 7:
                return new Vector3(27f, 5.75f, 121f);
            case 8:
                return new Vector3(-2f, 6.4f, 126f);
            case 9:
                return new Vector3(80f, 1.1f, 1.4f);
            case 10:
                return new Vector3(83.5f, 1.35f, 29.8f);
            case 11:
                return new Vector3(83.5f, 3.55f, 52.5f);
            case 12:
                return new Vector3(83.5f, 3.8f, 91.5f);
            case 13:
                return new Vector3(160f, 1.1f, 1.2f);
            case 14:
                return new Vector3(162f, 1.5f, 30.5f);
            case 15:
                return new Vector3(164f, 4.1f, 58.5f);
            case 16:
                return new Vector3(164f, 4.1f, 81.5f);
            case 17:
                return new Vector3(166f, 4.9f, 112.5f);
            default:
                return GetFallbackCheckpointSpawnPosition(checkpoint);
        }
    }

    private static float GetCheckpointSpawnYaw(int checkpointIndex)
    {
        switch (checkpointIndex)
        {
            case 5:
                return 90f;
            case 7:
                return 270f;
            case 8:
                return 315f;
            case 14:
                return 25f;
            case 17:
                return 315f;
            default:
                return 0f;
        }
    }

    private static Vector3 GetFallbackCheckpointSpawnPosition(Transform checkpoint)
    {
        Collider collider = checkpoint.GetComponent<Collider>();
        if (collider == null)
        {
            return checkpoint.position + Vector3.up;
        }

        Bounds bounds = collider.bounds;
        return new Vector3(bounds.center.x, bounds.min.y + 0.85f, bounds.center.z);
    }

    private static void RepairTiltedBlueWall(string oldWallName, string wallName, Vector3 position, Vector3 scale, Quaternion rotation)
    {
        GameObject wall = GameObject.Find(wallName);
        GameObject oldWall = GameObject.Find(oldWallName);

        if (wall == null)
        {
            wall = oldWall;
        }
        else if (oldWall != null && oldWall != wall)
        {
            Object.DestroyImmediate(oldWall);
        }

        if (wall == null)
        {
            Material wallRun = GetOrCreateMaterial("M_WallRun_Blue", new Color(0.1f, 0.45f, 0.95f));
            Transform parent = GameObject.Find(RootName)?.transform;
            if (parent == null)
            {
                return;
            }

            wall = CreateCube(wallName, position, scale, rotation, wallRun, "Ground", parent);
            return;
        }

        wall.name = wallName;
        wall.layer = LayerMask.NameToLayer("Ground");
        wall.transform.SetPositionAndRotation(position, rotation);
        wall.transform.localScale = scale;

        Collider collider = wall.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = true;
            collider.isTrigger = false;
        }

        if (wall.GetComponent<SolidObstacle>() == null)
        {
            wall.AddComponent<SolidObstacle>();
        }
    }

    private static void ExtendExistingCourseIfNeeded()
    {
        if (GameObject.Find("Right Turn Platform") != null)
        {
            MoveFinishToExtendedEndIfNeeded();
            return;
        }

        Transform parent = GameObject.Find(RootName)?.transform;
        if (parent == null)
        {
            return;
        }

        GameObject oldFinish = GameObject.Find("Finish Area");
        if (oldFinish != null)
        {
            Object.DestroyImmediate(oldFinish);
        }

        GameObject oldFinal = GameObject.Find("Final Platform");
        if (oldFinal != null)
        {
            Object.DestroyImmediate(oldFinal);
        }

        Material path = GetOrCreateMaterial("M_Path_Slate", new Color(0.25f, 0.3f, 0.33f));
        Material obstacle = GetOrCreateMaterial("M_Obstacle_Coral", new Color(0.95f, 0.28f, 0.2f));
        Material climbable = GetOrCreateMaterial("M_Climbable_Green", new Color(0.18f, 0.72f, 0.42f));
        Material checkpoint = GetOrCreateMaterial("M_Checkpoint_Cyan", new Color(0.1f, 0.8f, 1f, 0.16f));
        Material finish = GetOrCreateMaterial("M_Finish_Gold", new Color(1f, 0.76f, 0.18f));
        Material arrow = GetOrCreateMaterial("M_Path_Arrow", new Color(1f, 0.93f, 0.22f));
        CreateExtendedCourse(parent, path, obstacle, climbable, checkpoint, finish, arrow);
    }

    private static void CreateAdditionalLevelsIfNeeded()
    {
        Transform parent = GameObject.Find(RootName)?.transform;
        if (parent == null)
        {
            return;
        }

        Material path = GetOrCreateMaterial("M_Path_Slate", new Color(0.25f, 0.3f, 0.33f));
        Material obstacle = GetOrCreateMaterial("M_Obstacle_Coral", new Color(0.95f, 0.28f, 0.2f));
        Material climbable = GetOrCreateMaterial("M_Climbable_Green", new Color(0.18f, 0.72f, 0.42f));
        Material wallRun = GetOrCreateMaterial("M_WallRun_Blue", new Color(0.1f, 0.45f, 0.95f));
        Material checkpoint = GetOrCreateMaterial("M_Checkpoint_Cyan", new Color(0.1f, 0.8f, 1f, 0.16f));
        Material finish = GetOrCreateMaterial("M_Finish_Gold", new Color(1f, 0.76f, 0.18f));
        Material arrow = GetOrCreateMaterial("M_Path_Arrow", new Color(1f, 0.93f, 0.22f));

        if (GameObject.Find("Level 2 Start Platform") == null)
        {
            CreateLevel2Course(parent, path, obstacle, climbable, wallRun, checkpoint, finish, arrow);
        }

        if (GameObject.Find("Level 3 Start Platform") == null)
        {
            CreateLevel3Course(parent, path, obstacle, climbable, wallRun, checkpoint, finish, arrow);
        }
    }

    private static void RepairLevelSystemSettings()
    {
        GameObject systems = GameObject.Find("Game Systems");
        if (systems == null)
        {
            Transform parent = GameObject.Find(RootName)?.transform;
            systems = new GameObject("Game Systems");
            if (parent != null)
            {
                systems.transform.SetParent(parent);
            }
        }

        PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
        FirstPersonCamera cameraController = Object.FindAnyObjectByType<FirstPersonCamera>();
        GameTimer timer = Object.FindAnyObjectByType<GameTimer>();
        if (timer == null)
        {
            timer = systems.AddComponent<GameTimer>();
        }

        RespawnManager respawnManager = Object.FindAnyObjectByType<RespawnManager>();
        if (respawnManager == null)
        {
            respawnManager = systems.AddComponent<RespawnManager>();
        }

        GameManager gameManager = Object.FindAnyObjectByType<GameManager>();
        if (gameManager == null)
        {
            gameManager = systems.AddComponent<GameManager>();
        }

        Transform[] levelStarts = EnsureLevelStartPoints(systems.transform);
        SetObjectReference(respawnManager, "player", player);
        SetObjectReference(respawnManager, "startSpawnPoint", levelStarts[0]);
        SetFloat(respawnManager, "fallY", -2.5f);
        SetFloat(respawnManager, "respawnCooldown", 0.45f);
        SetFloat(respawnManager, "levelRestartCooldown", 0.9f);
        SetFloat(respawnManager, "checkpointCatchupDistance", 4f);

        SetObjectReference(gameManager, "timer", timer);
        SetObjectReference(gameManager, "cameraController", cameraController);
        SetObjectReference(gameManager, "player", player);
        SetObjectReference(gameManager, "respawnManager", respawnManager);
        SetTransformArray(gameManager, "levelStartPoints", levelStarts);
        SetInt(gameManager, "totalLevels", 3);
        SetInt(gameManager, "maxLivesPerLevel", 3);
        SetBool(gameManager, "showMainMenuOnStart", true);
    }

    private static void RepairLevelTriggers()
    {
        CourseStart[] starts = Object.FindObjectsByType<CourseStart>(FindObjectsInactive.Include);
        for (int i = 0; i < starts.Length; i++)
        {
            CourseStart start = starts[i];
            if (start == null)
            {
                continue;
            }

            SetInt(start, "levelNumber", GetLevelNumberFromName(start.gameObject.name));
            SetBool(start, "startOnlyOnce", false);
        }

        FinishArea[] finishes = Object.FindObjectsByType<FinishArea>(FindObjectsInactive.Include);
        for (int i = 0; i < finishes.Length; i++)
        {
            FinishArea finish = finishes[i];
            if (finish == null)
            {
                continue;
            }

            SetInt(finish, "levelNumber", GetLevelNumberFromName(finish.gameObject.name));
            Collider collider = finish.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = true;
                collider.isTrigger = true;
            }
        }
    }

    private static int GetLevelNumberFromName(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
        {
            return 1;
        }

        if (objectName.Contains("Level 3", StringComparison.OrdinalIgnoreCase))
        {
            return 3;
        }

        if (objectName.Contains("Level 2", StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        return 1;
    }

    private static void MoveFinishToExtendedEndIfNeeded()
    {
        GameObject finish = GameObject.Find("Finish Area");
        if (finish == null)
        {
            return;
        }

        finish.transform.SetPositionAndRotation(new Vector3(-11f, 7.6f, 132f), Quaternion.identity);
        finish.transform.localScale = new Vector3(7f, 2.4f, 1f);

        Collider collider = finish.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = true;
            collider.isTrigger = true;
        }
    }

    private static void RepairRampAndClimbApproach()
    {
        Material path = GetOrCreateMaterial("M_Path_Slate", new Color(0.25f, 0.3f, 0.33f));
        GameObject ramp = GameObject.Find("Ramp");
        Transform parent = ramp != null ? ramp.transform.parent : GameObject.Find(RootName)?.transform;

        if (ramp != null)
        {
            ramp.transform.SetPositionAndRotation(new Vector3(0f, 0.91f, 38f), Quaternion.Euler(-3f, 0f, 0f));
            ramp.transform.localScale = new Vector3(5.5f, 0.35f, 7.5f);
            ramp.layer = LayerMask.NameToLayer("Ground");

            Collider rampCollider = ramp.GetComponent<Collider>();
            if (rampCollider != null)
            {
                rampCollider.enabled = true;
                rampCollider.isTrigger = false;
            }

            if (ramp.GetComponent<SolidObstacle>() == null)
            {
                ramp.AddComponent<SolidObstacle>();
            }
        }

        GameObject approach = GameObject.Find("Climb Approach Platform");
        if (approach == null && parent != null)
        {
            approach = CreateCube("Climb Approach Platform", new Vector3(0f, 1.15f, 43.05f), new Vector3(5.5f, 0.35f, 3.1f), Quaternion.identity, path, "Ground", parent);
        }
        else if (approach != null)
        {
            approach.transform.SetPositionAndRotation(new Vector3(0f, 1.15f, 43.05f), Quaternion.identity);
            approach.transform.localScale = new Vector3(5.5f, 0.35f, 3.1f);
            approach.layer = LayerMask.NameToLayer("Ground");
        }

        GameObject ledge = GameObject.Find("Climb Ledge");
        if (ledge != null)
        {
            ledge.transform.position = new Vector3(0f, 1.2f, 46f);
            ledge.transform.localScale = new Vector3(5.5f, 2.4f, 2.4f);
            ledge.layer = LayerMask.NameToLayer("Climbable");

            Collider ledgeCollider = ledge.GetComponent<Collider>();
            if (ledgeCollider != null)
            {
                ledgeCollider.enabled = true;
                ledgeCollider.isTrigger = false;
            }

            if (ledge.GetComponent<SolidObstacle>() == null)
            {
                ledge.AddComponent<SolidObstacle>();
            }
        }
    }

    private static void RepairRespawnSettings()
    {
        RespawnManager respawnManager = Object.FindAnyObjectByType<RespawnManager>();
        if (respawnManager != null)
        {
            SetFloat(respawnManager, "fallY", -2.5f);
            SetFloat(respawnManager, "respawnCooldown", 0.45f);
            SetFloat(respawnManager, "levelRestartCooldown", 0.9f);
            SetFloat(respawnManager, "checkpointCatchupDistance", 4f);
        }

        GameObject fallResetZone = GameObject.Find("Fall Reset Zone");
        if (fallResetZone != null)
        {
            fallResetZone.transform.SetPositionAndRotation(new Vector3(80f, -2.5f, 68f), Quaternion.identity);
            fallResetZone.transform.localScale = new Vector3(230f, 1f, 152f);
            return;
        }

        Transform parent = GameObject.Find(RootName)?.transform;
        if (parent == null)
        {
            return;
        }

        Material fallReset = GetOrCreateMaterial("M_Fall_Reset_Red", new Color(1f, 0.08f, 0.06f, 0.35f));
        CreateTrigger<FallResetZone>("Fall Reset Zone", new Vector3(80f, -2.5f, 68f), new Vector3(230f, 1f, 152f), fallReset, "Checkpoint", parent);
    }

    private static void RepairFallRecoveryFloor()
    {
        Transform parent = GameObject.Find(RootName)?.transform;
        if (parent == null)
        {
            return;
        }

        Material fallReset = GetOrCreateMaterial("M_Fall_Reset_Red", new Color(1f, 0.08f, 0.06f, 0.35f));
        GameObject floor = GameObject.Find("Fall Recovery Floor");
        GameObject oldSafetyFloor = GameObject.Find("Safety Floor");

        if (floor == null && oldSafetyFloor != null)
        {
            oldSafetyFloor.name = "Fall Recovery Floor";
            floor = oldSafetyFloor;
        }

        if (floor == null)
        {
            CreateFallRecoveryFloor(parent, fallReset);
            return;
        }

        floor.transform.SetParent(parent);
        floor.transform.SetPositionAndRotation(new Vector3(80f, -4f, 68f), Quaternion.identity);
        floor.transform.localScale = new Vector3(230f, 0.35f, 154f);
        floor.layer = LayerMask.NameToLayer("Checkpoint");

        Renderer renderer = floor.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = fallReset;
        }

        Collider collider = floor.GetComponent<Collider>();
        if (collider == null)
        {
            collider = floor.AddComponent<BoxCollider>();
        }

        collider.enabled = true;
        collider.isTrigger = false;

        FallResetZone triggerReset = floor.GetComponent<FallResetZone>();
        if (triggerReset != null)
        {
            Object.DestroyImmediate(triggerReset);
        }

        if (floor.GetComponent<FallRespawnSurface>() == null)
        {
            floor.AddComponent<FallRespawnSurface>();
        }
    }
}
