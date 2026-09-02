using UnityEngine;
using Unity.Cinemachine;

namespace Watermelon
{
    // Attach this script to the Main Camera GameObject (same one that has CinemachineBrain).
    // Assign it in GameController inspector field "Cinematic Intro".
    public class CinematicIntroController : MonoBehaviour
    {
        [Tooltip("Total duration of the fly-in animation (seconds).")]
        [SerializeField] float introDuration = 2.8f;

        [Tooltip("Ease curve — slow start, fast middle, slow at end.")]
        [SerializeField] AnimationCurve moveCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Manual Override (optional)")]
        [Tooltip("Assign an empty GameObject to set the EXACT start position & rotation manually in Scene view. Leave empty to use auto mode.")]
        [SerializeField] Transform manualStartPoint;

        [Tooltip("If Manual Start Point is empty, use these XYZ values as start position directly.")]
        [SerializeField] bool useManualXYZ = false;
        [SerializeField] Vector3 manualStartPosition = new Vector3(0f, 3f, 30f);
        [SerializeField] Vector3 manualStartRotation = new Vector3(15f, 0f, 0f);

        [Tooltip("Starting FOV when using manual start point or manual XYZ.")]
        [SerializeField] float startFOV = 80f;

        [Header("End Position Adjustment")]
        [Tooltip("Pushes the final camera position relative to Cinemachine offset. Z- = more backward, Y- = more close/low. Does NOT affect gameplay camera.")]
        [SerializeField] Vector3 endPositionOffset = new Vector3(0f, 0f, -3f);

        [Header("Auto Mode (used when Manual Start Point is empty)")]
        [Tooltip("How far ahead on the track (Z+) the camera starts.")]
        [SerializeField] float startForwardOffset = 60f;

        [Tooltip("Lowers the camera start position so the view is more frontal. 0 = same as gameplay height.")]
        [SerializeField] float startHeightReduction = 5f;

        private Camera mainCamera;
        private CinemachineBrain cameraBrain;
        private TweenCase tweenCase;

        private void Awake()
        {
            mainCamera = GetComponent<Camera>();
            cameraBrain = GetComponent<CinemachineBrain>();
        }

        public void Play(Transform playerTransform, SimpleCallback onComplete)
        {
            if (tweenCase != null && !tweenCase.IsCompleted)
                tweenCase.Kill();

            // Read gameplay camera data from active Cinemachine virtual camera
            Vector3 followOffset = new Vector3(0f, 8f, -12f);

            if (CinemachineCameraController.ActiveVirtualCamera != null)
            {
                var follow = CinemachineCameraController.ActiveVirtualCamera.VirtualCamera
                                 .GetComponent<CinemachineFollow>();
                if (follow != null)
                    followOffset = follow.FollowOffset;
            }

            cameraBrain.enabled = false;

            Vector3 playerPos = playerTransform.position;

            // endPos = exact current Main Camera transform (read BEFORE brain was disabled)
            // This guarantees the cinematic lands at the exact same position/rotation as gameplay
            Vector3    endPos = mainCamera.transform.position;
            Quaternion endRot = mainCamera.transform.rotation;
            float      gameplayFOV = mainCamera.fieldOfView;

            // --- Start position & rotation ---
            Vector3    startPos;
            Quaternion startRot;
            float      startFov;

            if (manualStartPoint != null)
            {
                // Use the manually placed GameObject's transform
                startPos = manualStartPoint.position;
                startRot = manualStartPoint.rotation;
                startFov = startFOV;
            }
            else if (useManualXYZ)
            {
                // Use direct XYZ + Euler values from inspector
                startPos = manualStartPosition;
                startRot = Quaternion.Euler(manualStartRotation);
                startFov = startFOV;
            }
            else
            {
                // Auto mode: push the gameplay position forward + lower it
                startPos = endPos + Vector3.forward * startForwardOffset;
                startPos.y -= startHeightReduction;
                startRot = endRot; // same angle as gameplay, just shifted forward
                startFov = startFOV;
            }

            // Snap camera to start
            mainCamera.transform.position = startPos;
            mainCamera.transform.rotation = startRot;
            mainCamera.fieldOfView        = startFov;

            tweenCase = Tween.DoFloat(0f, 1f, introDuration, (t) =>
            {
                float curved = moveCurve.Evaluate(t);

                mainCamera.transform.position = Vector3.Lerp(startPos, endPos, curved);
                mainCamera.transform.rotation = Quaternion.Slerp(startRot, endRot, curved);
                mainCamera.fieldOfView        = Mathf.Lerp(startFov, gameplayFOV, curved);

            }).OnComplete(() =>
            {
                mainCamera.fieldOfView = gameplayFOV;
                cameraBrain.enabled    = true;
                onComplete?.Invoke();
            });
        }

        // Call this to let the player skip the cinematic with a tap
        public void Skip(SimpleCallback onComplete)
        {
            if (tweenCase != null && !tweenCase.IsCompleted)
                tweenCase.Kill();

            cameraBrain.enabled = true;
            onComplete?.Invoke();
        }

        // ── Preview helpers ──────────────────────────────────────────────

        // Returns the calculated start position based on current settings
        private Vector3 GetPreviewStartPos()
        {
            if (manualStartPoint != null)
                return manualStartPoint.position;

            if (useManualXYZ)
                return manualStartPosition;

            // Auto mode fallback — use inspector values directly
            Vector3 autoStart = new Vector3(0f, 0f, startForwardOffset);
            autoStart.y -= startHeightReduction;
            return autoStart;
        }

        private Quaternion GetPreviewStartRot()
        {
            if (manualStartPoint != null)
                return manualStartPoint.rotation;

            if (useManualXYZ)
                return Quaternion.Euler(manualStartRotation);

            return Quaternion.identity;
        }

        // Click in Inspector (runtime) → camera jumps to start position so you can see it
        [Button]
        public void PreviewStartPosition()
        {
            if (mainCamera == null) mainCamera = GetComponent<Camera>();
            if (cameraBrain == null) cameraBrain = GetComponent<CinemachineBrain>();

            cameraBrain.enabled = false;
            mainCamera.transform.position = GetPreviewStartPos();
            mainCamera.transform.rotation = GetPreviewStartRot();
            mainCamera.fieldOfView        = startFOV;
        }

        // Click in Inspector (runtime) → camera snaps back to gameplay position
        [Button]
        public void PreviewEndPosition()
        {
            if (mainCamera == null) mainCamera = GetComponent<Camera>();
            if (cameraBrain == null) cameraBrain = GetComponent<CinemachineBrain>();

            cameraBrain.enabled = true;
        }

        // Draws an orange gizmo in Scene view showing where the start position is
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
            Vector3 pos = GetPreviewStartPos();
            Gizmos.DrawSphere(pos, 0.4f);
            Gizmos.DrawLine(pos, pos + GetPreviewStartRot() * Vector3.forward * 3f);

            // Label
            #if UNITY_EDITOR
            UnityEditor.Handles.Label(pos + Vector3.up * 0.8f, "Cinematic Start");
            #endif
        }
    }
}
