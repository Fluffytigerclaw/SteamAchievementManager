// Added in this altered version (not part of the original SAM).
using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace SAM.API
{
    public static class WebCache
    {
        private static readonly string Root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SAM", "cache");

        static WebCache()
        {
            ServicePointManager.DefaultConnectionLimit = 8;
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.UseNagleAlgorithm = false;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        // maxAge: how long a cached copy is used without re-downloading.
        public static byte[] Get(Uri uri, TimeSpan maxAge)
        {
            string path;
            using (var sha = SHA1.Create())
            {
                path = Path.Combine(Root, BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(uri.AbsoluteUri))).Replace("-", ""));
            }

            bool cached = File.Exists(path);
            if (cached && DateTime.UtcNow - File.GetLastWriteTimeUtc(path) < maxAge)
            {
                try { return File.ReadAllBytes(path); }
                catch (IOException) { }
            }

            byte[] data;
            try
            {
                using WebClient client = new();
                data = client.DownloadData(uri);
            }
            catch (WebException) when (cached)
            {
                return File.ReadAllBytes(path); // offline: stale copy is better than nothing
            }

            try
            {
                Directory.CreateDirectory(Root);
                File.WriteAllBytes(path, data);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return data;
        }
    }
}
