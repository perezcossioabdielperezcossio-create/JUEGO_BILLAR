using UnityEngine;

namespace QuestBilliards.Controles.Interfaz
{
    public abstract class MenuBase : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        protected MenuManager Manager { get; private set; }

        // Solicita al gestor que abra este menú.
        public void Open(MenuManager manager)
        {
            if (manager == null) return;
            Manager = manager;
            manager.Open(this);
        }

        // Solicita el cierre del menú y actualiza su estado si no hay gestor.
        public void Close()
        {
            if (Manager != null) Manager.Close(this);
            else SetOpen(false);
        }

        // Actualiza el estado del menú y avisa a la clase que controla su visibilidad.
        internal void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            OnMenuVisibilityChanged(open);
        }

        protected virtual void OnMenuVisibilityChanged(bool visible) { }

        protected virtual void OnDestroy()
        {
            if (Manager != null) Manager.Close(this);
        }
    }
}
