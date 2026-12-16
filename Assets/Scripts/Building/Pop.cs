using UnityEngine;

namespace TruckCamper
{
    /// <summary>Короткая анимация «встаёт на место»: деталь вырастает из уменьшенного размера.</summary>
    public class Pop : MonoBehaviour
    {
        private Vector3 target;
        private float t;

        private void OnEnable()
        {
            target = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
            t = 0f;
            transform.localScale = target * 0.5f;
        }

        private void Update()
        {
            if (t >= 1f) return;
            t += Time.deltaTime / 0.18f;
            float k = Mathf.Clamp01(t);
            float overshoot = 1f + Mathf.Sin(k * Mathf.PI) * 0.12f;
            transform.localScale = Vector3.Lerp(target * 0.5f, target, k) * overshoot;
            if (k >= 1f) transform.localScale = target;
        }
    }
}
