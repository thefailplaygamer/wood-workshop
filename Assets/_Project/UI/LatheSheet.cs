using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Minigames;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// Side view of the spinning blank. Each bar is one slice of the wood, the green band is
    /// what you are aiming for, the red line is where it snaps and the bright line is where
    /// the chisel rides.
    /// </summary>
    public sealed class LatheSheet : Sheet
    {
        public override bool Quietly => true;

        protected override bool Wanted => Lathe.Active != null && Lathe.Active.Job != null;

        Stock _stock;
        Label _depth, _even, _hint;
        Meter _part;
        VisualElement _help;
        Label _helpLine;

        protected override VisualElement Raise()
        {
            var sheet = Bits.Box("sheet--quiet");

            var foot = Bits.Box();
            foot.style.position = Position.Absolute;
            foot.style.left = 0f;
            foot.style.right = 0f;
            foot.style.bottom = 90f;
            foot.style.alignItems = Align.Center;

            _help = Bits.Box("card");
            _help.style.width = 520f;
            _help.style.marginBottom = 8f;
            _help.Add(Bits.Text(Lang.T("lathe.hint.wheel")));
            _help.Add(Bits.Text(Lang.T("lathe.hint.mouse")));
            _helpLine = Bits.Text();
            _help.Add(_helpLine);
            foot.Add(_help);

            var card = Bits.Box("card");
            card.style.width = 820f;

            var top = Bits.Row();
            _depth = Bits.Text();
            top.Add(_depth);
            top.Add(Bits.Gap(24f));
            _even = Bits.Text();
            top.Add(_even);
            top.Add(Bits.Grow());

            _part = new Meter();
            _part.Root.style.width = 260f;
            top.Add(_part.Root);
            card.Add(top);

            _stock = new Stock();
            _stock.style.height = 130f;
            _stock.style.marginTop = 8f;
            card.Add(_stock);

            _hint = Bits.Text("", "t--centre");
            _hint.style.marginTop = 8f;
            card.Add(_hint);

            foot.Add(card);
            sheet.Add(foot);
            return sheet;
        }

        protected override void Paint()
        {
            var lathe = Lathe.Active;
            if (lathe == null || lathe.Job == null) return;

            var job = lathe.Job;
            bool tooDeep = job.TooDeepAt(lathe.Cursor);

            _stock.Show(job, lathe.Cursor, tooDeep);

            Bits.Say(_depth, Lang.T("lathe.depth")
                             + Mathf.RoundToInt((job.Start - job.Depth) / 0.05f));
            Bits.Say(_even, Lang.T("lathe.even") + Mathf.RoundToInt(job.Evenness * 100f) + " %"
                            + (job.Torn > 0 ? Lang.T("lathe.torn.short") : ""));
            _part.Set(job.Completion);

            Bits.Say(_hint, tooDeep ? Lang.T("lathe.deep.warn") : Lang.T("lathe.hint"));
            _hint.EnableInClassList("t--bad", tooDeep);

            Help(lathe, job, tooDeep);
        }

        /// <summary>
        /// Three lines above the bench. Nobody guesses a wheel, and nobody guesses that a deep
        /// cut tears the wood, so it is written down until the piece is well under way.
        /// </summary>
        void Help(Lathe lathe, LatheJob job, bool tooDeep)
        {
            bool fresh = Time.time - lathe.Since < 14f && job.Completion < 0.35f;
            bool tearing = job.Torn > 0;

            Bits.Only(_help, fresh || tearing || tooDeep);
            if (!fresh && !tearing && !tooDeep) return;

            Bits.Say(_helpLine, tearing
                ? Lang.T("lathe.torn")
                : (tooDeep ? Lang.T("lathe.deep.once") : Lang.T("lathe.steps")));

            _helpLine.EnableInClassList("t--bad", tearing || tooDeep);
        }
    }

    /// <summary>The wood itself, slice by slice, painted straight into the element.</summary>
    public sealed class Stock : VisualElement
    {
        LatheJob _job;
        float _cursor;
        bool _deep;

        public Stock()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Paint;
        }

        public void Show(LatheJob job, float cursor, bool deep)
        {
            _job = job;
            _cursor = cursor;
            _deep = deep;
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext context)
        {
            if (_job == null) return;

            var paint = context.painter2D;
            float width = contentRect.width;
            float height = contentRect.height;
            if (width <= 1f || height <= 1f) return;

            float mid = height / 2f;
            float scale = height / 2f / _job.Start;

            Fill(paint, new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, 0.4f));

            // What the dowel is supposed to measure, as a band around the middle.
            Band(paint, width, mid, scale, _job.Target + _job.Tolerance, _job.Target - _job.Tolerance,
                 new Color(0.3f, 0.7f, 0.35f, 0.22f));

            float segment = width / _job.Radius.Length;
            for (int i = 0; i < _job.Radius.Length; i++)
            {
                float radius = _job.Radius[i];
                float half = radius * scale;
                Fill(paint, new Rect(i * segment, mid - half, segment - 1f, half * 2f),
                     Colour(_job, radius));
            }

            Edge(paint, width, mid, scale, _job.Target - _job.Tolerance,
                 new Color(0.85f, 0.3f, 0.25f, 0.9f));

            var depth = _deep
                ? new Color(0.95f, 0.45f, 0.2f, 0.95f)
                : new Color(0.55f, 0.8f, 1f, 0.95f);
            Edge(paint, width, mid, scale, _job.Depth, depth);

            float at = width * _cursor;
            Fill(paint, new Rect(at - 1.5f, 0f, 3f, height), new Color(1f, 0.95f, 0.8f, 0.9f));

            // The bite, drawn where it happens: the wood this pass would take at the chisel.
            float bite = _job.BiteAt(_cursor);
            if (bite <= 0f) return;

            float top = (_job.Depth + bite) * scale;
            float bottom = _job.Depth * scale;
            var soft = new Color(depth.r, depth.g, depth.b, 0.35f);

            Fill(paint, new Rect(at - 9f, mid - top, 18f, top - bottom), soft);
            Fill(paint, new Rect(at - 9f, mid + bottom, 18f, top - bottom), soft);
        }

        static Color Colour(LatheJob job, float radius)
        {
            if (radius <= job.Target - job.Tolerance * 0.6f) return new Color(0.85f, 0.45f, 0.35f);
            if (radius <= job.Target + job.Tolerance) return new Color(0.55f, 0.8f, 0.5f);
            return new Color(0.68f, 0.5f, 0.3f);
        }

        static void Band(Painter2D paint, float width, float mid, float scale, float outer,
                         float inner, Color colour)
        {
            float o = outer * scale;
            float i = inner * scale;
            Fill(paint, new Rect(0f, mid - o, width, o - i), colour);
            Fill(paint, new Rect(0f, mid + i, width, o - i), colour);
        }

        static void Edge(Painter2D paint, float width, float mid, float scale, float radius,
                         Color colour)
        {
            float r = radius * scale;
            Fill(paint, new Rect(0f, mid - r, width, 1.5f), colour);
            Fill(paint, new Rect(0f, mid + r, width, 1.5f), colour);
        }

        static void Fill(Painter2D paint, Rect rect, Color colour)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;

            paint.fillColor = colour;
            paint.BeginPath();
            paint.MoveTo(new Vector2(rect.xMin, rect.yMin));
            paint.LineTo(new Vector2(rect.xMax, rect.yMin));
            paint.LineTo(new Vector2(rect.xMax, rect.yMax));
            paint.LineTo(new Vector2(rect.xMin, rect.yMax));
            paint.ClosePath();
            paint.Fill();
        }
    }
}
