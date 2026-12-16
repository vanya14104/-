using UnityEngine;
using UnityEngine.InputSystem;

namespace TruckCamper
{
    /// <summary>Весь ввод игры (Input System). Действия создаются кодом: клавиатура, мышь, геймпад.</summary>
    [DefaultExecutionOrder(-200)]
    public class PlayerInput : MonoBehaviour
    {
        public static PlayerInput Instance { get; private set; }

        private InputAction move, lookMouse, lookPad, sprint, jump, crouch, interactE, interactF;
        private InputAction fire, fire2, drop, tablet, pause, rotate, lights, handbrake, scroll, save, load;
        private InputAction[] slots = new InputAction[4];

        public Vector2 Move => move.ReadValue<Vector2>();
        /// <summary>Поворот обзора за кадр в градусах (мышь + стик).</summary>
        public Vector2 Look
        {
            get
            {
                var s = GameBootstrap.Settings;
                float mouse = s != null ? s.mouseSensitivity : 0.1f;
                float pad = s != null ? s.gamepadLookSpeed : 120f;
                return lookMouse.ReadValue<Vector2>() * mouse + lookPad.ReadValue<Vector2>() * pad * Time.unscaledDeltaTime;
            }
        }
        public bool Sprint => sprint.IsPressed();
        public bool JumpPressed => jump.WasPressedThisFrame();
        public bool Crouch => crouch.IsPressed();
        public bool InteractEPressed => interactE.WasPressedThisFrame();
        public bool InteractEHeld => interactE.IsPressed();
        public bool InteractFPressed => interactF.WasPressedThisFrame();
        public bool InteractFHeld => interactF.IsPressed();
        public bool FireHeld => fire.IsPressed();
        public bool FirePressed => fire.WasPressedThisFrame();
        public bool Fire2Held => fire2.IsPressed();
        public bool Fire2Pressed => fire2.WasPressedThisFrame();
        public bool DropPressed => drop.WasPressedThisFrame();
        public bool TabletPressed => tablet.WasPressedThisFrame();
        public bool PausePressed => pause.WasPressedThisFrame();
        public bool RotatePressed => rotate.WasPressedThisFrame();
        public bool LightsPressed => lights.WasPressedThisFrame();
        public bool HandbrakeHeld => handbrake.IsPressed();
        public bool SavePressed => save.WasPressedThisFrame();
        public bool LoadPressed => load.WasPressedThisFrame();
        /// <summary>Прокрутка колеса: +1 вверх, -1 вниз, 0 нет.</summary>
        public int ScrollStep
        {
            get
            {
                float y = scroll.ReadValue<Vector2>().y;
                return y > 0.1f ? 1 : y < -0.1f ? -1 : 0;
            }
        }
        public int SlotPressed
        {
            get
            {
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }

        // Руль и педали грузовика (клавиатура — Move, геймпад — триггеры)
        private InputAction gasTrigger, brakeTrigger;
        public float Steer => Mathf.Clamp(Move.x, -1f, 1f);
        public float Gas => Mathf.Clamp01(Mathf.Max(Move.y, gasTrigger.ReadValue<float>()));
        public float Brake => Mathf.Clamp01(Mathf.Max(-Move.y, brakeTrigger.ReadValue<float>()));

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

            lookMouse = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
            lookPad = new InputAction("LookPad", InputActionType.Value, "<Gamepad>/rightStick");
            scroll = new InputAction("Scroll", InputActionType.Value, "<Mouse>/scroll");
            gasTrigger = new InputAction("Gas", InputActionType.Value, "<Gamepad>/rightTrigger");
            brakeTrigger = new InputAction("Brake", InputActionType.Value, "<Gamepad>/leftTrigger");

            sprint = Btn("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            jump = Btn("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            crouch = Btn("Crouch", "<Keyboard>/leftCtrl", "<Gamepad>/rightStickPress");
            interactE = Btn("InteractE", "<Keyboard>/e", "<Gamepad>/buttonWest");
            interactF = Btn("InteractF", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            fire = Btn("Fire", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            fire2 = Btn("Fire2", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            drop = Btn("Drop", "<Keyboard>/q", "<Gamepad>/buttonEast");
            tablet = Btn("Tablet", "<Keyboard>/tab", "<Gamepad>/select");
            pause = Btn("Pause", "<Keyboard>/escape", "<Gamepad>/start");
            rotate = Btn("Rotate", "<Keyboard>/r", "<Gamepad>/rightShoulder");
            lights = Btn("Lights", "<Keyboard>/l", "<Gamepad>/dpad/up");
            handbrake = Btn("Handbrake", "<Keyboard>/space", "<Gamepad>/buttonEast");
            save = Btn("Save", "<Keyboard>/f5", "<Gamepad>/dpad/left");
            load = Btn("Load", "<Keyboard>/f9", "<Gamepad>/dpad/right");

            string[] keys = { "<Keyboard>/1", "<Keyboard>/2", "<Keyboard>/3", "<Keyboard>/4" };
            for (int i = 0; i < 4; i++) slots[i] = Btn("Slot" + (i + 1), keys[i], null);
        }

        private static InputAction Btn(string name, string primary, string secondary)
        {
            var a = new InputAction(name, InputActionType.Button);
            a.AddBinding(primary);
            if (!string.IsNullOrEmpty(secondary)) a.AddBinding(secondary);
            return a;
        }

        private InputAction[] All()
        {
            var list = new System.Collections.Generic.List<InputAction>
            {
                move, lookMouse, lookPad, sprint, jump, crouch, interactE, interactF, fire, fire2, drop,
                tablet, pause, rotate, lights, handbrake, scroll, save, load, gasTrigger, brakeTrigger
            };
            list.AddRange(slots);
            return list.ToArray();
        }

        private void OnEnable() { foreach (var a in All()) a.Enable(); }
        private void OnDisable() { foreach (var a in All()) a.Disable(); }

        private void OnDestroy()
        {
            foreach (var a in All()) a.Dispose();
            if (Instance == this) Instance = null;
        }
    }
}
