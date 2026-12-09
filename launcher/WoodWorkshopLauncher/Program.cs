using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace WoodWorkshop.Launcher
{
    /// <summary>
    /// Starts Wood Workshop and keeps it current. One file, nothing to install: it asks GitHub
    /// for the newest release, downloads it if the installed one is older, and runs the game.
    ///
    /// Saves are not in here. The game keeps them under AppData, so replacing the whole game
    /// folder never costs anybody their workshop.
    /// </summary>
    static class Program
    {
        const string Repository = "thefailplaygamer/wood-workshop";
        const string AssetName = "wood-workshop-win64.zip";
        const string GameFolder = "spiel";
        const string GameExe = "WoodWorkshop.exe";
        const string Stamp = "version.txt";

        static string Home => AppContext.BaseDirectory;
        static string GamePath => Path.Combine(Home, GameFolder);
        static string ExePath => Path.Combine(GamePath, GameExe);
        static string StampPath => Path.Combine(GamePath, Stamp);

        static async Task<int> Main(string[] args)
        {
            try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { }
            try { Console.Title = "Wood Workshop"; } catch { }

            bool wait = Array.IndexOf(args, "--warten") >= 0;

            Line("Wood Workshop");
            Line("");

            string installed = Installed();
            Line(installed == null ? "Noch nicht installiert." : "Installiert ist " + installed + ".");

            Release newest = null;
            try
            {
                newest = await Newest();
            }
            catch (Exception error)
            {
                Line("GitHub antwortet nicht: " + Short(error));
            }

            if (newest == null)
            {
                if (File.Exists(ExePath))
                {
                    Line("Es laeuft die Version, die schon hier liegt.");
                    return Start(wait);
                }

                return Stop("Ohne Netz und ohne Installation geht es nicht. Einmal mit Internet " +
                            "starten, danach laeuft das Spiel auch offline.");
            }

            if (newest.Version == installed && File.Exists(ExePath))
            {
                Line("Das ist die neueste Version.");
            }
            else
            {
                Line(installed == null
                     ? "Version " + newest.Version + " wird geholt."
                     : "Version " + newest.Version + " ist neu und wird geholt.");

                if (!string.IsNullOrEmpty(newest.Note)) Line("   " + newest.Note);

                try
                {
                    await Install(newest);
                }
                catch (Exception error)
                {
                    if (!File.Exists(ExePath))
                        return Stop("Das Holen ist schiefgegangen: " + Short(error));

                    Line("Das Holen ist schiefgegangen: " + Short(error));
                    Line("Es laeuft die Version, die schon hier liegt.");
                }
            }

            return Start(wait);
        }

        // ---- GitHub ---------------------------------------------------------------------

        sealed class Release
        {
            public string Version;
            public string Note;
            public string Url;
            public long Size;
        }

        static HttpClient Net()
        {
            var client = new HttpClient();
            client.Timeout = TimeSpan.FromMinutes(30);

            // Nothing about the person who runs this goes to GitHub, only the name of the tool.
            client.DefaultRequestHeaders.Add("User-Agent", "WoodWorkshopLauncher");
            client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
            return client;
        }

        static async Task<Release> Newest()
        {
            using (var client = Net())
            {
                string address = "https://api.github.com/repos/" + Repository + "/releases/latest";
                string answer = await client.GetStringAsync(address);

                using (var json = JsonDocument.Parse(answer))
                {
                    var root = json.RootElement;

                    var release = new Release
                    {
                        Version = Plain(Text(root, "tag_name")),
                        Note = Text(root, "name")
                    };

                    if (root.TryGetProperty("assets", out var assets))
                    {
                        foreach (var asset in assets.EnumerateArray())
                        {
                            if (Text(asset, "name") != AssetName) continue;

                            release.Url = Text(asset, "browser_download_url");
                            if (asset.TryGetProperty("size", out var size) &&
                                size.TryGetInt64(out long bytes)) release.Size = bytes;
                            break;
                        }
                    }

                    if (string.IsNullOrEmpty(release.Version) || string.IsNullOrEmpty(release.Url))
                        return null;

                    return release;
                }
            }
        }

        static string Text(JsonElement element, string name) =>
            element.TryGetProperty(name, out var found) && found.ValueKind == JsonValueKind.String
                ? found.GetString() : null;

        /// <summary>A tag reads v0.2.0, the stamp in the game folder reads 0.2.0.</summary>
        static string Plain(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return tag;
            return tag[0] == 'v' || tag[0] == 'V' ? tag.Substring(1) : tag;
        }

        // ---- installing -----------------------------------------------------------------

        static string Installed()
        {
            try
            {
                if (!File.Exists(StampPath) || !File.Exists(ExePath)) return null;
                string text = File.ReadAllText(StampPath).Trim();
                return text.Length == 0 ? null : text;
            }
            catch { return null; }
        }

        static async Task Install(Release release)
        {
            string box = Path.Combine(Path.GetTempPath(), "wood-workshop-" + release.Version + ".zip");
            string fresh = GamePath + ".neu";
            string old = GamePath + ".alt";

            await Download(release, box);

            Line("Wird entpackt.");
            if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
            ZipFile.ExtractToDirectory(box, fresh);

            if (!File.Exists(Path.Combine(fresh, GameExe)))
                throw new Exception("Im Paket steckt kein " + GameExe);

            if (Directory.Exists(old)) Directory.Delete(old, true);
            if (Directory.Exists(GamePath)) Directory.Move(GamePath, old);

            Directory.Move(fresh, GamePath);
            File.WriteAllText(StampPath, release.Version);

            Forget(old);
            Forget(box);

            Line("Version " + release.Version + " liegt bereit.");
        }

        static async Task Download(Release release, string box)
        {
            using (var client = Net())
            using (var answer = await client.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead))
            {
                answer.EnsureSuccessStatusCode();

                long whole = answer.Content.Headers.ContentLength ?? release.Size;
                long done = 0;
                int shown = -1;

                Forget(box);

                using (var from = await answer.Content.ReadAsStreamAsync())
                using (var to = new FileStream(box, FileMode.Create, FileAccess.Write, FileShare.None,
                                               1 << 16, true))
                {
                    var buffer = new byte[1 << 16];

                    while (true)
                    {
                        int read = await from.ReadAsync(buffer, 0, buffer.Length);
                        if (read <= 0) break;

                        await to.WriteAsync(buffer, 0, read);
                        done += read;

                        int part = whole > 0 ? (int)(done * 100 / whole) : -1;
                        if (part == shown) continue;

                        shown = part;
                        Console.Write("\r   " + (part < 0 ? Megabytes(done) : part + " Prozent, " +
                                      Megabytes(whole)) + "    ");
                    }
                }

                Console.Write("\r");
                Line("   Geholt, " + Megabytes(done) + ".");
            }
        }

        static string Megabytes(long bytes) => (bytes / (1024 * 1024)) + " MB";

        static void Forget(string path)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, true);
                else if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        // ---- starting -------------------------------------------------------------------

        static int Start(bool wait)
        {
            if (!File.Exists(ExePath)) return Stop("Das Spiel liegt nicht da, wo es liegen sollte.");

            Line("");
            Line("Viel Spass.");

            var how = new ProcessStartInfo
            {
                FileName = ExePath,
                WorkingDirectory = GamePath,
                UseShellExecute = true
            };

            var game = Process.Start(how);
            if (wait && game != null) game.WaitForExit();
            return 0;
        }

        // ---- talking --------------------------------------------------------------------

        static void Line(string text) => Console.WriteLine(text);

        static int Stop(string why)
        {
            Line("");
            Line(why);
            Line("");
            Line("Taste druecken, dann schliesst sich das Fenster.");

            try { Console.ReadKey(true); } catch { }
            return 1;
        }

        static string Short(Exception error)
        {
            var inner = error;
            while (inner.InnerException != null) inner = inner.InnerException;
            return inner.Message;
        }
    }
}
