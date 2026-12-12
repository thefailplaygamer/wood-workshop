using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Minigames;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The beat. A band you want to hit and a marker running back and forth over it, which is
    /// the whole of chopping and of every station that works in strokes.
    /// </summary>
    public sealed class Track
    {
        public readonly VisualElement Root;

        readonly VisualElement _sweet;
        readonly VisualElement _marker;
        readonly Label _level;

        public Track()
        {
            Root = Bits.Row();
            Root.style.alignItems = Align.Center;

            var track = new VisualElement();
            track.style.width = 320f;
            track.style.height = 16f;
            track.style.backgroundColor = new Color(0f, 0f, 0f, 0.5f);
            track.style.overflow = Overflow.Hidden;

            _sweet = new VisualElement();
            _sweet.style.position = Position.Absolute;
            _sweet.style.top = 0f;
            _sweet.style.bottom = 0f;
            track.Add(_sweet);

            _marker = new VisualElement();
            _marker.style.position = Position.Absolute;
            _marker.style.top = 0f;
            _marker.style.bottom = 0f;
            _marker.style.width = 3f;
            _marker.style.backgroundColor = Color.white;
            track.Add(_marker);

            Root.Add(track);

            _level = Bits.Text();
            _level.AddToClassList("shadow");
            _level.style.marginLeft = 8f;
            Root.Add(_level);
        }

        public void Set(RhythmBar rhythm, bool stuck)
        {
            float half = rhythm.Half;
            _sweet.style.left = Length.Percent((rhythm.Centre - half) * 100f);
            _sweet.style.width = Length.Percent(half * 200f);
            _sweet.style.backgroundColor = stuck
                ? new Color(0.82f, 0.38f, 0.24f, 0.8f)
                : new Color(0.5f, 0.69f, 0.41f, 0.8f);

            _marker.style.left = Length.Percent(rhythm.Phase * 100f);

            bool lit = rhythm.Level > 0;
            Bits.Only(_level, lit);
            if (lit) Bits.Say(_level, Lang.T("hud.rhythm", rhythm.Level));
        }
    }

    /// <summary>
    /// The two handed saw. Which end comes next, how the last stroke sat, and nothing else,
    /// because that is all anybody can act on.
    /// </summary>
    public sealed class Saw
    {
        public readonly VisualElement Root;

        readonly VisualElement _pull;
        readonly VisualElement _push;
        readonly Label _says;
        readonly Meter _stroke;

        public Saw()
        {
            Root = Bits.Box();
            Root.style.alignItems = Align.Center;

            var track = Bits.Row();
            track.style.width = 320f;
            track.style.height = 16f;
            track.style.backgroundColor = new Color(0f, 0f, 0f, 0.5f);

            _pull = Half(Lang.T("hud.saw.pull"));
            _push = Half(Lang.T("hud.saw.push"));
            track.Add(_pull);
            track.Add(_push);
            Root.Add(track);

            _says = Bits.Shout();
            _says.style.marginTop = 4f;
            Root.Add(_says);

            _stroke = new Meter("bar--thin");
            _stroke.Root.style.width = 320f;
            _stroke.Root.style.marginTop = 4f;
            Root.Add(_stroke.Root);
        }

        static VisualElement Half(string text)
        {
            var half = new VisualElement();
            half.style.width = Length.Percent(50f);
            half.style.height = Length.Percent(100f);
            half.style.justifyContent = Justify.Center;

            var label = Bits.Text(text);
            label.AddToClassList("shadow");
            label.style.marginLeft = 8f;
            half.Add(label);

            return half;
        }

        public void Set(HandStation station)
        {
            bool pull = station.NextSide < 0;

            var lit = station.Stuck
                ? new Color(0.82f, 0.38f, 0.24f, 0.85f)
                : new Color(0.5f, 0.69f, 0.41f, 0.85f);
            var dark = new Color(0f, 0f, 0f, 0f);

            _pull.style.backgroundColor = pull ? lit : dark;
            _push.style.backgroundColor = pull ? dark : lit;

            Bits.Say(_says, station.Stuck
                ? Lang.T("hud.saw.stuck")
                : (pull ? Lang.T("hud.mouse.left") : Lang.T("hud.mouse.right")));

            _stroke.Set(station.LastStroke);
        }
    }
}
