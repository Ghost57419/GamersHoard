// Packages for Scraping 
using HtmlAgilityPack;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

// Packages for Steam
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SeniorDesignProject
{
    public class AppHost : Form
    {
        public SteamApp steamApplication; // Might could delete this one
        public List<SteamApp> steamApps = new List<SteamApp>();
        public List<GameStopData> products = new List<GameStopData>();

        private SteamService steamService;

        // Booleans for the background Steam processes
        private bool allowClose = false;

        public AppHost()
        {
            Text = "Senior Design Project";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1300, 700);
            MinimumSize = new Size(500, 300);
            BackColor = Theme.BgApp;

            // First screen shown. Navigation code swaps this out via FindForm().
            var home = new MainScreenPreset();
            home.Dock = DockStyle.Fill;
            Controls.Add(home);
            Load += AppHost_Load;
            FormClosing += AppHost_FormClosing;


        }

        private async void AppHost_Load(object sender, EventArgs e)
        {
            // Start of Web-Scraping. Best to keep running as there is very
            // little control of the search.
            // PlaywrightScraper scraper = new PlaywrightScraper();

            // products = await scraper.GetProductsAsync(
              //  "https://www.gamestop.com/video-games"
               // );

            // Console.WriteLine("Total products retrieved: " + products.Count);

            // End of Web-Scraper call.

            // Start of RAWG Service - Keep the same for search functionality.
            // This entire section can be moved to whichever file owns search functionality.
            // If an entire section of code can be moved, then there is no point in it being here

            //string rawgAPIkey = "";
            //// f3fe4b846f884541acd648c4ec5c5724
            //RawgService rawgService = new RawgService(rawgAPIkey);

            //try
            //{
            //    // Search for Portal 2
            //    List<RawGame> games =
            //        await rawgService.SearchGamesAsync("Portal 2"); // Replace this with the user input in string argument. 

            //    // Display the search results
            //    foreach (RawGame Rgame in games)
            //    {
            //        Console.WriteLine("RAWG ID" + Rgame.ID);
            //        Console.WriteLine("Game Name: " + Rgame.Name);
            //        Console.WriteLine("Release Date: " + Rgame.Released);
            //        Console.WriteLine("Rating: " + Rgame.Rating);
            //        Console.WriteLine("-----------------------------");
            //    }
            //    // Retrieve and save the first matching game's JSON
            //    if (games.Count > 0)
            //    {
            //        await rawgService.SaveGameDetailsAsync(games[0].ID); // This is calling the specific game in the search field.

            //        Console.WriteLine("Game JSON saved successfully!");
            //    }
            //    else
            //    {
            //        Console.WriteLine("No games were found.");
            //    }
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine("RAWG API Error: " + ex.Message);
            //}

            // END of Rawg Service

            // Start of Steam Service. Keep partially running for base list of games. 

            // string steamAPIkey = "FFD6CDF82914056731409CE473D539F4";

            // steamService = new SteamService(steamAPIkey);
             
            // Start the background updater.
            // await steamService.StartBackgroundCatalogueUpdaterAsync();

            // Console.WriteLine("Steam background updater started.");

            // Test of Steam Search functionality.
            // List<SteamApp> results = await steamService.GetSteamGame("Portal");

            // Display the search results
            // Console.WriteLine("\n========== STEAM SEARCH RESULTS ==========");

            // Console.WriteLine("Search term: Portal");

            // Console.WriteLine("Results found: " + results.Count);

            // foreach(SteamApp app in results)
            // {
                // Console.WriteLine("App ID: " + app.AppId + " | Name: " + app.Name);
            // }

            // Console.WriteLine("==========================================\n");

            // END of Steam Service

        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // AppHost
            // 
            this.ClientSize = new System.Drawing.Size(284, 261);
            this.Name = "AppHost";
            this.Load += new System.EventHandler(this.AppHost_Load_1);
            this.ResumeLayout(false);

        }

        private async void AppHost_FormClosing(object sender, FormClosingEventArgs e)
        {
            if(allowClose)
            {
                return;
            }

            // Prevent the application from closing immediately.
            e.Cancel = true;

            // Stop the Steam background updater.
            if(steamService != null)
            {
                await steamService.StopBackgroundCatalogueUpdaterAsync();
            }

            // Allow the application to close now.
            allowClose = true;
            Close();
        }

        private void AppHost_Load_1(object sender, EventArgs e)
        {

        }
    }
}
