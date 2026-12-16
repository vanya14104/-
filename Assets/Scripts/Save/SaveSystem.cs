using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Сохранение/загрузка в JSON: F5 / F9 и через меню паузы.</summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private TruckController truck;
        [SerializeField] private TruckCabin cabin;
        [SerializeField] private TruckElectrics electrics;
        [SerializeField] private PlacementController placement;
        [SerializeField] private string fileName = "truck_save.json";

        private string FilePath => Path.Combine(Application.persistentDataPath, fileName);

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var input = PlayerInput.Instance;
            if (input == null) return;
            if (input.SavePressed) Save();
            if (input.LoadPressed) Load();
        }

        private static HingedDoor[] Doors() =>
            FindObjectsByType<HingedDoor>(FindObjectsSortMode.None).OrderBy(d => d.name).ToArray();

        // ---------- Сохранение ----------

        public void Save()
        {
            var res = ResourceManager.Instance;
            var data = new SaveData
            {
                playerPosition = player.transform.position,
                playerYaw = player.Yaw,
                seated = cabin.Occupied,
                truckPosition = truck.transform.position,
                truckEuler = truck.transform.eulerAngles,
                headlights = electrics.Headlights,
                interiorLight = electrics.Interior,
                timeOfDay = DayNightCycle.Instance != null ? DayNightCycle.Instance.TimeOfDay : 0f,
                selectedSlot = hands.Selected
            };

            // Если сидим за рулём, позицию игрока для выхода берём рядом с кабиной
            if (cabin.Occupied) data.playerPosition = truck.transform.TransformPoint(new Vector3(-2f, 0f, 2.2f));

            foreach (var d in Doors()) data.doorsOpen.Add(d.IsOpen);
            foreach (ResourceType t in Enum.GetValues(typeof(ResourceType)))
                data.resources.Add(new ResourceSave { type = t.ToString(), value = res.Get(t) });

            foreach (var s in ConstructionSite.All)
                data.sites.Add(new SiteSave
                {
                    blueprint = s.Def.name, x = s.Origin.x, y = s.Origin.y, rotated = s.Rotated,
                    stage = s.Stage, installed = (int[])s.Installed.Clone(), enabled = s.Enabled
                });

            for (int i = 0; i < PlayerHands.BeltSize; i++)
                data.belt[i] = hands.belt[i] != null ? hands.belt[i].name : "";

            foreach (var item in WorldItem.All)
            {
                if (item.IsHeld) continue;
                data.items.Add(new ItemSave { id = item.Def.name, count = item.Count, position = item.transform.position, euler = item.transform.eulerAngles });
            }
            if (hands.Held != null)
            {
                data.hasHeld = true;
                data.held = new ItemSave { id = hands.Held.Def.name, count = hands.Held.Count };
            }

            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            WarningCenter.Instance?.Toast("Игра сохранена");
            Debug.Log("[TruckCamper] Сохранено: " + FilePath);
        }

        // ---------- Загрузка ----------

        public void Load()
        {
            if (!File.Exists(FilePath))
            {
                WarningCenter.Instance?.Toast("Сохранение не найдено");
                return;
            }
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            var catalog = GameBootstrap.Catalog;
            var res = ResourceManager.Instance;

            placement.Cancel();
            hands.Connector?.ReleaseConnector();

            // 1. Убираем всё текущее
            foreach (var site in ConstructionSite.All.ToArray()) DestroyImmediate(site.gameObject);
            foreach (var item in WorldItem.All.ToArray()) DestroyImmediate(item.gameObject);
            for (int i = 0; i < PlayerHands.BeltSize; i++) hands.belt[i] = null;
            hands.ForgetHeld();

            // 2. Грузовик
            truck.Teleport(data.truckPosition, Quaternion.Euler(data.truckEuler));
            electrics.Headlights = data.headlights;
            electrics.Interior = data.interiorLight;
            var doors = Doors();
            for (int i = 0; i < doors.Length && i < data.doorsOpen.Count; i++) doors[i].SetOpenInstant(data.doorsOpen[i]);

            // 3. Игрок: сидит или стоит
            if (data.seated)
            {
                if (!cabin.Occupied) cabin.Enter(player, hands);
            }
            else
            {
                if (cabin.Occupied) cabin.Exit();
                player.Teleport(data.playerPosition, data.playerYaw);
            }

            // 4. Стройплощадки (до ресурсов — они задают максимумы)
            foreach (var s in data.sites)
            {
                var def = catalog.FindBlueprint(s.blueprint);
                if (def == null) continue;
                var grid = TruckGrid.For(def.surface);
                var site = ConstructionSite.Create(def, grid, new Vector2Int(s.x, s.y), s.rotated);
                site.Restore(s.stage, s.installed, s.enabled);
            }
            ModuleSimulator.ApplyBonusesNow();

            // 5. Ресурсы и время
            foreach (var r in data.resources)
                if (Enum.TryParse(r.type, out ResourceType t)) res.SetValue(t, r.value);
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.TimeOfDay = data.timeOfDay;

            // 6. Предметы в мире
            foreach (var i in data.items)
            {
                var def = catalog.FindItem(i.id);
                if (def == null) continue;
                ItemFactory.Create(def, i.count, i.position, Quaternion.Euler(i.euler));
            }

            // 7. Пояс и предмет в руках
            for (int i = 0; i < PlayerHands.BeltSize && i < data.belt.Length; i++)
                hands.belt[i] = string.IsNullOrEmpty(data.belt[i]) ? null : catalog.FindItem(data.belt[i]);
            hands.SelectSlot(data.selectedSlot);
            if (data.hasHeld)
            {
                var def = catalog.FindItem(data.held.id);
                if (def != null)
                {
                    var item = ItemFactory.Create(def, data.held.count, player.transform.position, Quaternion.identity);
                    hands.TryPickUp(item);
                }
            }

            WarningCenter.Instance?.Toast("Игра загружена");
        }
    }
}
