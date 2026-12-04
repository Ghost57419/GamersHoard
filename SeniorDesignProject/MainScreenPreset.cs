using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Drawing.Text;
namespace SeniorDesignProject
{

    public partial class MainScreenPreset : UserControl
    {
        private const float BaseW = 1600f;
        private const float BaseH = 865f;

        // Fraction of the total screen width the sidebar will take up
        private const float SidebarFraction = 0.215f;
        private const int CollapsedSidebarWidth = 64;

        // Put text in search boxes as placeholder
        private const string NavPlaceholder = "Search:";
        private const string RecPlaceholder = "Search Recommendations:";

        private Font _buttonFont, _inputFont, _arrowFont;

        private TableLayoutPanel _sidebar, _topBar;
        private FlowLayoutPanel _gameFlow;
        private bool _sidebarCollapsed;

        private string _activeLibrary;
        private GameFilter _filter;
        private List<GameData> _games = new List<GameData>();

        private monitor monitorObject = new monitor();
        private AppHost host;

        // Shared intance of the data integration.
        private DataIntegration dataIntegration;
        private JSONReader jsonReader;

        // used for online searching
        private bool _searching;

        // Defualt constructor for the Visual Studio designer 
        public MainScreenPreset(DataIntegration dataIntegration)
        {
            // Stuff needed to integrate shared data.
            this.dataIntegration = dataIntegration ?? throw new ArgumentNullException(nameof(dataIntegration));
            jsonReader = new JSONReader(this.dataIntegration);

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

            RefreshLibraries();
            LoadGames(null);

        //    host = (AppHost)FindForm();
            
        }

        private void ApplyLayout()
        {
            splitContainer1.IsSplitterFixed = true;

            var sidebar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(12),
                BackColor = Color.Transparent
            };

            sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 9f));
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 12f));
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 12f));
            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 12f));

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

            serNav.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            serNav.Margin = new Padding(0, 0, 8, 0);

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
                RowCount = 2,
                Padding = new Padding(16),
                BackColor = Color.Transparent
            };

            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 9f)); // search bar
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 91f)); // game cards\

            serRec.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            serRec.Margin = new Padding(0);
            content.Controls.Add(serRec, 0, 0);

            // Game cards layout with wrapping
            GameDisplayPnl.Dock = DockStyle.Fill;
            GameDisplayPnl.Margin = new Padding(0, 8, 0, 0);

            var gameFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            GameDisplayPnl.Controls.Add(gameFlow);
            content.Controls.Add(GameDisplayPnl, 0, 1);

            splitContainer1.Panel2.Controls.Add(content);

            _sidebar = sidebar;
            _topBar = topBar;
            _gameFlow = gameFlow;

            serNav.Text = NavPlaceholder;
            serRec.Text = RecPlaceholder;

            //// scroll when too many games
            //GameDisplayPnl.Dock = DockStyle.Fill;
            //GameDisplayPnl.Margin = new Padding(0, 8, 0, 0);
            //GameDisplayPnl.AutoScroll = true;
            //content.Controls.Add(GameDisplayPnl, 0, 1);

            //splitContainer1.Panel2.Controls.Add(content);

            // Debugging stuff to see if changes have been applied
            //sidebar.BackColor = Color.Magenta;
            //topBar.BackColor = Color.Cyan;
            //content.BackColor = Color.Yellow;
        }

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
        }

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

        private void WireEvents()
        {
            button1.Click += (s, e) => ToggleSidebar();
            btnAdvSer.Click += btnAdvSer_Click;

            SetupPlaceholder(serNav, NavPlaceholder, RefreshLibraries);

            // Keep placeholder functionality
            SetupPlaceholder(serRec, RecPlaceholder, () => { });

            // Only search online when Enter is pressed
            serRec.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) return;
                e.SuppressKeyPress = true;

                string search = SearchText(serRec, RecPlaceholder);

                // filter out already loaded games from short searches
                if (search.Length < 3)
                {
                    RenderGames(); 
                    return;
                }

                await SearchOnlineAsync(search);

                //{
                //    e.SuppressKeyPress = true;

                //    string search = SearchText(serRec, RecPlaceholder);

                //    if (!string.IsNullOrWhiteSpace(search))
                //    {
                //        try
                //        {
                //            // Retrieve the AppHost.
                //            host = FindForm() as AppHost;

                //            if(host == null)
                //            {
                //                Console.WriteLine("Could not find AppHost!");
                //                return;
                //            }

                //            // Search Steam and download missing game details
                //            await host.dataRetrieval.GetSteamGame(search);

                //            // Search RAWG and save the detailed game JSON files.
                //            await RawgFindGame(search);

                //            // Integrate the available source files.
                //            await dataIntegration.UpdateGameDataAsync();

                //            // Retrieve the permanent GameIDs mathcing the search.
                //            List<int> gameIDs = dataIntegration.SearchCatalog(search);

                //            // Read each integrated game using its permanent GameID
                //            foreach(int gameID in gameIDs)
                //            {
                //                GameInstance gameObject = jsonReader.GetGame(gameID);

                //                // Skip games that could not be loaded
                //                if(gameObject == null)
                //                {
                //                    continue;
                //                }

                //                // Convert the GameInstance into GameData for the UI.
                //                GameData temp = new GameData
                //                {
                //                    Name = gameObject.Name,
                //                    Store = gameObject.BestStore,
                //                    Price = gameObject.CurrentPrice,
                //                    Description = gameObject.Description,
                //                    CoverPath = gameObject.Image
                //                };

                //                // Check to see if the game is already in UI catalog
                //                GameData existingGame = UiData.Catalog.FirstOrDefault(
                //                    game => string.Equals(
                //                        game.Name, 
                //                        temp.Name, 
                //                        StringComparison.OrdinalIgnoreCase
                //                        )
                //                    );
                //                // Add a new game or update the existing entry
                //                if(existingGame == null)
                //                {
                //                    UiData.Catalog.Add(temp);
                //                }
                //                else
                //                {
                //                    existingGame.Store = temp.Store;
                //                    existingGame.Price = temp.Price;
                //                    existingGame.Description = temp.Description;
                //                    existingGame.CoverPath = temp.CoverPath;
                //                }
                //            }

                //            // Refresh the displayed games.
                //            LoadGames(null);
                //        }
                //        catch(Exception ex)
                //        {
                //            Console.WriteLine("Game search error: " + ex.Message);
                //        }
                //    }
                //}
            };
        }

        private async Task SearchOnlineAsync(string search)
        {
            if (_searching) return; // While search running, ignore enter presses
            _searching = true;

            try
            {
                AppHost app = FindForm() as AppHost;
                if (app == null || dataIntegration == null) return;

                // Network downloads (await without freezing main window)
                await app.dataRetrieval.GetSteamGame(search);
                await RawgFindGame(search);

                // Merge files and read on background thread
                await Task.Run(async () => { await dataIntegration.UpdateGameDataAsync(); });
                List<GameData> found = await Task.Run(() => ReadMatches(search));

                if (IsDisposed) return;

                // Add new games/refresh already displayed
                foreach (GameData temp in found)
                {
                    GameData existing = UiData.Catalog.FirstOrDefault(c =>
                        string.Equals(c.Name, temp.Name, StringComparison.OrdinalIgnoreCase));

                    if (existing != null)
                    {
                        UiData.Catalog.Add(temp);
                    }
                    else
                    {
                        existing.Store = temp.Store;
                        existing.Price = temp.Price;
                        existing.Description = temp.Description;
                        existing.CoverPath = temp.CoverPath;
                        existing.ScreenshotPaths = temp.ScreenshotPaths;
                    }
                }

                _activeLibrary = null;
                RefreshLibraries();
                LoadGames(null);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Game search error: " + ex.Message);
            }
            finally
            {
                _searching = false;
            }
        }

        // Read files for games matching search
        private List<GameData> ReadMatches(string search)
        {
            List<GameData> result = new List<GameData>();

            foreach (int gameID in dataIntegration.SearchCatalog(search).Take(60))
            {
                GameInstance g = jsonReader.GetGame(gameID);
                if (g != null) continue;

                GameData d = new GameData
                {
                    Name = g.Name,
                    Store = g.BestStore,
                    Price = g.CurrentPrice,
                    Description = System.Net.WebUtility.HtmlDecode(g.Description ?? ""),
                    CoverPath = g.Image
                };

                // Used for screenshots on game details page
                if (!string.IsNullorWhiteSpace(g.Screenshot)) d.ScreenshotPaths.Add(g.Screenshot);

               result.Add(d);
            }

            return result;
        }

        private void SetupPlaceholder(TextBox box, string placeholder, Action onChange)
        {
            box.Enter += (s, e) =>
            {
                if (box.Text == placeholder)
                {
                    box.Text = "";
                    box.ForeColor = Theme.TextPrimary;
                }
            };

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
            string rawgAPIkey = "YOUR_RAWG_API_KEY";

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

        private static string SearchText(TextBox box, string placeholder)
        {
            return box.Text == placeholder ? "" : box.Text.Trim();
        }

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

            serNav.Visible = show;
            databaseContainer.Visible = show;
            btnHome.Visible = show;
            btnAdvSer.Visible = show;
            btnNewLib.Visible = show;


            _topBar.ColumnStyles[0].Width = show ? 78f : 0f;
            _topBar.ColumnStyles[1].Width = show ? 22f : 100f;
            button1.Text = show ? "<" : ">";

            ScaleUi();
        }

        private void btnAdvSer_Click(object sender, EventArgs e)
        {
            using (AdvancedSearchForm dialog = new AdvancedSearchForm(_filter))
            {
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }

                _filter = dialog.Filter;
                UpdateAdvancedButton();
                RenderGames();
            }
        }

        private void UpdateAdvancedButton()
        {
            btnAdvSer.Text = _filter == null ? "Advanced Search" : "Advanced Search \u2022";
        }

        private static void SetFont(ref Font cache, float size, FontStyle style, params Control[] targets)
        {
            Font old = cache;
            cache = new Font("Segoe UI", size, style, GraphicsUnit.Point);
            foreach (Control c in targets) c.Font = cache;
            if (old != null) old.Dispose();
        }

        private void button2_Click(object sender, EventArgs e) 
        {
            string name = Dialogs.Prompt(FindForm(), "New Library", "Library name:");

            if (name == null)
            {
                return;
            }

            name = name.Trim();
            
            if (name.Length == 0)
            {
                MessageBox.Show(FindForm(), "Enter a library name.",
                    "New Library",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (UiData.Find(name) != null)
            {
                MessageBox.Show(FindForm(), "A library named \"" +
                    name + "\" already exists.",
                    "New Library", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            UiData.AddLibrary(name);

            // Make sure new entry isnt hidden
            ResetSearchBox(serNav, NavPlaceholder);

            _activeLibrary = name;
            DatabaseTool db = monitorObject.getOrCreateDatabase(name);
            //monitorObject.addDatabase(db, name);

            RefreshLibraries();
            LoadGames(name);
            //DatabaseTool db = new DatabaseTool("games");


            // This is all for pure testing

            // Some button will take the name, likely from the monitor, 
            

            // Retrieve the info from the gamesDictionary

            //gamesDictionary steamGames = new gamesDictionary("steam.txt");
            //string ID = steamGames.retrieveID("counterstrike");


            //AppHost host = (AppHost)FindForm();
            //string ID = null;
            //if(host != null)
            //{
            //    ID = host.steamApplication.AppId.ToString();
            //    foreach (SteamApp app in host.steamApps)
            //    {
            //        //ID = app.AppId.ToString();

            //        //JSONReader fileReader = new JSONReader();
            //        //GameInstance game = fileReader.getGameData(ID);

            //        //if (game != null)
            //        //{
            //        //    db.addEntry(game);
            //        //}
            //    }
            //}

            //JSONReader fileReader = new JSONReader();
            //GameInstance game = fileReader.getGameData(ID);


            //// Take the ID and read the JSON and get the game file
            //if (game != null)
            //{
            //    db.addEntry(game);
            //}


            ////JSONReader fileReader = new JSONReader();
            ////GameInstance game = fileReader.getGameData(ID);
            ////// Add the game
            ////if (game != null)
            ////{
            ////    db.addEntry(game);
            ////}

            ////GameInstance game1 = new GameInstance("Minecraft", 2.99m, "A game", "An image", "Gamestop", 23.99m, 23.99m, "PNG", "PNG");
            ////GameInstance game2 = new GameInstance("Fortnite", 22.99m, "A game", "An image", "Gamestop", 26.99m, 23.99m, "PNG", "PNG");

            ////db.addEntry(game1);
            ////db.addEntry(game2);
        }

        private void Library_Selected(object sender, EventArgs e)
        {
            databaseInstance clicked = (databaseInstance)sender;
            _activeLibrary = clicked.DatabaseName;

            foreach (databaseInstance entry in 
                databaseContainer.Controls.OfType<databaseInstance>())
            {
                entry.IsActive = entry == clicked;
            }

            LoadGames(_activeLibrary);
        }

        // Transfer data to be used in the UI

        private void RefreshLibraries()
        {
            string search = SearchText(serNav, NavPlaceholder);

            List<string> names = UiData.Libraries
                .Select(l => l.Name)
                .Where(n => n.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();

            databaseContainer.SuspendLayout();

            foreach (Control c in databaseContainer.Controls.Cast<Control>().ToList())
            {
                databaseContainer.Controls.Remove(c);
                c.Dispose();
            }

            for (int i = names.Count - 1; i >= 0; i--)
            {
                databaseInstance entry = new databaseInstance();
                entry.DatabaseName = names[i];
                entry.Dock = DockStyle.Top;
                entry.IsActive = names[i] == _activeLibrary;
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

        private void LoadGames(string library)
        {
            if (library == null)
            {
                _games = UiData.AllGames();
            }
            else
            {
                LibraryData lib = UiData.Find(library);
                _games = lib != null ? lib.Games.ToList() : new List<GameData>();
            }

            RenderGames();
        }

        // Applies search box and filter 
        private void RenderGames()
        {
            string search = SearchText(serRec, RecPlaceholder);
            
            List<GameData> shown = _games
                .Where(g => search.Length == 0 ||
                (g.Name != null && g.Name.IndexOf(search,
                StringComparison.OrdinalIgnoreCase) >= 0))
                .Where(g => _filter == null || _filter.Matches(g))
                .ToList();

            _gameFlow.SuspendLayout();

            foreach (Control c in _gameFlow.Controls.Cast<Control>().ToList())
            {
                _gameFlow.Controls.Remove(c);
                c.Dispose();
            }

            foreach (GameData game in shown)
            {
                gamePanel card = new gamePanel();
                card.LibraryChanged += (s, e) => LoadGames(_activeLibrary);
                card.Margin = new Padding(6);
                card.SetGame(game);
                _gameFlow.Controls.Add(card);
            }

            if (shown.Count == 0)
            {
                _gameFlow.Controls.Add(new Label
                {
                    Text = _games.Count == 0 ? "No games in here yet." : "No games match search",
                    AutoSize = true,
                    ForeColor = Theme.TextMuted,
                    BackColor = Color.Transparent,
                    Margin = new Padding(12)
                });
            }

            _gameFlow.ResumeLayout();
        }

        private void btnHome_Click(object sender, EventArgs e) 
        {
            _activeLibrary = null;
            _filter = null;

            ResetSearchBox(serNav, NavPlaceholder);
            ResetSearchBox(serRec, RecPlaceholder);
            btnHome.Focus();

            UpdateAdvancedButton();
            RefreshLibraries();
            LoadGames(null);
        }

        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e) { }
    }
}
