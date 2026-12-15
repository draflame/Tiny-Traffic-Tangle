using System.Collections;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(CarView))]
    public sealed class CarSelectionFeedback : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.3f;
        [SerializeField, Min(0f)] private float shakeDistance = 0.06f;
        private Coroutine routine;
        private Vector3 restingPosition;
        private CarView view;

        public void ShowBlocked()
        {
            ResetFeedback();
            view = GetComponent<CarView>();
            restingPosition = transform.localPosition;
            routine = StartCoroutine(Shake());
        }

        public void ResetFeedback()
        {
            if (routine == null) return;
            StopCoroutine(routine);
            routine = null;
            Restore();
        }

        private IEnumerator Shake()
        {
            view.SetFeedbackTint(new Color(1f, 0.25f, 0.25f));
            var elapsed = 0f;
            while (elapsed < duration)
            {
                var t = elapsed / duration;
                transform.localPosition = restingPosition + Vector3.right
                    * (Mathf.Sin(t * Mathf.PI * 8f) * shakeDistance * (1f - t));
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Restore();
            routine = null;
        }

        private void Restore()
        {
            transform.localPosition = restingPosition;
            if (view != null && view.ColorDefinition != null) view.SetColor(view.ColorDefinition);
        }

        private void OnDisable() => ResetFeedback();
    }
}
