using System.Drawing;
using System.Windows.Forms;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel.Attributes;

namespace Panobticon.Components
{
    /// <summary>
    /// Left-click color-mode tabs [Gradient][Bipolar][Grade] under the Display Conductor body.
    /// Same interaction pattern as GazeAttributes.
    /// </summary>
    public class DisplayConductorAttributes : GH_ComponentAttributes
    {
        private const int TabH = 20;
        private RectangleF[] _tabs = new RectangleF[3];

        public DisplayConductorAttributes(C03_DisplayConductor owner) : base(owner) { }

        protected override void Layout()
        {
            base.Layout();
            var b = Bounds;
            b.Height += TabH;
            Bounds = b;

            float w = b.Width / 3f;
            float y = b.Bottom - TabH;
            for (int i = 0; i < 3; i++)
                _tabs[i] = new RectangleF(b.Left + i * w, y, w, TabH);
        }

        protected override void Render(GH_Canvas canvas, Graphics g, GH_CanvasChannel channel)
        {
            base.Render(canvas, g, channel);
            if (channel != GH_CanvasChannel.Objects) return;

            var owner = Owner as C03_DisplayConductor;
            if (owner == null) return;

            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using (var font = new Font("Arial", 6f, FontStyle.Regular))
            {
                for (int i = 0; i < 3; i++)
                {
                    bool active = owner.ColorMode == i;
                    Color fill = active ? Color.FromArgb(80, 160, 220) : Color.FromArgb(225, 225, 225);
                    using (var brush = new SolidBrush(fill))
                        g.FillRectangle(brush, _tabs[i]);
                    g.DrawRectangle(Pens.Gray, _tabs[i].X, _tabs[i].Y, _tabs[i].Width, _tabs[i].Height);
                    using (var txt = new SolidBrush(active ? Color.White : Color.Black))
                        g.DrawString(C03_DisplayConductor.ModeLabels[i], font, txt, _tabs[i], sf);
                }
            }
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas canvas, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left)
            {
                var owner = Owner as C03_DisplayConductor;
                if (owner != null)
                    for (int i = 0; i < 3; i++)
                        if (_tabs[i].Contains(e.CanvasLocation))
                        {
                            owner.SetColorMode(i);
                            return GH_ObjectResponse.Handled;
                        }
            }
            return base.RespondToMouseDown(canvas, e);
        }
    }
}
