using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace QSPlugin
{
    public partial class QSLayerForm : Form
    {
        public string SelectedCategory { get; private set; }
        public double? Thickness { get; private set; }
        public double? Breadth { get; private set; }
        public double? Height { get; private set; }
        public double? Width { get; private set; }
        public bool SubtractMainSlab { get; private set; } = true;
        public bool IsNegative { get; private set; } = false;
        public bool IsConfirmed { get; private set; } = false;

        public QSLayerForm()
        {
         
            SetupForm();
        }

        private ComboBox cbCategory;
        private Label lblThickness, lblBreadth, lblHeight, lblWidth;
        private TextBox txtThickness, txtBreadth, txtHeight, txtWidth;
        private CheckBox chkSubtractMain, chkIsNegative;
        private Button btnOK, btnCancel;

        private void SetupForm()
        {
            this.Text = "QS Layer Input";
            this.Width = 400;
            this.Height = 300;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterScreen;

            // Category dropdown
            cbCategory = new ComboBox { Left = 20, Top = 20, Width = 150 };
            cbCategory.Items.AddRange(new string[]
            {
                "Main Slab", "Slab", "Beam", "Drop Panel", "Landing", "Stairs", "(-) Openings"
            });
            cbCategory.SelectedIndexChanged += CbCategory_SelectedIndexChanged;
            cbCategory.SelectedIndex = 0;
            this.Controls.Add(cbCategory);

            // Thickness
            lblThickness = new Label { Left = 20, Top = 60, Text = "Thickness:" };
            txtThickness = new TextBox { Left = 120, Top = 60, Width = 100 };
            this.Controls.Add(lblThickness);
            this.Controls.Add(txtThickness);

            // Breadth
            lblBreadth = new Label { Left = 20, Top = 90, Text = "Breadth:" };
            txtBreadth = new TextBox { Left = 120, Top = 90, Width = 100 };
            this.Controls.Add(lblBreadth);
            this.Controls.Add(txtBreadth);

            // Height
            lblHeight = new Label { Left = 20, Top = 120, Text = "Height:" };
            txtHeight = new TextBox { Left = 120, Top = 120, Width = 100 };
            this.Controls.Add(lblHeight);
            this.Controls.Add(txtHeight);

            // Width
            lblWidth = new Label { Left = 20, Top = 150, Text = "Width:" };
            txtWidth = new TextBox { Left = 120, Top = 150, Width = 100 };
            this.Controls.Add(lblWidth);
            this.Controls.Add(txtWidth);

            // Checkboxes
            chkSubtractMain = new CheckBox { Left = 20, Top = 180, Text = "Subtract Main Slab (Beam/Slab)", Checked = true };
            chkIsNegative = new CheckBox { Left = 20, Top = 210, Text = "Negative Layer (Openings)" };
            this.Controls.Add(chkSubtractMain);
            this.Controls.Add(chkIsNegative);

            // Buttons
            btnOK = new Button { Left = 50, Top = 240, Width = 100, Text = "OK" };
            btnCancel = new Button { Left = 200, Top = 240, Width = 100, Text = "Cancel" };
            btnOK.Click += BtnOK_Click;
            btnCancel.Click += BtnCancel_Click;
            this.Controls.Add(btnOK);
            this.Controls.Add(btnCancel);

            UpdateInputFields();
        }

        private void CbCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateInputFields();
        }

        private void UpdateInputFields()
        {
            string category = cbCategory.SelectedItem.ToString();

            // Enable/disable input fields based on category
            lblThickness.Visible = txtThickness.Visible =
                category == "Main Slab" || category == "Slab" || category == "Drop Panel" || category == "Landing" || category == "(-) Openings";

            lblBreadth.Visible = txtBreadth.Visible = category == "Beam";
            lblHeight.Visible = txtHeight.Visible = category == "Beam";
            lblWidth.Visible = txtWidth.Visible = category == "Stairs";

            chkSubtractMain.Visible = category == "Beam" || category == "Slab";
            chkSubtractMain.Checked = true;

            chkIsNegative.Visible = category == "(-) Openings";
            chkIsNegative.Checked = category == "(-) Openings";
        }

        private void BtnOK_Click(object sender, EventArgs e)
        {
            SelectedCategory = cbCategory.SelectedItem.ToString();
            IsNegative = chkIsNegative.Checked;
            SubtractMainSlab = chkSubtractMain.Checked;

            double temp;
            Thickness = double.TryParse(txtThickness.Text, out temp) ? temp : (double?)null;
            Breadth = double.TryParse(txtBreadth.Text, out temp) ? temp : (double?)null;
            Height = double.TryParse(txtHeight.Text, out temp) ? temp : (double?)null;
            Width = double.TryParse(txtWidth.Text, out temp) ? temp : (double?)null;

            IsConfirmed = true;
            this.Close();
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            IsConfirmed = false;
            this.Close();
        }
    }
}
