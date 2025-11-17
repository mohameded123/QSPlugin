using QSPlugin.MODELS;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;

namespace QSPlugin.UI
{
    public partial class Column_definition_form : Form
    {
        private string Building;
        public event EventHandler BuildingChanged;
        public event EventHandler<QSPlugin.MODELS.Column> on_add_column;
        public event EventHandler<QSPlugin.MODELS.Column> on_delete_column;
        public event EventHandler<QSPlugin.MODELS.Column> on_update_column;
       // List<Column> columns;



        private PropertyInfo[] _columnProps; // cache LayerRecord properties


        public Column_definition_form(string building, List<Column> columns)
        {
            this.Building = building ?? "";
            InitializeComponent();
            lblBuilding.Text = $"building : {this.Building}";
           // this.columns = columns;
        }

        private void btnChoose_Click(object sender, EventArgs e)
        {


        }

        private void Building_Click(object sender, EventArgs e)
        {

        }

        private void Column_definition_form_Load(object sender, EventArgs e)
        {
            var T = typeof(Column);
            _columnProps = T.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            // dynamically create columns
            lst_col.Columns.Clear();
            foreach (var prop in _columnProps)
            {
                Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument.Editor.WriteMessage(prop.Name + "-");

                lst_col.Columns.Add(prop.Name, 100);
            }
          //  RefreshColumnsList(columns);

            //RefreshLayerList(new List<LayerRecord>());

            //this.btnAdd.Click += this.BtnAdd_Click;
            //this.btnUpdate.Click += BtnUpdate_Click;
            //this.btnDelete.Click += BtnDelete_Click;


        }
        public void RefreshColumnsList(List<Column> columns)
        {
            if (columns == null || this._columnProps == null) return;

            lst_col.Items.Clear();

            foreach (var c in columns)
            {
                var values = new List<string>();

                foreach (var prop in _columnProps)
                {
                    object val = prop.GetValue(c);
                    if (prop.PropertyType == typeof(LayerCategory))
                        values.Add(val != null ? (val as LayerCategory).Code : "");
                    else
                        values.Add(val != null ? val.ToString() : "");
                }

                var item = new ListViewItem(values[0]);
                for (int i = 1; i < values.Count; i++)
                    item.SubItems.Add(values[i]);

                lst_col.Items.Add(item);
            }
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            var c = add_helper();
            this.on_add_column.Invoke(this, c);
        }

        private Column add_helper()
        {
            //var C = new Column("");
            double temp = 0.0;
            double.TryParse(txtB.Text, out temp);
            double B = temp;

            double.TryParse(txtH.Text, out temp);
            double H = temp;
            String col_name = txtprefix.Text + txtnumber.Text;
            Debug.WriteLine("Column name: " + col_name);
            Column C = new Column { Name = col_name, B = B, H = H, Building = Building };

            return C;
        }
        private Column DeleteOrUpdateHelper()
        {
            var C = new Column();
            var type = typeof(Column);
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            // 1) Extract selected row from ListView
            var listViewData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (lst_col.SelectedItems.Count > 0)
            {
                var selected = lst_col.SelectedItems[0];

                for (int i = 0; i < lst_col.Columns.Count; i++)
                {
                    string col = lst_col.Columns[i].Text;
                    string val = selected.SubItems[i].Text;
                    listViewData[col] = val;
                }
            }

            // 2) Fill object *except* UI-controlled values
            foreach (var prop in props)
            {
                //// ✅ Skip UI-overridden boolean properties
                //if (prop.Name == nameof(LayerRecord.is_area_based) ||
                //    prop.Name == nameof(LayerRecord.is_multi_line_extraction) ||
                //    prop.Name == nameof(LayerRecord.is_subtract) ||
                //    prop.Name == nameof(LayerRecord.IsSlabDeducted) ||
                //    prop.Name == nameof(LayerRecord.is_Text_extraction))
                //{
                //    continue; // do NOT load from ListView
                //}

                // ✅ Handle ID separately
                if (prop.Name == "Id")
                {
                    if (listViewData.TryGetValue("Id", out var idText) &&
                        int.TryParse(idText, out var id))
                    {
                        prop.SetValue(C, id);
                    }
                    continue;
                }

                if (!listViewData.TryGetValue(prop.Name, out string raw) || string.IsNullOrWhiteSpace(raw))
                    continue;

                object value = null;
                var target = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

                try
                {
                    if (target.IsEnum)
                    {
                        value = Enum.Parse(target, raw);
                    }
                    else if (target == typeof(LayerCategory))
                    {
                        value = CategoryRegistry.Get(raw);
                    }
                    else
                    {
                        value = Convert.ChangeType(raw, target);
                    }
                }
                catch { }

                prop.SetValue(C, value);
            }

            // 3) ✅ Override with UI controls (these always override ListView)
            double.TryParse(txtB.Text, out var b); C.B = b;
            double.TryParse(txtH.Text, out var h); C.H = h;



            return C;
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            var c = DeleteOrUpdateHelper();
            on_update_column.Invoke(this, c);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            var c = DeleteOrUpdateHelper();
            this.on_delete_column.Invoke(this, c);
        }

        private void lst_col_SelectedIndexChanged(object sender, EventArgs e)
        {
            Debug.WriteLine("iwas chnguibg");
            var C = new Column();
            var type = typeof(Column);
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            // 1) Extract selected row from ListView
            var listViewData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (lst_col.SelectedItems.Count > 0)
            {
                var selected = lst_col.SelectedItems[0];

                for (int i = 0; i < lst_col.Columns.Count; i++)
                {
                    string col = lst_col.Columns[i].Text;
                    string val = selected.SubItems[i].Text;
                    listViewData[col] = val;
                }
            }

            // 2) Fill object *except* UI-controlled values
            foreach (var prop in props)
            {
                //// ✅ Skip UI-overridden boolean properties
                //if (prop.Name == nameof(LayerRecord.is_area_based) ||
                //    prop.Name == nameof(LayerRecord.is_multi_line_extraction) ||
                //    prop.Name == nameof(LayerRecord.is_subtract) ||
                //    prop.Name == nameof(LayerRecord.IsSlabDeducted) ||
                //    prop.Name == nameof(LayerRecord.is_Text_extraction))
                //{
                //    continue; // do NOT load from ListView
                //}

                // ✅ Handle ID separately
                if (prop.Name == "Id")
                {
                    if (listViewData.TryGetValue("Id", out var idText) &&
                        int.TryParse(idText, out var id))
                    {
                        prop.SetValue(C, id);
                    }
                    continue;
                }

                if (!listViewData.TryGetValue(prop.Name, out string raw) || string.IsNullOrWhiteSpace(raw))
                    continue;

                object value = null;
                var target = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

                try
                {
                    if (target.IsEnum)
                    {
                        value = Enum.Parse(target, raw);
                    }
                    else if (target == typeof(LayerCategory))
                    {
                        value = CategoryRegistry.Get(raw);
                    }
                    else
                    {
                        value = Convert.ChangeType(raw, target);
                    }
                }
                catch { }

                prop.SetValue(C, value);
            }
            txtB.Text = C.B.ToString();
            txtH.Text = C.H.ToString();
            if (txtprefix.Text != null || txtprefix.Text != "")
            { txtprefix.Text = "C"; }
            if (C.Name != null)
                txtnumber.Text = C.Name.TrimStart(txtprefix.Text.ToCharArray());
            else 
                Debug.WriteLine("Column name is null");

        }
    }
}
