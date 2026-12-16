using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Сохранение/загрузка в JSON: F5 — сохранить, F9 — загрузить.</summary>
    public class SaveSystem : MonoBehaviour
    {
        [SerializeField] private TruckController truck;
        [Tooltip("Все модули, которые могут быть в сохранении")]
        [SerializeField] private List<ModuleDefinition> catalog = new List<ModuleDefinition>();
        [SerializeField] private string fileName = "truck_save.json";

        private string FilePath => Path.Combine(Application.persistentDataPath, fileName);

        private void Update()
        {
            var input = GameInput.Instance;
            if (input == null) return;
            if (input.SavePressed) Save();
            if (input.LoadPressed) Load();
        }

        public void Save()
        {
            var res = ResourceManager.Instance;
            var data = new SaveData
            {
                truckPosition = truck.transform.position,
                truckEuler = truck.transform.eulerAngles,
                timeOfDay = DayNightCycle.Instance != null ? DayNightCycle.Instance.TimeOfDay : 0f
            };

            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
                data.resources.Add(new ResourceSave { type = type.ToString(), value = res.Get(type) });

            foreach (var m in BodyGrid.Instance.Modules)
                data.modules.Add(new ModuleSave { id = m.Definition.name, x = m.Origin.x, y = m.Origin.y, rotated = m.Rotated });

            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            WarningCenter.Instance?.Toast("Игра сохранена");
            Debug.Log("Сохранено: " + FilePath);
        }

        public void Load()
        {
            if (!File.Exists(FilePath))
            {
                WarningCenter.Instance?.Toast("Сохранение не найдено");
                return;
            }

            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            var res = ResourceManager.Instance;
            var grid = BodyGrid.Instance;

            // Сначала модули — они задают максимумы ресурсов
            grid.Clear();
            foreach (var ms in data.modules)
            {
                var def = catalog.Find(d => d != null && d.name == ms.id);
                if (def == null)
                {
                    Debug.LogWarning("Неизвестный модуль в сохранении: " + ms.id);
                    continue;
                }
                grid.Restore(def, new Vector2Int(ms.x, ms.y), ms.rotated);
            }

            foreach (var rs in data.resources)
            {
                if (Enum.TryParse(rs.type, out ResourceType type)) res.SetValue(type, rs.value);
            }

            if (DayNightCycle.Instance != null) DayNightCycle.Instance.TimeOfDay = data.timeOfDay;

            // Телепорт грузовика
            var body = truck.Body;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            var rot = Quaternion.Euler(data.truckEuler);
            body.position = data.truckPosition;
            body.rotation = rot;
            truck.transform.SetPositionAndRotation(data.truckPosition, rot);

            WarningCenter.Instance?.Toast("Игра загружена");
        }
    }
}
