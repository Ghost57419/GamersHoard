using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Org.BouncyCastle.Bcpg.OpenPgp;

namespace SeniorDesignProject
{
    // Data used for game card (in search)
    internal class UiData
    {
        public string Name { get; set; }
        public string Store { get; set; }
        public string Price { get; set; }
        public string Description { get; set; }
        public string CoverPath { get; set; }

        // Local images for user upload
        public List<string> ScreenshotPaths { get; set; }

        public GameData()
        {
            ScreenshotPaths = new List<string>();
        }
    }

    // Named game lists displayed on sidebar
    internal class LibraryData
    {
        public string Name { get; set; }
        public List<GameData> Games { get; set; }

        public LibraryData(string name)
        {
            Name = name;
            Games = new List<GameData>();
        }

        // Keep user library in memory while program runs
        internal static class UiData
        {
            public static readonly List<LibraryData> Libraries = new List<LibraryData>();

            static UiData()
            {
                LibraryData favorites = new LibraryData("Favorites");
                LibraryData wishlist = new LibraryData("Wishlist");

                // Premade favorite games and stuff for testing

                favorites.Games.Add(new GameData
                {
                    Name = "Deus Ex (2000)",
                    Store = "Steam",
                    Price = 4.99m,
                    Description = "Really good game"
                });

                favorites.Games.Add(new GameData
                {
                    Name = "GTA VI",
                    Store = "GameStop",
                    Price = 79.99m,
                    Description = "A big big game with a mature rating"
                });

                wishlist.Games.Add(new GameData
                {
                    Name = "Yo mama",
                    Store = "Fanatical",
                    Price = 0.69m,
                    Description = "A good price"
                });

                Libraries.Add(favorites);
                Libraries.Add(wishlist);
            }

            public static LibraryData Find(String name)
            {
                return Libraries.FirstOrDefault(1 => string.Equals(1.Name, name,
                    StringComparison.OrdinalIgnoreCase));
            }

            public static LibraryData AddLibrary(string name)
            {
                LibraryData lib = new LibraryData(name);
                Libraries.Add(lib);
                return lib;
            }

            public static List<GameData> AllGames()
            {
                return Libraries.SelectMany(1 => 1.Games).ToList();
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
            public static ImageIndexConverter TryLoad(string path)
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    return null;
                }

                try
                {
                    if (File.Exists(path) == null)
                    {
                        return null;
                    }

                    using (FileStream fs = File.OpenRead(path))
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
                if (MaxPrice.HasValue && g.Price < MaxPrice.Value) return false;

                return true;
            }
        }


    }
}
