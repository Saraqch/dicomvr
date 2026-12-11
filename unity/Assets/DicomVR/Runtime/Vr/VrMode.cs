using System.Collections.Generic;
using DicomVR.Core.Domain.Math;
using DicomVR.Unity.App;
using DicomVR.Unity.Rendering;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR;
#if DICOMVR_XR
using UnityEngine.XR.Management;
#endif

namespace DicomVR.Unity.Vr
{
    /// <summary>
    /// Immersive mode. With a headset the pose comes from OpenXR; without one, a simulator moves the head with
    /// the keyboard and the mouse. In both cases the rotation is smoothed with SLERP over quaternions.
    /// </summary>
    public sealed class VrMode : MonoBehaviour
    {
        private const float ModelScale = 0.3f;
        private const float HalfEyeDistance = 0.032f;
        private const float WalkSpeed = 0.9f;
        private const float TurnSpeed = 110f;
        private const float RayLength = 6f;
        private const float SmoothRate = 20f;

        private AppState _state;
        private VolumeScene _scene;
        private Transform _rig;
        private Transform _head;
        private Camera _left;
        private Camera _right;
        private Hand[] _hands;
        private Quaterniond _rotation = Quaterniond.Identity;
        private float _yaw;
        private float _pitch;
        private bool _turning;
        private bool _centred;
        private float _twoHandDistance;
        private float _twoHandScale;

        public bool HasHeadset { get; private set; }

        public bool Active { get; private set; }

        /// <summary>Draws one image for each eye side by side.</summary>
        public bool Stereo { get; set; }

        /// <summary>False while the user types in a field.</summary>
        public bool Focused { get; set; } = true;

        /// <summary>Mouse in the simulator, from (0, 0) to (1, 1).</summary>
        public Vector2 Pointer { get; set; } = new Vector2(0.5f, 0.5f);

        /// <summary>Point of the patient touched by the ray, in millimetres.</summary>
        public Vector3d? Hit { get; private set; }

        public void Bind(AppState state, VolumeScene scene)
        {
            _state = state;
            _scene = scene;
            _rig = new GameObject("Rig").transform;
            _rig.SetParent(transform, false);
            _head = new GameObject("Head").transform;
            _head.SetParent(_rig, false);
            _left = AddCamera("Left eye");
            _right = AddCamera("Right eye");
            _hands = new[] { new Hand(_rig, XRNode.RightHand), new Hand(_rig, XRNode.LeftHand) };
        }

        public void Enter()
        {
            if (Active)
            {
                return;
            }

            Active = true;
            HasHeadset = StartHeadset();
            _scene.ResetPose();
            _scene.Model.localScale = Vector3.one * ModelScale;
            _rig.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _yaw = _pitch = 0;
            _centred = false;
            _rotation = Quaterniond.Identity;
            _head.localPosition = new Vector3(0, 0.1f, -1.9f);
            _left.enabled = true;
        }

        public void Leave()
        {
            Active = false;
            _turning = false;
            _left.enabled = _right.enabled = false;
            foreach (var hand in _hands)
            {
                hand.Hide();
            }

            _scene.ResetPose();
            Hit = null;
            StopHeadset();
        }

        public void SetBackground(Color color) => _left.backgroundColor = _right.backgroundColor = color;

        /// <summary>Shows the simulator inside one element of the window.</summary>
        public void Place(VisualElement view)
        {
            if (!Active || view.panel == null)
            {
                return;
            }

            if (HasHeadset)
            {
                _left.rect = new Rect(0, 0, 1, 1);
                return;
            }

            Ui.ScenePane.Place(_left, view);
            _right.enabled = Stereo;
            if (Stereo)
            {
                var r = _left.rect;
                _left.rect = new Rect(r.x, r.y, r.width / 2, r.height);
                _right.rect = new Rect(r.x + (r.width / 2), r.y, r.width / 2, r.height);
            }
        }

        public void Press(int button)
        {
            if (button == 0)
            {
                Mark();
            }
            else if (button == 1)
            {
                _turning = true;
            }
        }

        public void Release(int button)
        {
            if (button == 1)
            {
                _turning = false;
            }
        }

        public void Scale(float factor)
        {
            var scale = Mathf.Clamp(_scene.Model.localScale.x * factor, 0.1f, 1.5f);
            _scene.Model.localScale = Vector3.one * scale;
        }

