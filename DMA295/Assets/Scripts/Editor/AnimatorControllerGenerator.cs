using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;

/// <summary>
/// Generates Animator Controllers for all NPC types.
/// Run from menu: StandGuard/Generate NPC Animator Controllers
/// </summary>
public class AnimatorControllerGenerator : EditorWindow
{
    private const string CONTROLLER_PATH = "Assets/Art/Animations/Controllers/";

    [MenuItem("StandGuard/Generate NPC Animator Controllers")]
    public static void GenerateAllControllers()
    {
        // Ensure directory exists
        if (!Directory.Exists(CONTROLLER_PATH))
            Directory.CreateDirectory(CONTROLLER_PATH);

        GenerateCriminalController();
        GenerateHomelessController();
        GenerateOldLadyController();
        GeneratePedestrianController();
        GenerateBusDriverController();

        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Animator Controllers Generated",
            "Created 5 NPC Animator Controllers:\n\n" +
            "- CriminalAnimator.controller\n" +
            "- HomelessAnimator.controller\n" +
            "- OldLadyAnimator.controller\n" +
            "- PedestrianAnimator.controller\n" +
            "- BusDriverAnimator.controller\n\n" +
            "Location: Assets/Art/Animations/Controllers/\n\n" +
            "Next: Assign animation clips to each state.",
            "OK");
    }

    #region Criminal NPC

    private static void GenerateCriminalController()
    {
        var controller = AnimatorController.CreateAnimatorControllerAtPath(
            CONTROLLER_PATH + "CriminalAnimator.controller");

        // Parameters
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("PurseGlance", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("ShoveGrabFlee", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Disengage", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

        var rootStateMachine = controller.layers[0].stateMachine;

        // Load animation clips from CityPeople
        var idleClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/idle_m_1_200f.fbx");
        var walkClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/locom_m_basicWalk_30f.fbx");
        var runClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/locom_m_running_20f.fbx");

        // States
        var idle = rootStateMachine.AddState("Idle", new Vector3(0, 0, 0));
        var walk = rootStateMachine.AddState("Walk", new Vector3(200, 0, 0));
        var purseGlance = rootStateMachine.AddState("PurseGlance", new Vector3(400, 100, 0));
        var shoveGrabFlee = rootStateMachine.AddState("ShoveGrabFlee", new Vector3(400, 0, 0));
        var disengage = rootStateMachine.AddState("Disengage", new Vector3(400, -100, 0));
        var run = rootStateMachine.AddState("Run", new Vector3(200, 100, 0));

        // Assign animation clips
        if (idleClip != null)
        {
            idle.motion = idleClip;
            purseGlance.motion = idleClip;
            disengage.motion = idleClip;
        }
        if (walkClip != null)
        {
            walk.motion = walkClip;
            shoveGrabFlee.motion = walkClip;
        }
        if (runClip != null) run.motion = runClip;

        rootStateMachine.defaultState = idle;

        // Transitions
        // Idle <-> Walk (based on Speed)
        var idleToWalk = idle.AddTransition(walk);
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0.2f;

        var walkToIdle = walk.AddTransition(idle);
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0.2f;

        // Walk -> Run (higher speed)
        var walkToRun = walk.AddTransition(run);
        walkToRun.AddCondition(AnimatorConditionMode.Greater, 3f, "Speed");
        walkToRun.hasExitTime = false;
        walkToRun.duration = 0.15f;

        var runToWalk = run.AddTransition(walk);
        runToWalk.AddCondition(AnimatorConditionMode.Less, 3f, "Speed");
        runToWalk.hasExitTime = false;
        runToWalk.duration = 0.15f;

        // Trigger transitions (Any State)
        var anyToPurseGlance = rootStateMachine.AddAnyStateTransition(purseGlance);
        anyToPurseGlance.AddCondition(AnimatorConditionMode.If, 0, "PurseGlance");
        anyToPurseGlance.hasExitTime = false;
        anyToPurseGlance.duration = 0.1f;

        var purseGlanceToIdle = purseGlance.AddTransition(idle);
        purseGlanceToIdle.hasExitTime = true;
        purseGlanceToIdle.exitTime = 0.9f;
        purseGlanceToIdle.duration = 0.2f;

        var anyToShoveGrab = rootStateMachine.AddAnyStateTransition(shoveGrabFlee);
        anyToShoveGrab.AddCondition(AnimatorConditionMode.If, 0, "ShoveGrabFlee");
        anyToShoveGrab.hasExitTime = false;
        anyToShoveGrab.duration = 0.1f;

        var shoveToRun = shoveGrabFlee.AddTransition(run);
        shoveToRun.hasExitTime = true;
        shoveToRun.exitTime = 0.9f;
        shoveToRun.duration = 0.1f;

        var anyToDisengage = rootStateMachine.AddAnyStateTransition(disengage);
        anyToDisengage.AddCondition(AnimatorConditionMode.If, 0, "Disengage");
        anyToDisengage.hasExitTime = false;
        anyToDisengage.duration = 0.2f;

        var disengageToWalk = disengage.AddTransition(walk);
        disengageToWalk.hasExitTime = true;
        disengageToWalk.exitTime = 0.9f;
        disengageToWalk.duration = 0.2f;

        Debug.Log("[AnimatorGenerator] Created CriminalAnimator.controller");
    }

    #endregion

    #region Homeless NPC

    private static void GenerateHomelessController()
    {
        var controller = AnimatorController.CreateAnimatorControllerAtPath(
            CONTROLLER_PATH + "HomelessAnimator.controller");

        // Parameters
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsAgitated", AnimatorControllerParameterType.Bool);

        var rootStateMachine = controller.layers[0].stateMachine;

        // Load animation clips from CityPeople
        var idleClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/idle_m_2_220f.fbx");
        var walkClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/locom_m_slowWalk_40f.fbx");

        // States
        var idle = rootStateMachine.AddState("Idle", new Vector3(0, 0, 0));
        var walk = rootStateMachine.AddState("Walk", new Vector3(200, 0, 0));
        var idleAgitated = rootStateMachine.AddState("IdleAgitated", new Vector3(0, 100, 0));
        var walkAgitated = rootStateMachine.AddState("WalkAgitated", new Vector3(200, 100, 0));
        var gesture = rootStateMachine.AddState("Gesture", new Vector3(100, 200, 0));

        // Assign animation clips
        if (idleClip != null)
        {
            idle.motion = idleClip;
            idleAgitated.motion = idleClip;
            gesture.motion = idleClip;
        }
        if (walkClip != null)
        {
            walk.motion = walkClip;
            walkAgitated.motion = walkClip;
        }

        rootStateMachine.defaultState = idle;

        // Idle <-> Walk
        var idleToWalk = idle.AddTransition(walk);
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        idleToWalk.AddCondition(AnimatorConditionMode.IfNot, 0, "IsAgitated");
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0.2f;

        var walkToIdle = walk.AddTransition(idle);
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0.2f;

        // Normal -> Agitated
        var idleToAgitated = idle.AddTransition(idleAgitated);
        idleToAgitated.AddCondition(AnimatorConditionMode.If, 0, "IsAgitated");
        idleToAgitated.hasExitTime = false;
        idleToAgitated.duration = 0.3f;

        var walkToAgitated = walk.AddTransition(walkAgitated);
        walkToAgitated.AddCondition(AnimatorConditionMode.If, 0, "IsAgitated");
        walkToAgitated.hasExitTime = false;
        walkToAgitated.duration = 0.3f;

        // Agitated -> Normal
        var agitatedToIdle = idleAgitated.AddTransition(idle);
        agitatedToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsAgitated");
        agitatedToIdle.hasExitTime = false;
        agitatedToIdle.duration = 0.5f;

        var agitatedWalkToWalk = walkAgitated.AddTransition(walk);
        agitatedWalkToWalk.AddCondition(AnimatorConditionMode.IfNot, 0, "IsAgitated");
        agitatedWalkToWalk.hasExitTime = false;
        agitatedWalkToWalk.duration = 0.5f;

        // Agitated idle <-> walk
        var agitatedIdleToWalk = idleAgitated.AddTransition(walkAgitated);
        agitatedIdleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        agitatedIdleToWalk.hasExitTime = false;
        agitatedIdleToWalk.duration = 0.2f;

        var agitatedWalkToIdle = walkAgitated.AddTransition(idleAgitated);
        agitatedWalkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        agitatedWalkToIdle.hasExitTime = false;
        agitatedWalkToIdle.duration = 0.2f;

        Debug.Log("[AnimatorGenerator] Created HomelessAnimator.controller");
    }

    #endregion

    #region Old Lady NPC

    private static void GenerateOldLadyController()
    {
        var controller = AnimatorController.CreateAnimatorControllerAtPath(
            CONTROLLER_PATH + "OldLadyAnimator.controller");

        // Parameters
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsDistressed", AnimatorControllerParameterType.Bool);
        controller.AddParameter("OnGround", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsShaken", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsGrateful", AnimatorControllerParameterType.Bool);
        controller.AddParameter("StandUp", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("SitDown", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("FallDown", AnimatorControllerParameterType.Trigger);

        var rootStateMachine = controller.layers[0].stateMachine;

        // Load animation clips from CityPeople
        var idleClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/idle_f_1_150f.fbx");
        var walkClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/locom_f_slowWalk_40f.fbx");

        // States
        var standing = rootStateMachine.AddState("Standing", new Vector3(0, 0, 0));
        var walking = rootStateMachine.AddState("Walking", new Vector3(200, 0, 0));
        var sitting = rootStateMachine.AddState("Sitting", new Vector3(0, -100, 0));
        var sittingDistressed = rootStateMachine.AddState("SittingDistressed", new Vector3(200, -100, 0));
        var onGround = rootStateMachine.AddState("OnGround", new Vector3(400, -100, 0));
        var standingUp = rootStateMachine.AddState("StandingUp", new Vector3(400, 0, 0));
        var sittingShaken = rootStateMachine.AddState("SittingShaken", new Vector3(0, -200, 0));
        var grateful = rootStateMachine.AddState("Grateful", new Vector3(200, -200, 0));

        // Assign animation clips
        if (idleClip != null)
        {
            standing.motion = idleClip;
            sitting.motion = idleClip;
            sittingDistressed.motion = idleClip;
            sittingShaken.motion = idleClip;
            grateful.motion = idleClip;
        }
        if (walkClip != null)
        {
            walking.motion = walkClip;
            standingUp.motion = walkClip; // Use walk as placeholder for standing up
        }

        rootStateMachine.defaultState = standing;

        // Standing <-> Walking
        var standToWalk = standing.AddTransition(walking);
        standToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        standToWalk.hasExitTime = false;
        standToWalk.duration = 0.2f;

        var walkToStand = walking.AddTransition(standing);
        walkToStand.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        walkToStand.hasExitTime = false;
        walkToStand.duration = 0.2f;

        // Sit down
        var standToSit = standing.AddTransition(sitting);
        standToSit.AddCondition(AnimatorConditionMode.If, 0, "SitDown");
        standToSit.hasExitTime = false;
        standToSit.duration = 0.5f;

        // Sitting -> Distressed
        var sitToDistressed = sitting.AddTransition(sittingDistressed);
        sitToDistressed.AddCondition(AnimatorConditionMode.If, 0, "IsDistressed");
        sitToDistressed.hasExitTime = false;
        sitToDistressed.duration = 0.3f;

        var distressedToSit = sittingDistressed.AddTransition(sitting);
        distressedToSit.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDistressed");
        distressedToSit.hasExitTime = false;
        distressedToSit.duration = 0.5f;

        // Fall to ground
        var anyToGround = rootStateMachine.AddAnyStateTransition(onGround);
        anyToGround.AddCondition(AnimatorConditionMode.If, 0, "FallDown");
        anyToGround.hasExitTime = false;
        anyToGround.duration = 0.2f;

        // Get up from ground
        var groundToStandUp = onGround.AddTransition(standingUp);
        groundToStandUp.AddCondition(AnimatorConditionMode.If, 0, "StandUp");
        groundToStandUp.hasExitTime = false;
        groundToStandUp.duration = 0.3f;

        var standUpToStand = standingUp.AddTransition(standing);
        standUpToStand.hasExitTime = true;
        standUpToStand.exitTime = 0.9f;
        standUpToStand.duration = 0.2f;

        // Shaken state
        var sitToShaken = sitting.AddTransition(sittingShaken);
        sitToShaken.AddCondition(AnimatorConditionMode.If, 0, "IsShaken");
        sitToShaken.hasExitTime = false;
        sitToShaken.duration = 0.3f;

        // Grateful state
        var shakenToGrateful = sittingShaken.AddTransition(grateful);
        shakenToGrateful.AddCondition(AnimatorConditionMode.If, 0, "IsGrateful");
        shakenToGrateful.hasExitTime = false;
        shakenToGrateful.duration = 0.5f;

        Debug.Log("[AnimatorGenerator] Created OldLadyAnimator.controller");
    }

    #endregion

    #region Pedestrian NPC

    private static void GeneratePedestrianController()
    {
        var controller = AnimatorController.CreateAnimatorControllerAtPath(
            CONTROLLER_PATH + "PedestrianAnimator.controller");

        // Parameters
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Sidestep", AnimatorControllerParameterType.Trigger);

        var rootStateMachine = controller.layers[0].stateMachine;

        // Load animation clips from CityPeople
        var idleClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/idle_m_1_200f.fbx");
        var walkClip = LoadAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/locom_m_basicWalk_30f.fbx");

        // States
        var idle = rootStateMachine.AddState("Idle", new Vector3(0, 0, 0));
        var walk = rootStateMachine.AddState("Walk", new Vector3(200, 0, 0));
        var sidestep = rootStateMachine.AddState("Sidestep", new Vector3(100, 100, 0));

        // Assign animation clips
        if (idleClip != null) idle.motion = idleClip;
        if (walkClip != null)
        {
            walk.motion = walkClip;
            sidestep.motion = walkClip; // Use walk as placeholder for sidestep
        }

        rootStateMachine.defaultState = idle;

        // Idle <-> Walk
        var idleToWalk = idle.AddTransition(walk);
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0.2f;

        var walkToIdle = walk.AddTransition(idle);
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0.2f;

        // Sidestep
        var anyToSidestep = rootStateMachine.AddAnyStateTransition(sidestep);
        anyToSidestep.AddCondition(AnimatorConditionMode.If, 0, "Sidestep");
        anyToSidestep.hasExitTime = false;
        anyToSidestep.duration = 0.1f;

        var sidestepToIdle = sidestep.AddTransition(idle);
        sidestepToIdle.hasExitTime = true;
        sidestepToIdle.exitTime = 0.9f;
        sidestepToIdle.duration = 0.2f;

        Debug.Log("[AnimatorGenerator] Created PedestrianAnimator.controller");
    }

    #endregion

    #region Bus Driver NPC

    private static void GenerateBusDriverController()
    {
        var controller = AnimatorController.CreateAnimatorControllerAtPath(
            CONTROLLER_PATH + "BusDriverAnimator.controller");

        // Parameters
        controller.AddParameter("DoorOpen", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("UseRadio", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("GestureInside", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

        var rootStateMachine = controller.layers[0].stateMachine;

        // States
        var seated = rootStateMachine.AddState("Seated", new Vector3(0, 0, 0));
        var doorOpen = rootStateMachine.AddState("DoorOpen", new Vector3(200, 0, 0));
        var useRadio = rootStateMachine.AddState("UseRadio", new Vector3(200, 100, 0));
        var gestureInside = rootStateMachine.AddState("GestureInside", new Vector3(200, -100, 0));
        var standing = rootStateMachine.AddState("Standing", new Vector3(0, 100, 0));

        rootStateMachine.defaultState = seated;

        // Door open
        var seatedToDoor = seated.AddTransition(doorOpen);
        seatedToDoor.AddCondition(AnimatorConditionMode.If, 0, "DoorOpen");
        seatedToDoor.hasExitTime = false;
        seatedToDoor.duration = 0.2f;

        var doorToSeated = doorOpen.AddTransition(seated);
        doorToSeated.hasExitTime = true;
        doorToSeated.exitTime = 0.9f;
        doorToSeated.duration = 0.2f;

        // Use radio
        var anyToRadio = rootStateMachine.AddAnyStateTransition(useRadio);
        anyToRadio.AddCondition(AnimatorConditionMode.If, 0, "UseRadio");
        anyToRadio.hasExitTime = false;
        anyToRadio.duration = 0.2f;

        var radioToSeated = useRadio.AddTransition(seated);
        radioToSeated.hasExitTime = true;
        radioToSeated.exitTime = 0.9f;
        radioToSeated.duration = 0.3f;

        // Gesture inside
        var anyToGesture = rootStateMachine.AddAnyStateTransition(gestureInside);
        anyToGesture.AddCondition(AnimatorConditionMode.If, 0, "GestureInside");
        anyToGesture.hasExitTime = false;
        anyToGesture.duration = 0.2f;

        var gestureToSeated = gestureInside.AddTransition(seated);
        gestureToSeated.hasExitTime = true;
        gestureToSeated.exitTime = 0.9f;
        gestureToSeated.duration = 0.3f;

        Debug.Log("[AnimatorGenerator] Created BusDriverAnimator.controller");
    }

    #endregion

    [MenuItem("StandGuard/Assign Animators to NPCs")]
    public static void AssignAnimatorsToNPCs()
    {
        int assigned = 0;

        // Find and assign animators
        assigned += AssignAnimator("Criminal", "CriminalAnimator");
        assigned += AssignAnimator("Criminal_Placeholder", "CriminalAnimator");
        assigned += AssignAnimator("Homeless", "HomelessAnimator");
        assigned += AssignAnimator("Homeless_Placeholder", "HomelessAnimator");
        assigned += AssignAnimator("OldLady", "OldLadyAnimator");
        assigned += AssignAnimator("OldLady_Placeholder", "OldLadyAnimator");
        assigned += AssignAnimator("Pedestrian", "PedestrianAnimator");
        assigned += AssignAnimator("Pedestrian_Placeholder", "PedestrianAnimator");
        assigned += AssignAnimator("BusDriver", "BusDriverAnimator");
        assigned += AssignAnimator("BusDriver_Placeholder", "BusDriverAnimator");

        EditorUtility.DisplayDialog("Animators Assigned",
            $"Assigned {assigned} animator controllers to NPCs.",
            "OK");
    }

    private static int AssignAnimator(string npcName, string controllerName)
    {
        GameObject npc = GameObject.Find(npcName);
        if (npc == null) return 0;

        Animator animator = npc.GetComponent<Animator>();
        if (animator == null)
            animator = npc.AddComponent<Animator>();

        string path = CONTROLLER_PATH + controllerName + ".controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);

        if (controller != null)
        {
            animator.runtimeAnimatorController = controller;
            Debug.Log($"[AnimatorGenerator] Assigned {controllerName} to {npcName}");
            return 1;
        }

        return 0;
    }

    /// <summary>
    /// Loads an animation clip from an FBX file.
    /// </summary>
    private static AnimationClip LoadAnimationClip(string fbxPath)
    {
        // Load all assets at path - FBX files contain multiple sub-assets
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);

        foreach (var asset in assets)
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                Debug.Log($"[AnimatorGenerator] Loaded animation clip: {clip.name} from {fbxPath}");
                return clip;
            }
        }

        Debug.LogWarning($"[AnimatorGenerator] No animation clip found in: {fbxPath}");
        return null;
    }
}
