using UnityEngine;
using UnityEngine.InputSystem;

namespace TruckCamper
{
    /// <summary>Весь ввод игры (Input System): клавиатура, мышь, геймпад. Действия создаются кодом.</summary>
    [DefaultExecutionOrder(-200)]
    public class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        private InputAction move, gas, brake, handbrake, build, interact;
        private InputAction place, remove, rotate, next, prev, save, load, navigate;

        // Руление и педали
        public float Steer => Mathf.Clamp(move.ReadValue<Vector2>().x, -1f, 1f);
        public float Gas => Mathf.Clamp01(Mathf.Max(move.ReadValue<Vector2>().y, gas.ReadValue<float>()));
        public float Brake => Mathf.Clamp01(Mathf.Max(-move.ReadValue<Vector2>().y, brake.ReadValue<float>()));
        public bool Handbrake => handbrake.IsPressed();

        // Режимы и взаимодействие
        public bool BuildPressed => build.WasPressedThisFrame();
        public bool InteractPressed => interact.WasPressedThisFrame();
        public bool InteractHeld => interact.IsPressed();

        // Строительство
        public bool PlacePressed => place.WasPressedThisFrame();
        public bool RemovePressed => remove.WasPressedThisFrame();
        public bool RotatePressed => rotate.WasPressedThisFrame();
        public bool NextPressed => next.WasPressedThisFrame();
        public bool PrevPressed => prev.WasPressedThisFrame();
        public Vector2 Navigate => navigate.ReadValue<Vector2>();

        // Сохранение
        public bool SavePressed => save.WasPressedThisFrame();
        public bool LoadPressed => load.WasPressedThisFrame();

        private void Awake()
        {
            Instance = this;

            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/s").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/a").With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/d").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            gas = new InputAction("Gas", InputActionType.Value, "<Gamepad>/rightTrigger");
            brake = new InputAction("Brake", InputActionType.Value, "<Gamepad>/leftTrigger");

            handbrake = Button("Handbrake", "<Keyboard>/space", "<Gamepad>/buttonEast");
            build = Button("Build", "<Keyboard>/e", "<Gamepad>/buttonNorth");
            interact = Button("Interact", "<Keyboard>/f", "<Gamepad>/buttonWest");

            place = Button("Place", "<Mouse>/leftButton", "<Gamepad>/buttonSouth");
            remove = Button("Remove", "<Mouse>/rightButton", "<Gamepad>/buttonEast");
            rotate = Button("Rotate", "<Keyboard>/r", "<Gamepad>/buttonWest");
            next = Button("NextModule", "<Keyboard>/tab", "<Gamepad>/rightShoulder");
            prev = Button("PrevModule", "<Keyboard>/q", "<Gamepad>/leftShoulder");

            save = Button("Save", "<Keyboard>/f5", "<Gamepad>/start");
            load = Button("Load", "<Keyboard>/f9", "<Gamepad>/select");

            navigate = new InputAction("Navigate", InputActionType.Value, "<Gamepad>/dpad");
        }

        private static InputAction Button(string name, string primary, string secondary)
        {
            var action = new InputAction(name, InputActionType.Button);
            action.AddBinding(primary);
            action.AddBinding(secondary);
            return action;
        }

        private void OnEnable()
        {
            foreach (var a in All()) a.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in All()) a.Disable();
        }

        private void OnDestroy()
        {
            foreach (var a in All()) a.Dispose();
            if (Instance == this) Instance = null;
        }

        private InputAction[] All() => new[]
        {
            move, gas, brake, handbrake, build, interact, place, remove,
            rotate, next, prev, save, load, navigate
        };
    }
}
