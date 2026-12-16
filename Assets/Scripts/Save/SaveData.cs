using System;
using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    [Serializable]
    public class ResourceSave
    {
        public string type;
        public float value;
    }

    [Serializable]
    public class ModuleSave
    {
        public string id;      // имя ассета ModuleDefinition
        public int x;
        public int y;
        public bool rotated;
    }

    /// <summary>Данные сохранения (JSON).</summary>
    [Serializable]
    public class SaveData
    {
        public List<ResourceSave> resources = new List<ResourceSave>();
        public List<ModuleSave> modules = new List<ModuleSave>();
        public Vector3 truckPosition;
        public Vector3 truckEuler;
        public float timeOfDay;
    }
}
