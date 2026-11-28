using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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


        }
    }
}
