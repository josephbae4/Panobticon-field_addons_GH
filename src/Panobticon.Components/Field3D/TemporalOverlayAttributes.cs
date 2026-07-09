using System.Drawing;
using System.Windows.Forms;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel.Attributes;

namespace Panobticon.Components
{
    /// <summary>
    /// Four left-clickable mode tabs: [Union][Intersect][Sum][Product].
    /// Same pattern as VisibilityFieldAttributes.
    /// </summary>
    public class TemporalOverlayAttributes : GH_ComponentAttributes
    {
        private const int TabH = 20;
        private RectangleF[] _tabs = new RectangleF[4];

        public TemporalOverlayAttributes(C06_TemporalOverlay owner) : base(owner) { }

        protected override void Layout()
        {
            base.Layout();
            var b = Bounds;
            b.Height += TabH;
            Bounds = b;

            float w = b.Width / 4f;
            float y = b.Bottom - TabH;
            for (int i = 0; i < 4; i++)
                _tabs[i] = new RectangleF(b.Left + i * w, y, w, TabH);
        }

        protected override void Render(GH_Canvas canvas, Graphics g, GH_CanvasChannel channel)
        {
            base.Render(canvas, g, channel);
            if (channel != GH_CanvasChannel.Objects) return;

            var owner = Owner as C06_TemporalOverlay;
            if (owner == null) return;

            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using (var font = new Font("Arial", 6f, FontStyle.Regular))
            {
                for (int i = 0; i < 4; i++)
                {
                    bool active = owner.Mode == i;
                    // Warm amber for temporal overlay (distinct from blue of VisibilityField)
                    Color fill = active ? Color.FromArgb(200, 120, 30) : Color.FromArgb(225, 225, 225);
                    using (var brush = new SolidBrush(fill))
                        g.FillRectangle(brush, _tabs[i]);
                    g.DrawRectangle(Pens.Gray, _tabs[i].X, _tabs[i].Y, _tabs[i].Width, _tabs[i].Height);
                    using (var txt = new SolidBrush(active ? Color.White : Color.Black))
                        g.DrawString(C06_TemporalOverlay.ModeLabels[i], font, txt, _tabs[i], sf);
                }
            }
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas canvas, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left)
            {
                var owner = Owner as C06_TemporalOverlay;
                if (owner != null)
                    for (int i = 0; i < 4; i++)
                        if (_tabs[i].Contains(e.CanvasLocation))
                        {
                            owner.SetMode(i);
                            return GH_ObjectResponse.Handled;
                        }
            }
            return base.RespondToMouseDown(canvas, e);
        }
    }
}
