using System;
using System.Collections.Generic;
using UnityEngine;

namespace TruckCamper
{
    [Serializable] public class ResourceSave { public string type; public float value; }

    [Serializable]
    public class SiteSave
    {
        public string blueprint;
        public int x, y;
        public bool rotated;
        public int stage;
        public int[] installed;
        public bool enabled;
    }

    [Serializable]
    public class ItemSave
    {
        public string id;
        public int count;
        public Vector3 position;
        public Vector3 euler;
    }

    /// <summary>Данные сохранения (JSON): игрок, грузовик, ресурсы, стройплощадки, предметы, пояс.</summary>
    [Serializable]
    public class SaveData
    {
        public Vector3 playerPosition;
        public float playerYaw;
        public bool seated;

        public Vector3 truckPosition;
        public Vector3 truckEuler;
        public bool headlights, interiorLight;
        public List<bool> doorsOpen = new List<bool>();

        public float timeOfDay;
        public List<ResourceSave> resources = new List<ResourceSave>();
        public List<SiteSave> sites = new List<SiteSave>();
        public List<ItemSave> items = new List<ItemSave>();

        public string[] belt = new string[PlayerHands.BeltSize];
        public int selectedSlot;
        public bool hasHeld;
        public ItemSave held = new ItemSave();
    }
}
