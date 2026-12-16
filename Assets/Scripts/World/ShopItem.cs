using UnityEngine;

namespace TruckCamper
{
    /// <summary>Товар на полке магазина: смотришь и покупаешь за рубли (E).</summary>
    public class ShopItem : InteractableBehaviour
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField] private float price = 10f;
        [Tooltip("Сколько штук даётся за покупку (шурупы — стопкой)")]
        [SerializeField] private int purchaseCount = 1;

        private void Start()
        {
            ItemFactory.BuildVisual(item, transform);
            var box = gameObject.AddComponent<BoxCollider>();
            box.size = Vector3.Max(item.size, new Vector3(0.2f, 0.2f, 0.2f));
        }

        public override string GetPrompt(PlayerInteractor player)
        {
            bool afford = ResourceManager.Instance.Has(ResourceType.Materials, price);
            string countText = purchaseCount > 1 ? $" ×{purchaseCount}" : "";
            return afford ? $"Купить {item.displayName}{countText} — {price:0} ₽" : $"{item.displayName}{countText} — {price:0} ₽ (не хватает денег)";
        }

        public override void Interact(PlayerInteractor player)
        {
            var res = ResourceManager.Instance;
            if (!res.TryConsume(ResourceType.Materials, price))
            {
                WarningCenter.Instance?.Toast("Не хватает денег");
                return;
            }
            player.Hands.GiveItem(item, purchaseCount);
            WarningCenter.Instance?.Toast($"Куплено: {item.displayName} (−{price:0} ₽)");
        }
    }
}
