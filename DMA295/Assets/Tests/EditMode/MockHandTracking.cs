using UnityEngine;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// Mock hand tracking data for testing gesture recognition without VR hardware.
    /// Can be used to simulate hand poses and movements in tests.
    /// </summary>
    public class MockHandTrackingData
    {
        public MockHandState Left { get; private set; } = new MockHandState();
        public MockHandState Right { get; private set; } = new MockHandState();
        public Vector3 HeadPosition { get; set; } = Vector3.zero;
        public Vector3 HeadForward { get; set; } = Vector3.forward;

        /// <summary>
        /// Simulates a pointing gesture with the right hand.
        /// </summary>
        public void SimulateRightPointing()
        {
            Right.IsTracked = true;
            Right.IsPointing = true;
            Right.IsIndexExtended = true;
            Right.IsMiddleExtended = false;
            Right.IsRingExtended = false;
            Right.IsPinkyExtended = false;
            Right.IsThumbExtended = true;
            Right.WristPosition = HeadPosition + HeadForward * 0.4f + Vector3.right * 0.2f;
            Right.IndexTipPosition = Right.WristPosition + HeadForward * 0.15f;
        }

        /// <summary>
        /// Simulates a fence position with both hands.
        /// </summary>
        public void SimulateFencePosition()
        {
            // Left hand in fence position
            Left.IsTracked = true;
            Left.IsOpenPalm = true;
            Left.WristPosition = HeadPosition + HeadForward * 0.35f + Vector3.left * 0.15f;
            Left.WristPosition += Vector3.up * 0.1f; // Slightly raised

            // Right hand in fence position
            Right.IsTracked = true;
            Right.IsOpenPalm = true;
            Right.WristPosition = HeadPosition + HeadForward * 0.35f + Vector3.right * 0.15f;
            Right.WristPosition += Vector3.up * 0.1f;
        }

        /// <summary>
        /// Simulates a phone pinch gesture near the head.
        /// </summary>
        public void SimulatePhonePinch()
        {
            Right.IsTracked = true;
            Right.IsPinching = true;
            Right.PinchStrength = 1f;
            Right.WristPosition = HeadPosition + Vector3.right * 0.15f + Vector3.up * 0.05f;
            Right.IndexTipPosition = Right.WristPosition + Vector3.forward * 0.05f;
            Right.ThumbTipPosition = Right.IndexTipPosition + Vector3.down * 0.02f;
        }

        /// <summary>
        /// Simulates a push gesture with velocity.
        /// </summary>
        public void SimulatePushGesture(float velocity)
        {
            Right.IsTracked = true;
            Right.IsOpenPalm = true;
            Right.WristPosition = HeadPosition + HeadForward * 0.4f;
            Right.WristVelocity = HeadForward * velocity;
        }

        /// <summary>
        /// Simulates a beckoning curl gesture.
        /// </summary>
        public void SimulateBeckoning()
        {
            Right.IsTracked = true;
            Right.IsIndexExtended = false;
            Right.IsMiddleExtended = false;
            Right.WristPosition = HeadPosition + HeadForward * 0.3f + Vector3.right * 0.2f;
        }

        /// <summary>
        /// Resets all hand states to default (not tracked).
        /// </summary>
        public void Reset()
        {
            Left = new MockHandState();
            Right = new MockHandState();
        }
    }

    /// <summary>
    /// Mock state for a single hand.
    /// </summary>
    public class MockHandState
    {
        // Tracking
        public bool IsTracked { get; set; } = false;

        // Positions
        public Vector3 WristPosition { get; set; } = Vector3.zero;
        public Vector3 IndexTipPosition { get; set; } = Vector3.zero;
        public Vector3 ThumbTipPosition { get; set; } = Vector3.zero;
        public Vector3 MiddleTipPosition { get; set; } = Vector3.zero;

        // Velocities
        public Vector3 WristVelocity { get; set; } = Vector3.zero;

        // Finger states
        public bool IsIndexExtended { get; set; } = false;
        public bool IsMiddleExtended { get; set; } = false;
        public bool IsRingExtended { get; set; } = false;
        public bool IsPinkyExtended { get; set; } = false;
        public bool IsThumbExtended { get; set; } = false;

        // Composite states
        public bool IsPointing { get; set; } = false;
        public bool IsOpenPalm { get; set; } = false;
        public bool IsPinching { get; set; } = false;
        public float PinchStrength { get; set; } = 0f;

        /// <summary>
        /// Gets the distance between thumb and index finger tips.
        /// </summary>
        public float GetPinchDistance()
        {
            return Vector3.Distance(ThumbTipPosition, IndexTipPosition);
        }
    }

    /// <summary>
    /// Test scenarios for gesture recognition.
    /// </summary>
    public static class GestureTestScenarios
    {
        /// <summary>
        /// Creates a sequence of hand states simulating a fence-to-push transition.
        /// </summary>
        public static MockHandTrackingData[] CreateFenceToPushSequence(int frameCount)
        {
            var sequence = new MockHandTrackingData[frameCount];

            for (int i = 0; i < frameCount; i++)
            {
                sequence[i] = new MockHandTrackingData();
                float t = i / (float)(frameCount - 1);

                if (t < 0.5f)
                {
                    // First half: fence position
                    sequence[i].SimulateFencePosition();
                }
                else
                {
                    // Second half: transition to push
                    sequence[i].SimulatePushGesture(Mathf.Lerp(0f, 2f, (t - 0.5f) * 2f));
                }
            }

            return sequence;
        }

        /// <summary>
        /// Creates hand data for testing distance calculations.
        /// </summary>
        public static MockHandTrackingData CreateAtDistance(float distance)
        {
            var data = new MockHandTrackingData
            {
                HeadPosition = Vector3.zero,
                HeadForward = Vector3.forward
            };

            data.Right.IsTracked = true;
            data.Right.WristPosition = Vector3.forward * distance;

            return data;
        }
    }
}
