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
        public SteamApp steamApplication;
        public List<SteamApp> steamApps = new List<SteamApp>();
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


        }

        private async void AppHost_Load(object sender, EventArgs e)
        {
            string steamAPIkey = "FFD6CDF82914056731409CE473D539F4";

            SteamService steamService = new SteamService(steamAPIkey);

            steamApps = await steamService.GetAppListAsync();

            foreach(SteamApp app in steamApps)
            {
                steamApplication = app;
                await steamService.SaveAppDetailsAsync(app.AppId, app.Name);

                await Task.Delay(2000);
            }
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

        private void AppHost_Load_1(object sender, EventArgs e)
        {

        }
    }
}
