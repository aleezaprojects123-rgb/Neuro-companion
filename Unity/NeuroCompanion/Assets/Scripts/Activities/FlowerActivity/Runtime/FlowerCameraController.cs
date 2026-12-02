// FlowerCameraController.cs
// NeuroCompanion — Flower Activity: shows Carl and the flower, then restores the view
//
// The garden moves the camera only during its entry flight, which is over before
// an activity can start. While Carl walks, the camera stays put and turns to watch him.

using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    public class FlowerCameraController : MonoBehaviour
    {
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
        private Vector3 _viewPosition;
        private Quaternion _viewRotation;
        private float _glideTime;

        public bool IsReturning => _mode == Mode.Returning;

        /// <summary>True while gliding to a flower or bird view.</summary>
        public bool IsFraming => _mode == Mode.Framing && _glideTime < GlideSeconds;

        /// <summary>Stays in place and turns gently to watch Carl walk.</summary>
        public void Follow(Transform subject)
        {
            if (!Acquire()) return;
            _subject = subject;
            _mode = Mode.Following;
        }

        /// <summary>
        /// Moves to a close view of a flower: a glide, or a cut when the glide would pass
        /// through plants. Safe to call repeatedly with the same view.
        /// </summary>
        public void Frame(Vector3 position, Vector3 target, bool glide)
        {
            Quaternion rotation = Quaternion.LookRotation(target - position);
            if (_mode == Mode.Framing && _viewPosition == position && _viewRotation == rotation) return;
            if (!Acquire()) return;

            _viewPosition = position;
            _viewRotation = rotation;
            BeginGlide(Mode.Framing);
            if (!glide) _glideTime = GlideSeconds;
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

            Vector3 position = _mode == Mode.Framing ? _viewPosition : _savedPosition;
            Quaternion rotation = _mode == Mode.Framing ? _viewRotation : _savedRotation;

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
