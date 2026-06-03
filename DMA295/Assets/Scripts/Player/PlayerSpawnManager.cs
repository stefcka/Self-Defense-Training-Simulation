using UnityEngine;

/// <summary>
/// Moves the OVRCameraRig to the PlayerSpawn position at runtime.
/// Includes ground detection to prevent falling through the floor.
/// Attach to any GameObject in the scene (e.g., GameManager).
/// </summary>
public class PlayerSpawnManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerSpawn;
    [SerializeField] private Transform cameraRig;

    [Header("Settings")]
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private bool matchRotation = true;

    [Header("Ground Detection")]
    [SerializeField] private bool preventFallThrough = true;
    [SerializeField] private float groundCheckDistance = 10f;
    [SerializeField] private float minHeightAboveGround = 0f; // 0 for floor-level tracking
    [SerializeField] private LayerMask groundLayers = -1; // All layers by default

    private void Start()
    {
        if (spawnOnStart)
        {
            SpawnPlayer();
        }
    }

    private void Update()
    {
        if (preventFallThrough && cameraRig != null)
        {
            EnsureAboveGround();
        }
    }

    public void SpawnPlayer()
    {
        // Find PlayerSpawn if not assigned
        if (playerSpawn == null)
        {
            var spawnObj = GameObject.Find("PlayerSpawn");
            if (spawnObj != null)
            {
                playerSpawn = spawnObj.transform;
            }
            else
            {
                Debug.LogWarning("[PlayerSpawnManager] No PlayerSpawn found in scene");
                return;
            }
        }

        // Find OVRCameraRig if not assigned
        if (cameraRig == null)
        {
            var ovrRig = FindAnyObjectByType<OVRCameraRig>();
            if (ovrRig != null)
            {
                cameraRig = ovrRig.transform;
            }
            else
            {
                Debug.LogWarning("[PlayerSpawnManager] No OVRCameraRig found in scene");
                return;
            }
        }

        // Get spawn position with ground check
        Vector3 spawnPosition = GetGroundedPosition(playerSpawn.position);

        // Move camera rig to spawn position
        cameraRig.position = spawnPosition;

        if (matchRotation)
        {
            cameraRig.rotation = playerSpawn.rotation;
        }

        Debug.Log($"[PlayerSpawnManager] Spawned player at {spawnPosition} (original: {playerSpawn.position})");
    }

    /// <summary>
    /// Gets a position that is guaranteed to be above the ground.
    /// </summary>
    private Vector3 GetGroundedPosition(Vector3 position)
    {
        // Raycast down from above the position to find ground
        Vector3 rayStart = position + Vector3.up * 2f;

        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, groundCheckDistance + 2f, groundLayers))
        {
            // Place at ground level plus minimum height
            Vector3 groundedPos = hit.point;
            groundedPos.y += minHeightAboveGround;

            Debug.Log($"[PlayerSpawnManager] Ground found at Y={hit.point.y}, positioning at Y={groundedPos.y}");
            return groundedPos;
        }

        // No ground found, use original position
        Debug.LogWarning($"[PlayerSpawnManager] No ground found below {position}, using original position");
        return position;
    }

    /// <summary>
    /// Continuously checks if player is below ground and corrects.
    /// </summary>
    private void EnsureAboveGround()
    {
        Vector3 currentPos = cameraRig.position;

        // Raycast down from current position
        if (Physics.Raycast(currentPos + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, groundCheckDistance, groundLayers))
        {
            float groundY = hit.point.y + minHeightAboveGround;

            // If we're below ground, correct it
            if (currentPos.y < groundY - 0.1f)
            {
                currentPos.y = groundY;
                cameraRig.position = currentPos;
                Debug.Log($"[PlayerSpawnManager] Corrected player position to Y={groundY} (was falling through ground)");
            }
        }
        else
        {
            // No ground detected - raycast down from higher up to find any ground
            if (Physics.Raycast(currentPos + Vector3.up * 5f, Vector3.down, out RaycastHit farHit, groundCheckDistance + 5f, groundLayers))
            {
                float groundY = farHit.point.y + minHeightAboveGround;
                if (currentPos.y < groundY)
                {
                    currentPos.y = groundY;
                    cameraRig.position = currentPos;
                    Debug.Log($"[PlayerSpawnManager] Recovered player from fall, placed at Y={groundY}");
                }
            }
        }
    }

    /// <summary>
    /// Respawn player at the spawn point (can be called during gameplay).
    /// </summary>
    public void RespawnPlayer()
    {
        SpawnPlayer();
    }
}
