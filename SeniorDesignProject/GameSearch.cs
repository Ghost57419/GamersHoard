using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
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
        }

        internal void LoadGame(GameData game)
        {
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


            //Image art = ImageLoader.TryLoad(game.CoverPath);

            //if (art != null)
            //{
            //    gameArt.Image = art;
            //}

            _images.Clear();
            _images.Add(ImageLoader.ImagePlaceholder());
            _imageIndex = 0;
            ShowCurrentImage();

            LoadImagesAsync(game);

            //foreach (string path in game.ScreenshotPaths)
            //{
            //    Image shot = ImageLoader.TryLoad(path);
            //    if (shot != null)
            //    {
            //        _images.Add(shot);
            //    }
            //}
            //if (_images.Count == 0 && gameImg.Image != null)
            //{
            //    //_images.Add(ImageLoader.Placeholder());
            //    _images.Add(ImageLoader.ImagePlaceholder());
            //}

            //_imageIndex = 0;
            //ShowCurrentImage();
        }

        // Downloads cover and screenshots
        private async void LoadImagesAsync(GameData game)
        {
            try
            {
                // start all screenshot downloads at once
                List<Task<Image>> shotTasks = game.ScreenshotPaths
                    .Select(p => ImageLoader.LoadAsync(p, ImageLoader.ScreenshotWidth))
                    .ToList();

                Image art = await ImageLoader.LoadAsync(game.CoverPath, ImageLoader.CoverWidth);
                if (IsDisposed) return;
                if (art != null) gameArt.Image = art;

                bool firstReal = true;
                foreach (Task<Image> task in shotTasks)
                {
                    Image shot = await task;
                    if (IsDisposed) return;
                    if (shot == null) continue;

                    // The first real screenshot will replace placeholder
                    if (firstReal)
                    {
                        _images.Clear();
                        _imageIndex = 0;
                        firstReal = false;
                    }

                    _images.Add(shot);
                    ShowCurrentImage(); // Arrow buttons become usable once 2+ screenshots downloaded
                }
            }
            catch{}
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
                RowCount = 3,
                BackColor = Color.Transparent
            };

            right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 8f));
            right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 84f));
            right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 8f));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 56f)); // screenshots
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 14f)); // price and store info
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 30f)); // description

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

            // Buttons and screenshots
            right.Controls.Add(lastImg, 0, 0); // <
            right.Controls.Add(gameImg, 1, 0); // Screenshot
            right.Controls.Add(nextImg, 2, 0); // >

            // Game price and store info
            right.Controls.Add(_info, 0, 1);
            right.SetColumnSpan(_info, 3);

            // Description panel for scrolling
            right.Controls.Add(_descrScroll, 0, 2);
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
            SetFont(ref _buttonFont, 12f * scale, FontStyle.Regular, backButton);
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