        private void Update()
        {
            if (!Active)
            {
                return;
            }

            if (HasHeadset)
            {
                TrackHeadset();
            }
            else
            {
                Simulate();
            }

            Hit = null;
            foreach (var hand in _hands)
            {
                Point(hand);
            }

            Grab();
        }

        private void Simulate()
        {
            if (Focused)
            {
                var move = new Vector3(
                    Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.E, KeyCode.Q), Axis(KeyCode.W, KeyCode.S));
                _head.localPosition += _head.localRotation * move * (WalkSpeed * Time.deltaTime);
            }

            if (_turning)
            {
                var turn = (Pointer - new Vector2(0.5f, 0.5f)) * (2 * TurnSpeed * Time.deltaTime);
                _yaw += turn.x;
                _pitch = Mathf.Clamp(_pitch - turn.y, -85, 85);
            }

            Look(Quaternion.Euler(_pitch, _yaw, 0));
            var eye = HalfEyeDistance * 2;
            _left.transform.localPosition = Vector3.left * (Stereo ? HalfEyeDistance : 0);
            _right.transform.localPosition = Vector3.right * (eye / 2);

            var view = Stereo
                ? new Vector3(Mathf.Repeat(Pointer.x * 2, 1), Pointer.y) : new Vector3(Pointer.x, Pointer.y);
            var ray = _left.ViewportPointToRay(view);
            var hand = _hands[0];
            hand.Tracked = true;
            hand.Pose.position = _head.TransformPoint(new Vector3(0.18f, -0.2f, 0.25f));
            hand.Aim = ray;
            hand.Pose.rotation = Quaternion.LookRotation(ray.direction, _head.up);
            hand.Grip = Focused && Input.GetKey(KeyCode.Space);
        }

        private void TrackHeadset()
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (device.TryGetFeatureValue(CommonUsages.devicePosition, out var position) &&
                device.TryGetFeatureValue(CommonUsages.deviceRotation, out var rotation))
            {
                if (!_centred)
                {
                    _centred = true;
                    var yaw = Quaternion.Euler(0, -rotation.eulerAngles.y, 0);
                    _rig.rotation = yaw;
                    _rig.position = new Vector3(0, 0.1f, -1.5f) - (yaw * position);
                }

                _head.localPosition = position;
                _head.localRotation = rotation;
            }

