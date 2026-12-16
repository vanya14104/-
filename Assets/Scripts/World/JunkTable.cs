using System;
using UnityEngine;

namespace TruckCamper
{
    [Serializable]
    public class JunkEntry
    {
        public ItemDefinition item;
        public float weight = 1f;
        public int minCount = 1;
        public int maxCount = 1;
    }

    /// <summary>Что и как часто появляется на свалке. Баланс — здесь.</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Junk Table", fileName = "JunkTable")]
    public class JunkTable : ScriptableObject
    {
        public JunkEntry[] entries = new JunkEntry[0];
        public int maxItems = 24;
        public int initialItems = 16;
        [Tooltip("Секунд между появлением нового хлама")]
        public float spawnInterval = 12f;
    }
}
