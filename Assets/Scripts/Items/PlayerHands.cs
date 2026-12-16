using UnityEngine;

namespace TruckCamper
{
    /// <summary>Руки игрока: деталь в руках, пояс инструментов (4 слота), работа инструментом (ЛКМ / ПКМ-разбор).</summary>
    [DefaultExecutionOrder(70)]
    public class PlayerHands : MonoBehaviour
    {
        public const int BeltSize = 4;

        [SerializeField] private Transform handAnchor;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private FirstPersonController controller;

        public ItemDefinition[] belt = new ItemDefinition[BeltSize];
        public int Selected { get; private set; }
        public WorldItem Held { get; private set; }
        public ServiceStation Connector { get; private set; }
        public Transform Anchor => handAnchor;

        private Transform toolHolder;
        private ItemDefinition shownTool;
        private ParticleSystem sparks;
        private AudioSource toolAudio, sfx;
        private bool working;
        private float hammerTimer;

        public ToolType ActiveTool
        {
            get
            {
                if (Held != null || Connector != null) return ToolType.None;
                var def = belt[Selected];
                return def != null ? def.tool : ToolType.None;
            }
        }

        private void Awake()
        {
            toolHolder = new GameObject("ToolHolder").transform;
            toolHolder.SetParent(handAnchor, false);

            var spark = new GameObject("ToolSparks");
            spark.transform.SetParent(transform, false);
            sparks = spark.AddComponent<ParticleSystem>();
            sparks.Stop();
            var main = sparks.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.35f;
            main.startSpeed = 2.5f;
            main.startSize = 0.035f;
            main.startColor = new Color(1f, 0.8f, 0.3f);
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = sparks.emission;
            emission.rateOverTime = 45f;
            var shape = sparks.shape;
            shape.angle = 28f;
            shape.radius = 0.01f;
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = MaterialLibrary.Particle();

            toolAudio = gameObject.AddComponent<AudioSource>();
            toolAudio.loop = true;
            toolAudio.spatialBlend = 0f;
            toolAudio.volume = 0.3f;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 0f;
        }

        public void SetVisible(bool visible) => handAnchor.gameObject.SetActive(visible);

        private void Update()
        {
            var input = PlayerInput.Instance;
            if (input == null) return;

            RefreshToolVisual();

            if (controller.Seated || CursorState.UiOpen)
            {
                StopWork();
                return;
            }

            // Выбор слота пояса
            int slot = input.SlotPressed;
            int scroll = input.ScrollStep;
            if (slot >= 0) SelectSlot(slot);
            else if (scroll != 0) SelectSlot((Selected - scroll + BeltSize) % BeltSize);

            if (input.DropPressed) Drop();
            if (input.Fire2Pressed && Held != null) PlaceGently();

            UpdateTool(input);
        }

        // ---------- Предметы ----------

        public void SelectSlot(int index)
        {
            index = Mathf.Clamp(index, 0, BeltSize - 1);
            if (Held != null && belt[index] != null) PlaceGently(); // руки освобождаем для инструмента
            Selected = index;
        }

        public bool TryPickUp(WorldItem item)
        {
            if (item == null || item.IsHeld) return false;
            if (Connector != null)
            {
                WarningCenter.Instance?.Toast("Руки заняты: верните пистолет/шнур (Q)");
                return false;
            }

            // Инструмент — на пояс
            if (item.Def.tool != ToolType.None)
            {
                for (int i = 0; i < BeltSize; i++)
                {
                    if (belt[i] != null) continue;
                    belt[i] = item.Def;
                    Selected = i;
                    if (Held != null) PlaceGently();
                    Destroy(item.gameObject);
                    return true;
                }
            }

            if (Held != null)
            {
                if (Held.Def == item.Def && item.Def.stackable)
                {
                    int take = Mathf.Min(item.Def.maxStack - Held.Count, item.Count);
                    if (take <= 0) return false;
                    Held.Count += take;
                    item.Count -= take;
                    if (item.Count <= 0) Destroy(item.gameObject);
                    return true;
                }
                WarningCenter.Instance?.Toast("Руки заняты: положите деталь (ПКМ)");
                return false;
            }

            Held = item;
            item.SetHeld(handAnchor);
            return true;
        }

