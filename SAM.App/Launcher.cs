// Added in this altered version.
using System;

namespace SAM
{
    internal static class Launcher
    {
        // No arguments: game list. An app ID: that game's achievements.
        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Picker.Program.Main();
            }
            else
            {
                Game.Program.Main(args);
            }
        }
    }
}
