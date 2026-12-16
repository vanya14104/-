using UnityEngine;

namespace TruckCamper
{
    /// <summary>Каталог всех предметов и чертежей (нужен для сохранения и планшета).</summary>
    [CreateAssetMenu(menuName = "TruckCamper/Catalog", fileName = "GameCatalog")]
    public class GameCatalog : ScriptableObject
    {
        public ItemDefinition[] items = new ItemDefinition[0];
        public BlueprintDefinition[] blueprints = new BlueprintDefinition[0];

        public ItemDefinition FindItem(string id)
        {
            foreach (var i in items) if (i != null && i.name == id) return i;
            return null;
        }

        public BlueprintDefinition FindBlueprint(string id)
        {
            foreach (var b in blueprints) if (b != null && b.name == id) return b;
            return null;
        }
    }
}
