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
        public List<GameStopData> products = new List<GameStopData>();

        private DataIntegration dataIntegration;

        public DataIntegration SharedDataIntegration => dataIntegration;

        public DataRetrieval dataRetrieval;

        private Task retrievalTask;

        public AppHost()
        {
            Text = "Senior Design Project";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1300, 700);
            MinimumSize = new Size(500, 300);
            BackColor = Theme.BgApp;

            // Creating a shared DataIntegration instance.
            dataIntegration = new DataIntegration();

            // First screen shown. Navigation code swaps this out via FindForm().
            var home = new MainScreenPreset(dataIntegration);
            home.Dock = DockStyle.Fill;
            Controls.Add(home);
            Load += AppHost_Load;


        }

        private async void AppHost_Load(object sender, EventArgs e)
        {


            dataRetrieval = new DataRetrieval(dataIntegration);

            retrievalTask = dataRetrieval.DataRetrievalAsync();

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
