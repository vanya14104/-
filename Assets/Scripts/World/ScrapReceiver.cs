using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Пункт приёма металлолома: предметы, брошенные в зону, продаются за scrapValue.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ScrapReceiver : MonoBehaviour
    {
        private BoxCollider zone;
        private float timer;
        private readonly HashSet<WorldItem> found = new HashSet<WorldItem>();

        private void Awake() => zone = GetComponent<BoxCollider>();

        private void Update()
        {
            timer += Time.deltaTime;
            if (timer < 0.5f) return;
            timer = 0f;

            Vector3 center = transform.TransformPoint(zone.center);
            Vector3 half = Vector3.Scale(zone.size, transform.lossyScale) * 0.5f;
            var hits = Physics.OverlapBox(center, half, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            found.Clear();
            foreach (var h in hits)
            {
                var item = h.GetComponentInParent<WorldItem>();
                if (item != null) found.Add(item);
            }

            float total = 0f;
            string last = null;
            foreach (var item in found)
            {
                if (item.IsHeld || item.Def.scrapValue <= 0f) continue;
                if (item.Body.linearVelocity.sqrMagnitude > 4f) continue;
                total += item.Def.scrapValue * item.Count;
                last = item.Def.displayName;
                Destroy(item.gameObject);
            }

            if (total > 0f)
            {
                ResourceManager.Instance.Add(ResourceType.Materials, total);
                WarningCenter.Instance?.Toast($"Сдано: {last}{(found.Count > 1 ? " и др." : "")} — +{total:0} ₽");
            }
        }
    }
}
