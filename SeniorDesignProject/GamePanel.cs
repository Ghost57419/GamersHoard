using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeniorDesignProject
{
    // Represents a game card on the main screen
    public partial class gamePanel : UserControl
    {
        private GameData _game;
        private Font _titleFont, _infoFont, _buttonFont;

        // Used for adding a game card to another library
        private Button _addButton;

        // Shows hovering text
        private ToolTip _tip = new ToolTip();

        // List of libraries shown after addbutton is clicked
        private ContextMenuStrip _libraryMenu;

        // Game added or removed
        public event EventHandler LibraryChanged;

        // Controls card scale
        private const float CardScale = 1.0f; // 1.0 normal, 10% increase per decimal point

        public gamePanel()
        {
            InitializeComponent();

            //Turns off auto-scaling which messes with proportions
            this.AutoScaleMode = AutoScaleMode.None;

            ApplyTheme();
            BuildAddButton();
            BuildLayout();

            // CardScale will fill the control

            float dpi = this.DeviceDpi / 96f;
            this.Size = new Size((int)(226 * dpi * CardScale), (int)(352 * dpi * CardScale));
            gameInstance.Dock = DockStyle.Fill;


            // Get rid of fonts when card is gone
            this.Disposed += (s, e) =>
            {
                if (_titleFont != null) _titleFont.Dispose();
                if (_infoFont != null) _infoFont.Dispose();
                if (_buttonFont != null) _buttonFont.Dispose();
            };
        }

        // Arrange card layout
        private void BuildLayout()
        {
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3, // Includes gaps
                RowCount = 5,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 4f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 92f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 4f));

            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 60f)); // Cover art
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 10f)); // title
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 8f)); // genre
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 15f)); // buttons
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 6f)); // bottom gap

            //cover art spans card width
            gameArt.Dock = DockStyle.Fill;
            gameArt.Margin = new Padding(0);
            gameArt.SizeMode = PictureBoxSizeMode.Zoom;
            grid.Controls.Add(gameArt, 0, 0);
            grid.SetColumnSpan(gameArt, 3);

            // text labels fill rows and fonts scale
            _titleFont = new Font("Segoe UI", 10f * CardScale, FontStyle.Bold);
            _infoFont = new Font("Segoe UI", 8f * CardScale, FontStyle.Regular);
            _buttonFont = new Font("Segoe UI", 9f * CardScale, FontStyle.Regular);

            // Properties for title
            title.AutoSize = false;
            title.AutoEllipsis = true;
            title.Dock = DockStyle.Fill;
            title.Margin = new Padding(0);
            title.TextAlign = ContentAlignment.BottomLeft;
            title.Font = _titleFont;
            grid.Controls.Add(title, 1, 1);

            // Properties for other details
            genre.AutoSize = false;
            genre.AutoEllipsis = true;
            genre.Dock = DockStyle.Fill;
            genre.Margin = new Padding(0);
            genre.TextAlign = ContentAlignment.TopLeft;
            genre.Font = _infoFont;
            grid.Controls.Add(genre, 1, 2);

            // Button row with details and add button
            TableLayoutPanel buttons = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0),
            };

            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 4f));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            gameDetails.Dock = DockStyle.Fill;
            gameDetails.Margin = new Padding(0);
            gameDetails.Font = _buttonFont;
            buttons.Controls.Add(gameDetails, 0, 0);

            _addButton.Dock = DockStyle.Fill;
            _addButton.Margin = new Padding(0);
            _addButton.Font = _buttonFont;
            buttons.Controls.Add(_addButton, 2, 0);

            grid.Controls.Add(buttons, 1, 3);

            gameInstance.Controls.Add(grid);
        }

        // Sets text and image for a certain game
        internal void SetGame(GameData game)
        {
            _game = game;

            title.Text = game.Name;
            genre.Text = game.Store + " - " + game.Price.ToString("C");

            genre.Text = game.Price > 0
                ? (string.IsNullOrEmpty(game.Store) ? "" : game.Store + " - ") + game.Price.ToString("C")
                : "No price listed";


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

        // Creates the "add to library" button
        private void BuildAddButton()
        {
            _addButton = new Button
            {
                Text = "+",
                //Location = new Point(gameDetails.Right + gap, gameDetails.Top),
                //Size = new Size(addWidth, gameDetails.Height)
            };

            Theme.StyleButton(_addButton, false);
            _addButton.FlatAppearance.BorderSize = 1;
            _addButton.FlatAppearance.BorderColor = Theme.Accent;

            _addButton.Click += AddButton_Click;

            _tip.SetToolTip(_addButton, "Add to library");

            // Clean menu and tootip when card is gone
            this.Disposed += (s, e) =>
            {
                if (_libraryMenu != null) _libraryMenu.Dispose();
                _tip.Dispose();
            };
        }

        // Builds new library menu so new ones appear
        private void AddButton_Click(object sender, EventArgs e)
        {
            if (_game == null) return;

            if (_libraryMenu != null) _libraryMenu.Dispose();
            _libraryMenu = new ContextMenuStrip();
            _libraryMenu.BackColor = Theme.BgSurface;
            _libraryMenu.ForeColor = Theme.TextPrimary;

            if (UiData.Libraries.Count == 0)
            {
                _libraryMenu.Items.Add(new ToolStripMenuItem("No Libraries yet") { Enabled = false });
            }

            foreach (LibraryData lib in UiData.Libraries)
            {
                bool alreadyIn = lib.Games.Contains(_game);

                ToolStripMenuItem item = new ToolStripMenuItem(
                    alreadyIn ? "Remove from " + lib.Name : "Add to " + lib.Name);
                item.Checked = alreadyIn; // Checkmark showing if already in library
                //item.Enabled = !alreadyIn;
                item.BackColor = Theme.BgSurface;
                item.ForeColor = alreadyIn ? Theme.TextMuted : Theme.TextPrimary;
                //item.Tag = lib;
                //item.Click += LibraryMenuItem_Click;
                item.Click += (s, ev) => ChangeMembership(lib, alreadyIn);
                _libraryMenu.Items.Add(item);
            }

            _libraryMenu.Show(_addButton, new Point(0, _addButton.Height));
        }

        private void ChangeMembership(LibraryData lib, bool remove)
        {
            string message;

            if (remove)
            {
                lib.Games.RemoveAll(gArt => gArt.Equals(_game));
                int index = lib.objectMon.databaseNames.IndexOf(lib.Name);
                lib.objectMon.databases[index].removeEntry(_game.Name);
                message = "Removed from " + lib.Name;
            }
            else
            {
                if (!lib.Games.Contains(_game))
                {
                    //lib.Games.Add(_game);
                    lib.addData(_game);
                }

                
                message = "Added to " + lib.Name;
            }

            _tip.Show(message, _addButton, 0, -_addButton.Height, 1500);

            this.BeginInvoke(new Action(() =>
            {
                if (LibraryChanged != null) LibraryChanged(this, EventArgs.Empty);
            }));
        }
                // Change this in one sec
                //private void LibraryMenuItem_Click(object sender, EventArgs e)
                //{
                //    ToolStripMenuItem item = (ToolStripMenuItem)sender;
                //    LibraryData lib = (LibraryData)item.Tag;

                //    string message;
                //    if (!lib.Games.Contains(_game))
                //    {
                //        lib.Games.Add(_game);
                //        message = "Removed from " + lib.Name;
                //    }
                //    else
                //    {
                //        lib.Games.Add(_game);
                //        message = "Added to " + lib.Name;
                //    }

                //    // confirmation pop up
                //    _tip.Show(message, _addButton, 0, -_addButton.Height, 1500);

                //    //redraw main screen to see updated library
                //    this.BeginInvoke(new Action(() =>
                //    {
                //        if (LibraryChanged != null)
                //        {
                //            LibraryChanged(this, EventArgs.Empty);
                //        }
                //    }));
                //}

        private void gameDetails01_Click(object sender, EventArgs e)
        {

            GameSearch view = new GameSearch();

            if (_game != null) view.LoadGame(_game);
            Navigation.Show(this, view);
        }

        private void gameArt_Click(object sender, EventArgs e)
        {
            gameDetails01_Click(sender, e);
        }
    }
}
