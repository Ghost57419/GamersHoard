using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Net.WebRequestMethods;
using Newtonsoft.Json;

// Gathers all relevant game information needed for the UI

namespace SeniorDesignProject
{
    // Data used for game card (in search)
    internal class GameData
    {
        public string Name { get; set; }
        public string Store { get; set; }
        public decimal Price { get; set; }
        public string Description { get; set; }
        public string CoverPath { get; set; }
        public bool isFree { get; set; }

        // Local images for user upload
        public List<string> ScreenshotPaths { get; set; }

        public GameData()
        {
            ScreenshotPaths = new List<string>();
        }

        public override bool Equals(object obj)
        {
            GameData other = obj as GameData;
            if (other == null) return false;

            return string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Store, other.Store, StringComparison.OrdinalIgnoreCase);
        }

        // FIlls screenshot paths from string of img addresses separated by ';'
        public void SetScreenshots(string joined)
        {
            ScreenshotPaths = new List<string>();

            if (string.IsNullOrWhiteSpace(joined))
                return;

            foreach (string p in joined.Split(';'))
            {
                if (!string.IsNullOrWhiteSpace(p))
                {
                    ScreenshotPaths.Add(p.Trim());
                }
            }

            // Debugging
            Console.WriteLine($"Screenshots loaded: {ScreenshotPaths.Count}");

            foreach (string path in ScreenshotPaths)
            {
                Console.WriteLine(path);
            }
        }
    }

    // Named game lists displayed on sidebar
    internal class LibraryData
    {
        public string Name { get; set; }
        public int index;
        public List<GameData> Games { get; set; }
        public List<GameInstance> instances;
        private DatabaseTool db;
        public monitor objectMon;

        // Creates a library and loads its saved games
        public LibraryData(string name, ref monitor monitorObject, int indexCount)
        {
            objectMon = monitorObject;
            Name = name;
            db = monitorObject.getOrCreateDatabase(name);
            index = indexCount;
            monitorObject.addDatabase(db, name);
            Games = new List<GameData>();

            instances = new List<GameInstance>();
            instances = db.getAllGames();


            // This will not happen if there is no data currently in the database
            if (instances.Count > 0)
            {
                foreach (GameInstance game in instances)
                {
                    GameData temp = new GameData();
                    temp.Name = game.Name;
                    temp.Store = game.BestStore;
                    temp.Price = game.CurrentPrice;
                    temp.Description = game.Description;
                    temp.CoverPath = game.Image;

                    Games.Add(temp);
                }
            }
        }

        public void addData(GameData game)
        {
            if (game == null)
                return;

            if (Games.Contains(game))
                return;


            GameInstance gameObject = new GameInstance(
                game.Name,
                game.Price,
                game.Description,
                game.CoverPath,
                game.Store,
                game.Price,
                game.Price,
                game.CoverPath,
                game.CoverPath
                );

            db.addEntry(gameObject);
            Games.Add(game);
        }

        public void Delete()
        {
            db.deleteDatabase();
            Games.Clear();
            instances.Clear();
        }
    }

    // Keep user library in memory while program runs
    internal static class UiData
    {
        public static monitor monitorObject = new monitor();
        public static readonly List<LibraryData> Libraries = new List<LibraryData>();
        public static readonly List<GameData> Catalog = new List<GameData>();
        public static int indexCounter = 2;
        

        static UiData()
        {
            //LibraryData favorites = new LibraryData("Favorites", monitorObject, 0);
            //LibraryData wishlist = new LibraryData("Wishlist", monitorObject, 1);

            // Premade favorite games and stuff for testing

            GameData deusEx = new GameData
            {
                Name = "Deus Ex (2000)",
                Store = "Steam",
                Price = 4.99m,
                Description = "The year is 2052. The world's economies are close to collapse and the gap between the insanely wealthy and the desperately poor grows ever wider. Worst of all, an ages old conspiracy bent on world domination has decided that the time is right to emerge from the shadows and take control.",
                CoverPath = "res:deusExcover",
                ScreenshotPaths = { "res:deusExshot1", "res:deusExshot2", "res:deusExshot3" }
            };

            GameData gta = new GameData
            {
                Name = "GTA V",
                Store = "GameStop",
                Price = 19.99m,
                Description = "Grand Theft Auto V for PC offers players the option to explore the award-winning world of Los Santos and Blaine County in resolutions of up to 4k and beyond, as well as the chance to experience the game running at 60 frames per second.",
                CoverPath = "res:gtaVcover",
                ScreenshotPaths = { "res:gtaVshot1", "res:gtaVshot2", "res:gtaVshot3" }
            };

            // Add games to catalog
            Catalog.Add(deusEx);
            Catalog.Add(gta);

            // Check monitor for any additional databases
            for (int i = 0; i < monitorObject.databases.Count; i++)
            {
                LibraryData libraryInstance = new LibraryData(monitorObject.databaseNames[i], ref monitorObject, indexCounter);

                // This will not happen if there is no data currently in the database
                if (libraryInstance.instances.Count > 0)
                {
                    foreach (GameInstance game in libraryInstance.instances)
                    {
                        GameData temp = new GameData();
                        temp.Name = game.Name;
                        temp.Store = game.BestStore;
                        temp.Price = game.CurrentPrice;
                        temp.Description = game.Description;
                        temp.CoverPath = game.Image;
                        libraryInstance.addData(temp);
                    }
                }

                Libraries.Add(libraryInstance);
                indexCounter++;
            }
        }

        public static LibraryData Find(String name)
        {
            return Libraries.FirstOrDefault(l => string.Equals(l.Name, name,
                StringComparison.OrdinalIgnoreCase));
        }

        public static LibraryData AddLibrary(string name)
        {
            LibraryData lib = new LibraryData(name, ref monitorObject, indexCounter);
            Libraries.Add(lib);
            indexCounter++;
            return lib;
        }

        // Removes a library instance
        public static void RemoveLibrary(string name)
        {
            LibraryData lib = Find(name);
            if (lib == null) return;

            lib.Delete();
            Libraries.Remove(lib);
        }

        public static List<GameData> AllGames()
        {
            // Main screen displays entire game catalog
            return Catalog.ToList();
        }
    }

    // Changes the screen from host form 
    internal static class Navigation
    {
        public static void Show(Control current, Control next)
        {
            Form host = current.FindForm();
            if (host == null)
            {
                return;
            }

            List<Control> old = host.Controls.Cast<Control>().ToList();

            next.Dock = DockStyle.Fill;
            host.Controls.Clear();
            host.Controls.Add(next);

            // Get rid of old screen after stuff
            host.BeginInvoke(new Action(() =>
            {
                foreach (Control c in old)
                {
                    c.Dispose();
                }
            }));
        }
    }

    // Loads an image file
    internal static class ImageLoader
    {
        private static Image _coverPlaceholder;
        private static Image _imgPlaceholder;

        public const int CoverWidth = 600;
        public const int ScreenshotWidth = 1000;

        private static readonly HttpClient asyncHttp = CreateAsyncClient();

        // Download 5 at once
        private static readonly System.Threading.SemaphoreSlim downloads = new System.Threading.SemaphoreSlim(5);

        private static readonly Dictionary<string, Image> cache = new Dictionary<string, Image>();
        private static readonly HashSet<string> failed = new HashSet<string>();
        private const int MaxCached = 40;

        //used for downloading screenshots from address
        private static HttpClient CreateAsyncClient()
        {
            HttpClient client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
            return client;
        }

        // Loads from a file, res, or web address
        // Return null if unable
        public static async Task<Image> LoadAsync(string path, int maxWidth)
        {

            if (string.IsNullOrWhiteSpace(path)) return null;

            if (!path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                Image local = TryLoad(path);
                if (local == null) return null;

                // Shrink size of big photos
                Image small = Shrink(local, maxWidth);
                local.Dispose();
                return small;
            }

            string key = maxWidth + "|" + path;

            lock (cache)
            {
                if (failed.Contains(key)) return null;

                Image hit;
                if (cache.TryGetValue(key, out hit)) return hit;
            }

            await downloads.WaitAsync();

            try
            {
                byte[] bytes = await asyncHttp.GetByteArrayAsync(path);

                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image original = Image.FromStream(ms))
                {
                    Image result = Shrink(original, maxWidth);

                    lock (cache)
                    {
                        if (cache.Count >= MaxCached) cache.Clear();
                        cache[key] = result;
                    }

                    return result;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Image failed: " + path + " - " + ex.Message);
                lock (cache) { failed.Add(key); }
                return null;
            }
            finally
            {
                downloads.Release();
            }
        }

        // Returns a copy no wider than maxWidth
        private static Image Shrink(Image source, int maxWidth)
        {
            if (source.Width <= maxWidth) return new Bitmap(source);

            int height = (int)((long)source.Height * maxWidth / source.Width);
            Bitmap small = new Bitmap(maxWidth, height);

            using (Graphics g = Graphics.FromImage(small))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0, maxWidth, height);
            }

            return small;
        }

        public static Image Placeholder()
        {
            if (_coverPlaceholder == null)
                _coverPlaceholder = Properties.Resources.CoverArtPlaceholder;

            return new Bitmap(_coverPlaceholder);
        }

        public static Image ImagePlaceholder()
        {
            if (_imgPlaceholder == null)
                _imgPlaceholder = Properties.Resources.ImagePlaceholder;

            return new Bitmap(_imgPlaceholder);
        }

        public static Image TryLoad(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            if (path.StartsWith("res:", StringComparison.OrdinalIgnoreCase))
                return LoadResource(path.Substring(4).Trim());

            try
            {
                if (!System.IO.File.Exists(path))
                {
                    // Check if the path is something like a URL instead
                    if (Uri.TryCreate(path, UriKind.Absolute, out Uri uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                    {
                        using (HttpClient client = new HttpClient())
                        {
                            byte[] imageData = client.GetByteArrayAsync(uri)
                                                        .GetAwaiter()
                                                        .GetResult();

                            using (MemoryStream ms = new MemoryStream(imageData))
                            using (Image img = Image.FromStream(ms))
                            {
                                return new Bitmap(img);
                            }
                        }
                    }

                    return null;
                }

                using (FileStream fs = System.IO.File.OpenRead(path))
                using (Image img = Image.FromStream(fs))
                {
                    return new Bitmap(img);
                }
            }
            catch
            {
                return null;
            }
        }

        // Loads an image stored in resources.resx
        // Similar to placeholder but used for demonstration purposes
        private static Image LoadResource(string name)
        {
            try
            {
                Image img = Properties.Resources.ResourceManager.GetObject(name) as Image;
                return img == null ? null : new Bitmap(img);
            }
            catch
            {
                return null;
            }
        }
    }

    // Used with user search feature
    internal class GameFilter
    {
        public string Store { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }

        public bool Matches(GameData g)
        {
            if (!string.IsNullOrEmpty(Store) &&
                (g.Store == null ||
                g.Store.IndexOf(Store, StringComparison.OrdinalIgnoreCase) < 0))
                return false;

            if (MinPrice.HasValue && g.Price < MinPrice.Value) return false;
            if (MaxPrice.HasValue && g.Price > MaxPrice.Value) return false;

            return true;
        }
    }

    // How advanced search controls will display
    internal class AdvancedSearchForm : Form
    {
        private readonly TextBox _store = new TextBox();
        private readonly TextBox _min = new TextBox();
        private readonly TextBox _max = new TextBox();

        // If fields left blank 
        public GameFilter Filter { get; private set; }

        public AdvancedSearchForm(GameFilter current)
        {
            Text = "Advanced Search";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(340, 190);
            BackColor = Theme.BgApp;
            ForeColor = Theme.TextPrimary;

            AddRow("Store", _store, 16);
            AddRow("Min price ($)", _min, 56);
            AddRow("Max price ($)", _max, 96);

            if (current != null)
            {
                _store.Text = current.Store ?? "";
                _min.Text = current.MinPrice.HasValue ?
                    current.MinPrice.Value.ToString("0.00") : "";
                _max.Text = current.MaxPrice.HasValue ?
                    current.MaxPrice.Value.ToString("0.00") : "";
            }

            // Used to apply search values
            Button apply = new Button
            {
                Text = "Apply",
                Left = 148,
                Top = 144,
                Width = 84,
                Height = 30
            };

            Button cancel = new Button
            {
                Text = "Cancel",
                Left = 240,
                Top = 144,
                Width = 84,
                Height = 30,
                DialogResult = DialogResult.Cancel
            };

            Theme.StyleButton(apply, true);
            Theme.StyleButton(cancel, false);
            apply.Click += Apply_Click;

            AcceptButton = apply;
            CancelButton = cancel;
            Controls.Add(apply);
            Controls.Add(cancel);
        }

        private void AddRow(string label, TextBox box, int top)
        {
            Controls.Add(new Label
            {
                Text = label,
                Left = 16,
                Top = top + 4,
                AutoSize = true
            });

            box.Left = 130;
            box.Top = top;
            box.Width = 194;
            Theme.StyleTextBox(box);
            box.ForeColor = Theme.TextPrimary;
            Controls.Add(box);
        }

        private void Apply_Click(object sender, EventArgs e)
        {
            decimal? min, max;
            if (!TryParsePrice(_min, out min))
            {
                return;
            }

            if (!TryParsePrice(_max, out max))
            {
                return;
            }

            if (min.HasValue && max.HasValue && min.Value > max.Value)
            {
                MessageBox.Show(this, "Min price can't be higher than max price.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);

                return;
            }

            string store = _store.Text.Trim();

            if (store.Length == 0 && !min.HasValue && !max.HasValue)
            {
                Filter = null;
            }
            else
            {
                Filter = new GameFilter { Store = store, MinPrice = min, MaxPrice = max };
            }

            DialogResult = DialogResult.OK;
        }

        private bool TryParsePrice(TextBox box, out decimal? value)
        {
            value = null;
            string text = box.Text.Trim().TrimStart('$');
                
            if (text.Length == 0)
            {
                return true;
            }

            decimal d;
            if (decimal.TryParse(text, NumberStyles.Number,
                CultureInfo.CurrentCulture, out d) && d >= 0)
            {
                value = d;
                return true;
            }

            MessageBox.Show(this, "Enter a valid price, for example 19.99.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);

            box.Focus();
            return false;
        }
    }

    internal static class Dialogs
    {
        // Small themed "type a value" box. Return null if cancelled.
        public static string Prompt(IWin32Window owner, string title, string label)
        {
            using (Form form = new Form())
            {
                form.Text = title;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterParent;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ShowInTaskbar = false;
                form.ClientSize = new Size(360, 130);
                form.BackColor = Theme.BgApp;
                form.ForeColor = Theme.TextPrimary;

                Label lbl = new Label
                {
                    Text = label,
                    Left = 16,
                    Top = 16,
                    AutoSize = true
                };

                TextBox box = new TextBox
                {
                    Left = 16,
                    Top = 44,
                    Width = 328
                };
                Theme.StyleTextBox(box);
                box.ForeColor = Theme.TextPrimary;

                Button ok = new Button
                {
                    Text = "OK",
                    Left = 172,
                    Top = 84,
                    Width = 80,
                    Height = 30,
                    DialogResult = DialogResult.OK
                };

                Button cancel = new Button
                {
                    Text = "Cancel",
                    Left = 264,
                    Top = 84,
                    Width = 80,
                    Height = 30,
                    DialogResult = DialogResult.Cancel
                };

                Theme.StyleButton(ok, true);
                Theme.StyleButton(cancel, false);

                form.AcceptButton = ok;
                form.CancelButton = cancel;
                form.Controls.AddRange(new Control[] { lbl, box, ok, cancel});

                return form.ShowDialog(owner) == DialogResult.OK ? box.Text : null;
            }
        }
    }

    // Screenshots added by user from own computer
    // Screenshots added to folder and remembered by game name in a json
    // UserScreenshots folder, user_screenshots.json 
    internal static class UserScreenshots
    {
        private static readonly string folder = Path.Combine(
            Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.FullName,
            "UserScreenshots");

        private static readonly string indexFile = Path.Combine(folder, "user_screenshots.json");

        private static Dictionary<string, List<string>> index;

        public static string LastError;

        // loads saved list when first needed
        private static void Load()
        {
            if (index != null) return;

            index = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            try
            {
                if (System.IO.File.Exists(indexFile))
                {
                    Dictionary<string, List<string>> saved =
                        JsonConvert.DeserializeObject<Dictionary<string, List<string>>>(
                            System.IO.File.ReadAllText(indexFile));

                    if (saved != null)
                    {
                        foreach (KeyValuePair<string, List<string>> pair in saved)
                            index[pair.Key] = pair.Value ?? new List<string>();
                    }
                }
            }
            catch
            {
                // starting with empty list
            }
        }

        // Screenshot saved earlier for games (if file doesnt exist then skip)
        public static List<string> Get(string gameName)
        {
            Load();

            List<string> list;
            if (gameName == null || !index.TryGetValue(gameName, out list))
                return new List<string>();

            return list.Where(p => System.IO.File.Exists(p)).ToList();
        }

        // Copies an image into folder.
        // Returns new path or null if file isn't readable
        public static string Add(string gameName, string sourcePath)
        {
            try
            {
                // Check if image readable
                using (Image test = Image.FromFile(sourcePath)) { }

                Directory.CreateDirectory(folder);

                string target = Path.Combine(folder,
                    Guid.NewGuid().ToString("N") + Path.GetExtension(sourcePath).ToLowerInvariant());
                System.IO.File.Copy(sourcePath, target);

                Load();

                List<string> list;
                if (!index.TryGetValue(gameName, out list))
                {
                    list = new List<string>();
                    index[gameName] = list;
                }

                list.Add(target);
                System.IO.File.WriteAllText(indexFile,
                    JsonConvert.SerializeObject(index, Formatting.Indented));

                return target;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return null;
            }
        }
    }
}
