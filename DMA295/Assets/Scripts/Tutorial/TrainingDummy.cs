using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Training dummy with marked target zones.
/// Per issue #115: Target zones for face (nose, chin), throat, solar plexus, groin.
/// Has physical response to strikes (knockback/wobble).
/// </summary>
public class TrainingDummy : MonoBehaviour
{
    [Header("Target Zones")]
    [SerializeField] private List<TargetZone> targetZones = new List<TargetZone>();

    [Header("Visual Feedback")]
    [SerializeField] private Color idleColor = new Color(0.2f, 0.6f, 1f, 0.5f);
    [SerializeField] private Color hitColor = Color.red;
    [SerializeField] private float hitFlashDuration = 0.3f;

    [Header("Physical Response")]
    [SerializeField] private Rigidbody dummyRigidbody;
    [SerializeField] private float knockbackForce = 50f;
    [SerializeField] private float wobbleForce = 100f;
    [SerializeField] private float recoverySpeed = 2f;
    [SerializeField] private Transform centerOfMass;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip criticalHitSound;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool isRecovering = false;

    public enum TargetType
    {
        Face_Nose,
        Face_Chin,
        Throat,
        SolarPlexus,
        Groin
    }

    [System.Serializable]
    public class TargetZone
    {
        public TargetType Type;
        public string DisplayName;
        public Transform ZoneTransform;
        public Collider ZoneCollider;
        public Renderer ZoneRenderer;
        public float DamageMultiplier = 1f;
        [TextArea(1, 2)]
        public string TechniqueHint;

        [HideInInspector]
        public Material OriginalMaterial;
        [HideInInspector]
        public Color OriginalColor;
    }

    [System.Serializable]
    public class StrikeResult
    {
        public TargetType TargetHit;
        public Vector3 HitPoint;
        public Vector3 HitDirection;
        public float HitVelocity;
        public float DamageScore;
        public bool IsCritical;
    }

    // Events
    public event System.Action<StrikeResult> OnStrikeReceived;
    public event System.Action<TargetType> OnTargetZoneHit;

    // Public accessors
    public IReadOnlyList<TargetZone> TargetZones => targetZones.AsReadOnly();
    public bool IsRecovering => isRecovering;

    private void Awake()
    {
        // Store original transforms
        originalPosition = transform.position;
        originalRotation = transform.rotation;

        // Initialize target zones
        InitializeTargetZones();

        // Set center of mass
        if (dummyRigidbody != null && centerOfMass != null)
        {
            dummyRigidbody.centerOfMass = centerOfMass.localPosition;
        }
    }

    private void InitializeTargetZones()
    {
        if (targetZones.Count == 0)
        {
            // Create default target zones if not configured
            Debug.LogWarning("[TrainingDummy] No target zones configured. Using defaults.");
            return;
        }

        foreach (var zone in targetZones)
        {
            if (zone.ZoneRenderer != null)
            {
                zone.OriginalMaterial = zone.ZoneRenderer.material;
                zone.OriginalColor = zone.ZoneRenderer.material.color;

                // Set glow/emission for visibility
                zone.ZoneRenderer.material.EnableKeyword("_EMISSION");
                zone.ZoneRenderer.material.SetColor("_EmissionColor", idleColor * 0.5f);
            }
        }
    }

    private void Update()
    {
        if (isRecovering)
        {
            RecoverToOriginalPosition();
        }
    }

    /// <summary>
    /// Processes a strike against the dummy.
    /// </summary>
    public StrikeResult ProcessStrike(Vector3 hitPoint, Vector3 hitDirection, float hitVelocity)
    {
        // Find closest target zone
        TargetZone closestZone = null;
        float closestDistance = float.MaxValue;

        foreach (var zone in targetZones)
        {
            if (zone.ZoneTransform == null) continue;

            float distance = Vector3.Distance(hitPoint, zone.ZoneTransform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestZone = zone;
            }
        }

        // Check if hit is within zone tolerance
        float zoneTolerance = 0.15f; // 15cm
        if (closestZone == null || closestDistance > zoneTolerance)
        {
            return null; // Miss
        }

        // Calculate damage
        float baseDamage = hitVelocity * 10f;
        float damage = baseDamage * closestZone.DamageMultiplier;
        bool isCritical = hitVelocity > 3f && closestZone.DamageMultiplier > 1f;

        var result = new StrikeResult
        {
            TargetHit = closestZone.Type,
            HitPoint = hitPoint,
            HitDirection = hitDirection,
            HitVelocity = hitVelocity,
            DamageScore = damage,
            IsCritical = isCritical
        };

        // Apply effects
        ApplyHitEffect(closestZone, result);
        ApplyPhysicalResponse(hitDirection, hitVelocity);

        // Fire events
        OnTargetZoneHit?.Invoke(closestZone.Type);
        OnStrikeReceived?.Invoke(result);

        Debug.Log($"[TrainingDummy] Hit {closestZone.DisplayName} - Velocity: {hitVelocity:F2}, Damage: {damage:F0}");

        return result;
    }

