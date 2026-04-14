using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Fallback panel selection system for when voice recognition fails or is unavailable.
/// Per GDD: "When voice recognition is not available or fails, players can use
/// pointing gestures to select verbal phrases from floating panels."
///
/// This system integrates with VerbalPlaylistPanelManager and provides:
/// - Gaze-based highlighting
/// - Pinch-to-select interaction
/// - Visual feedback on selection
/// - Timeout-based auto-fallback when voice fails
/// </summary>
public class FallbackPanelSelector : MonoBehaviour
{
    public static FallbackPanelSelector Instance { get; private set; }

    [Header("Activation Settings")]
    [SerializeField] private bool alwaysShowPanels = false;
    [SerializeField] private float voiceFailureTimeout = 5f;
    [SerializeField] private bool autoActivateOnVoiceFailure = true;

    [Header("Selection Settings")]
    [SerializeField] private float gazeHighlightTime = 0.3f;
    [SerializeField] private float selectionCooldown = 0.5f;
    [SerializeField] private LayerMask panelLayer;

    [Header("Visual Feedback")]
    [SerializeField] private Color highlightColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Color selectedColor = new Color(0.3f, 1f, 0.3f, 1f);
    [SerializeField] private float pulseSpeed = 3f;
    [SerializeField] private float pulseIntensity = 0.2f;

    [Header("Audio Feedback")]
    [SerializeField] private AudioClip highlightSound;
    [SerializeField] private AudioClip selectSound;
    [SerializeField] private AudioSource audioSource;

    [Header("State")]
    [SerializeField] private bool isActive = false;
    [SerializeField] private bool voiceRecognitionAvailable = false;

    // Selection state
    private VerbalPanel currentHighlightedPanel;
    private float highlightTimer = 0f;
    private float cooldownTimer = 0f;
    private float voiceFailureTimer = 0f;
    private bool wasVoiceListening = false;

    // References
    private Transform playerHead;
    private HandTrackingState handState;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        handState = HandTrackingState.Instance;
        playerHead = handState?.HeadTransform ?? Camera.main?.transform;

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        // Subscribe to voice recognition events
        EventBus.Subscribe<VoiceRecognitionStateChangedEvent>(OnVoiceRecognitionStateChanged);
        EventBus.Subscribe<VoiceRecognitionFailedEvent>(OnVoiceRecognitionFailed);

