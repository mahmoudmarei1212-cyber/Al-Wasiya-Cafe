using System.Drawing;
using System.Windows.Forms;

namespace Windows_Programming_project
{
    public static class UiFactory
    {
        public static Button CreateStyledButton(string text, Color bg, Color fg)
        {
            Button btn = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = fg,
                FlatStyle = FlatStyle.Flat,
                Height = 40,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.MouseEnter += (s, e) => btn.BackColor = ControlPaint.Light(bg, 0.15f);
            btn.MouseLeave += (s, e) => btn.BackColor = bg;
            return btn;
        }

        public static Panel CreateSpacer(int height) =>
            new Panel { Dock = DockStyle.Top, Height = height, BackColor = Color.Transparent };
    }
}