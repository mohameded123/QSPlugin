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
            // QSForm
            // 
            this.ClientSize = new System.Drawing.Size(664, 340);
            this.Controls.Add(this.btnStart);
            this.Controls.Add(this.btnFinish);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Name = "QSForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Load += new System.EventHandler(this.QSForm_Load);
            this.ResumeLayout(false);

        }
    }
}
