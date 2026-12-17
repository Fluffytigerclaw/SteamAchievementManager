// Added in this altered version: change preview, backups, export, links.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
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

            strip.Items.Add(export);
            strip.Items.Add(links);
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
            List<string> lines = new();
            foreach (ListViewItem item in this._AchievementListView.Items)
            {
                if (item.Tag is Stats.AchievementInfo a && a.IsAchieved != item.Checked)
                {
                    lines.Add((item.Checked ? "+ Unlock " : "- Lock ") + a.Name);
                }
            }
            lines.AddRange(this._Statistics.Where(s => s.IsModified).Select(s => "~ Stat " + s.DisplayName));

            if (lines.Count == 0) return true;

            var more = lines.Count > 15 ? $"\n...and {lines.Count - 15} more" : "";
            if (MessageBox.Show(this, string.Join("\n", lines.Take(15)) + more + "\n\nCommit these changes?",
                    "Review changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return false;
            }

            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SAM", "backups", this._GameId.ToString(CultureInfo.InvariantCulture));
            return this.TryWrite(Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".csv"));
        }
    }
}
