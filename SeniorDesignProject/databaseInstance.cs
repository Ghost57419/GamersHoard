using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;



namespace SeniorDesignProject
{
    public partial class databaseInstance : UserControl
    {
        public event EventHandler Selected;
        private bool _active;
        private Font _font;
        private Label _deleteLabel;
        private ToolTip _tip = new ToolTip();

        // Shows when remove button is clicked
        public event EventHandler DeleteLib;

        public databaseInstance()
        {
            InitializeComponent();

            this.AutoSize = false;
            clark.AutoSize = false;

            // text alligned and fills its square
            clarksSon.AutoSize = false;
            clarksSon.AutoEllipsis = true;
            clarksSon.Dock = DockStyle.Fill;
            clarksSon.TextAlign = ContentAlignment.MiddleLeft;

            // Create a remove library button on the side of library entries
            _deleteLabel = new Label
            {
                Text = "\u00D7",
                Dock = DockStyle.Right,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            clark.Controls.Add(_deleteLabel);
            _tip.SetToolTip(_deleteLabel, "Delete library");

            // Turn red when mouse hovers over button
            _deleteLabel.MouseEnter += (s, e) => _deleteLabel.ForeColor = Theme.Danger;
            // Turn gray when mouse leaves button
            _deleteLabel.MouseLeave += (s, e) => _deleteLabel.ForeColor = Theme.TextMuted;

            // Tell the main screen, without selecting the library
            _deleteLabel.Click += (s, e) =>
            {
                if (DeleteLib != null) DeleteLib(this, EventArgs.Empty);
            };

            // Change sizing based on width changes
            this.Resize += (s, e) => UpdateSize();
            this.Disposed += (s, e) =>
            {
                if (_font != null) _font.Dispose();
                if (_tip != null) _tip.Dispose();
            };

            UpdateSize();


            this.BackColor = Theme.BgSurface;
            this.Padding = new Padding(4, 3, 4, 3);

            clark.BorderStyle = BorderStyle.None;
            clark.BackColor = Theme.BgSurface;
            clark.Cursor = Cursors.Hand;

            clarksSon.BackColor = Color.Transparent;
            clarksSon.ForeColor = Theme.TextPrimary;
            clarksSon.Cursor = Cursors.Hand;

            // Label will be at the top of the panel
            clarksSon.Click += clark_Click;
        }

        private void UpdateSize()
        {
            if (Width < 20) return;

            int h = (int)(Width * 0.16f);
            if (Height != h)
            {
                Height = h;
                return;
            }

            Font old = _font;
            _font = new Font("Segoe UI", Height * 0.34f, FontStyle.Regular, GraphicsUnit.Pixel);
            clarksSon.Font = _font;

            _deleteLabel.Font = _font;
            _deleteLabel.Width = (int)(Height * 0.9f);

            if (old != null) old.Dispose();

            clarksSon.Padding = new Padding((int)(Height * 0.3f), 0, 0, 0);
        }

        public string DatabaseName
        {
            get { return clarksSon.Text; }
            set { clarksSon.Text = value; }
        }

        // Will highight the currently open entry
        public bool IsActive
        {
            set 
            {
                _active = value;
                clark.BackColor = value ? Theme.Accent : Theme.BgSurface;
                clark.Invalidate(); // Redraw outline in new color
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void clark_Paint(object sender, PaintEventArgs e)
        {
            Color line = _active ? Theme.TextPrimary : Theme.TextMuted;

            using (Pen pen = new Pen(line, 1))
            {
                Rectangle r = clark.ClientRectangle;
                r.Width -= 1;
                r.Height -= 1;
                e.Graphics.DrawRectangle(pen, r);
            }
        }

        private void clark_Click(object sender, EventArgs e)
        {
            //DatabaseTool database = new DatabaseTool();

            //List<GameInstance> games = database.getAllGames();

            //foreach (GameInstance game in games)
            //{
            //    Console.WriteLine("----------------------");
            //    Console.WriteLine("Name: " + game.Name);
            //    Console.WriteLine("Lowest Price: " + game.LowestPrice);
            //    Console.WriteLine("Description: " + game.Description);
            //    Console.WriteLine("Image: " + game.Image);
            //    Console.WriteLine("Best Store: " + game.BestStore);
            //    Console.WriteLine("Average Price: " + game.AveragePrice);
            //}

            //this.Parent.Controls.Remove(this);
            if (Selected != null)
            {
                Selected(this, EventArgs.Empty);
            }
        }

        private void clarksSon_Click(object sender, EventArgs e)
        {

        }
    }
}
