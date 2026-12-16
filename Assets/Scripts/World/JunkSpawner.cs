using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Свалка: кучи физических деталей, которые со временем обновляются.</summary>
    public class JunkSpawner : MonoBehaviour
    {
        [SerializeField] private JunkTable table;
        [SerializeField] private float radius = 11f;

        private readonly List<WorldItem> spawned = new List<WorldItem>();
        private float timer;

        private void Start()
        {
            for (int i = 0; i < table.initialItems; i++) SpawnOne();
        }

        private void Update()
        {
            timer += Time.deltaTime;
            if (timer < table.spawnInterval) return;
            timer = 0f;

            // Убираем из учёта то, что унесли или забрали
            spawned.RemoveAll(i => i == null || i.IsHeld || (i.transform.position - transform.position).sqrMagnitude > (radius + 6f) * (radius + 6f));
            if (spawned.Count < table.maxItems) SpawnOne();
        }

        private void SpawnOne()
        {
            var entry = Pick();
            if (entry == null || entry.item == null) return;

            Vector2 r = Random.insideUnitCircle * radius;
            Vector3 start = transform.position + new Vector3(r.x, 40f, r.y);
            if (!Physics.Raycast(start, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore)) return;

            int count = entry.item.stackable ? Random.Range(entry.minCount, entry.maxCount + 1) : 1;
            var item = ItemFactory.Create(entry.item, count, hit.point + Vector3.up * 0.4f, Random.rotation);
            spawned.Add(item);
        }

        private JunkEntry Pick()
        {
            float total = 0f;
            foreach (var e in table.entries) total += e.weight;
            float roll = Random.value * total;
            foreach (var e in table.entries)
            {
                roll -= e.weight;
                if (roll <= 0f) return e;
            }
            return table.entries.Length > 0 ? table.entries[0] : null;
        }
    }
}
