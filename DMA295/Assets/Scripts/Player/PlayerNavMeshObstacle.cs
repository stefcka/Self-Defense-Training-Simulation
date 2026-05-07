using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Adds a NavMeshObstacle at the player's position so NPCs avoid walking through the player.
/// Follows the player's head position but stays at ground level.
/// </summary>
public class PlayerNavMeshObstacle : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float obstacleRadius = 0.5f; // Size of hole carved in NavMesh where player stands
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

        // Enable carving so the NavMesh has a hole where the player stands.
        // This forces NPCs to pathfind AROUND the player instead of through them.
        // Note: RVO only works between NavMeshAgents, NOT between agents and obstacles.
        // With carving=false the obstacle does nothing and agents try to walk through the player.
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false; // Carve even when player is moving
        obstacle.carvingMoveThreshold = 0.1f; // Update carving when player moves 10cm
        obstacle.carvingTimeToStationary = 0.1f; // Quick carve updates

        FindHeadTransform();

        Debug.Log($"[PlayerNavMeshObstacle] Created NavMeshObstacle with radius {obstacleRadius}m, carving={obstacle.carving}");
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
