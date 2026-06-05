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

    // Cache player colliders to ignore during raycasts
    private Collider[] playerColliders;

    private void Start()
    {
        if (spawnOnStart)
        {
            SpawnPlayer();
        }
    }

    private bool hasSpawned = false;
    private float spawnGraceTime = 2f; // Wait 2 seconds after spawn before checking
    private float timeSinceSpawn = 0f;

    private void Update()
    {
        if (!hasSpawned || !preventFallThrough || cameraRig == null) return;

        timeSinceSpawn += Time.deltaTime;

        // Wait for VR tracking to stabilize after spawn
        if (timeSinceSpawn < spawnGraceTime) return;

        EnsureAboveGround();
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

        // Cache player colliders to ignore during ground checks
        CachePlayerColliders();

        // Get spawn position with ground check
        Vector3 spawnPosition = GetGroundedPosition(playerSpawn.position);

        // Move camera rig to spawn position
        cameraRig.position = spawnPosition;

        if (matchRotation)
        {
            cameraRig.rotation = playerSpawn.rotation;
        }

        Debug.Log($"[PlayerSpawnManager] Spawned player at {spawnPosition} (original: {playerSpawn.position})");

        hasSpawned = true;
        timeSinceSpawn = 0f;
    }

    /// <summary>
    /// Gets a position that is guaranteed to be above the ground.
    /// </summary>
    private Vector3 GetGroundedPosition(Vector3 position)
    {
        // Raycast down from above the position to find ground
        Vector3 rayStart = position + Vector3.up * 2f;

        if (RaycastIgnoringPlayer(rayStart, Vector3.down, out RaycastHit hit, groundCheckDistance + 2f))
        {
            // Place at ground level plus minimum height
            Vector3 groundedPos = hit.point;
            groundedPos.y += minHeightAboveGround;

            Debug.Log($"[PlayerSpawnManager] Ground found: {hit.collider.name} (layer={LayerMask.LayerToName(hit.collider.gameObject.layer)}) at Y={hit.point.y}");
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
        if (RaycastIgnoringPlayer(currentPos + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, groundCheckDistance))
        {
            float groundY = hit.point.y + minHeightAboveGround;

            // If we're significantly below ground (more than 1 meter), correct it
            if (currentPos.y < groundY - 1f)
            {
                Debug.Log($"[PlayerSpawnManager] Below ground! player Y={currentPos.y}, ground={hit.collider.name} at Y={hit.point.y}");
                currentPos.y = groundY;
                cameraRig.position = currentPos;
            }
        }
        else
        {
            // No ground detected - raycast down from higher up to find any ground
            if (RaycastIgnoringPlayer(currentPos + Vector3.up * 5f, Vector3.down, out RaycastHit farHit, groundCheckDistance + 5f))
            {
                float groundY = farHit.point.y + minHeightAboveGround;
                if (currentPos.y < groundY)
                {
                    Debug.Log($"[PlayerSpawnManager] FALL DETECTED: player at Y={currentPos.y}, ground={farHit.collider.name} at Y={farHit.point.y}");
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

    /// <summary>
    /// Cache all colliders on the player/camera rig to ignore during raycasts.
    /// </summary>
    private void CachePlayerColliders()
    {
        var colliderList = new System.Collections.Generic.List<Collider>();

        // Get colliders from cameraRig
        if (cameraRig != null)
        {
            colliderList.AddRange(cameraRig.GetComponentsInChildren<Collider>(true));
        }

        // Also find PlayerController if it exists separately
        var playerController = GameObject.Find("PlayerController");
        if (playerController != null)
        {
            colliderList.AddRange(playerController.GetComponentsInChildren<Collider>(true));
            Debug.Log($"[PlayerSpawnManager] Found PlayerController with {playerController.GetComponentsInChildren<Collider>(true).Length} colliders");
        }

        // Find any object with "Player" tag
        var taggedPlayers = GameObject.FindGameObjectsWithTag("Player");
        foreach (var p in taggedPlayers)
        {
            colliderList.AddRange(p.GetComponentsInChildren<Collider>(true));
        }

        playerColliders = colliderList.ToArray();
        Debug.Log($"[PlayerSpawnManager] Cached {playerColliders.Length} player colliders to ignore");
    }

    /// <summary>
    /// Check if a collider belongs to the player.
    /// </summary>
    private bool IsPlayerCollider(Collider col)
    {
        if (playerColliders == null) return false;
        foreach (var pc in playerColliders)
        {
            if (pc == col) return true;
        }
        return false;
    }

    /// <summary>
    /// Raycast ignoring player colliders. Returns true if non-player ground was hit.
    /// </summary>
    private bool RaycastIgnoringPlayer(Vector3 origin, Vector3 direction, out RaycastHit hit, float distance)
    {
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, distance, groundLayers);

        // Find closest non-player hit
        float closestDist = float.MaxValue;
        hit = default;
        bool found = false;

        foreach (var h in hits)
        {
            if (!IsPlayerCollider(h.collider) && h.distance < closestDist)
            {
                closestDist = h.distance;
                hit = h;
                found = true;
            }
        }

        return found;
    }
}
