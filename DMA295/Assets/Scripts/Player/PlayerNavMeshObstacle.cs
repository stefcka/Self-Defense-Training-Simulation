using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Adds a NavMeshObstacle at the player's position so NPCs avoid walking through the player.
/// Follows the player's head position but stays at ground level.
/// </summary>
public class PlayerNavMeshObstacle : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float obstacleRadius = 0.4f;
    [SerializeField] private float obstacleHeight = 1.8f;

    private NavMeshObstacle obstacle;
    private Transform headTransform;

    private void Start()
    {
        // Create obstacle on this object
        obstacle = gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Capsule;
        obstacle.radius = obstacleRadius;
        obstacle.height = obstacleHeight;

        // Use carving for proper pathfinding avoidance
        // These settings balance responsiveness with performance
        obstacle.carving = true;
        obstacle.carvingMoveThreshold = 0.25f;  // Only re-carve when moved 25cm (reduces CPU load)
        obstacle.carvingTimeToStationary = 0.5f; // Wait 0.5s before carving (reduces frequent updates)
        obstacle.carveOnlyStationary = false;    // Still block while moving

        FindHeadTransform();

        Debug.Log($"[PlayerNavMeshObstacle] Created NavMeshObstacle with radius {obstacleRadius}m");
    }

    private void FindHeadTransform()
    {
        if (HandTrackingState.Instance != null)
        {
            headTransform = HandTrackingState.Instance.HeadTransform;
        }

        if (headTransform == null)
        {
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null)
            {
                headTransform = cameraRig.centerEyeAnchor;
            }
        }

        if (headTransform == null)
        {
            headTransform = Camera.main?.transform;
        }
    }

    private void Update()
    {
        if (headTransform == null)
        {
            FindHeadTransform();
            return;
        }

        // Follow head position but stay at ground level (y = 0 or raycast to ground)
        Vector3 targetPos = headTransform.position;
        targetPos.y = 0f; // Ground level

        transform.position = targetPos;
    }
}
