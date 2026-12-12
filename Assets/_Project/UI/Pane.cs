using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The shape every window of a single thing has: a card in the middle, a head, a body,
    /// your own slots at the bottom and one line that says what just happened.
    /// </summary>
    public abstract class Pane : Sheet
    {
        protected Label Title;
        protected Label Note;
        protected VisualElement Body;
        protected VisualElement Top;
        protected VisualElement Bottom;
        protected SlotGrid Mine;

        /// <summary>Shuts the window. Every way out goes through here.</summary>
        protected abstract void Shut();

        public override bool Away()
        {
            Shut();
            return true;
        }

        protected VisualElement Card(string title, bool withPack = true)
        {
            var veil = Bits.Box("veil");
            var card = Bits.Box("card");
            veil.Add(card);

            Top = Bits.Row("bar-top");
            Title = Bits.Head(title);
            Top.Add(Title);
            Top.Add(Bits.Grow());
            card.Add(Top);

            Body = Bits.Box();
            card.Add(Body);

            if (withPack)
            {
                var head = Bits.Dim(Lang.T("ui.pack"));
                head.style.marginTop = 16f;
                head.style.marginBottom = 4f;
                card.Add(head);

                Mine = new SlotGrid(9, true);
                card.Add(Mine);
            }

            Note = Bits.Dim();
            Note.style.marginTop = 8f;
            card.Add(Note);

            Bottom = Bits.Row("bar-bottom");
            Bottom.Add(Bits.Grow());
            Bottom.Add(Bits.Knob(Lang.T("ui.close"), Shut));
            card.Add(Bottom);

            return veil;
        }

        /// <summary>Your own nine slots, which every one of these windows shows.</summary>
        protected void Pack()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || Mine == null) return;

            var pack = runtime.Company.Pack;
            Mine.Lit = pack.Selected;
            Mine.Show(pack.Items, runtime.Content, (int)Holder.Pack,
                      runtime.Company.CarryLimit, pack);
        }

        protected void Says(string line)
        {
            bool shown = !string.IsNullOrEmpty(line);
            Bits.Only(Note, shown);
            if (shown) Bits.Say(Note, line);
        }
    }
}
