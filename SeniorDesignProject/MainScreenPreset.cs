using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace SeniorDesignProject
{
    // The main screen consists of the following:
    // Left sidebar with library lists and game cards located on the right

    public partial class MainScreenPreset : UserControl
    {
        // Following are used for prograss bar styling
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int PBM_SETBKCOLOR = 0x2001; // track color
        private const int PBM_SETBARCOLOR = 0x0409; // moving bar color

        // Size to be used for inital layout
        private const float BaseW = 1600f;
        private const float BaseH = 865f;

        // Fraction of the total screen width the sidebar will take up
        private const float SidebarFraction = 0.215f;
        private const int CollapsedSidebarWidth = 64;

        // Put text in search boxes as placeholder
        private const string NavPlaceholder = "Search Libraries:";
        private const string RecPlaceholder = "Search For Games:";

        // Fonts kept here and applied when screen resized
        private Font _buttonFont, _inputFont, _arrowFont;

        // Grids created in ApplyLayout
        private TableLayoutPanel _sidebar, _topBar;

        // Panel which game cards are added to to support wrapping and scrolling
        private FlowLayoutPanel _gameFlow;

        // Keeps track of sidebar status (collapsed or not collapsed)
        private bool _sidebarCollapsed;

        // Library that is currently open
        private string _activeLibrary;

        // Advanced search settings apply
        private GameFilter _filter;

        // List of games to be loaded for the current view
        private List<GameData> _games = new List<GameData>();

        //private monitor monitorObject = new monitor();

        // Window which holds the main screen
        private AppHost host;

        // Shared intance of the data integration.
        private DataIntegration dataIntegration;

        // Used for reading game data stored in JSON
        private JSONReader jsonReader;

        private bool enterPressed = false;

        // Defualt constructor for the Visual Studio designer 
        public MainScreenPreset(DataIntegration dataIntegration)
        {
            // Stuff needed to integrate shared data.
            this.dataIntegration = dataIntegration ?? throw new ArgumentNullException(nameof(dataIntegration));
            jsonReader = new JSONReader(this.dataIntegration);

            // Create controls from designer file
            InitializeComponent();

            ApplyLayout();
            ApplyTheme();
            WireEvents();
            ScaleUi();

            // Re-scales based on control size
            this.Resize += (s, e) => ScaleUi();
            this.Disposed += (s, e) =>
            {
                if (_buttonFont != null) _buttonFont.Dispose();
                if (_inputFont != null) _inputFont.Dispose();
                if (_arrowFont != null) _arrowFont.Dispose();
            };

            // Fill sidebar with libraries and show each game
            RefreshLibraries();
            LoadGames(null);

        //    host = (AppHost)FindForm();
            
        }

        // Rearrange controls from designer to a grid based structure
        private void ApplyLayout()
        {
            // User can't drag divider between sidebar and games listed
            splitContainer1.IsSplitterFixed = true;

            // Sidebar grid layout: 1 column (sidebar)
            // 5 rows (search, libraries, home button, add lib button, advanced search  
            var sidebar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(12),
                BackColor = Color.Transparent
            };

            sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f)); // Whole sidebar
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 9f)); // search
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 55f)); // libraries
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 12f)); // Home butoon
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 12f)); // Advanced search button
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 12f)); // New lib button

            // Sidebar top row (search box and < button)
            var topBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                BackColor = Color.Transparent
            };

            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 78f));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
            topBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // search box will stretch across cell
            serNav.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            serNav.Margin = new Padding(0, 0, 8, 0);

            // < button will fill its cell
            button1.Dock = DockStyle.Fill;
            button1.Margin = new Padding(0, 4, 0, 4);

            topBar.Controls.Add(serNav, 0, 0);
            topBar.Controls.Add(button1, 1, 0);
            sidebar.Controls.Add(topBar, 0, 0);

            // Row 1: Library list fills its cell
            databaseContainer.Dock = DockStyle.Fill;
            databaseContainer.Margin = new Padding(0, 8, 0, 8);
            databaseContainer.AutoScroll = true;
            sidebar.Controls.Add(databaseContainer, 0, 1);

            // Rows 2-4: three buttons
            Button[] stacked = { btnHome, btnAdvSer, btnNewLib };
            for (int i = 0; i < stacked.Length; i++)
            {
                stacked[i].Dock = DockStyle.Fill;
                stacked[i].Margin = new Padding(0, 4, 0, 4);
                sidebar.Controls.Add(stacked[i], 0, 2 + i);
            }

            splitContainer1.Panel1.Controls.Add(sidebar);

            // -- Content (Panel2): search bar, game cards
            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16),
                BackColor = Color.Transparent
            };

            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 9f)); // search bar
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 12f * DeviceDpi / 96f)); // Loading bar
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 91f)); // game cards

            serRec.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            serRec.Margin = new Padding(0, 0, 0, 2);
            content.Controls.Add(serRec, 0, 0);

            // Loading bar gets row right under search bar
            progressBar1.Dock = DockStyle.Fill;
            progressBar1.Margin = new Padding(0);
            progressBar1.Style = ProgressBarStyle.Marquee;
            progressBar1.MarqueeAnimationSpeed = 30;
            progressBar1.Visible = false;
            content.Controls.Add(progressBar1, 0, 1);

            // Game cards layout with wrapping
            GameDisplayPnl.Dock = DockStyle.Fill;
            GameDisplayPnl.Margin = new Padding(0, 8, 0, 0);

            // Cards added to this panel
            // Game cards "flow" fleft to right and wrap at edge of screen
            var gameFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            GameDisplayPnl.Controls.Add(gameFlow);
            content.Controls.Add(GameDisplayPnl, 0, 2);

            splitContainer1.Panel2.Controls.Add(content);

            // Saved into fiels to be used b other methods
            _sidebar = sidebar;
            _topBar = topBar;
            _gameFlow = gameFlow;

            // Show placeholder text in both search boxes
            serNav.Text = NavPlaceholder;
            serRec.Text = RecPlaceholder;
        }

        // Applies the theme colors from theme class
        private void ApplyTheme()
        {
            this.BackColor = Theme.BgApp;
            this.ForeColor = Theme.TextPrimary;

            // Sidebar (Panel1) 
            splitContainer1.BackColor = Theme.BgApp;
            splitContainer1.BorderStyle = BorderStyle.None;
            splitContainer1.Panel1.BackColor = Theme.BgSidebar;
            splitContainer1.Panel2.BackColor = Theme.BgApp;

            // Panels
            databaseContainer.BackColor = Theme.BgSurface;
            databaseContainer.BorderStyle = BorderStyle.None;
            GameDisplayPnl.BackColor = Theme.BgApp;

            // Buttons
            Theme.StyleButton(btnNewLib, primary: true);
            Theme.StyleButton(btnHome, primary: false);
            Theme.StyleButton(btnAdvSer, primary: false);
            Theme.StyleButton(button1, primary: false);

            // Search boxes
            Theme.StyleTextBox(serNav);
            Theme.StyleTextBox(serRec);

            // Re-applies style whenever Windows creates (or re-creates) the bar's handle
            progressBar1.HandleCreated += (s, e) => ApplyBarTheme();
            if (progressBar1.IsHandleCreated) ApplyBarTheme();

        }

        // Switches bar to classic style and then changes colors
        private void ApplyBarTheme()
        {
            SetWindowTheme(progressBar1.Handle, "", "");

            SendMessage(progressBar1.Handle, PBM_SETBKCOLOR, IntPtr.Zero,
                (IntPtr)ColorTranslator.ToWin32(Theme.BgSurface));
            SendMessage(progressBar1.Handle, PBM_SETBARCOLOR, IntPtr.Zero,
                (IntPtr)ColorTranslator.ToWin32(Theme.Accent));
        }

        // Set sidebar width and all font sizes based on screen size
        private void ScaleUi()
        {
            // Avoids scaling for absurdly small sizes
            if (Width < 100 || Height < 100) return;

            // Scale factor
            float scale = Math.Min(Width / BaseW, Height / BaseH);
            scale = Math.Max(0.6f, Math.Min(scale, 1.8f));

            // Sidebar stuff

            int sidebar = _sidebarCollapsed ? CollapsedSidebarWidth : (int)(splitContainer1.Width * SidebarFraction);

            int max = splitContainer1.Width - splitContainer1.Panel2MinSize;
            splitContainer1.SplitterDistance = Math.Max(splitContainer1.Panel1MinSize, Math.Min(sidebar, max));

            // Base font sizes
            SetFont(ref _buttonFont, 12f * scale, FontStyle.Regular, btnHome, btnAdvSer, btnNewLib);
            SetFont(ref _inputFont, 12f * scale, FontStyle.Regular, serNav, serRec);
            SetFont(ref _arrowFont, 12f * scale, FontStyle.Bold, button1);
        }

        // Connects button events not already handled by designer
        private void WireEvents()
        {
            // "<" button collapses/expands sidebar
            button1.Click += (s, e) => ToggleSidebar();

            // Advanced search button opens window for filtered search
            btnAdvSer.Click += btnAdvSer_Click;

            // Typing in search box re-filters libraries listed
            SetupPlaceholder(serNav, NavPlaceholder, RefreshLibraries);

            // Gmae search box behavior
            SetupPlaceholder(serRec, RecPlaceholder, () => { });

            // Only search when Enter key is pressed
            serRec.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && enterPressed == false)
                {
                    enterPressed = true;
                    e.SuppressKeyPress = true;

                    // Disable user interaction while searching.
                    serRec.Enabled = false;
                    serNav.Enabled = false;
                    databaseContainer.Enabled = false;
                    btnHome.Enabled = false;
                    btnAdvSer.Enabled = false;
                    btnNewLib.Enabled = false;

                    progressBar1.Visible = true;
                    ClearDisplayedGames();

                    string search = SearchText(serRec, RecPlaceholder);

                    // Fillter games already loaded
                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        try
                        {
                            //progressBar1.Visible = true;
                            // Retrieve the AppHost.
                            host = FindForm() as AppHost;

                            if(host == null)
                            {
                                Console.WriteLine("Could not find AppHost!");
                                return;
                            }

                            // Search Steam and download missing game details
                            await host.dataRetrieval.GetSteamGame(search);

                            // Search RAWG and save the detailed game JSON files.
                            await RawgFindGame(search);

                            // Integrate the available source files.
                            await dataIntegration.UpdateGameDataAsync();

                            // Retrieve the permanent GameIDs mathcing the search.
                            List<int> gameIDs = await dataIntegration.SearchCatalog(search, 20);
                            GameDisplayPnl.Visible = false;
                            progressBar1.Visible = true;
                            // Read each integrated game using its permanent GameID
                            foreach (int gameID in gameIDs)
                            {
                                // Refresh the displayed games.
                                //GameDisplayPnl.Visible = false;
                                //progressBar1.Visible = true;

                                GameInstance gameObject = jsonReader.GetGame(gameID);

                                // Skip games that could not be loaded
                                if(gameObject == null)
                                {
                                    continue;
                                }

                                // Convert the GameInstance into GameData for the UI.
                                GameData temp = new GameData
                                {
                                    Name = gameObject.Name,
                                    Store = gameObject.BestStore,
                                    Price = gameObject.CurrentPrice,
                                    Description = gameObject.Description,
                                    CoverPath = gameObject.Image
                                };

                                temp.isFree = jsonReader.IsFree(gameID);

                                // Screeenshot address for game details page
                                //if (!string.IsNullOrWhiteSpace(gameObject.Screenshot))
                                //    temp.ScreenshotPaths.Add(gameObject.Screenshot);
                                temp.SetScreenshots(gameObject.Screenshot);

                                // Check to see if the game is already in UI catalog
                                GameData existingGame = UiData.Catalog.FirstOrDefault(
                                    game => string.Equals(
                                        game.Name, 
                                        temp.Name, 
                                        StringComparison.OrdinalIgnoreCase
                                        )
                                    );
                                // Add a new game or update the existing entry
                                if(existingGame == null)
                                {
                                    UiData.Catalog.Add(temp);
                                }
                                else
                                {
                                    existingGame.Store = temp.Store;
                                    existingGame.Price = temp.Price;
                                    existingGame.Description = temp.Description;
                                    existingGame.CoverPath = temp.CoverPath;
                                    existingGame.ScreenshotPaths = temp.ScreenshotPaths;
                                    existingGame.isFree = temp.isFree;
                                }
                            }



                            // Load and render the game cards.
                            await LoadGames(_activeLibrary);

                            // Display the completed game cards.
                            //GameDisplayPnl.Visible = true;
                            //GameDisplayPnl.Refresh();

                        }
                        catch(Exception ex)
                        {
                            //progressBar1.Visible = false;
                            Console.WriteLine("Game search error: " + ex.Message);
                        }
                        finally
                        {
                            // Re-enable user interaction.
                            serRec.Enabled = true;
                            serNav.Enabled = true;
                            databaseContainer.Enabled = true;
                            btnHome.Enabled = true;
                            btnAdvSer.Enabled = true;
                            btnNewLib.Enabled = true;

                            GameDisplayPnl.Visible = true;
                            progressBar1.Visible = false;

                            enterPressed = false;
                        }
                    }
                }
            };
        }

        // Text box will show placeholder text when not searched in yet
        private void SetupPlaceholder(TextBox box, string placeholder, Action onChange)
        {
            // Clicking in box removes placeholder so user can type
            box.Enter += (s, e) =>
            {
                if (box.Text == placeholder)
                {
                    box.Text = "";
                    box.ForeColor = Theme.TextPrimary;
                }
            };

            // Placeholder returned when box left empty
            box.Leave += (s, e) =>
            {
                if (box.Text.Length == 0)
                {
                    box.Text = placeholder;
                    box.ForeColor = Theme.TextSecondary;
                }
            };

            box.TextChanged += (s, e) =>
            {
                if (box.Text != placeholder)
                    onChange();
            };
        }

        // Searches RAWG databse and saves detailed JSON file for results
        private async Task<List<RawGame>> RawgFindGame(string gameName)
        {
            // Create a list to hold the RAWG search results.
            List<RawGame> games = new List<RawGame>();

            // Check whether the search input is empty.
            if (string.IsNullOrWhiteSpace(gameName))
            {
                return games;
            }

            // RAWG API key here.
            string rawgAPIkey = "f3fe4b846f884541acd648c4ec5c5724";
            // 

            // Create the RAWG service.
            RawgService rawgService = new RawgService(rawgAPIkey);

            try
            {
                // Search RAWG using the requested game name.
                games = await rawgService.SearchGamesAsync(gameName);

                // Check whether any games were returned.
                if (games.Count == 0)
                {
                    Console.WriteLine("No RAWG games were found.");
                    return games;
                }

                // Retrieve and save the detailed JSON for each search result.
                foreach (RawGame game in games)
                {
                    Console.WriteLine("RAWG ID: " + game.ID);
                    Console.WriteLine("Game Name: " + game.Name);
                    Console.WriteLine("Release Date: " + game.Released);
                    Console.WriteLine("Rating: " + game.Rating);
                    Console.WriteLine("-----------------------------");

                    try
                    {
                        // Save the complete RAWG JSON using its RAWG ID.
                        await rawgService.SaveGameDetailsAsync(game.ID);

                        Console.WriteLine(
                            "Saved RAWG JSON for: " + game.Name
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(
                            "Unable to save RAWG game " +
                            game.Name + ": " + ex.Message
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("RAWG API Error: " + ex.Message);
            }

            return games;
        }

        // Retruns the user text entered in search box
        private static string SearchText(TextBox box, string placeholder)
        {
            return box.Text == placeholder ? "" : box.Text.Trim();
        }

        // Search bar returns to placeholder text if nothing entered
        private static void ResetSearchBox(TextBox box, string placeholder)
        {
            box.Text = placeholder;
            box.ForeColor = Theme.TextSecondary;
        }

        // Make sidebar collapse and grow
        private void ToggleSidebar()
        {
            _sidebarCollapsed = !_sidebarCollapsed;
            bool show = !_sidebarCollapsed;

            // Hide all sidebar elements except < button
            serNav.Visible = show;
            databaseContainer.Visible = show;
            btnHome.Visible = show;
            btnAdvSer.Visible = show;
            btnNewLib.Visible = show;

            // Search column reduced to 0% and button takes width of sidebar
            _topBar.ColumnStyles[0].Width = show ? 78f : 0f;
            _topBar.ColumnStyles[1].Width = show ? 22f : 100f;

            // < = collapse
            // > = expand
            button1.Text = show ? "<" : ">";

            // Apply changes made to sidebar width
            ScaleUi();
        }

        // Advanced search button functionality
        private async void btnAdvSer_Click(object sender, EventArgs e)
        {
            using (AdvancedSearchForm dialog = new AdvancedSearchForm(_filter))
            {
                // Closing window doesnt change anything
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }

                // new filter from advanced search is saved and games on screen updated
                _filter = dialog.Filter;
                UpdateAdvancedButton();
                await RenderGamesAsync();
            }
        }

        // Shows that advanced search is applied by changind appearance of adv search button
        private void UpdateAdvancedButton()
        {
            btnAdvSer.Text = _filter == null ? "Advanced Search" : "Advanced Search \u2022";
        }

        // Creates a font and disposes the previous one
        private static void SetFont(ref Font cache, float size, FontStyle style, params Control[] targets)
        {
            Font old = cache;
            cache = new Font("Segoe UI", size, style, GraphicsUnit.Point);
            foreach (Control c in targets) c.Font = cache;
            if (old != null) old.Dispose();
        }

        // New library button is clicked
        private async void button2_Click(object sender, EventArgs e) 
        {
            // Show window for user to type a name
            string name = Dialogs.Prompt(FindForm(), "New Library", "Library name:");

            if (name == null)
            {
                return;
            }

            name = name.Trim();
            
            // Reject names if left blank
            if (name.Length == 0)
            {
                MessageBox.Show(FindForm(), "Enter a library name.",
                    "New Library",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Reject names already used (case insensitive)
            if (UiData.Find(name) != null)
            {
                MessageBox.Show(FindForm(), "A library named \"" +
                    name + "\" already exists.",
                    "New Library", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Creates the library
            UiData.AddLibrary(name);

            // Make sure new entry isnt hidden
            ResetSearchBox(serNav, NavPlaceholder);

            _activeLibrary = name;
            //DatabaseTool db = monitorObject.getOrCreateDatabase(name);
            //monitorObject.addDatabase(db, name);

            RefreshLibraries();
            await LoadGames(name);
            //DatabaseTool db = new DatabaseTool("games");
        }

        // A library in the sidebar is clicked by user
        private async void Library_Selected(object sender, EventArgs e)
        {
            databaseInstance clicked = (databaseInstance)sender;
            ResetSearchBox(serNav, NavPlaceholder);

            if(_activeLibrary == clicked.DatabaseName)
            {
                return;
            }

            _activeLibrary = clicked.DatabaseName;

            foreach (databaseInstance entry in
                databaseContainer.Controls.OfType<databaseInstance>())
            {
                entry.IsActive = entry == clicked;
            }

            await LoadGames(_activeLibrary);

        }

        // Refresh library list in sidebar after filtered search
        private void RefreshLibraries()
        {
            string search = SearchText(serNav, NavPlaceholder);

            // List of libraries containing text searched
            List<string> names = UiData.Libraries
                .Select(l => l.Name)
                .Where(n => n.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();

            // Pause drawing of libraries while making new list so it doesnt flicker
            databaseContainer.SuspendLayout();
            //progressBar1.ResumeLayout();

            // Get rid of old entires bu disposing them
            foreach (Control c in databaseContainer.Controls.Cast<Control>().ToList())
            {
                databaseContainer.Controls.Remove(c);
                c.Dispose();
            }

            // Add libraries in current list
            for (int i = names.Count - 1; i >= 0; i--)
            {
                databaseInstance entry = new databaseInstance();
                entry.DatabaseName = names[i];
                entry.Dock = DockStyle.Top;
                entry.IsActive = names[i] == _activeLibrary; // Highlight open library
                entry.Selected += Library_Selected;
                entry.DeleteLib += Library_DeleteLib;
                databaseContainer.Controls.Add(entry);
            }

            databaseContainer.ResumeLayout();
        }

        // Functionality for remove button on each library entry
        private void Library_DeleteLib(object sender, EventArgs e)
        {
            string name = ((databaseInstance)sender).DatabaseName;

            DialogResult answer = MessageBox.Show(FindForm(),
                "Delete library \"" + name + "\"? (Cannot be undone)",
                "Delete Library?", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (answer != DialogResult.Yes) return;

            // Rebuild entry after click is finished
            this.BeginInvoke(new Action(() =>
            {
                UiData.RemoveLibrary(name);

                // Go back to home if library currently open
                if (string.Equals(_activeLibrary, name, StringComparison.OrdinalIgnoreCase))
                    _activeLibrary = null;

                RefreshLibraries();
                LoadGames(_activeLibrary);
            }));
        }

        // Load games for current view
        private async Task LoadGames(string library)
        {
            progressBar1.Visible = true;
            progressBar1.BringToFront();

            serRec.Enabled = false;
            serNav.Enabled = false;
            databaseContainer.Enabled = false;
            btnHome.Enabled = false;
            btnAdvSer.Enabled = false;
            btnNewLib.Enabled = false;

            progressBar1.Visible = true;

            try
            {
                // Give the progress bar time to start animating.
                await Task.Delay(50);

                if (library == null)
                {
                    _games = UiData.AllGames();
                }
                else
                {
                    LibraryData lib = UiData.Find(library);

                    _games = lib != null
                        ? lib.Games.ToList()
                        : new List<GameData>();
                }

                // Show the panel so cards can appear as they are created.
                GameDisplayPnl.Visible = true;

                await RenderGamesAsync();
            }
            finally
            {
                serRec.Enabled = true;
                serNav.Enabled = true;
                databaseContainer.Enabled = true;
                btnHome.Enabled = true;
                btnAdvSer.Enabled = true;
                btnNewLib.Enabled = true;

                GameDisplayPnl.Visible = true;
                progressBar1.Visible = false;

                enterPressed = false;
            }


        }

        // Applies search box and filter 
        // Rebuild game cards from loaded games
        private async Task RenderGamesAsync()
        {

            try
            {
                string search = SearchText(serRec, RecPlaceholder);

                List<GameData> shown = _games
                    .Where(g => search.Length == 0 ||
                        (g.Name != null && g.Name.IndexOf(
                            search, StringComparison.OrdinalIgnoreCase) >= 0))
                    .Where(g => _filter == null || _filter.Matches(g))
                    .ToList();

                // Remove old cards.
                foreach (Control c in _gameFlow.Controls.Cast<Control>().ToList())
                {
                    _gameFlow.Controls.Remove(c);
                    c.Dispose();
                }

                await Task.Yield();

                int count = 0;

                foreach (GameData game in shown)
                {
                    gamePanel card = new gamePanel();

                    card.LibraryChanged += async (s, e) =>
                        await LoadGames(_activeLibrary);

                    card.Margin = new Padding(6);

                    // Add the card immediately.
                    await card.SetGameAsync(game);

                    // Only display it after everything is ready
                    _gameFlow.Controls.Add(card);

                    count++;

                    if (count % 5 == 0)
                        await Task.Yield();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Render error: " + ex);
            }
            finally
            {
                GameDisplayPnl.Visible = true;
                GameDisplayPnl.Refresh();
            }

        }

        private void progressBar1_Click(object sender, EventArgs e)
        {

        }

        // Clear games currently displayed
        private void ClearDisplayedGames()
        {
            _gameFlow.SuspendLayout();

            foreach (Control c in _gameFlow.Controls.Cast<Control>().ToList())
            {
                _gameFlow.Controls.Remove(c);
                c.Dispose();
            }

            _gameFlow.ResumeLayout();
        }

        // Clear all search filters and show all ganes
        private async void btnHome_Click(object sender, EventArgs e) 
        {
            if(_activeLibrary == null)
            {
                return;
            }
            _activeLibrary = null;
            _filter = null;

            ResetSearchBox(serNav, NavPlaceholder);
            ResetSearchBox(serRec, RecPlaceholder);
            btnHome.Focus();

            UpdateAdvancedButton();
            RefreshLibraries();
            await LoadGames(null);
        }

        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e) { }
    }
}
