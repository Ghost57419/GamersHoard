using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeniorDesignProject
{
    public partial class GameSearch : UserControl
    {

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        // Design-time size for font scaling
        private const float BaseW = 1600f;
        private const float BaseH = 865f;

        // Caching fonts for quicker disposal when rescaling
        private Font _titleFont, _bodyFont, _buttonFont, _arrowFont, _infoFont;
        private readonly List<Image> _images = new List<Image>();
        private int _imageIndex;
        private Panel _descrScroll; // Used to allow scrolling in description panels
        private Label _info; // Price & store info under screenshots
        
        private Button _addShot; // + Add Screenshot"
        private GameData _game; // The game shown on page
        private Image _placeholderShot; // false when only placeholder showing

        public GameSearch()
        {
            // Place controls using designer file
            InitializeComponent(); 

            // Layout, colors, then fonts and sizes are applied
            ApplyLayout();
            ApplyTheme();
            ScaleUi();

            // Re-scales the fonts and header height when control resized
            this.Resize += (s, e) => ScaleUi();
            this.Disposed += (s, e) =>
            {
                if (_titleFont != null) _titleFont.Dispose();
                if (_bodyFont != null) _bodyFont.Dispose();
                if (_arrowFont != null) _arrowFont.Dispose();
                if (_buttonFont != null) _buttonFont.Dispose();
                if (_infoFont != null) _infoFont.Dispose();
            };

            // This is a problem this gets disabled somewhere and I've strong armed it.
            splitContainer1.Enabled = true;

            lastImg.Click += (s, e) => StepImage(-1);

            gameArt.Image = ImageLoader.Placeholder(); // Cover art placeholder
            gameImg.Image = ImageLoader.ImagePlaceholder(); // Game image placeholder

            if (gameImg.Image != null) _images.Add(gameImg.Image);
            ShowCurrentImage();

            this.Load += (s, e) => System.Diagnostics.Debug.WriteLine(
                "Add button: visible=" + _addShot.Visible + ", bounds=" + _addShot.Bounds +
                ", inGrid=" + (_addShot.Parent != null));
        }

        internal void LoadGame(GameData game)
        {

            _game = game;

            // Get name and description
            gameName.Text = game.Name;

            if (game.Description != null)
            {
                Descr.Text = game.Description;
            }
            else
            {
                Descr.Text = "";
            }

            _info.Text = BuildInfoText(game);

            FitDescription();
            _descrScroll.AutoScrollPosition = new Point(0, 0); // Start at beginning of text

            // add screenshots uploaded bu user (skip ones already on list)
            foreach (string saved in UserScreenshots.Get(game.Name))
            {
                if (!game.ScreenshotPaths.Contains(saved)) game.ScreenshotPaths.Add(saved);
            }

            // Split any entry that still holds several ';' -joined addresses
            List<string> cleaned = new List<string>();
            foreach(string entry in game.ScreenshotPaths)
            {
                if (string.IsNullOrWhiteSpace(entry)) continue;

                foreach (string part in entry.Split(';'))
                {
                    string p = part.Trim();
                    if (p.Length > 0 && !cleaned.Contains(p)) cleaned.Add(p);
                }
            }
            game.ScreenshotPaths = cleaned;

            // Shows in output window how many addresses game has
            System.Diagnostics.Debug.WriteLine(game.Name + ": " + game.ScreenshotPaths.Count + " screenshot address(es");

            // Show placeholder first
            _images.Clear();

            _placeholderShot = ImageLoader.ImagePlaceholder();

            _images.Add(_placeholderShot);

            _imageIndex = 0;

            ShowCurrentImage();

            LoadImagesAsync(game);
        }

        // Downloads cover and screenshots
        private async void LoadImagesAsync(GameData game)
        {
            try
            {
                // copy of list bc upload can add to real during download
                List<Task<Image>> shotTasks = game.ScreenshotPaths
                    .ToList()
                    .Select(p => ImageLoader.LoadAsync(p, ImageLoader.ScreenshotWidth))
                    .ToList();

                Image art = await ImageLoader.LoadAsync(game.CoverPath, ImageLoader.CoverWidth);
                if (IsDisposed) return;
                if (art != null) gameArt.Image = art;

                //bool firstReal = true;
                foreach (Task<Image> task in shotTasks)
                {
                    Image shot = await task;
                    if (IsDisposed) return;
                    if (shot != null) AddRealShot(shot, false);
                }
            }
            catch(Exception ex)
            {
                // Image problem shouldnt cause crash
                System.Diagnostics.Debug.WriteLine("screenshot loading failed: " + ex);
            }
        }

        private void AddRealShot(Image img, bool jumpTo)
        {
            if (_images.Count == 1 && ReferenceEquals(_images[0], _placeholderShot))
                _images.Clear();

            _images.Add(img);

            if (jumpTo) _imageIndex = _images.Count - 1; // show added image

            ShowCurrentImage(); // Arrow buttons turn on once 2+ screenshots
        }


        private void StepImage(int delta)
        {
            if (_images.Count < 2)
            {
                return;
            }

            _imageIndex = (_imageIndex + delta + _images.Count) % _images.Count;
            ShowCurrentImage();
        }

        private void ShowCurrentImage()
        {
            if (_images.Count > 0)
            {
                gameImg.Image = _images[_imageIndex];
            }

            lastImg.Enabled = nextImg.Enabled = _images.Count > 1;
        }


        // Layout used for control arrangement
        private void ApplyLayout()
        {
            splitContainer1.IsSplitterFixed = true;

            // Creates the header
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(12, 8, 12, 8),
                BackColor = Color.Transparent
            };

            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 76f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12f));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            backButton.Dock = DockStyle.Fill;
            backButton.Margin = new Padding(0);

            gameName.AutoSize = false;
            gameName.Dock = DockStyle.Fill;
            gameName.TextAlign = ContentAlignment.MiddleCenter;

            header.Controls.Add(backButton, 0, 0);
            header.Controls.Add(gameName, 1, 0);
            splitContainer1.Panel1.Controls.Add(header);

            // Creates the Bodyf
            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(16),
                BackColor = Color.Transparent
            };

            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70f));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            gameArt.Dock = DockStyle.Fill;
            gameArt.SizeMode = PictureBoxSizeMode.Zoom; // Preserve aspect ratio
            gameArt.Margin = new Padding(0, 0, 16, 0);
            body.Controls.Add(gameArt, 0, 0);

            // Creates Right Side
            var right = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 4,
                BackColor = Color.Transparent
            };

            right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 8f));
            right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 84f));
            right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 8f));

            right.RowStyles.Add(new RowStyle(SizeType.Percent, 60f)); // screenshots
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f * DeviceDpi / 96f)); // Add screenshot button
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 12f)); // price and store info
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 28f)); // description

            lastImg.Dock = DockStyle.Fill;
            lastImg.Margin = new Padding(8, 40, 0, 40);

            nextImg.Dock = DockStyle.Fill;
            nextImg.Margin = new Padding(0, 40, 0, 40);

            // Using arrows instead of text
            lastImg.Text = "\u25C0";
            nextImg.Text = "\u25B6";

            gameImg.Dock = DockStyle.Fill;
            gameImg.SizeMode = PictureBoxSizeMode.Zoom;
            gameImg.Margin = new Padding(0);

            // Label goes inside panel so it can scroll
            _descrScroll = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 12, 0, 0),
                AutoScroll = true
            };

            _descrScroll.HandleCreated += (s, e) => SetWindowTheme(_descrScroll.Handle, "DarkMode_Explorer", null);

            Descr.AutoSize = true; // Grows taller as text wraps
            Descr.Dock = DockStyle.None;
            Descr.Location = new Point(0, 0);
            Descr.AutoEllipsis = false; // Panel scrolls instead of cutting off

            // Move label into the scroll panel
            _descrScroll.Controls.Add(Descr);

            // Keep text wrapped in panel width when window is resized
            _descrScroll.Resize += (s, e) => FitDescription();

            // Scrolling happens only when mouse over panel
            _descrScroll.MouseEnter += (s, e) => _descrScroll.Focus();
            Descr.MouseEnter += (s, e) => _descrScroll.Focus();

            // Game price and store info displayed under screenshots
            _info = new Label
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 12, 0, 0),
                Padding = new Padding(12, 4, 12, 4),
                AutoSize = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft
            };

            // Button for adding user's own screenshots
            _addShot = new Button
            {
                Text = "+ Add Your Screenshot",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 8, 0, 0)
            };

            _addShot.Click += AddShot_Click;

            // Buttons and screenshots
            right.Controls.Add(lastImg, 0, 0); // <
            right.Controls.Add(gameImg, 1, 0); // Screenshot
            right.Controls.Add(nextImg, 2, 0); // >

            right.Controls.Add(_addShot, 1, 1); // Add screenshot button

            // Game price and store info
            right.Controls.Add(_info, 0, 2);
            right.SetColumnSpan(_info, 3);

            // Description panel for scrolling
            right.Controls.Add(_descrScroll, 0, 3);
            right.SetColumnSpan(_descrScroll, 3);

            body.Controls.Add(right, 1, 0);
            splitContainer1.Panel2.Controls.Add(body);

            // Used for debugging
            //header.BackColor = Color.Magenta;
            //body.BackColor = Color.Cyan;
            //right.BackColor = Color.Yellow;
        }

        // Colors

        private void ApplyTheme()
        {
            this.BackColor = Theme.BgApp;
            this.ForeColor = Theme.TextPrimary;

            splitContainer1.BackColor = Theme.BgApp;
            splitContainer1.BorderStyle = BorderStyle.None;
            splitContainer1.Panel1.BackColor = Theme.BgSidebar;
            splitContainer1.Panel2.BackColor = Theme.BgApp;

            gameName.BackColor = Color.Transparent;
            gameName.ForeColor = Theme.TextPrimary;

            Theme.StyleButton(backButton, primary: false);
            Theme.StyleButton(lastImg, primary: false);
            Theme.StyleButton(nextImg, primary: false);
            Theme.StyleButton(_addShot, primary: true);

            gameArt.BorderStyle = BorderStyle.None;
            gameArt.BackColor = Theme.BgSurface;
            gameImg.BorderStyle = BorderStyle.None;
            gameImg.BackColor = Theme.BgSurface;

            Descr.BorderStyle = BorderStyle.None;
            Descr.BackColor = Theme.BgSurface;
            Descr.ForeColor = Theme.TextPrimary;
            Descr.Padding = new Padding(12);

            _descrScroll.BackColor = Theme.BgSurface;

            _info.BackColor = Theme.BgSurface;
            _info.ForeColor = Theme.TextPrimary;
        }

        // Creates line for price and store info under screenshots
        private static string BuildInfoText(GameData g)
        {
            string where = string.IsNullOrEmpty(g.Store) ? "" : " from " + g.Store;

            if (g.isFree)
                return string.IsNullOrEmpty(g.Store) ? "Free to play from Steam" : "Free to play " + where;

            if (g.Price <= 0)
            {
                return string.IsNullOrEmpty(g.Store)
                    ? "No price listed"
                    : "No price listed | " + g.Store;
            }

            
            return "Best price: " + g.Price.ToString("C") + where;
        }

        private void FitDescription()
        {
            if (_descrScroll == null || _descrScroll.ClientSize.Width < 50) return;

            int width = _descrScroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
            Descr.MinimumSize = new Size(width, 0);
            Descr.MaximumSize = new Size(width, 0);
        }

        private void ScaleUi()
        {
            if (Width < 100 || Height < 100) return;

            float scale = Math.Min(Width / BaseW, Height / BaseH);
            scale = Math.Max(0.6f, Math.Min(scale, 1.8f));

            int header = (int)(splitContainer1.Height * 0.14f);
            int max = splitContainer1.Height - splitContainer1.Panel2MinSize;
            splitContainer1.SplitterDistance = Math.Max(splitContainer1.Panel1MinSize, Math.Min(header, max));

            SetFontCool(ref _titleFont, 40f * scale, FontStyle.Bold, gameName);
            SetFont(ref _bodyFont, 16f * scale, FontStyle.Regular, Descr);
            SetFont(ref _buttonFont, 12f * scale, FontStyle.Regular, backButton, _addShot);
            SetFont(ref _arrowFont, 18f * scale, FontStyle.Regular, lastImg, nextImg);
            SetFont(ref _infoFont, 14f * scale, FontStyle.Regular, _info);
        }

        private static void SetFont(ref Font cache, float size, FontStyle style, params Control[] targets)
        {
            Font old = cache;
            cache = new Font("Segoe UI", size, style, GraphicsUnit.Point);
            foreach (Control c in targets) c.Font = cache;
            if (old != null) old.Dispose();

        }

        private static void SetFontCool(ref Font cache, float size, FontStyle style, params Control[] targets)
        {
            Font old = cache;
            cache = new Font("Unispace", size, style, GraphicsUnit.Point);
            foreach (Control c in targets) c.Font = cache;
            if (old != null) old.Dispose();

        }

        // Events

        // Lets user pick image files from computer
        private async void AddShot_Click(object sender, EventArgs e)
        {
            try
            {
                if (_game == null) return;

                string[] files;

                using (OpenFileDialog dialog = new OpenFileDialog())
                {
                    dialog.Title = "Choose screenshots";
                    dialog.Filter = "Images (*.png;*.jpg;*.bmp;*.gif)|*.png;*.jpeg;*.bmp;*.gif";
                    dialog.Multiselect = true;

                    if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                    files = dialog.FileNames;
                }

                foreach (string file in files)
                {
                    // Copy it into app's UserScreenshots folder
                    string saved = UserScreenshots.Add(_game.Name, file);
                    if (saved == null)
                    {
                        MessageBox.Show(FindForm(), "Could not add " + Path.GetFileName(file) + ":\n" + UserScreenshots.LastError,
                            "Add Screenshot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        continue;
                    }

                    _game.ScreenshotPaths.Add(saved);

                    Image img = await ImageLoader.LoadAsync(saved, ImageLoader.ScreenshotWidth);
                    if (IsDisposed) return;

                    if (img == null)
                    {
                        MessageBox.Show(FindForm(), "The picture was saved but could not be displayed.",
                            "Add Screenshot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        continue;
                    }

                    AddRealShot(img, true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(FindForm(), ex.Message, "Add Screenshot", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // Retrieve the AppHost.

            AppHost host = FindForm() as AppHost;

            // Make sure AppHost is found.
            if(host == null)
            {
                return;
            }

            Navigation.Show(this, new MainScreenPreset(host.SharedDataIntegration));

            //Form host = this.FindForm();
            //if (host == null) return;

            //MainScreenPreset mainMenu = new MainScreenPreset();
            //mainMenu.Dock = DockStyle.Fill;

            //host.Controls.Clear();
            //host.Controls.Add(mainMenu);
        }

        private void label1_Click(object sender, EventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void button2_Click(object sender, EventArgs e) 
        {
            StepImage(1);
        }
        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e) { }
    }
}
