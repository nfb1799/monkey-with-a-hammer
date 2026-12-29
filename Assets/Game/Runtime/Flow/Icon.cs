using UnityEngine;
using UnityEngine.UIElements;

namespace MonkeyHammer
{
    /// <summary>A small drawn shape for the HUD. Its fill comes from the USS color, and "off" leaves only the outline.</summary>
    [UxmlElement]
    public partial class Icon : VisualElement
    {
        public enum Shape { Heart, Star, Bolt }

        static readonly Color Ink = new Color32(0x23, 0x21, 0x1F, 255);

        Shape kind;
        bool on = true;

        [UxmlAttribute] public Shape Kind { get => kind; set { kind = value; MarkDirtyRepaint(); } }
        public bool On { get => on; set { if (on == value) return; on = value; EnableInClassList("off", !value); MarkDirtyRepaint(); } }

        public Icon() { pickingMode = PickingMode.Ignore; AddToClassList("icon"); generateVisualContent += Draw; }
        public Icon(Shape kind) : this() => this.kind = kind;

        void Draw(MeshGenerationContext context)
        {
            var p = context.painter2D;
            var r = contentRect;
            if (r.width < 1f) return;
            Vector2 At(float x, float y) => new Vector2(r.x + r.width * x, r.y + r.height * y);
            p.lineWidth = r.width * 0.1f;
            p.lineJoin = LineJoin.Round;
            p.strokeColor = Ink;
            p.fillColor = on ? resolvedStyle.color : new Color(0.14f, 0.13f, 0.12f, 0.15f);
            p.BeginPath();
            switch (kind)
            {
                case Shape.Heart:
                    p.MoveTo(At(0.5f, 0.92f));
                    p.BezierCurveTo(At(-0.1f, 0.5f), At(0.05f, 0.06f), At(0.3f, 0.08f));
                    p.BezierCurveTo(At(0.42f, 0.08f), At(0.5f, 0.2f), At(0.5f, 0.28f));
                    p.BezierCurveTo(At(0.5f, 0.2f), At(0.58f, 0.08f), At(0.7f, 0.08f));
                    p.BezierCurveTo(At(0.95f, 0.06f), At(1.1f, 0.5f), At(0.5f, 0.92f));
                    break;
                case Shape.Star:
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.PI * (i / 5f - 0.5f), d = i % 2 == 0 ? 0.47f : 0.24f;
                        var q = At(0.5f + Mathf.Cos(a) * d, 0.53f + Mathf.Sin(a) * d);
                        if (i == 0) p.MoveTo(q); else p.LineTo(q);
                    }
                    break;
                case Shape.Bolt:
                    p.MoveTo(At(0.6f, 0.05f)); p.LineTo(At(0.18f, 0.55f)); p.LineTo(At(0.46f, 0.55f));
                    p.LineTo(At(0.38f, 0.95f)); p.LineTo(At(0.82f, 0.42f)); p.LineTo(At(0.54f, 0.42f));
                    break;
            }
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}