        /// <summary>Расходует n единиц из руки.</summary>
        public void ConsumeHeld(int n)
        {
            if (Held == null) return;
            Held.Count -= n;
            if (Held.Count <= 0)
            {
                Destroy(Held.gameObject);
                Held = null;
            }
        }

        public void GiveItem(ItemDefinition def, int count)
        {
            var item = ItemFactory.Create(def, count, controller.PlayerCamera.transform.position + controller.PlayerCamera.transform.forward * 0.8f, Quaternion.identity);
            if (!TryPickUp(item))
                item.Release(item.transform.position, item.transform.rotation, controller.CarryVelocity);
        }

        public void Drop()
        {
            if (Connector != null)
            {
                Connector.ReleaseConnector();
                return;
            }

            var cam = controller.PlayerCamera.transform;
            if (Held != null)
            {
                var item = Held;
                Held = null;
                item.Release(cam.position + cam.forward * 0.6f, item.transform.rotation,
                    cam.forward * GameBootstrap.Settings.throwForce + controller.CarryVelocity);
            }
            else if (belt[Selected] != null)
            {
                var def = belt[Selected];
                belt[Selected] = null;
                var item = ItemFactory.Create(def, 1, cam.position + cam.forward * 0.6f, Quaternion.identity);
                item.Release(item.transform.position, item.transform.rotation,
                    cam.forward * GameBootstrap.Settings.throwForce * 0.6f + controller.CarryVelocity);
            }
        }

        /// <summary>ПКМ: аккуратно положить деталь на поверхность перед собой.</summary>
        public void PlaceGently()
        {
            if (Held == null) return;
            var cam = controller.PlayerCamera.transform;
            var item = Held;
            Held = null;
            Vector3 pos;
            if (Physics.Raycast(cam.position, cam.forward, out var hit, 2.6f, ~0, QueryTriggerInteraction.Ignore))
                pos = hit.point + hit.normal * (item.HalfHeight + 0.03f);
            else
                pos = cam.position + cam.forward * 1.4f;
            item.Release(pos, Quaternion.Euler(0f, controller.Yaw, 0f), controller.CarryVelocity);
        }

        /// <summary>Забыть предмет в руках (он уже уничтожен, например при загрузке).</summary>
        public void ForgetHeld() { Held = null; }

        public void SetConnector(ServiceStation station) => Connector = station;
        public void ClearConnector() => Connector = null;

        // ---------- Инструмент ----------

        private void RefreshToolVisual()
        {
            var wanted = (Held == null && Connector == null) ? belt[Selected] : null;
            if (wanted == shownTool) return;
            foreach (Transform child in toolHolder) Destroy(child.gameObject);
            shownTool = wanted;
            if (wanted != null) ItemFactory.BuildVisual(wanted, toolHolder);
        }

        private void UpdateTool(PlayerInput input)
        {
            var tool = ActiveTool;
            bool fire = input.FireHeld, fire2 = input.Fire2Held;
            var target = interactor.ToolTarget;
            if (tool == ToolType.None || target == null || (!fire && !fire2))
            {
                StopWork();
                return;
            }

            float progress;
            bool did = fire
                ? target.ToolWork(this, tool, Time.deltaTime, out progress)
                : target.ToolDisassemble(this, tool, Time.deltaTime, out progress);

            if (!did)
            {
                StopWork();
                return;
            }

            if (!working)
            {
                working = true;
                sparks.Play();
                toolAudio.clip = ProceduralAudio.ToolLoop;
                toolAudio.pitch = tool == ToolType.Screwdriver ? 1.2f : 0.7f;
                toolAudio.Play();
            }
            sparks.transform.position = interactor.HitPoint;
            interactor.Progress = Mathf.Clamp01(progress);
            toolHolder.localPosition = Random.insideUnitSphere * 0.006f;
            if (tool == ToolType.Hammer)
            {
                hammerTimer += Time.deltaTime;
                if (hammerTimer > 0.35f) { hammerTimer = 0f; sfx.PlayOneShot(ProceduralAudio.Thud); }
            }
        }

        private void StopWork()
        {
            if (working)
            {
                working = false;
                sparks.Stop();
                toolAudio.Stop();
            }
            interactor.Progress = -1f;
            if (toolHolder != null) toolHolder.localPosition = Vector3.zero;
        }
    }
}
