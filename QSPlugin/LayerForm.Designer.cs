using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace QSPlugin
{
    partial class LayerForm
    {
        private ComboBox cbCategory;
        private TextBox txtThickness, txtB, txtH;
        private Button btnAdd, btnUpdate, btnDelete;
        private ListView listViewLayers;
        private CheckBox chkIsSlabDeducted;

        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.cbCategory = new ComboBox();
            this.txtThickness = new TextBox();
            this.txtB = new TextBox();
            this.txtH = new TextBox();
            this.btnAdd = new Button();
            this.btnUpdate = new Button();
            this.btnDelete = new Button();
            this.listViewLayers = new ListView();
            this.chkIsSlabDeducted = new CheckBox();

            this.SuspendLayout();

            // Form properties
            this.Text = "QS Layers Manager";
            this.ClientSize = new System.Drawing.Size(700, 500);
            this.StartPosition = FormStartPosition.CenterScreen;

            // Label and controls
            Label lblCategory = new Label { Text = "Category:", Left = 20, Top = 20, Width = 80 };
            this.cbCategory.Left = 110;
            this.cbCategory.Top = 20;
            this.cbCategory.Width = 150;
            this.cbCategory.DropDownStyle = ComboBoxStyle.DropDownList;

            Label lblThickness = new Label { Text = "Thickness:", Left = 20, Top = 60, Width = 80 };
            this.txtThickness.Left = 110;
            this.txtThickness.Top = 60;
            this.txtThickness.Width = 100;

            Label lblB = new Label { Text = "B:", Left = 20, Top = 100, Width = 80 };
            this.txtB.Left = 110;
            this.txtB.Top = 100;
            this.txtB.Width = 100;

            Label lblH = new Label { Text = "H:", Left = 20, Top = 140, Width = 80 };
            this.txtH.Left = 110;
            this.txtH.Top = 140;
            this.txtH.Width = 100;

            // Buttons
            this.btnAdd.Text = "Add";
            this.btnAdd.Left = 250;
            this.btnAdd.Top = 20;
            this.btnAdd.Width = 80;
            this.btnAdd.Click += this.BtnAdd_Click;

            this.btnUpdate.Text = "Update";
            this.btnUpdate.Left = 250;
            this.btnUpdate.Top = 60;
            this.btnUpdate.Width = 80;
            this.btnUpdate.Click += BtnUpdate_Click;

            this.btnDelete.Text = "Delete";
            this.btnDelete.Left = 250;
            this.btnDelete.Top = 100;
            this.btnDelete.Width = 80;
            this.btnDelete.Click += BtnDelete_Click;

            // CheckBox
            this.chkIsSlabDeducted.Text = "Is Slab Deducted";
            this.chkIsSlabDeducted.Left = 20;
            this.chkIsSlabDeducted.Top = 170;
            this.chkIsSlabDeducted.Width = 200;

            // ListView
            this.listViewLayers.Left = 20;
            this.listViewLayers.Top = 200;
            this.listViewLayers.Width = 640;
            this.listViewLayers.Height = 230;
            this.listViewLayers.View = View.Details;
            this.listViewLayers.FullRowSelect = true;
            this.listViewLayers.GridLines = true;
            // Designer-safe columns
            //this.listViewLayers.Columns.Add("Category", 120);
            //this.listViewLayers.Columns.Add("Thickness", 100);
            //this.listViewLayers.Columns.Add("B", 100);
            //this.listViewLayers.Columns.Add("H", 100);
            //this.listViewLayers.Columns.Add("Deducted", 100);

            // Add controls to form
            this.Controls.Add(lblCategory);
            this.Controls.Add(cbCategory);
            this.Controls.Add(lblThickness);
            this.Controls.Add(txtThickness);
            this.Controls.Add(lblB);
            this.Controls.Add(txtB);
            this.Controls.Add(lblH);
            this.Controls.Add(txtH);
            this.Controls.Add(btnAdd);
            this.Controls.Add(btnUpdate);
            this.Controls.Add(btnDelete);
            this.Controls.Add(listViewLayers);
            this.Controls.Add(chkIsSlabDeducted);

            // Wire form events
            this.Load += LayerForm_Load;

            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        // Populate combo at runtime only
   

        //// Placeholder event handlers; keep signatures intact for designer
        //private void BtnAdd_Click(object sender, EventArgs e) { /* runtime code */ }
        //private void BtnUpdate_Click(object sender, EventArgs e) { /* runtime code */ }
        //private void BtnDelete_Click(object sender, EventArgs e) { /* runtime code */ }
    }
}