        // Check initial state
        CheckVoiceAvailability();
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<VoiceRecognitionStateChangedEvent>(OnVoiceRecognitionStateChanged);
        EventBus.Unsubscribe<VoiceRecognitionFailedEvent>(OnVoiceRecognitionFailed);
    }

    private void Update()
    {
        // Update cooldown
        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }

        // Track voice failure timeout
        UpdateVoiceFailureTracking();

        // Only process selection when active
        if (!isActive && !alwaysShowPanels)
            return;

        // Process pointing/gaze selection
        ProcessGazeSelection();

        // Process pinch selection
        ProcessPinchSelection();
    }

    private void UpdateVoiceFailureTracking()
    {
        if (!autoActivateOnVoiceFailure)
            return;

        // Check if voice recognition is listening but not getting results
        bool currentlyListening = IsVoiceListening();

        if (currentlyListening && !wasVoiceListening)
        {
            // Started listening
            voiceFailureTimer = voiceFailureTimeout;
        }
        else if (currentlyListening && voiceFailureTimer > 0)
        {
            voiceFailureTimer -= Time.deltaTime;

            if (voiceFailureTimer <= 0)
            {
                // Voice timed out - activate fallback panels
                ActivateFallbackMode("Voice recognition timeout");
            }
        }

        wasVoiceListening = currentlyListening;
    }

    private void ProcessGazeSelection()
    {
        if (playerHead == null)
            return;

        // Cast ray from either pointing hand or head
        Ray selectionRay = GetSelectionRay();

        if (Physics.Raycast(selectionRay, out RaycastHit hit, 3f, panelLayer))
        {
            var panel = hit.collider.GetComponent<VerbalPanel>();

            if (panel != null)
            {
                if (panel != currentHighlightedPanel)
                {
                    // New panel highlighted
                    UnhighlightCurrent();
                    HighlightPanel(panel);
                    highlightTimer = 0f;
                }
                else
                {
                    // Continue highlighting
                    highlightTimer += Time.deltaTime;

                    // Apply pulse effect
                    ApplyPulseEffect(panel);
                }
            }
            else
            {
                UnhighlightCurrent();
            }
        }
        else
        {
            UnhighlightCurrent();
        }
    }

    private Ray GetSelectionRay()
    {
        // If pointing gesture is active, use pointing ray
        if (GestureRecognizer.Instance != null && GestureRecognizer.Instance.IsPointing)
        {
            return GestureRecognizer.Instance.GetPointingRay();
        }

        // Otherwise use head gaze
        if (playerHead != null)
        {
            return new Ray(playerHead.position, playerHead.forward);
        }

        return new Ray(Vector3.zero, Vector3.forward);
    }

    private void ProcessPinchSelection()
    {
        if (currentHighlightedPanel == null)
            return;

        if (cooldownTimer > 0)
            return;

        // Check for pinch gesture
        bool isPinching = false;

        if (handState != null)
        {
            isPinching = handState.Left.IsPinching || handState.Right.IsPinching;
        }

        if (isPinching && highlightTimer >= gazeHighlightTime)
        {
            SelectCurrentPanel();
        }
    }

    private void HighlightPanel(VerbalPanel panel)
    {
        currentHighlightedPanel = panel;

        var textMesh = panel.GetComponent<TextMesh>();
        if (textMesh != null)
        {
            // Store original color and apply highlight
            // Note: Original color is stored in VerbalPanel.Flash()
        }

        var renderer = panel.GetComponent<Renderer>();
        if (renderer != null)
        {
            // Apply highlight material
        }

        // Play highlight sound
        if (highlightSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(highlightSound, 0.5f);
        }

        EventBus.Publish(new FallbackPanelHighlightedEvent
        {
            PhraseId = panel.PhraseData.Id,
            DisplayText = panel.PhraseData.DisplayText
        });
    }

    private void UnhighlightCurrent()
    {
        if (currentHighlightedPanel == null)
            return;

        // Restore original appearance
        // The VerbalPanel handles its own color restoration in Update()

        currentHighlightedPanel = null;
        highlightTimer = 0f;
    }

    private void ApplyPulseEffect(VerbalPanel panel)
    {
        var textMesh = panel.GetComponent<TextMesh>();
        if (textMesh == null)
            return;

        // Calculate pulse
        float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseIntensity;
        float alpha = 1f + pulse;

        // Apply to color
        Color color = highlightColor;
        color.a = Mathf.Clamp01(alpha);
        textMesh.color = color;
    }

    private void SelectCurrentPanel()
    {
        if (currentHighlightedPanel == null)
            return;

        // Play select sound
        if (selectSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(selectSound);
        }

        // Flash the panel
        currentHighlightedPanel.Flash();

        // Trigger selection through VerbalPlaylistPanelManager
        currentHighlightedPanel.OnSelect();

        EventBus.Publish(new FallbackPanelSelectedEvent
        {
            PhraseId = currentHighlightedPanel.PhraseData.Id,
            DisplayText = currentHighlightedPanel.PhraseData.DisplayText,
            SelectionTime = highlightTimer
        });

        // Start cooldown
        cooldownTimer = selectionCooldown;

        // Clear highlight
        UnhighlightCurrent();
    }

    #region Voice Recognition Integration

    private void CheckVoiceAvailability()
    {
        // Check if voice recognition is available
        // This would integrate with VoiceRecognitionManager when available
        voiceRecognitionAvailable = false; // Assume not available until confirmed

        if (!voiceRecognitionAvailable && !isActive)
        {
            ActivateFallbackMode("Voice recognition not available");
        }
    }

    private bool IsVoiceListening()
    {
        // This would check the actual voice recognition state
        // For now, return false as voice system may not be implemented yet
        return false;
    }

    private void OnVoiceRecognitionStateChanged(VoiceRecognitionStateChangedEvent e)
    {
        voiceRecognitionAvailable = e.IsAvailable;

        if (!voiceRecognitionAvailable && autoActivateOnVoiceFailure)
        {
            ActivateFallbackMode("Voice recognition unavailable");
        }
        else if (voiceRecognitionAvailable && !alwaysShowPanels)
        {
            DeactivateFallbackMode();
        }
    }

    private void OnVoiceRecognitionFailed(VoiceRecognitionFailedEvent e)
    {
        if (autoActivateOnVoiceFailure)
        {
            ActivateFallbackMode($"Voice recognition failed: {e.Reason}");
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Activates fallback panel selection mode.
    /// </summary>
    public void ActivateFallbackMode(string reason = "Manual activation")
    {
        if (isActive)
            return;

        isActive = true;

        // Show panels
        if (VerbalPlaylistPanelManager.Instance != null)
        {
            VerbalPlaylistPanelManager.Instance.ShowPanels();
        }

        EventBus.Publish(new FallbackModeActivatedEvent { Reason = reason });

        Debug.Log($"[FallbackPanelSelector] Activated: {reason}");
    }

    /// <summary>
    /// Deactivates fallback panel selection mode.
    /// </summary>
    public void DeactivateFallbackMode()
    {
        if (!isActive)
            return;

        isActive = false;
        UnhighlightCurrent();

        // Hide panels if not always showing
        if (!alwaysShowPanels && VerbalPlaylistPanelManager.Instance != null)
        {
            VerbalPlaylistPanelManager.Instance.HidePanels();
        }

        EventBus.Publish(new FallbackModeDeactivatedEvent());

        Debug.Log("[FallbackPanelSelector] Deactivated");
    }

    /// <summary>
    /// Toggles between voice and fallback modes.
    /// </summary>
    public void ToggleFallbackMode()
    {
        if (isActive)
            DeactivateFallbackMode();
        else
            ActivateFallbackMode("Manual toggle");
    }

    /// <summary>
    /// Sets whether panels should always be visible.
    /// </summary>
    public void SetAlwaysShowPanels(bool show)
    {
        alwaysShowPanels = show;
        PlayerPrefs.SetInt("AlwaysShowVerbalPanels", show ? 1 : 0);
        PlayerPrefs.Save();

        if (show)
        {
            VerbalPlaylistPanelManager.Instance?.ShowPanels();
        }
    }

    public bool IsActive => isActive;
    public bool IsVoiceAvailable => voiceRecognitionAvailable;
    public VerbalPanel CurrentHighlightedPanel => currentHighlightedPanel;

    #endregion
}

#region Events

public struct FallbackModeActivatedEvent
{
    public string Reason;
}

public struct FallbackModeDeactivatedEvent { }

public struct FallbackPanelHighlightedEvent
{
    public string PhraseId;
    public string DisplayText;
}

public struct FallbackPanelSelectedEvent
{
    public string PhraseId;
    public string DisplayText;
    public float SelectionTime;
}

public struct VoiceRecognitionStateChangedEvent
{
    public bool IsAvailable;
    public bool IsListening;
}

public struct VoiceRecognitionFailedEvent
{
    public string Reason;
    public float ConfidenceScore;
}

#endregion
