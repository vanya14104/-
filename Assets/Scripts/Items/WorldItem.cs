using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Предмет в мире: физическое тело, можно взять (E), бросить (Q), положить (ПКМ).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class WorldItem : InteractableBehaviour
    {
        public static readonly List<WorldItem> All = new List<WorldItem>();

        public ItemDefinition Def { get; private set; }
        public int Count { get; set; } = 1;
        public Rigidbody Body { get; private set; }
        public bool IsHeld { get; private set; }

        private Collider[] colliders;

        public void Init(ItemDefinition def, int count)
        {
            Def = def;
            Count = count;
            Body = GetComponent<Rigidbody>();
            colliders = GetComponents<Collider>();
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public override string GetPrompt(PlayerInteractor player)
        {
            if (IsHeld) return null;
            var held = player.Hands.Held;
            if (held != null && held.Def == Def && Def.stackable) return $"Добавить в стопку: {Def.displayName}";
            return Count > 1 ? $"Взять {Def.displayName} ×{Count}" : $"Взять {Def.displayName}";
        }

        public override void Interact(PlayerInteractor player) => player.Hands.TryPickUp(this);

        /// <summary>В руки: тело отключается, предмет становится ребёнком руки.</summary>
        public void SetHeld(Transform anchor)
        {
            IsHeld = true;
            Body.isKinematic = true;
            foreach (var c in colliders) c.enabled = false;
            transform.SetParent(anchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>Отпустить предмет в мир.</summary>
        public void Release(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            IsHeld = false;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(position, rotation);
            foreach (var c in colliders) c.enabled = true;
            Body.isKinematic = false;
            Body.linearVelocity = velocity;
            Body.angularVelocity = Vector3.zero;
            Body.WakeUp();
        }

        /// <summary>Размер по высоте для аккуратной укладки на поверхность.</summary>
        public float HalfHeight => Def != null ? Mathf.Max(Def.size.y, 0.05f) * 0.5f : 0.1f;
    }
}
