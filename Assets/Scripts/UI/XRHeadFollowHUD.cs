using UnityEngine;

namespace AjnaMed.UI
{
    /// <summary>
    /// Keeps an XR World-Space HUD smoothly positioned in front of the user's head/camera
    /// so it follows head movement comfortably without jarring 1:1 jitter.
    /// </summary>
    public class XRHeadFollowHUD : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform headTransform;

        [Header("Placement")]
        [Tooltip("Forward distance from the user's face in meters.")]
        [SerializeField] private float distance = 1.85f;
        [Tooltip("Vertical offset relative to eye level in meters.")]
        [SerializeField] private float verticalOffset = -0.06f;

        [Header("Smoothing")]
        [SerializeField] private float positionSmoothSpeed = 7f;
        [SerializeField] private float rotationSmoothSpeed = 8f;
        [Tooltip("Include head pitch (up/down tilt) clamped to avoid flipping.")]
        [SerializeField] private bool followPitch = true;
        [SerializeField] private float maxPitchAngle = 35f;

        private bool _initialized;

        private void Start()
        {
            ResolveHead();
            SnapToHead();
        }

        private void LateUpdate()
        {
            if (headTransform == null)
            {
                ResolveHead();
                if (headTransform == null) return;
            }

            if (!_initialized)
            {
                SnapToHead();
                return;
            }

            GetTargetPose(out Vector3 targetPos, out Quaternion targetRot);

            float posT = 1f - Mathf.Exp(-positionSmoothSpeed * Time.unscaledDeltaTime);
            float rotT = 1f - Mathf.Exp(-rotationSmoothSpeed * Time.unscaledDeltaTime);

            transform.position = Vector3.Lerp(transform.position, targetPos, posT);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotT);
        }

        private void ResolveHead()
        {
            if (headTransform == null && Camera.main != null)
                headTransform = Camera.main.transform;
        }

        private void SnapToHead()
        {
            if (headTransform == null) return;
            GetTargetPose(out Vector3 targetPos, out Quaternion targetRot);
            transform.position = targetPos;
            transform.rotation = targetRot;
            _initialized = true;
        }

        private void GetTargetPose(out Vector3 targetPos, out Quaternion targetRot)
        {
            Vector3 forward = headTransform.forward;

            if (followPitch)
            {
                // Clamp vertical tilt so HUD stays comfortable if looking straight up/down
                Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z);
                if (flatFwd.sqrMagnitude < 0.0001f) flatFwd = Vector3.forward;
                flatFwd.Normalize();

                float pitch = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                pitch = Mathf.Clamp(pitch, -maxPitchAngle, maxPitchAngle);
                Quaternion yawRot = Quaternion.LookRotation(flatFwd, Vector3.up);
                forward = yawRot * Quaternion.Euler(-pitch, 0f, 0f) * Vector3.forward;
            }
            else
            {
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
                forward.Normalize();
            }

            targetPos = headTransform.position + forward * distance + Vector3.up * verticalOffset;
            targetRot = Quaternion.LookRotation(targetPos - headTransform.position, Vector3.up);
        }
    }
}
