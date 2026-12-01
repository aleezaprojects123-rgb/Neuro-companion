// FlowerCameraController.cs
// NeuroCompanion — Flower Activity: shows Carl and the flower, then restores the view
//
// The garden moves the camera only during its entry flight, which is over before
// an activity can start.

using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    public class FlowerCameraController : MonoBehaviour
    {
        /// <summary>A view from the near side of the pink rose, with Carl beside it.</summary>
        public static readonly Vector3 FlowerViewPosition = new Vector3(1.9f, 1.4f, -17.2f);
        public static readonly Vector3 FlowerViewTarget = new Vector3(4.15f, 0.6f, -14.65f);

        private const float GlideSeconds = 3f;
        private const float FollowSharpness = 1.5f;

        private enum Mode { None, Following, Framing, Returning }

        private Mode _mode = Mode.None;
        private Camera _camera;
        private Transform _subject;

        private Vector3 _savedPosition;
        private Quaternion _savedRotation;
        private Vector3 _fromPosition;
        private Quaternion _fromRotation;
        private float _glideTime;

        public bool IsReturning => _mode == Mode.Returning;

        /// <summary>Stays in place and turns gently to watch Carl walk.</summary>
        public void Follow(Transform subject)
        {
            if (!Acquire()) return;
            _subject = subject;
            _mode = Mode.Following;
        }

        /// <summary>Glides to the close view of the flower. Safe to call repeatedly.</summary>
        public void Frame()
        {
            if (_mode == Mode.Framing || !Acquire()) return;
            BeginGlide(Mode.Framing);
        }

        /// <summary>Glides back to the view in use before the activity.</summary>
        public void Restore()
        {
            if (_mode == Mode.None || _mode == Mode.Returning) return;
            BeginGlide(Mode.Returning);
        }

        /// <summary>Restores the previous view at once.</summary>
        public void SnapRestore()
        {
            if (_mode == Mode.None) return;
            if (_camera != null)
                _camera.transform.SetPositionAndRotation(_savedPosition, _savedRotation);
            _mode = Mode.None;
        }

        // Records the current view the first time the activity takes the camera.
        private bool Acquire()
        {
            if (_mode != Mode.None) return _camera != null;

            _camera = Camera.main;
            if (_camera == null) return false;

            _savedPosition = _camera.transform.position;
            _savedRotation = _camera.transform.rotation;
            return true;
        }

        private void BeginGlide(Mode mode)
        {
            if (_camera == null)
            {
                _mode = Mode.None;
                return;
            }

            _fromPosition = _camera.transform.position;
            _fromRotation = _camera.transform.rotation;
            _glideTime = 0f;
            _mode = mode;
        }

        private void LateUpdate()
        {
            if (_mode == Mode.None) return;
            if (_camera == null)
            {
                _mode = Mode.None;
                return;
            }

            Transform view = _camera.transform;

            if (_mode == Mode.Following)
            {
                if (_subject == null) return;
                Quaternion look = Quaternion.LookRotation(_subject.position + Vector3.up * 0.9f - view.position);
                view.rotation = Quaternion.Slerp(view.rotation, look,
                    1f - Mathf.Exp(-FollowSharpness * Time.deltaTime));
                return;
            }

            _glideTime += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_glideTime / GlideSeconds));

            Vector3 position = _mode == Mode.Framing ? FlowerViewPosition : _savedPosition;
            Quaternion rotation = _mode == Mode.Framing
                ? Quaternion.LookRotation(FlowerViewTarget - FlowerViewPosition)
                : _savedRotation;

            view.SetPositionAndRotation(
                Vector3.Lerp(_fromPosition, position, t),
                Quaternion.Slerp(_fromRotation, rotation, t));

            if (_mode == Mode.Returning && _glideTime >= GlideSeconds)
                SnapRestore();
        }

        private void OnDisable()
        {
            SnapRestore();
        }
    }
}
