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

        public databaseInstance()
        {
            InitializeComponent();

            clark.BorderStyle = BorderStyle.None;
            clark.BackColor = Theme.BgSurface;
            clark.Cursor = Cursors.Hand;

            clarksSon.BackColor = Color.Transparent;
            clarksSon.ForeColor = Theme.TextPrimary;
            clarksSon.Cursor = Cursors.Hand;

            // Label will be at the top of the panel
            clarksSon.Click += clark_Click;
        }

        public string DatabaseName
        {
            get { return clarksSon.Text; }
            set { clarksSon.Text = value; }
        }

        // Will highight the currently open entry
        public bool IsActive
        {
            set { clark.BackColor = value ? Theme.Accent : Theme.BgSurface; }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void clark_Paint(object sender, PaintEventArgs e)
        {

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