            foreach (var hand in _hands)
            {
                if (hand.Read() && hand.TriggerPressed)
                {
                    Point(hand);
                    Mark();
                }
            }
        }

        private void Look(Quaternion goal)
        {
            var target = new Quaterniond(goal.w, goal.x, goal.y, goal.z);
            _rotation = Quaterniond.Slerp(_rotation, target, 1 - Mathf.Exp(-SmoothRate * Time.deltaTime));
            _head.localRotation = new Quaternion(
                (float)_rotation.X, (float)_rotation.Y, (float)_rotation.Z, (float)_rotation.W);
        }

        private void Point(Hand hand)
        {
            if (!hand.Tracked)
            {
                hand.Hide();
                return;
            }

            var touches = _scene.TryPick(hand.Aim, out var point);
            var end = hand.Aim.GetPoint(RayLength);
            if (touches)
            {
                Hit = point;
                end = _scene.Model.TransformPoint(_state.Space.ToModel(point));
            }

            hand.Show(end, touches);
        }

        private void Mark()
        {
            if (Hit.HasValue)
            {
                _state.Measure(Hit.Value);
            }
        }

        private void Grab()
        {
            var model = _scene.Model;
            if (_hands[0].Grip && _hands[1].Grip)
            {
                var distance = Vector3.Distance(_hands[0].Pose.position, _hands[1].Pose.position);
                if (_twoHandDistance <= 0)
                {
                    _twoHandDistance = distance;
                    _twoHandScale = model.localScale.x;
                }

                model.localScale = Vector3.one * Mathf.Clamp(_twoHandScale * distance / _twoHandDistance, 0.1f, 1.5f);
                _hands[0].Holding = _hands[1].Holding = false;
                return;
            }

            _twoHandDistance = 0;
            foreach (var hand in _hands)
            {
                hand.Move(model);
            }
        }

        private static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);

        private Camera AddCamera(string label)
        {
            var camera = new GameObject(label).AddComponent<Camera>();
            camera.transform.SetParent(_head, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.fieldOfView = 60;
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 50;
            camera.depthTextureMode = DepthTextureMode.Depth;
            camera.enabled = false;
            return camera;
        }

        private static bool StartHeadset()
        {
#if DICOMVR_XR
            var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null)
            {
                return false;
            }

            manager.InitializeLoaderSync();
            if (manager.activeLoader == null)
            {
                return false;
            }

            manager.StartSubsystems();
            return true;
#else
            return false;
#endif
        }

        private void StopHeadset()
        {
#if DICOMVR_XR
            if (HasHeadset)
            {
                XRGeneralSettings.Instance.Manager.StopSubsystems();
                XRGeneralSettings.Instance.Manager.DeinitializeLoader();
            }
#endif
            HasHeadset = false;
        }

        /// <summary>One controller: its pose, its buttons and the ray it draws.</summary>
        private sealed class Hand
        {
            private readonly XRNode _node;
            private readonly Transform _rig;
            private readonly Transform _ray;
            private readonly Transform _tip;
            private readonly Material _material;
            private bool _wasPressed;
            private Vector3 _grabPosition;
            private Quaternion _grabRotation;

            public Hand(Transform rig, XRNode node)
            {
                _rig = rig;
                _node = node;
                Pose = new GameObject("Hand").transform;
                Pose.SetParent(rig, false);
                _material = VolumeScene.Solid(Color.white);
                _ray = Make(PrimitiveType.Cylinder);
                _tip = Make(PrimitiveType.Sphere);
                _tip.localScale = Vector3.one * 0.025f;
                Hide();
            }

            public Transform Pose { get; }

            public Ray Aim { get; set; }

            public bool Tracked { get; set; }

            public bool TriggerPressed { get; private set; }

            public bool Grip { get; set; }

            public bool Holding { get; set; }

            public bool Read()
            {
                var device = InputDevices.GetDeviceAtXRNode(_node);
                Tracked = device.TryGetFeatureValue(CommonUsages.devicePosition, out var position) &
                          device.TryGetFeatureValue(CommonUsages.deviceRotation, out var rotation);
                if (!Tracked)
                {
                    Grip = TriggerPressed = false;
                    return false;
                }

                Pose.localPosition = position;
                Pose.localRotation = rotation;
                Aim = new Ray(Pose.position, Pose.forward);
                device.TryGetFeatureValue(CommonUsages.triggerButton, out var pressed);
                device.TryGetFeatureValue(CommonUsages.gripButton, out var grip);
                TriggerPressed = pressed && !_wasPressed;
                _wasPressed = pressed;
                Grip = grip;
                return true;
            }

            /// <summary>The model follows the hand while the grip is held (HU-15).</summary>
            public void Move(Transform model)
            {
                if (!Grip)
                {
                    Holding = false;
                    return;
                }

                if (!Holding)
                {
                    Holding = true;
                    _grabPosition = Pose.InverseTransformPoint(model.position);
                    _grabRotation = Quaternion.Inverse(Pose.rotation) * model.rotation;
                }

                model.SetPositionAndRotation(Pose.TransformPoint(_grabPosition), Pose.rotation * _grabRotation);
            }

            public void Show(Vector3 end, bool touches)
            {
                _ray.gameObject.SetActive(true);
                _tip.gameObject.SetActive(touches);
                _material.color = touches ? new Color(0.18f, 0.62f, 1f) : new Color(0.55f, 0.58f, 0.62f);
                var start = Pose.position;
                _ray.position = (start + end) / 2;
                _ray.rotation = Quaternion.FromToRotation(Vector3.up, end - start);
                _ray.localScale = new Vector3(0.006f, Vector3.Distance(start, end) / 2, 0.006f);
                _tip.position = end;
            }

            public void Hide()
            {
                Tracked = Grip = Holding = false;
                _ray.gameObject.SetActive(false);
                _tip.gameObject.SetActive(false);
            }

            private Transform Make(PrimitiveType type)
            {
                var o = GameObject.CreatePrimitive(type);
                Object.Destroy(o.GetComponent<Collider>());
                o.GetComponent<MeshRenderer>().sharedMaterial = _material;
                o.transform.SetParent(_rig, true);
                return o.transform;
            }
        }
    }
}
