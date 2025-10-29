using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace QSPlugin
{
    partial class LayerForm
    {
        private ComboBox cbCategory;
        private TextBox  txtB, txtH;
        private Button btnAdd, btnUpdate, btnDelete;
        private ListView listViewLayers;
        private CheckBox chkIsSlabDeducted;


        private CheckBox chkIsAreaBased;
        private CheckBox chkIsMultiLineExtraction;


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

        //private void InitializeComponent()
        //{
        //    this.cbCategory = new ComboBox();

        //    this.txtB = new TextBox();
        //    this.txtH = new TextBox();
        //    this.btnAdd = new Button();
        //    this.btnUpdate = new Button();
        //    this.btnDelete = new Button();
        //    this.listViewLayers = new ListView();
        //    this.chkIsSlabDeducted = new CheckBox();

        //    this.SuspendLayout();

        //    // Form properties
        //    this.Text = "QS Layers Manager";
        //    this.ClientSize = new System.Drawing.Size(700, 500);
        //    this.StartPosition = FormStartPosition.CenterScreen;

        //    // Label and controls
        //    Label lblCategory = new Label { Text = "Category:", Left = 20, Top = 20, Width = 80 };
        //    this.cbCategory.Left = 110;
        //    this.cbCategory.Top = 20;
        //    this.cbCategory.Width = 150;
        //    this.cbCategory.DropDownStyle = ComboBoxStyle.DropDownList;



        //    Label lblB = new Label { Text = "B:", Left = 20, Top = 100, Width = 80 };
        //    this.txtB.Left = 110;
        //    this.txtB.Top = 100;
        //    this.txtB.Width = 100;

        //    Label lblH = new Label { Text = "H/THICKNESS:", Left = 20, Top = 140, Width = 80 };
        //    this.txtH.Left = 110;
        //    this.txtH.Top = 140;
        //    this.txtH.Width = 100;

        //    // Buttons
        //    this.btnAdd.Text = "Add";
        //    this.btnAdd.Left = 250;
        //    this.btnAdd.Top = 20;
        //    this.btnAdd.Width = 80;
        //    this.btnAdd.Click += this.BtnAdd_Click;

        //    this.btnUpdate.Text = "Update";
        //    this.btnUpdate.Left = 250;
        //    this.btnUpdate.Top = 60;
        //    this.btnUpdate.Width = 80;
        //    this.btnUpdate.Click += BtnUpdate_Click;

        //    this.btnDelete.Text = "Delete";
        //    this.btnDelete.Left = 250;
        //    this.btnDelete.Top = 100;
        //    this.btnDelete.Width = 80;
        //    this.btnDelete.Click += BtnDelete_Click;

        //    // CheckBox
        //    this.chkIsSlabDeducted.Text = "Is Slab Deducted";
        //    this.chkIsSlabDeducted.Left = 20;
        //    this.chkIsSlabDeducted.Top = 170;
        //    this.chkIsSlabDeducted.Width = 200;

        //    // ListView
        //    this.listViewLayers.Left = 20;
        //    this.listViewLayers.Top = 200;
        //    this.listViewLayers.Width = 640;
        //    this.listViewLayers.Height = 230;
        //    this.listViewLayers.View = View.Details;
        //    this.listViewLayers.FullRowSelect = true;
        //    this.listViewLayers.GridLines = true;

        //    // Add controls to form
        //    this.Controls.Add(lblCategory);
        //    this.Controls.Add(cbCategory);

        //    this.Controls.Add(lblB);
        //    this.Controls.Add(txtB);
        //    this.Controls.Add(lblH);
        //    this.Controls.Add(txtH);
        //    this.Controls.Add(btnAdd);
        //    this.Controls.Add(btnUpdate);
        //    this.Controls.Add(btnDelete);
        //    this.Controls.Add(listViewLayers);
        //    this.Controls.Add(chkIsSlabDeducted);

        //    // Wire form events
        //    this.Load += LayerForm_Load;

        //    this.ResumeLayout(false);
        //    this.PerformLayout();
        //}

        private void InitializeComponent()
        {
            this.cbCategory = new ComboBox();
            this.txtB = new TextBox();
            this.txtH = new TextBox();
            this.btnAdd = new Button();
            this.btnUpdate = new Button();
            this.btnDelete = new Button();
            this.listViewLayers = new ListView();
            this.chkIsSlabDeducted = new CheckBox();
            this.chkIsAreaBased = new CheckBox();
            this.chkIsMultiLineExtraction = new CheckBox();

            this.SuspendLayout();

            // Form properties
            this.Text = "QS Layers Manager";
            this.ClientSize = new System.Drawing.Size(700, 520);
            this.StartPosition = FormStartPosition.CenterScreen;

            // Label and controls
            Label lblCategory = new Label { Text = "Category:", Left = 20, Top = 20, Width = 80 };
            this.cbCategory.Left = 110;
            this.cbCategory.Top = 20;
            this.cbCategory.Width = 150;
            this.cbCategory.DropDownStyle = ComboBoxStyle.DropDownList;

            Label lblB = new Label { Text = "B:", Left = 20, Top = 100, Width = 80 };
            this.txtB.Left = 110;
            this.txtB.Top = 100;
            this.txtB.Width = 100;

            Label lblH = new Label { Text = "H/THICKNESS:", Left = 20, Top = 140, Width = 100 };
            this.txtH.Left = 130;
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

            // CheckBoxes
            this.chkIsSlabDeducted.Text = "Is Slab Deducted";
            this.chkIsSlabDeducted.Left = 20;
            this.chkIsSlabDeducted.Top = 170;
            this.chkIsSlabDeducted.Width = 200;

            this.chkIsAreaBased.Text = "Is Area Based Extraction";
            this.chkIsAreaBased.Left = 20;
            this.chkIsAreaBased.Top = 200;
            this.chkIsAreaBased.Width = 220;
            this.chkIsAreaBased.Checked = true; // default true

            this.chkIsMultiLineExtraction.Text = "Is Multi-Line Extraction";
            this.chkIsMultiLineExtraction.Left = 20;
            this.chkIsMultiLineExtraction.Top = 230;
            this.chkIsMultiLineExtraction.Width = 220;
            this.chkIsMultiLineExtraction.Checked = false; // default false

            // ListView
            this.listViewLayers.Left = 20;
            this.listViewLayers.Top = 270;
            this.listViewLayers.Width = 640;
            this.listViewLayers.Height = 230;
            this.listViewLayers.View = View.Details;
            this.listViewLayers.FullRowSelect = true;
            this.listViewLayers.GridLines = true;

            // Add controls to form
            this.Controls.Add(lblCategory);
            this.Controls.Add(cbCategory);
            this.Controls.Add(lblB);
            this.Controls.Add(txtB);
            this.Controls.Add(lblH);
            this.Controls.Add(txtH);
            this.Controls.Add(btnAdd);
            this.Controls.Add(btnUpdate);
            this.Controls.Add(btnDelete);
            this.Controls.Add(chkIsSlabDeducted);
            this.Controls.Add(chkIsAreaBased);
            this.Controls.Add(chkIsMultiLineExtraction);
            this.Controls.Add(listViewLayers);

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