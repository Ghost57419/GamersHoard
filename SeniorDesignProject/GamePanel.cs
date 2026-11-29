using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeniorDesignProject
{
    public partial class gamePanel : UserControl
    {
        private GameData _game;

        public gamePanel()
        {
            InitializeComponent();
            ApplyTheme();
        }

        internal void SetGame(GameData game)
        {
            _game = game;

            // Make sure that text will not go outside of its frame
            title.AutoSize = false;
            title.AutoEllipsis = true;
            title.Width = 192;

            genre.AutoSize = false;
            genre.AutoEllipsis = true;
            genre.Width = 192;

            title.Text = game.Name;
            genre.Text = game.Store + " - " + game.Price.ToString("C");

            Image art = ImageLoader.TryLoad(game.CoverPath);
            if (art != null)
            {
                gameArt.Image = art;
            }
        }


        private void ApplyTheme()
        {
            // The back of the control
            this.BackColor = Theme.BgApp;

            // Card
            gameInstance.BackColor = Theme.BgSurface;
            gameInstance.BorderStyle = BorderStyle.None;

            // Cover art
            gameArt.BorderStyle = BorderStyle.None;
            gameArt.BackColor = Theme.BgSidebar;

            // Text
            title.BackColor = Color.Transparent;
            title.ForeColor = Theme.TextPrimary;
            genre.BackColor = Color.Transparent;
            genre.ForeColor = Theme.TextSecondary;

            // Button
            Theme.StyleButton(gameDetails, primary: true);

        }

        private void gameDetails01_Click(object sender, EventArgs e)
        {

            GameSearch game = new GameSearch();

            Form.ActiveForm.Controls.Clear();

            game.Dock = DockStyle.Fill;

            Form.ActiveForm.Controls.Add(game);

        }

        private void gameArt_Click(object sender, EventArgs e)
        {

        }
    }
}
