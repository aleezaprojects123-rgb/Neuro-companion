// SubjectGlow.cs
// NeuroCompanion — Garden activity: a gentle glow on the flower or bird Carl asks about
//
// A soft, warm light just above the subject breathes slowly in and out while Carl waits
// for the answer, so the patient knows exactly what to look at. It fades in and out
// gently and never flashes. No material or scene object is changed.

using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    public class SubjectGlow : MonoBehaviour
    {
        public Color colour = new Color(1f, 0.93f, 0.72f);
        [Tooltip("Brightest and dimmest point of each slow breath.")]
        public float peakIntensity = 2.4f;
        public float restIntensity = 0.9f;
        [Tooltip("Seconds for one slow breath in and out.")]
        public float breathSeconds = 2.8f;
        [Tooltip("Seconds to fade in or out.")]
        public float fadeSeconds = 0.8f;
        [Tooltip("Height of the light above the subject's centre.")]
        public float heightAbove = 0.45f;

        private Light _light;
        private bool _on;
        private float _fade;     // 0..1
        private float _timer;

        public bool IsOn => _on;

        private void Awake()
        {
            var go = new GameObject("SubjectGlow");
            go.transform.SetParent(transform, false);
            _light = go.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = colour;
            _light.shadows = LightShadows.None;
            _light.intensity = 0f;
            _light.enabled = false;
        }

        /// <summary>Glows at a subject. Calling again with the same place keeps it going smoothly.</summary>
        public void Show(Vector3 subjectCentre, float range)
        {
            Vector3 position = subjectCentre + Vector3.up * heightAbove;
            if (!_on || (_light.transform.position - position).sqrMagnitude > 0.01f) _timer = 0f;
            _light.transform.position = position;
            _light.range = range;
            _on = true;
        }

        public void Hide()
        {
            _on = false;
        }

        private void Update()
        {
            _fade = Mathf.MoveTowards(_fade, _on ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
            if (_fade <= 0f)
            {
                if (_light.enabled) _light.enabled = false;
                return;
            }

            _timer += Time.deltaTime;
            float breath = 0.5f - 0.5f * Mathf.Cos(_timer / breathSeconds * Mathf.PI * 2f); // 0..1, starts low
            _light.enabled = true;
            _light.intensity = Mathf.Lerp(restIntensity, peakIntensity, breath) * _fade;
        }
    }
}
