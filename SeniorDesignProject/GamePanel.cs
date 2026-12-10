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
    // Card contains: cover art, title, store, price
    // Buttons: View details, add to library ("+")
    public partial class gamePanel : UserControl
    {
        private GameData _game; // Game whose info is displayed on card
        private Font _titleFont, _infoFont, _buttonFont; // Fonts for easy disposal when card is removed
        private Button _addButton; // Used for adding a game card to another library
        private ToolTip _tip = new ToolTip(); // Used for hovering text and button conformation
        private ContextMenuStrip _libraryMenu;  // List of libraries shown after add utton is clicked
        public event EventHandler LibraryChanged; // Used after changes made to library so screen can be refreshed
        private const float CardScale = 1.0f; // 1.0 normal, 10% increase per decimal point

        public gamePanel()
        {
            InitializeComponent();

            // Placeholder image applied in case image cannot be found later
            gameArt.Image = ImageLoader.Placeholder();

            this.AutoScaleMode = AutoScaleMode.None; // Disabled so proportions can be set below

            ApplyTheme();
            BuildAddButton();
            BuildLayout();

            // Determines card size on screen based on user device DPI
            float dpi = this.DeviceDpi / 96f;
            this.Size = new Size((int)(226 * dpi * CardScale), (int)(352 * dpi * CardScale));
            gameInstance.Dock = DockStyle.Fill; // Game panel will fill entire control

            // Get rid of fonts when card is removed
            this.Disposed += (s, e) =>
            {
                if (_titleFont != null) _titleFont.Dispose();
                if (_infoFont != null) _infoFont.Dispose();
                if (_buttonFont != null) _buttonFont.Dispose();
            };
        }

        // Arranges cards on menu using a row and column structure
        private void BuildLayout()
        {
            // Creates main grid
            // Columns: 3 (left gap, content, right gap)
            // Rows: 5 (game content on card)
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 5,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            // Determines column size by percentage
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 4f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 92f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 4f));

            // Determines row size by percentage
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 60f)); // Cover art
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 10f)); // title
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 8f)); // genre
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 15f)); // buttons
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 6f)); // bottom gap

            // Cover art spans card width
            gameArt.Dock = DockStyle.Fill;
            gameArt.Margin = new Padding(0);
            gameArt.SizeMode = PictureBoxSizeMode.Zoom;
            grid.Controls.Add(gameArt, 0, 0);
            grid.SetColumnSpan(gameArt, 3); // Cover all 3 columns

            // Text labels fill rows and fonts scale to card size
            _titleFont = new Font("Segoe UI", 10f * CardScale, FontStyle.Bold);
            _infoFont = new Font("Segoe UI", 8f * CardScale, FontStyle.Regular);
            _buttonFont = new Font("Segoe UI", 9f * CardScale, FontStyle.Regular);

            // Properties for title
            // Name will fill row. If name too long, "..." is added to prevent runoff
            title.AutoSize = false;
            title.AutoEllipsis = true;
            title.Dock = DockStyle.Fill;
            title.Margin = new Padding(0);
            title.TextAlign = ContentAlignment.BottomLeft;
            title.Font = _titleFont;
            grid.Controls.Add(title, 1, 1);

            // Properties for other details (store and price)
            genre.AutoSize = false;
            genre.AutoEllipsis = true;
            genre.Dock = DockStyle.Fill;
            genre.Margin = new Padding(0);
            genre.TextAlign = ContentAlignment.TopLeft;
            genre.Font = _infoFont;
            grid.Controls.Add(genre, 1, 2);

            // Button row with details and add button
            // Separate grid used so percentage can be split for buttons
            TableLayoutPanel buttons = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0),
            };

            // Details button, gap, Add button
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 4f));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Game details button
            gameDetails.Dock = DockStyle.Fill;
            gameDetails.Margin = new Padding(0);
            gameDetails.Font = _buttonFont;
            buttons.Controls.Add(gameDetails, 0, 0);

            // Add to library button
            _addButton.Dock = DockStyle.Fill;
            _addButton.Margin = new Padding(0);
            _addButton.Font = _buttonFont;
            buttons.Controls.Add(_addButton, 2, 0);

            // Grid added to main grid and then card
            grid.Controls.Add(buttons, 1, 3);
            gameInstance.Controls.Add(grid);
        }

        // Sets text and image for a certain game
        // Called for each card created
        internal async Task SetGameAsync(GameData game)
        {
            _game = game;

            title.Text = game.Name;

            genre.Text = game.isFree
                ? "Free to play"
                : game.Price > 0
                    ? (string.IsNullOrEmpty(game.Store) ? "" : game.Store + " - ")
                    + game.Price.ToString("C")
                    : "No Price Listed";

            // Hide image while loading
            gameArt.Visible = false;

            Image art = await Task.Run(() =>
                ImageLoader.TryLoad(game.CoverPath));

            if (IsDisposed || Disposing)
            {
                art?.Dispose();
                return;
            }

            // Only use placeholder if no image was found
            if (art == null)
                art = ImageLoader.Placeholder();

            Image oldImage = gameArt.Image;

            gameArt.Image = art;

            // Show image after loading
            gameArt.Visible = true;

            if (oldImage != null &&
                oldImage != ImageLoader.Placeholder())
            {
                oldImage.Dispose();
            }
        }

        // Colors defined in Theme class are applied to game panel
        private void ApplyTheme()
        {
            // The back of the control
            this.BackColor = Theme.BgApp;

            // Game Card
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

            // View Details button highlighted blue
            Theme.StyleButton(gameDetails, primary: true);
        }

        // Creates and styles the "add to library" button
        private void BuildAddButton()
        {
            _addButton = new Button
            {
                Text = "+"
            };

            // Same button style but with blue border
            Theme.StyleButton(_addButton, false);
            _addButton.FlatAppearance.BorderSize = 1;
            _addButton.FlatAppearance.BorderColor = Theme.Accent;

            _addButton.Click += AddButton_Click;

            // Hover text explaining what "+" button does
            _tip.SetToolTip(_addButton, "Add to a library");

            // Clean menu and tootip when card is removed
            this.Disposed += (s, e) =>
            {
                if (_libraryMenu != null) _libraryMenu.Dispose();
                _tip.Dispose();
            };
        }

        // Builds new library menu so new libraries appear
        // Used when "+" button is clicked
        private void AddButton_Click(object sender, EventArgs e)
        {
            // If no game card, cannot add to a library
            if (_game == null) return;

            // Make a new library menu and discard old one
            if (_libraryMenu != null) _libraryMenu.Dispose();
            _libraryMenu = new ContextMenuStrip();
            _libraryMenu.BackColor = Theme.BgSurface;
            _libraryMenu.ForeColor = Theme.TextPrimary;

            // Show message if no libraries exist
            if (UiData.Libraries.Count == 0)
            {
                _libraryMenu.Items.Add(new ToolStripMenuItem("No Libraries Yet") { Enabled = false });
            }

            // Show a menu item for each library
            foreach (LibraryData lib in UiData.Libraries)
            {
                // Compare games by name and store to determine if alreadu in library
                bool alreadyIn = lib.Games.Contains(_game);

                ToolStripMenuItem item = new ToolStripMenuItem(
                    alreadyIn ? "Remove from " + lib.Name : "Add to " + lib.Name);
                item.Checked = alreadyIn; // Checkmark showing if already in library

                // Apply theme colors
                item.BackColor = Theme.BgSurface;
                item.ForeColor = alreadyIn ? Theme.TextMuted : Theme.TextPrimary;

                // Perform action chosen by user.
                // Add or remove games from a chosen libray
                item.Click += (s, ev) => ChangeMembership(lib, alreadyIn);
                _libraryMenu.Items.Add(item);
            }

            // Determines where library menu is placed 
            _libraryMenu.Show(_addButton, new Point(0, _addButton.Height));
        }

        // Adds a chosen game card to a library chosen by the user
        private void ChangeMembership(LibraryData lib, bool remove)
        {
            string message;

            if (remove)
            {
                // Remove the chosen game from the games listed in the chosen library 
                lib.Games.RemoveAll(g => g.Equals(_game));

                // Delete the game from the library database file
                int index = lib.objectMon.databaseNames.IndexOf(lib.Name);
                lib.objectMon.databases[index].removeEntry(_game.Name);
                message = "Removed from " + lib.Name;
            }
            else
            {
                // Check if game already in library
                if (!lib.Games.Contains(_game))
                {
                    // Add game to the library list and save to database file
                    lib.addData(_game);
                }

                message = "Added to " + lib.Name;
            }

            // tooltip shown above button after action has finished
            // (shows "added to <library>" or "removed from <library>"
            _tip.Show(message, _addButton, 0, -_addButton.Height, 1500);

            // Redraw main screen after click is finshed by user
            //this.BeginInvoke(new Action(() =>
            //{
            //    if (LibraryChanged != null) LibraryChanged(this, EventArgs.Empty);
            //}));
        }

        // View details button functionality
        // Opens the chosen game's details page
        private void gameDetails01_Click(object sender, EventArgs e)
        {
            GameSearch view = new GameSearch();

            // Fill game details page with all game info
            if (_game != null) view.LoadGame(_game);

            // Change from current screen to details page
            Navigation.Show(this, view);
        }

        // Clicking cover art has same functionality as "view details" button
        private void gameArt_Click(object sender, EventArgs e)
        {
            gameDetails01_Click(sender, e);
        }
    }
}
