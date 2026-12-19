// Added in this altered version: pinned and hidden games.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SAM
{
    internal static class Library
    {
        public static readonly HashSet<uint> Pinned = new();
        public static readonly HashSet<uint> Hidden = new();

        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SAM", "library.txt");

        static Library()
        {
            try
            {
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    var parts = line.Split(' ');
                    if (parts.Length == 2 && uint.TryParse(parts[1], out var id))
                    {
                        (parts[0] == "pin" ? Pinned : Hidden).Add(id);
                    }
                }
            }
            catch (Exception) { } // no saved library yet
        }

        public static void Toggle(HashSet<uint> set, uint id)
        {
            if (set.Remove(id) == false) set.Add(id);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, Pinned.Select(i => "pin " + i).Concat(Hidden.Select(i => "hide " + i)));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
