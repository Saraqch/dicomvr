using UnityEngine;

namespace DicomVR.Unity.Rendering
{
    /// <summary>Camera that turns around the patient model and draws inside one part of the window.</summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        private const float MinimumDistance = 1.5f;
        private const float MaximumDistance = 20f;

        private float _yaw;
        private float _pitch;
        private float _distance;

        public Camera Camera { get; private set; }

        public Camera Background { get; private set; }

        public static OrbitCamera Create()
        {
            var back = new GameObject("Background camera").AddComponent<Camera>();
            back.depth = -10;
            back.cullingMask = 0;
            back.clearFlags = CameraClearFlags.SolidColor;
            var orbit = new GameObject("Orbit camera").AddComponent<OrbitCamera>();
            orbit.Background = back;
            orbit.Camera = orbit.gameObject.AddComponent<Camera>();
            orbit.Camera.clearFlags = CameraClearFlags.SolidColor;
            orbit.Camera.fieldOfView = 40;
            orbit.Camera.nearClipPlane = 0.05f;
            orbit.Camera.farClipPlane = 100;
            orbit.Camera.depthTextureMode = DepthTextureMode.Depth;
            orbit.Camera.enabled = false;
            orbit.ResetView();
            return orbit;
        }

        public void ResetView()
        {
            _yaw = 20;
            _pitch = 10;
            _distance = 7;
            transform.SetPositionAndRotation(
                Quaternion.Euler(_pitch, _yaw, 0) * Vector3.back * _distance, Quaternion.Euler(_pitch, _yaw, 0));
        }

        public void Rotate(Vector2 pixels)
        {
            _yaw += pixels.x * 0.4f;
            _pitch = Mathf.Clamp(_pitch + pixels.y * 0.4f, -89, 89);
        }

        public void Zoom(float steps) =>
            _distance = Mathf.Clamp(_distance * Mathf.Pow(1.1f, steps), MinimumDistance, MaximumDistance);

        private void LateUpdate()
        {
            var t = 1 - Mathf.Exp(-18 * Time.deltaTime);
            var rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(_pitch, _yaw, 0), t);
            var distance = Mathf.Lerp(transform.position.magnitude, _distance, t);
            transform.SetPositionAndRotation(rotation * Vector3.back * distance, rotation);
        }
    }
}
