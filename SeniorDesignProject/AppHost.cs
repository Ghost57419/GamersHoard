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

            // Start of Steam Service. Keep partially running for base list of games. 

            //    string steamAPIkey = "FFD6CDF82914056731409CE473D539F4";
            //
            //    steamService = new SteamService(steamAPIkey);
            //     
            //    // Start the background updater.
            //    await steamService.StartBackgroundCatalogueUpdaterAsync();
            //
            //    Console.WriteLine("Steam background updater started.");

            // Test of Steam Search functionality.
            //    List<SteamApp> results = await steamService.GetSteamGame("Portal");
            //
            //     //Display the search results
            //    Console.WriteLine("\n========== STEAM SEARCH RESULTS ==========");
            //
            //    Console.WriteLine("Search term: Portal");
            //
            //    Console.WriteLine("Results found: " + results.Count);
            //
            //    foreach(SteamApp app in results)
            //    {
            //        Console.WriteLine("App ID: " + app.AppId + " | Name: " + app.Name);
            //    }
            //
            //    Console.WriteLine("==========================================\n");

            // END of Steam Service

            DataRetrieval dataRetrieval = new DataRetrieval();

            await dataRetrieval.DataRetrievalAsync();

            // Testing to see if there is a game with the matching name.
            List<SteamApp> results = await dataRetrieval.GetSteamGame("Portal");

            // End of Web-Scraper call.
            List<SteamApp> result = await dataRetrieval.GetSteamGame("ThisGameShouldNotExist12345");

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

        // This is here to detect if the application closes.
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
