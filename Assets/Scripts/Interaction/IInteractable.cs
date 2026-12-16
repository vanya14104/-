using UnityEngine;

namespace TruckCamper
{
    public enum InteractKey { E, F }

    /// <summary>Всё, с чем можно взаимодействовать лучом от прицела.</summary>
    public interface IInteractable
    {
        InteractKey Key { get; }
        /// <summary>true — действие работает, пока клавиша удерживается.</summary>
        bool IsHold { get; }
        /// <summary>Подсказка без клавиши («Взять брус»). null — взаимодействие сейчас недоступно.</summary>
        string GetPrompt(PlayerInteractor player);
        /// <summary>Дополнительная строка-информация (может быть null).</summary>
        string GetInfo(PlayerInteractor player);
        void Interact(PlayerInteractor player);
        void InteractHold(PlayerInteractor player, float dt);
    }

    /// <summary>Цели для инструментов: ЛКМ — работа, ПКМ — разбор.</summary>
    public interface IToolTarget
    {
        string GetToolPrompt(PlayerHands hands);
        bool ToolWork(PlayerHands hands, ToolType tool, float dt, out float progress);
        bool ToolDisassemble(PlayerHands hands, ToolType tool, float dt, out float progress);
    }

    /// <summary>Удобная база: по умолчанию клавиша E, одно нажатие.</summary>
    public abstract class InteractableBehaviour : MonoBehaviour, IInteractable
    {
        public virtual InteractKey Key => InteractKey.E;
        public virtual bool IsHold => false;
        public abstract string GetPrompt(PlayerInteractor player);
        public virtual string GetInfo(PlayerInteractor player) => null;
        public virtual void Interact(PlayerInteractor player) { }
        public virtual void InteractHold(PlayerInteractor player, float dt) { }
    }
}
