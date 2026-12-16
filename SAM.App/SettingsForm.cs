// Added in this altered version.
using System.Drawing;
using System.Windows.Forms;

namespace SAM
{
    internal class SettingsForm : Form
    {
        public SettingsForm()
        {
            this.Text = "Settings";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.AutoSize = true;
            this.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.Font = new Font("Segoe UI", 9.75f);

            var panel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                Padding = new Padding(16),
                WrapContents = false,
            };
            var theme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Width = 200 };
            theme.Items.AddRange(Theme.Names);
            theme.SelectedItem = Theme.Name;
            if (theme.SelectedIndex < 0) theme.SelectedIndex = 0;
            var animations = new CheckBox { Text = "Fade-in animations", Checked = Theme.Animations, AutoSize = true };

            panel.Controls.Add(new Label { Text = "Theme", AutoSize = true });
            panel.Controls.Add(theme);
            panel.Controls.Add(animations);
            panel.Controls.Add(new Label
            {
                AutoSize = true,
                MaximumSize = new Size(360, 0),
                Margin = new Padding(3, 16, 3, 3),
                Text = "What this app does\n\n" +
                       "Shows the Steam games you own and lets you view, unlock or lock their achievements and edit stats.\n\n" +
                       "1. Keep Steam open and signed in.\n" +
                       "2. Double-click a game.\n" +
                       "3. Tick or untick achievements, then press Commit Changes.\n\n" +
                       "Refresh reloads the list. Add by ID finds a missing game.\n" +
                       "Changing achievements is against Steam's rules; use at your own risk.",
            });
            this.Controls.Add(panel);

            Theme.Style(this);
            Theme.FadeIn(this);
            this.Load += (s, e) => Theme.Set(Theme.Name, Theme.Animations);
            theme.SelectedIndexChanged += (s, e) => Theme.Set((string)theme.SelectedItem, animations.Checked);
            animations.CheckedChanged += (s, e) => Theme.Set((string)theme.SelectedItem, animations.Checked);
        }
    }
}
