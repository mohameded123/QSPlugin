using System;
using System.Windows.Forms;

namespace QSPlugin
{
    partial class QSForm
    {
        private System.ComponentModel.IContainer components = null;
        private Button btnStart;
        private Button btnFinish;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.btnStart = new System.Windows.Forms.Button();
            this.btnFinish = new System.Windows.Forms.Button();
            this.cb_ext_unit = new System.Windows.Forms.ComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.btnToggleWatcher = new System.Windows.Forms.Button();
            this.button2 = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // btnStart
            // 
            this.btnStart.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnStart.Location = new System.Drawing.Point(30, 30);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(604, 50);
            this.btnStart.TabIndex = 0;
            this.btnStart.Text = "Start Extraction";
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            // 
            // btnFinish
            // 
            this.btnFinish.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnFinish.Location = new System.Drawing.Point(30, 100);
            this.btnFinish.Name = "btnFinish";
            this.btnFinish.Size = new System.Drawing.Size(604, 50);
            this.btnFinish.TabIndex = 1;
            this.btnFinish.Text = "Finish & Export";
            this.btnFinish.Click += new System.EventHandler(this.btnFinish_Click);
            // 
            // cb_ext_unit
            // 
            this.cb_ext_unit.FormattingEnabled = true;
            this.cb_ext_unit.Location = new System.Drawing.Point(236, 222);
            this.cb_ext_unit.Name = "cb_ext_unit";
            this.cb_ext_unit.Size = new System.Drawing.Size(111, 24);
            this.cb_ext_unit.TabIndex = 2;
            this.cb_ext_unit.SelectedIndexChanged += new System.EventHandler(this.cb_ext_unit_SelectedIndexChanged);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(143, 225);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(87, 16);
            this.label1.TabIndex = 3;
            this.label1.Text = "extraction unit";
            this.label1.Click += new System.EventHandler(this.label1_Click);
            // 
            // btnToggleWatcher
            // 
            this.btnToggleWatcher.Location = new System.Drawing.Point(488, 194);
            this.btnToggleWatcher.Name = "btnToggleWatcher";
            this.btnToggleWatcher.Size = new System.Drawing.Size(146, 79);
            this.btnToggleWatcher.TabIndex = 4;
            this.btnToggleWatcher.Text = "ToggleWatcher";
            this.btnToggleWatcher.UseVisualStyleBackColor = true;
            this.btnToggleWatcher.Click += new System.EventHandler(this.btnToggleWatcher_Click);
            // 
            // button2
            // 
            this.button2.Location = new System.Drawing.Point(364, 194);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(110, 79);
            this.button2.TabIndex = 5;
            this.button2.Text = "button2";
            this.button2.UseVisualStyleBackColor = true;
            // 
            // QSForm
            // 
            this.ClientSize = new System.Drawing.Size(783, 410);
            this.Controls.Add(this.button2);
            this.Controls.Add(this.btnToggleWatcher);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.cb_ext_unit);
            this.Controls.Add(this.btnStart);
            this.Controls.Add(this.btnFinish);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Name = "QSForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Load += new System.EventHandler(this.QSForm_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private ComboBox cb_ext_unit;
        private Label label1;
        private Button btnToggleWatcher;
        private Button button2;
    }
}
