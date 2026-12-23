using System;
using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The pieces every window is built from. Short names on purpose: a window should read like
    /// a list of what is in it, not like a wall of element construction.
    /// </summary>
    public static class Bits
    {
        public static Label Text(string text = "", string extra = null)
        {
            var label = new Label(Keys.Hint(text));
            label.AddToClassList("t");
            if (extra != null) label.AddToClassList(extra);
            return label;
        }

        public static Label Dim(string text = "") => Text(text, "t--dim");

        public static Label Head(string text = "")
        {
            var label = new Label(text);
            label.AddToClassList("t");
            label.AddToClassList("t--head");
            return label;
        }

        public static Label Number(string text = "")
        {
            var label = new Label(text);
            label.AddToClassList("t");
            label.AddToClassList("t--number");
            return label;
        }

        public static Label Shout(string text = "")
        {
            var label = new Label(text);
            label.AddToClassList("t");
            label.AddToClassList("t--shout");
            return label;
        }

        public static Button Knob(string text, Action hit, string extra = null)
        {
            var button = new Button(hit == null ? (Action)null : () => hit()) { text = text };
            button.AddToClassList("knob");
            if (extra != null) button.AddToClassList(extra);
            return button;
        }

        public static VisualElement Box(string extra = null)
        {
            var box = new VisualElement();
            if (extra != null) box.AddToClassList(extra);
            return box;
        }

        public static VisualElement Row(string extra = null)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            if (extra != null) row.AddToClassList(extra);
            return row;
        }

        /// <summary>Takes whatever space is left, which is how a row keeps its ends apart.</summary>
        public static VisualElement Grow()
        {
            var air = new VisualElement();
            air.AddToClassList("grow");
            return air;
        }

        public static VisualElement Gap(float width)
        {
            var air = new VisualElement();
            air.style.width = width;
            return air;
        }

        public static void Only(VisualElement element, bool shown)
        {
            if (element == null) return;
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Lets the mouse go straight through, through everything inside it as well.</summary>
        public static void Air(VisualElement element)
        {
            element.pickingMode = PickingMode.Ignore;
            foreach (var child in element.Children()) Air(child);
        }

        /// <summary>Writes a label only when the text changed, which keeps the layout still.</summary>
        public static void Say(Label label, string text)
        {
            if (label == null) return;
            text = Keys.Hint(text);
            if (label.text != text) label.text = text;
        }

        public static void Able(Button button, bool able)
        {
            if (button == null) return;
            button.SetEnabled(able);
        }
    }

    /// <summary>A bar that fills up. Progress, load, how far an act has come.</summary>
    public sealed class Meter
    {
        public readonly VisualElement Root;
        readonly VisualElement _fill;

        public Meter(string extra = null)
        {
            Root = new VisualElement();
            Root.AddToClassList("bar");
            if (extra != null) Root.AddToClassList(extra);

            _fill = new VisualElement();
            _fill.AddToClassList("bar__fill");
            Root.Add(_fill);
        }

        public void Set(float part)
        {
            float clamped = part < 0f ? 0f : (part > 1f ? 1f : part);
            _fill.style.width = Length.Percent(clamped * 100f);
        }

        /// <summary>Plain, good or bad. Nothing else, because a bar with five colours says nothing.</summary>
        public void Tone(string extra)
        {
            _fill.RemoveFromClassList("bar__fill--good");
            _fill.RemoveFromClassList("bar__fill--bad");
            if (extra != null) _fill.AddToClassList(extra);
        }
    }
}
