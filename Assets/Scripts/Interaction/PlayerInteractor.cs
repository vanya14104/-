using System;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Луч взаимодействия от прицела (~2.5 м): ищет IInteractable / IToolTarget и обрабатывает E и F.</summary>
    [DefaultExecutionOrder(60)]
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerHands hands;
        [SerializeField] private FirstPersonController controller;

        public PlayerHands Hands => hands;
        public FirstPersonController Controller => controller;

        public string Prompt { get; private set; }
        public string Info { get; private set; }
        public string ToolPrompt { get; private set; }
        /// <summary>Прогресс удерживаемой работы 0..1, -1 если работы нет (задаёт PlayerHands).</summary>
        public float Progress { get; set; } = -1f;
        public IInteractable Target { get; private set; }
        public IToolTarget ToolTarget { get; private set; }
        public Vector3 HitPoint { get; private set; }
        public bool HasHit { get; private set; }

        private readonly RaycastHit[] buffer = new RaycastHit[24];
        private static readonly DistanceComparer Comparer = new DistanceComparer();

        private class DistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private void Update()
        {
            Prompt = Info = ToolPrompt = null;
            Target = null;
            ToolTarget = null;
            HasHit = false;

            var input = PlayerInput.Instance;
            var settings = GameBootstrap.Settings;
            if (input == null || settings == null || controller.Seated || CursorState.UiOpen) return;

            var cam = controller.PlayerCamera;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            int n = Physics.RaycastNonAlloc(ray, buffer, settings.interactDistance, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(buffer, 0, n, Comparer);

            for (int i = 0; i < n; i++)
            {
                var col = buffer[i].collider;
                if (col.transform.IsChildOf(transform)) continue;
                var inter = col.GetComponentInParent<IInteractable>();
                var tool = col.GetComponentInParent<IToolTarget>();
                if (col.isTrigger && inter == null && tool == null) continue;

                HasHit = true;
                HitPoint = buffer[i].point;
                Target = inter;
                ToolTarget = tool;
                break;
            }

            if (ToolTarget != null) ToolPrompt = ToolTarget.GetToolPrompt(hands);
            if (Target == null) return;

            Info = Target.GetInfo(this);
            string prompt = Target.GetPrompt(this);
            if (prompt == null) return;

            bool keyE = Target.Key == InteractKey.E;
            Prompt = $"[{(keyE ? "E" : "F")}] {prompt}";

            if (Target.IsHold)
            {
                if (keyE ? input.InteractEHeld : input.InteractFHeld) Target.InteractHold(this, Time.deltaTime);
            }
            else if (keyE ? input.InteractEPressed : input.InteractFPressed)
            {
                Target.Interact(this);
            }
        }
    }
}
