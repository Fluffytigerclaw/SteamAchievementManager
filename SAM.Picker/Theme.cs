// Added in this altered version (not part of the original SAM).
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SAM
{
    internal static class Theme
    {
        public static readonly Color Back = Color.FromArgb(23, 26, 33);
        public static readonly Color Panel = Color.FromArgb(32, 38, 49);
        public static readonly Color Hover = Color.FromArgb(52, 66, 86);
        public static readonly Color Text = Color.FromArgb(220, 225, 232);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string app, string id);

        public static void Apply(Form form)
        {
            form.Font = new Font("Segoe UI", 9.75f);
            form.MinimumSize = new Size(800, 500);
            form.Size = new Size(1000, 680);
            form.StartPosition = FormStartPosition.CenterScreen;
            form.HandleCreated += (s, e) =>
            {
                int on = 1;
                DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int)); // dark title bar
            };
            Style(form);
        }

        private static void Style(Control c)
        {
            c.ForeColor = Text;
            c.BackColor = c is ListView || c is Form || c is TabPage ? Back : Panel;

            if (c is ListView)
            {
                c.HandleCreated += (s, e) => SetWindowTheme(c.Handle, "DarkMode_Explorer", null);
            }
            else if (c is ToolStrip strip)
            {
                strip.Renderer = new ToolStripProfessionalRenderer(new Colors()) { RoundedEdges = false };
                strip.GripStyle = ToolStripGripStyle.Hidden;
                strip.Padding = new Padding(6, 4, 6, 4);
                foreach (ToolStripItem item in strip.Items)
                {
                    Style(item);
                }
            }
            else if (c is DataGridView grid)
            {
                grid.EnableHeadersVisualStyles = false;
                grid.BackgroundColor = Back;
                grid.GridColor = Hover;
                grid.BorderStyle = BorderStyle.None;
                grid.DefaultCellStyle.BackColor = Back;
                grid.DefaultCellStyle.ForeColor = Text;
                grid.DefaultCellStyle.SelectionBackColor = Hover;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Panel;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Text;
                grid.RowHeadersDefaultCellStyle.BackColor = Panel;
            }

            foreach (Control child in c.Controls)
            {
                Style(child);
            }
        }

        private static void Style(ToolStripItem item)
        {
            item.ForeColor = Text;
            if (item is ToolStripTextBox box)
            {
                box.BackColor = Back;
                box.BorderStyle = BorderStyle.FixedSingle;
            }
            if (item is ToolStripDropDownItem parent)
            {
                foreach (ToolStripItem child in parent.DropDownItems)
                {
                    child.BackColor = Panel;
                    Style(child);
                }
            }
        }

        private class Colors : ProfessionalColorTable
        {
            public override Color ToolStripGradientBegin => Panel;
            public override Color ToolStripGradientMiddle => Panel;
            public override Color ToolStripGradientEnd => Panel;
            public override Color ToolStripBorder => Panel;
            public override Color ToolStripDropDownBackground => Panel;
            public override Color ImageMarginGradientBegin => Panel;
            public override Color ImageMarginGradientMiddle => Panel;
            public override Color ImageMarginGradientEnd => Panel;
            public override Color MenuItemSelected => Hover;
            public override Color MenuItemBorder => Hover;
            public override Color ButtonSelectedGradientBegin => Hover;
            public override Color ButtonSelectedGradientMiddle => Hover;
            public override Color ButtonSelectedGradientEnd => Hover;
            public override Color ButtonSelectedBorder => Hover;
            public override Color SeparatorDark => Hover;
        }
    }
}
