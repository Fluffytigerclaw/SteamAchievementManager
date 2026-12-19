// Added in this altered version: change preview, backups, export, links.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SAM.Game
{
    internal partial class Manager
    {
        private void InitExtras(ToolStrip strip)
        {
            var export = new ToolStripButton("Export CSV");
            export.Click += (s, e) =>
            {
                using SaveFileDialog dialog = new() { Filter = "CSV|*.csv", FileName = $"achievements-{this._GameId}.csv" };
                if (dialog.ShowDialog(this) == DialogResult.OK) this.TryWrite(dialog.FileName);
            };

            var links = new ToolStripDropDownButton("Links");
            this.AddLink(links, "Store page", "https://store.steampowered.com/app/{0}");
            this.AddLink(links, "Guides", "https://steamcommunity.com/app/{0}/guides/");
            this.AddLink(links, "SteamDB", "https://steamdb.info/app/{0}/");

            var restore = new ToolStripButton("Restore");
            restore.Click += (s, e) => this.Restore();
            var reset = new ToolStripButton("Fresh start");
            reset.Click += (s, e) => this.FreshStart();

            this._ProtectedOnly = new ToolStripButton("Protected only") { CheckOnClick = true, ToolTipText = "Show only achievements Steam will not let you change" };
            this._ProtectedOnly.Click += (s, e) => this.GetAchievements();
            strip.Items.Add(this._ProtectedOnly);

            // Click a column header to sort; click again to reverse.
            this._AchievementListView.ListViewItemSorter = this._Sorter;
            this._AchievementListView.ColumnClick += (s, e) =>
            {
                this._Sorter.Descending = this._Sorter.Column == e.Column && this._Sorter.Descending == false;
                this._Sorter.Column = e.Column;
                this._AchievementListView.Sort();
            };

            var checkSel = new ToolStripButton("Check selected");
            checkSel.Click += (s, e) => this.SetSelected(true);
            var uncheckSel = new ToolStripButton("Uncheck selected");
            uncheckSel.Click += (s, e) => this.SetSelected(false);
            strip.Items.Add(checkSel);
            strip.Items.Add(uncheckSel);

            // Ctrl+Z / Ctrl+Y for ticks that have not been committed yet.
            this._AchievementListView.ItemChecked += (s, e) =>
            {
                if (this._IsUpdatingAchievementList || this._Replaying || e.Item.Tag is not Stats.AchievementInfo a) return;
                this._Undo.Push((a.Id, e.Item.Checked));
                this._Redo.Clear();
            };
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.Z) { this.Replay(this._Undo, this._Redo, false); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.Y) { this.Replay(this._Redo, this._Undo, true); e.Handled = true; }
            };

            var statMenu = new ContextMenuStrip();
            statMenu.Items.Add("Revert this stat", null, (s, e) => this.RevertStats(false));
            statMenu.Items.Add("Revert all stats", null, (s, e) => this.RevertStats(true));
            this._StatisticsDataGridView.ContextMenuStrip = statMenu;

            var schedule = new ToolStripButton("Commit at time...");
            schedule.Click += (s, e) => this.ScheduleCommit(schedule);
            strip.Items.Add(schedule);

            strip.Items.Add(restore);
            strip.Items.Add(reset);
            strip.Items.Add(export);
            strip.Items.Add(links);
        }

        private readonly Stack<(string Id, bool State)> _Undo = new();
        private readonly Stack<(string Id, bool State)> _Redo = new();
        private bool _Replaying;

        private void SetSelected(bool state)
        {
            foreach (ListViewItem item in this._AchievementListView.SelectedItems)
            {
                if (item.Tag is Stats.AchievementInfo a && (a.Permission & 3) == 0) item.Checked = state;
            }
        }

        // Moves the latest tick from one stack to the other and applies the old state.
        private void Replay(Stack<(string Id, bool State)> from, Stack<(string Id, bool State)> to, bool apply)
        {
            while (from.Count > 0)
            {
                var (id, state) = from.Pop();
                var item = this._AchievementListView.Items.Cast<ListViewItem>()
                    .FirstOrDefault(i => i.Tag is Stats.AchievementInfo a && a.Id == id);
                if (item == null) continue; // hidden by a filter

                to.Push((id, state));
                this._Replaying = true;
                item.Checked = apply ? state : !state;
                this._Replaying = false;
                return;
            }
        }

        private void RevertStats(bool all)
        {
            var targets = all
                ? this._Statistics.ToList()
                : this._StatisticsDataGridView.SelectedCells.Cast<DataGridViewCell>()
                    .Select(c => c.OwningRow.DataBoundItem as Stats.StatInfo).Where(x => x != null).Distinct().ToList();
            foreach (var stat in targets)
            {
                try
                {
                    if (stat is Stats.IntStatInfo i) i.IntValue = i.OriginalValue;
                    else if (stat is Stats.FloatStatInfo f) f.FloatValue = f.OriginalValue;
                }
                catch (Stats.StatIsProtectedException) { }
            }
            this._StatisticsDataGridView.Refresh();
        }

        private static string Old(Stats.StatInfo s) =>
            Convert.ToString(s is Stats.IntStatInfo i ? i.OriginalValue : s is Stats.FloatStatInfo f ? (object)f.OriginalValue : null, CultureInfo.InvariantCulture);

        private System.Windows.Forms.Timer _ScheduleTimer;
        private bool _Preconfirmed;

        // Commits your ticked changes at a chosen time. Steam stamps the unlock
        // with the real time of the commit; the app cannot change that.
        private void ScheduleCommit(ToolStripButton button)
        {
            if (this._ScheduleTimer != null)
            {
                this._ScheduleTimer.Dispose();
                this._ScheduleTimer = null;
                button.Text = "Commit at time...";
                return;
            }

            using Form dialog = new()
            {
                Text = "Commit at time", FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false,
                StartPosition = FormStartPosition.CenterParent, ClientSize = new System.Drawing.Size(340, 120),
            };
            var label = new Label { Left = 12, Top = 12, Width = 316, Height = 36, Text = "Pick when to commit. Keep this window open until then (Steam counts it as playing the game)." };
            var picker = new DateTimePicker { Left = 12, Top = 56, Width = 220, Format = DateTimePickerFormat.Custom, CustomFormat = "ddd d MMM  HH:mm", Value = DateTime.Now.AddMinutes(5) };
            var ok = new Button { Left = 250, Top = 84, Width = 78, Text = "Schedule", DialogResult = DialogResult.OK };
            dialog.Controls.AddRange(new Control[] { label, picker, ok });
            SAM.Theme.Style(dialog);

            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            var at = picker.Value;
            if (at <= DateTime.Now)
            {
                MessageBox.Show(this, "Pick a time in the future.", "Commit at time");
                return;
            }
            if (this.ConfirmStore() == false) return;

            this._ScheduleTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            this._ScheduleTimer.Tick += (s, e) =>
            {
                var left = at - DateTime.Now;
                if (left.TotalSeconds > 0)
                {
                    button.Text = $"Cancel ({left:hh\\:mm\\:ss})";
                    return;
                }
                this._ScheduleTimer.Dispose();
                this._ScheduleTimer = null;
                button.Text = "Commit at time...";
                this._Preconfirmed = true;
                this.OnStore(this, EventArgs.Empty);
                this._Preconfirmed = false;
            };
            this._ScheduleTimer.Start();
        }

        private ToolStripButton _ProtectedOnly;
        private readonly AchievementSorter _Sorter = new();

        private class AchievementSorter : System.Collections.IComparer
        {
            public int Column;
            public bool Descending;

            public int Compare(object x, object y)
            {
                var a = (Stats.AchievementInfo)((ListViewItem)x).Tag;
                var b = (Stats.AchievementInfo)((ListViewItem)y).Tag;
                int result = this.Column switch
                {
                    1 => string.Compare(a.Description, b.Description, StringComparison.OrdinalIgnoreCase),
                    2 => Nullable.Compare(a.UnlockTime, b.UnlockTime),
                    _ => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase),
                };
                return this.Descending ? -result : result;
            }
        }

        private string BackupFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SAM", "backups", this._GameId.ToString(CultureInfo.InvariantCulture));

        private bool Backup() => this.TryWrite(Path.Combine(this.BackupFolder,
            DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".csv"));

        // Only stages the old values; the user still reviews and commits them.
        private void Restore()
        {
            Directory.CreateDirectory(this.BackupFolder);
            using OpenFileDialog dialog = new() { Filter = "CSV|*.csv", InitialDirectory = this.BackupFolder };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            string text;
            try { text = File.ReadAllText(dialog.FileName); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                MessageBox.Show(this, e.Message, "Could not open", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var saved = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(text, "^(achievement|stat),\"((?:[^\"]|\"\")*)\",\"(?:[^\"]|\"\")*\",\"?([^\"\r\n]*)", RegexOptions.Multiline))
            {
                saved[m.Groups[1].Value + ":" + m.Groups[2].Value.Replace("\"\"", "\"")] = m.Groups[3].Value;
            }

            int skipped = 0;
            foreach (ListViewItem item in this._AchievementListView.Items)
            {
                if (item.Tag is Stats.AchievementInfo a && saved.TryGetValue("achievement:" + a.Id, out var value) &&
                    bool.TryParse(value, out var achieved) && item.Checked != achieved)
                {
                    if ((a.Permission & 3) != 0) skipped++;
                    else item.Checked = achieved;
                }
            }

            foreach (var stat in this._Statistics)
            {
                if (saved.TryGetValue("stat:" + stat.Id, out var value) == false) continue;
                try
                {
                    if (stat is Stats.IntStatInfo i) i.IntValue = int.Parse(value, CultureInfo.InvariantCulture);
                    else if (stat is Stats.FloatStatInfo f) f.FloatValue = float.Parse(value, CultureInfo.InvariantCulture);
                }
                catch (Exception e) when (e is Stats.StatIsProtectedException || e is FormatException || e is OverflowException)
                {
                    skipped++;
                }
            }
            this._StatisticsDataGridView.Refresh();

            MessageBox.Show(this,
                $"Backup loaded ({skipped} protected or invalid entries skipped). Press Commit Changes to apply.\n" +
                "Achievements hidden by a filter are not restored, and Steam unlock times cannot be restored.",
                "Restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void FreshStart()
        {
            using Form dialog = new()
            {
                Text = "Fresh start", FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false,
                StartPosition = FormStartPosition.CenterParent, ClientSize = new System.Drawing.Size(380, 130),
            };
            var label = new Label { Left = 12, Top = 12, Width = 356, Height = 40, Text = "This locks ALL achievements and resets stats for this game.\nType RESET to continue." };
            var box = new TextBox { Left = 12, Top = 58, Width = 356 };
            var ok = new Button { Left = 278, Top = 92, Width = 90, Text = "Reset", Enabled = false, DialogResult = DialogResult.OK };
            box.TextChanged += (s, e) => ok.Enabled = box.Text == "RESET";
            dialog.Controls.AddRange(new Control[] { label, box, ok });
            SAM.Theme.Style(dialog);

            if (dialog.ShowDialog(this) != DialogResult.OK || this.Backup() == false) return;

            if (this._SteamClient.SteamUserStats.ResetAllStats(true) == false || this.Store() == false)
            {
                MessageBox.Show(this, "Steam did not accept the reset.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            this.RefreshStats();
        }

        private void AddLink(ToolStripDropDownButton menu, string text, string format)
        {
            menu.DropDownItems.Add(text, null, (s, e) =>
                Process.Start(string.Format(CultureInfo.InvariantCulture, format, this._GameId)));
        }

        private static string Csv(object value) =>
            "\"" + Convert.ToString(value, CultureInfo.InvariantCulture).Replace("\"", "\"\"") + "\"";

        // Saves what Steam currently holds (not the unsaved ticks).
        private bool TryWrite(string path)
        {
            StringBuilder text = new("type,id,name,value\r\n");
            foreach (ListViewItem item in this._AchievementListView.Items)
            {
                if (item.Tag is Stats.AchievementInfo a)
                {
                    text.AppendLine($"achievement,{Csv(a.Id)},{Csv(a.Name)},{a.IsAchieved}");
                }
            }
            foreach (var stat in this._Statistics)
            {
                object value = stat is Stats.IntStatInfo i ? i.OriginalValue
                    : stat is Stats.FloatStatInfo f ? f.OriginalValue : null;
                text.AppendLine($"stat,{Csv(stat.Id)},{Csv(stat.DisplayName)},{Csv(value)}");
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, text.ToString(), Encoding.UTF8);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                MessageBox.Show(this, e.Message, "Could not save", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Preview the changes, then back up. False means do not commit.
        private bool ConfirmStore()
        {
            if (this._Preconfirmed) return this.Backup();

            List<string> lines = new();
            foreach (ListViewItem item in this._AchievementListView.Items)
            {
                if (item.Tag is Stats.AchievementInfo a && a.IsAchieved != item.Checked)
                {
                    lines.Add((item.Checked ? "+ Unlock " : "- Lock ") + a.Name);
                }
            }
            lines.AddRange(this._Statistics.Where(s => s.IsModified).Select(s => $"~ {s.DisplayName}: {Old(s)} -> {Convert.ToString(s.Value, CultureInfo.InvariantCulture)}"));

            if (lines.Count == 0) return true;

            var more = lines.Count > 15 ? $"\n...and {lines.Count - 15} more" : "";
            if (MessageBox.Show(this, string.Join("\n", lines.Take(15)) + more + "\n\nCommit these changes?",
                    "Review changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return false;
            }

            return this.Backup();
        }
    }
}
