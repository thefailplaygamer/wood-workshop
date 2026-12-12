using UnityEngine.UIElements;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// One thing the interface can show. Built once, kept, shown when the game says so and
    /// brought up to date every frame it is on screen. Nothing is rebuilt per frame, because a
    /// window that is rebuilt sixty times a second cannot hold a text field or a scroll bar.
    /// </summary>
    public abstract class Sheet
    {
        public VisualElement Root { get; private set; }

        VisualElement _parent;
        bool _showing;

        /// <summary>True for the heads up display, which hangs behind the windows.</summary>
        public virtual bool Quietly => false;

        /// <summary>True for what has to sit over every window.</summary>
        public virtual bool OnTop => false;

        public bool Showing => _showing;

        /// <summary>Whether the game wants this on screen right now.</summary>
        protected abstract bool Wanted { get; }

        /// <summary>Builds the elements. Called once, the first time it is wanted.</summary>
        protected abstract VisualElement Raise();

        /// <summary>Brings the numbers and words up to date. Called while it is on screen.</summary>
        protected virtual void Paint() { }

        protected virtual void Opened() { }
        protected virtual void Closed() { }

        /// <summary>Escape was pressed. True when this sheet dealt with it.</summary>
        public virtual bool Away() => false;

        internal void Hang(VisualElement parent) => _parent = parent;

        internal void Tick()
        {
            bool wanted = Wanted;

            if (!wanted)
            {
                if (!_showing) return;

                _showing = false;
                if (Root != null) Root.style.display = DisplayStyle.None;
                Closed();
                return;
            }

            if (Root == null)
            {
                Root = Raise();
                if (Root == null) return;
                _parent.Add(Root);
            }

            if (!_showing)
            {
                _showing = true;
                Root.style.display = DisplayStyle.Flex;
                Opened();
            }

            Paint();
        }
    }
}