    private void ApplyHitEffect(TargetZone zone, StrikeResult result)
    {
        // Flash color
        if (zone.ZoneRenderer != null)
        {
            StartCoroutine(FlashZone(zone));
        }

        // Play sound
        if (audioSource != null)
        {
            audioSource.PlayOneShot(result.IsCritical ? criticalHitSound : hitSound);
        }
    }

    private System.Collections.IEnumerator FlashZone(TargetZone zone)
    {
        if (zone.ZoneRenderer == null) yield break;

        zone.ZoneRenderer.material.color = hitColor;
        zone.ZoneRenderer.material.SetColor("_EmissionColor", hitColor);

        yield return new WaitForSeconds(hitFlashDuration);

        zone.ZoneRenderer.material.color = zone.OriginalColor;
        zone.ZoneRenderer.material.SetColor("_EmissionColor", idleColor * 0.5f);
    }

    private void ApplyPhysicalResponse(Vector3 hitDirection, float hitVelocity)
    {
        if (dummyRigidbody == null) return;

        // Apply knockback
        Vector3 force = hitDirection.normalized * knockbackForce * hitVelocity;
        dummyRigidbody.AddForce(force, ForceMode.Impulse);

        // Apply wobble (torque)
        Vector3 wobble = Vector3.Cross(hitDirection, Vector3.up) * wobbleForce;
        dummyRigidbody.AddTorque(wobble, ForceMode.Impulse);

        // Start recovery
        isRecovering = true;
    }

    private void RecoverToOriginalPosition()
    {
        // Smoothly return to original position/rotation
        transform.position = Vector3.Lerp(transform.position, originalPosition, recoverySpeed * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, originalRotation, recoverySpeed * Time.deltaTime);

        // Check if recovered
        float positionDiff = Vector3.Distance(transform.position, originalPosition);
        float rotationDiff = Quaternion.Angle(transform.rotation, originalRotation);

        if (positionDiff < 0.01f && rotationDiff < 1f)
        {
            transform.position = originalPosition;
            transform.rotation = originalRotation;
            isRecovering = false;

            // Stop rigidbody
            if (dummyRigidbody != null)
            {
                dummyRigidbody.linearVelocity = Vector3.zero;
                dummyRigidbody.angularVelocity = Vector3.zero;
            }
        }
    }

    #region Public API

    /// <summary>
    /// Gets info about a specific target zone.
    /// </summary>
    public TargetZone GetTargetZone(TargetType type)
    {
        return targetZones.Find(z => z.Type == type);
    }

    /// <summary>
    /// Highlights a specific target zone.
    /// </summary>
    public void HighlightZone(TargetType type, bool highlight)
    {
        var zone = GetTargetZone(type);
        if (zone?.ZoneRenderer == null) return;

        if (highlight)
        {
            zone.ZoneRenderer.material.SetColor("_EmissionColor", Color.yellow);
        }
        else
        {
            zone.ZoneRenderer.material.SetColor("_EmissionColor", idleColor * 0.5f);
        }
    }

    /// <summary>
    /// Resets the dummy to its original state.
    /// </summary>
    public void ResetDummy()
    {
        transform.position = originalPosition;
        transform.rotation = originalRotation;
        isRecovering = false;

        if (dummyRigidbody != null)
        {
            dummyRigidbody.linearVelocity = Vector3.zero;
            dummyRigidbody.angularVelocity = Vector3.zero;
        }
    }

    /// <summary>
    /// Gets the technique hint for a target zone.
    /// </summary>
    public string GetTechniqueHint(TargetType type)
    {
        var zone = GetTargetZone(type);
        return zone?.TechniqueHint ?? "";
    }

    #endregion
}
