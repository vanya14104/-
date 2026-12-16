using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Зона лестницы (триггер). Внутри зоны W/S двигают игрока вверх/вниз.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Ladder : MonoBehaviour
    {
        private static readonly List<Ladder> All = new List<Ladder>();
        private BoxCollider zone;

        private void Awake() => zone = GetComponent<BoxCollider>();
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public static bool IsOnLadder(Vector3 worldPoint)
        {
            foreach (var l in All)
            {
                if (l.zone == null || !l.zone.enabled) continue;
                if ((l.zone.ClosestPoint(worldPoint) - worldPoint).sqrMagnitude < 1e-5f) return true;
            }
            return false;
        }
    }
}
