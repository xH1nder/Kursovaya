using System;
using CityGeneration.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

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
        [SerializeField, Min(0.1f)] private float orbitSensitivity = 4f;
        [SerializeField, Min(0.01f)] private float zoomSensitivity = 0.15f;
        [SerializeField, Min(0.0001f)] private float panSensitivity = 0.002f;

        public float Yaw => yaw;
        public float Pitch => pitch;
        public float Distance => distance;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public Vector3 Target => target;

        private void Awake()
        {
            ApplyView();
        }

        private void LateUpdate()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return;

            var pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!pointerOverUi)
            {
                if (mouse.rightButton.isPressed)
                    Orbit(mouse.delta.x.ReadValue() * orbitSensitivity,
                        -mouse.delta.y.ReadValue() * orbitSensitivity * 0.75f);
                if (mouse.middleButton.isPressed)
                    Pan(mouse.delta.ReadValue());

                var scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    Zoom(scroll / 120f);
            }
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

        public void FrameCity(CityData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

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
    }
}
