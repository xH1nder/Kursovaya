using System;
using CityGeneration.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CityGeneration.View
{
    /// <summary>
    /// Mouse-driven orbit camera. Public transformations are also usable by editor tools and tests.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CityOrbitCamera : MonoBehaviour
    {
        [SerializeField] private Vector3 target = Vector3.zero;
        [SerializeField, Min(0.1f)] private float distance = 40f;
        [SerializeField] private float yaw = 45f;
        [SerializeField, Range(15f, 85f)] private float pitch = 50f;
        [SerializeField, Min(1f)] private float minDistance = 4f;
        [SerializeField, Min(2f)] private float maxDistance = 180f;
        [SerializeField, Min(0.05f)] private float orbitSensitivity = 0.35f;
        [SerializeField, Min(0.01f)] private float zoomSensitivity = 1.5f;
        [SerializeField, Min(0.0001f)] private float panSensitivity = 0.002f;
        [SerializeField, Min(0.05f)] private float freeLookSensitivity = 0.35f;
        [SerializeField, Min(0.1f)] private float freeMoveSpeed = 12f;

        private bool freeFlyEnabled;
        private float freeYaw;
        private float freePitch;

        public float Yaw => yaw;
        public float Pitch => pitch;
        public float Distance => distance;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public Vector3 Target => target;
        public bool IsFreeFlyEnabled => freeFlyEnabled;
        public float FreeMoveSpeed => freeMoveSpeed;

        private void Awake()
        {
            ApplyView();
        }

        private void LateUpdate()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || IsTextInputFocused())
                return;
            if (keyboard.spaceKey.wasPressedThisFrame)
                SetFreeFly(!freeFlyEnabled);

            var mouse = Mouse.current;
            var pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (freeFlyEnabled)
            {
                if (mouse != null && mouse.rightButton.isPressed && !pointerOverUi)
                    FreeLook(mouse.delta.ReadValue());

                var movement = new Vector2(
                    (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                    (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f),
                    (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                    (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f));
                var vertical = (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed ? 1f : 0f) -
                               (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed ? 1f : 0f);
                MoveFree(movement, vertical, Time.deltaTime);
                return;
            }

            if (mouse == null || pointerOverUi)
                return;
            if (mouse.rightButton.isPressed)
                Orbit(mouse.delta.x.ReadValue() * orbitSensitivity,
                    -mouse.delta.y.ReadValue() * orbitSensitivity * 0.75f);
            if (mouse.middleButton.isPressed)
                Pan(mouse.delta.ReadValue());

            var scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                Zoom(scroll / 120f);
        }

        public void Orbit(float yawDelta, float pitchDelta)
        {
            yaw = Mathf.Repeat(yaw + yawDelta, 360f);
            pitch = Mathf.Clamp(pitch + pitchDelta, 15f, 85f);
            ApplyView();
        }

        public void Zoom(float scrollDelta)
        {
            distance = Mathf.Clamp(distance * Mathf.Exp(-scrollDelta * zoomSensitivity),
                minDistance, maxDistance);
            ApplyView();
        }

        public void Pan(Vector2 mouseDelta)
        {
            var planarRotation = Quaternion.Euler(0f, yaw, 0f);
            var offset = new Vector3(-mouseDelta.x, 0f, -mouseDelta.y);
            target += planarRotation * offset * (distance * panSensitivity);
            ApplyView();
        }

        public void SetFreeFly(bool enabled)
        {
            if (freeFlyEnabled == enabled)
                return;

            freeFlyEnabled = enabled;
            if (enabled)
            {
                freeYaw = transform.eulerAngles.y;
                freePitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);
                return;
            }

            yaw = freeYaw;
            pitch = Mathf.Clamp(freePitch, 15f, 85f);
            target = transform.position + transform.forward * distance;
            ApplyView();
        }

        public void FreeLook(Vector2 mouseDelta)
        {
            if (!freeFlyEnabled)
                return;
            freeYaw = Mathf.Repeat(freeYaw + mouseDelta.x * freeLookSensitivity, 360f);
            freePitch = Mathf.Clamp(freePitch - mouseDelta.y * freeLookSensitivity, -85f, 85f);
            transform.rotation = Quaternion.Euler(freePitch, freeYaw, 0f);
        }

        public void MoveFree(Vector2 movement, float vertical, float deltaTime)
        {
            if (!freeFlyEnabled)
                return;
            var offset = transform.right * movement.x + transform.forward * movement.y +
                         Vector3.up * vertical;
            transform.position += Vector3.ClampMagnitude(offset, 1f) *
                                  (freeMoveSpeed * Mathf.Max(0f, deltaTime));
        }

        public void FrameCity(CityData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            freeFlyEnabled = false;
            target = Vector3.zero;
            distance = Mathf.Clamp(Mathf.Max(data.Width, data.Height) * 1.25f,
                minDistance, maxDistance);
            ApplyView();
        }

        public void ApplyView()
        {
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            pitch = Mathf.Clamp(pitch, 15f, 85f);
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = target + rotation * Vector3.back * distance;
            transform.rotation = Quaternion.LookRotation(target - transform.position, Vector3.up);
        }

        private static bool IsTextInputFocused()
        {
            if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null)
                return false;
            var input = EventSystem.current.currentSelectedGameObject.GetComponent<InputField>();
            return input != null && input.isFocused;
        }
    }
}
