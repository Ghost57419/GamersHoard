namespace SeniorDesignProject
{
    partial class MainScreenPreset
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.databaseContainer = new System.Windows.Forms.Panel();
            this.btnAdvSer = new System.Windows.Forms.Button();
            this.btnNewLib = new System.Windows.Forms.Button();
            this.btnHome = new System.Windows.Forms.Button();
            this.serNav = new System.Windows.Forms.TextBox();
            this.button1 = new System.Windows.Forms.Button();
            this.GameDisplayPnl = new System.Windows.Forms.Panel();
            this.progressBar1 = new System.Windows.Forms.ProgressBar();
            this.serRec = new System.Windows.Forms.TextBox();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            this.GameDisplayPnl.SuspendLayout();
            this.SuspendLayout();
            // 
            // splitContainer1
            // 
            this.splitContainer1.BackColor = System.Drawing.SystemColors.Control;
            this.splitContainer1.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.splitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer1.Location = new System.Drawing.Point(0, 0);
            this.splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.databaseContainer);
            this.splitContainer1.Panel1.Controls.Add(this.btnAdvSer);
            this.splitContainer1.Panel1.Controls.Add(this.btnNewLib);
            this.splitContainer1.Panel1.Controls.Add(this.btnHome);
            this.splitContainer1.Panel1.Controls.Add(this.serNav);
            this.splitContainer1.Panel1.Controls.Add(this.button1);
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.GameDisplayPnl);
            this.splitContainer1.Panel2.Controls.Add(this.serRec);
            this.splitContainer1.Panel2.Paint += new System.Windows.Forms.PaintEventHandler(this.splitContainer1_Panel2_Paint);
            this.splitContainer1.Size = new System.Drawing.Size(800, 450);
            this.splitContainer1.SplitterDistance = 172;
            this.splitContainer1.TabIndex = 0;
            // 
            // databaseContainer
            // 
            this.databaseContainer.AutoScroll = true;
            this.databaseContainer.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.databaseContainer.Location = new System.Drawing.Point(12, 38);
            this.databaseContainer.Name = "databaseContainer";
            this.databaseContainer.Size = new System.Drawing.Size(146, 245);
            this.databaseContainer.TabIndex = 5;
            // 
            // btnAdvSer
            // 
            this.btnAdvSer.Location = new System.Drawing.Point(11, 349);
            this.btnAdvSer.Name = "btnAdvSer";
            this.btnAdvSer.Size = new System.Drawing.Size(100, 35);
            this.btnAdvSer.TabIndex = 4;
            this.btnAdvSer.Text = "Advanced Search";
            this.btnAdvSer.UseVisualStyleBackColor = true;
            // 
            // btnNewLib
            // 
            this.btnNewLib.Location = new System.Drawing.Point(12, 390);
            this.btnNewLib.Name = "btnNewLib";
            this.btnNewLib.Size = new System.Drawing.Size(100, 35);
            this.btnNewLib.TabIndex = 3;
            this.btnNewLib.Text = "+ New Library";
            this.btnNewLib.UseVisualStyleBackColor = true;
            this.btnNewLib.Click += new System.EventHandler(this.button2_Click);
            // 
            // btnHome
            // 
            this.btnHome.Location = new System.Drawing.Point(12, 308);
            this.btnHome.Name = "btnHome";
            this.btnHome.Size = new System.Drawing.Size(101, 35);
            this.btnHome.TabIndex = 2;
            this.btnHome.Text = "Home";
            this.btnHome.UseVisualStyleBackColor = true;
            this.btnHome.Click += new System.EventHandler(this.btnHome_Click);
            // 
            // serNav
            // 
            this.serNav.Location = new System.Drawing.Point(12, 12);
            this.serNav.Name = "serNav";
            this.serNav.Size = new System.Drawing.Size(100, 20);
            this.serNav.TabIndex = 1;
            this.serNav.Text = "Search..";
            // 
            // button1
            // 
            this.button1.Location = new System.Drawing.Point(128, 9);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(29, 22);
            this.button1.TabIndex = 0;
            this.button1.Text = "<";
            this.button1.UseVisualStyleBackColor = true;
            // 
            // GameDisplayPnl
            // 
            this.GameDisplayPnl.Controls.Add(this.progressBar1);
            this.GameDisplayPnl.Location = new System.Drawing.Point(22, 50);
            this.GameDisplayPnl.Margin = new System.Windows.Forms.Padding(2);
            this.GameDisplayPnl.Name = "GameDisplayPnl";
            this.GameDisplayPnl.Size = new System.Drawing.Size(578, 377);
            this.GameDisplayPnl.TabIndex = 4;
            // 
            // progressBar1
            // 
            this.progressBar1.Location = new System.Drawing.Point(41, 160);
            this.progressBar1.MarqueeAnimationSpeed = 50;
            this.progressBar1.Name = "progressBar1";
            this.progressBar1.Size = new System.Drawing.Size(499, 23);
            this.progressBar1.Style = System.Windows.Forms.ProgressBarStyle.Marquee;
            this.progressBar1.TabIndex = 0;
            this.progressBar1.Visible = false;
            this.progressBar1.Click += new System.EventHandler(this.progressBar1_Click);
            // 
            // serRec
            // 
            this.serRec.Location = new System.Drawing.Point(204, 15);
            this.serRec.Name = "serRec";
            this.serRec.Size = new System.Drawing.Size(222, 20);
            this.serRec.TabIndex = 3;
            this.serRec.Text = "Search Recommendations..";
            // 
            // MainScreenPreset
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.splitContainer1);
            this.Name = "MainScreenPreset";
            this.Size = new System.Drawing.Size(800, 450);
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel1.PerformLayout();
            this.splitContainer1.Panel2.ResumeLayout(false);
            this.splitContainer1.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            this.GameDisplayPnl.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.TextBox serNav;
        private System.Windows.Forms.TextBox serRec;
        private System.Windows.Forms.Button btnNewLib;
        private System.Windows.Forms.Button btnHome;
        private System.Windows.Forms.Button btnAdvSer;
        private System.Windows.Forms.Panel databaseContainer;
        private System.Windows.Forms.Panel GameDisplayPnl;
        private System.Windows.Forms.ProgressBar progressBar1;
    }
}

