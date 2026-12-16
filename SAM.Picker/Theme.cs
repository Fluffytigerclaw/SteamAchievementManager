// Added in this altered version (not part of the original SAM).
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SAM
{
    internal static class Theme
    {
        public static readonly string[] Names = { "Dark", "Midnight", "Light" };

        public static string Name = "Dark";
        public static bool Animations = true;
        public static Color Back, Panel, Hover, Text, Locked;

        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SAM", "settings.txt");

        static Theme()
        {
            try
            {
                var lines = File.ReadAllLines(SettingsPath);
                Name = lines[0];
                Animations = lines[1] == "True";
            }
            catch (Exception) { } // first run or unreadable: keep defaults
            SetColors();
        }

        public static void Set(string name, bool animations)
        {
            Name = name;
            Animations = animations;
            SetColors();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                File.WriteAllLines(SettingsPath, new[] { Name, Animations.ToString() });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            foreach (Form form in Application.OpenForms)
            {
                Style(form);
                SetWindowLook(form);
                form.Invalidate(true);
            }
        }

        private static void SetColors()
        {
            bool light = Name == "Light", midnight = Name == "Midnight";
            Back = light ? Color.White : midnight ? Color.Black : Color.FromArgb(23, 26, 33);
            Panel = light ? Color.FromArgb(240, 242, 245) : midnight ? Color.FromArgb(16, 16, 20) : Color.FromArgb(32, 38, 49);
            Hover = light ? Color.FromArgb(208, 225, 245) : midnight ? Color.FromArgb(40, 40, 56) : Color.FromArgb(52, 66, 86);
            Text = light ? Color.FromArgb(25, 28, 34) : Color.FromArgb(220, 225, 232);
            Locked = light ? Color.FromArgb(255, 220, 220) : Color.FromArgb(64, 0, 0);
        }

        public static void FadeIn(Form form)
        {
            if (Animations == false)
            {
                return;
            }

            form.Opacity = 0;
            var timer = new System.Windows.Forms.Timer { Interval = 15 };
            var clock = new System.Diagnostics.Stopwatch();
            timer.Tick += (s, e) =>
            {
                double t = Math.Min(1.0, clock.ElapsedMilliseconds / 220.0);
                form.Opacity = 1 - Math.Pow(1 - t, 3); // ease-out
                if (t >= 1)
                {
                    timer.Dispose();
                }
            };
            form.Shown += (s, e) =>
            {
                clock.Start();
                timer.Start();
            };
        }

        private static void SetWindowLook(Control c)
        {
            if (c.IsHandleCreated == false)
            {
                return;
            }

            bool dark = Name != "Light";
            if (c is Form)
            {
                int on = dark ? 1 : 0;
                DwmSetWindowAttribute(c.Handle, 20, ref on, sizeof(int)); // title bar
            }
            else if (c is ListView)
            {
                SetWindowTheme(c.Handle, dark ? "DarkMode_Explorer" : "Explorer", null);
            }

            foreach (Control child in c.Controls)
            {
                SetWindowLook(child);
            }
        }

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
            Style(form);
            form.Load += (sender, e) => SetWindowLook(form);
            FadeIn(form);
        }

        public static void Style(Control c)
        {
            c.ForeColor = Text;
            c.BackColor = c is ListView || c is Form || c is TabPage ? Back : Panel;

            if (c is ToolStrip strip)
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
