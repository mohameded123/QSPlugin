using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace QSPlugin
{
    public partial class LayerForm : Form
    {
        public event EventHandler<LayerRecord> AddLayerRequested;
        public event EventHandler<LayerRecord> UpdateLayerRequested;
        public event EventHandler<LayerRecord> DeleteLayerRequested;

        private PropertyInfo[] _layerProps; // cache LayerRecord properties

        public LayerForm()
        {
            InitializeComponent();
        }

        private void LayerForm_Load(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;

            try
            {
                cbCategory.DataSource = Enum.GetValues(typeof(LayerCategory));
            }
            catch
            {
                cbCategory.DataSource = null;
            }

            // reflect LayerRecord properties
            var T = typeof(LayerRecord);
            _layerProps = T.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            // dynamically create columns
            listViewLayers.Columns.Clear();
            foreach (var prop in _layerProps)
            {
                Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument.Editor.WriteMessage(prop.Name + "-");

                listViewLayers.Columns.Add(prop.Name, 100);
            }
            //RefreshLayerList(new List<LayerRecord>());
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            var record = add_helper();
            AddLayerRequested?.Invoke(this, record);
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (listViewLayers.SelectedItems.Count == 0) return;
            var record = DeleteOrUpdateHelper();
            UpdateLayerRequested?.Invoke(this, record);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (listViewLayers.SelectedItems.Count == 0) return;
            var record = DeleteOrUpdateHelper();
            DeleteLayerRequested?.Invoke(this, record);
        }

        private LayerRecord add_helper()
        {
            var x = new LayerRecord
            {
                Category = (LayerCategory)cbCategory.SelectedItem,
                Thickness = double.TryParse(txtThickness.Text, out var t) ? t : 0,
                B = double.TryParse(txtB.Text, out var b) ? b : 0,
                H = double.TryParse(txtH.Text, out var h) ? h : 0,
                IsSlabDeducted = chkIsSlabDeducted.Checked
            };

            x.Category.GenerateLayerName(x);
            return x;
        }
        private LayerRecord DeleteOrUpdateHelper()
        {
            var record = new LayerRecord();
            var recordType = typeof(LayerRecord);
            var props = recordType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            // 1️⃣ Extract data from ListView → Dictionary<ColumnName, Value>
            Dictionary<string, string> listViewData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (listViewLayers.SelectedItems.Count > 0)
            {
                var selected = listViewLayers.SelectedItems[0];
                for (int i = 0; i < listViewLayers.Columns.Count && i < selected.SubItems.Count; i++)
                {
                    string columnName = listViewLayers.Columns[i].Text;
                    string value = selected.SubItems[i].Text;
                    listViewData[columnName] = value;
                }
            }

            // after building listViewData dictionary...
            var idProp = typeof(LayerRecord).GetProperty("Id");
            if (idProp != null && listViewData.TryGetValue("Id", out var idText) && !string.IsNullOrWhiteSpace(idText))
            {
                var idType = Nullable.GetUnderlyingType(idProp.PropertyType) ?? idProp.PropertyType;
                object parsed = null;
                if (idType == typeof(int) && int.TryParse(idText, out var ii)) parsed = ii;
                else if (idType == typeof(long) && long.TryParse(idText, out var ll)) parsed = ll;
                else if (idType == typeof(Guid) && Guid.TryParse(idText, out var gg)) parsed = gg;
                else parsed = idText; // fallback to raw string

                if (parsed != null) idProp.SetValue(record, parsed);
            }

            // 2️⃣ Build dictionary of UI controls by property name prefix (txt / cb / chk)
            //Dictionary<string, Control> uiControls = new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase);
            //foreach (Control ctrl in this.Controls)
            //{
            //    if (ctrl is TextBox || ctrl is ComboBox || ctrl is CheckBox)
            //    {
            //        string name = ctrl.Name;
            //        if (name.StartsWith("txt", StringComparison.OrdinalIgnoreCase))
            //            uiControls[name.Substring(3)] = ctrl;
            //        else if (name.StartsWith("cb", StringComparison.OrdinalIgnoreCase))
            //            uiControls[name.Substring(2)] = ctrl;
            //        else if (name.StartsWith("chk", StringComparison.OrdinalIgnoreCase))
            //            uiControls[name.Substring(3)] = ctrl;
            //    }
            //}

            // 3️⃣ Populate record using ListView + UI controls (UI overrides ListView)
            foreach (var prop in props)
            {
                object value = null;
                var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

                // A. Start with ListView value if available
                if (listViewData.TryGetValue(prop.Name, out string listValue) && !string.IsNullOrWhiteSpace(listValue))
                {
                    try
                    {
                        if (targetType.IsEnum)
                            value = Enum.Parse(targetType, listValue);
                        else
                            value = Convert.ChangeType(listValue, targetType);
                    }
                    catch { }
                }

                // B. Override with UI control value (if exists)
                //if (uiControls.TryGetValue(prop.Name, out Control ctrl))
                //{
                //    object uiValue = null;
                //    if (ctrl is TextBox txt)
                //    {
                //        if (targetType == typeof(double) || targetType == typeof(float) || targetType == typeof(decimal))
                //            uiValue = double.TryParse(txt.Text, out var d) ? d : 0;
                //        else if (targetType == typeof(int))
                //            uiValue = int.TryParse(txt.Text, out var i) ? i : 0;
                //        else
                //            uiValue = txt.Text;
                //    }
                //    else if (ctrl is ComboBox cb)
                //    {
                //        if (targetType.IsEnum)
                //            uiValue = cb.SelectedItem ?? Activator.CreateInstance(targetType);
                //        else
                //            uiValue = cb.SelectedItem;
                //    }
                //    else if (ctrl is CheckBox chk)
                //    {
                //        if (targetType == typeof(bool))
                //            uiValue = chk.Checked;
                //    }

                //    if (uiValue != null)
                //        value = uiValue; // ✅ override ListView value
                //}

                //if (value != null)
                //    prop.SetValue(record, value);

              
                    prop.SetValue(record, value);


            }
            Double t;
              Double.TryParse(txtThickness.Text , out t );
            record.Thickness = t;
            Double.TryParse(txtB.Text, out t);
            record.B = t;
            Double.TryParse(txtH.Text, out t);
            record.H = t;

            // 4️⃣ Regenerate layer name if category exists
            try
            {
                record.Category.GenerateLayerName(record);
            }
            catch { }

            return record;
        }

        //private LayerRecord delete_update_helper()
        //{
        //    if (listViewLayers.SelectedItems.Count == 0)
        //        return null;

        //    var selectedItem = listViewLayers.SelectedItems[0];

        //    // Safely parse the ID (usually in the first column)
        //    var id = 0;
        //    //if (int.TryParse(selectedItem.SubItems[0].Text, out var parsedId))
        //    //    id = parsedId;
        //    MessageBox.Show("Selected ID: " + selectedItem.SubItems[0].Text);
        //    var record = new LayerRecord
        //    {
        //        Id = selectedItem.SubItems[0].Text, // Make sure you have Id property in LayerRecord
                
        //        Category = Enum.TryParse(selectedItem.SubItems[1].Text, out LayerCategory cat) ? cat : LayerCategory.Slab,
        //        Thickness = double.TryParse(selectedItem.SubItems[2].Text, out var t) ? t : 0,
        //        B = double.TryParse(selectedItem.SubItems[3].Text, out var b) ? b : 0,
        //        H = double.TryParse(selectedItem.SubItems[4].Text, out var h) ? h : 0,
        //        IsSlabDeducted = bool.TryParse(selectedItem.SubItems[5].Text, out var slab) && slab
        //    };

        //    record.Category.GenerateLayerName(record);
        //    return record;
        //}

        public void RefreshLayerList(List<LayerRecord> layers)
        {
            if (layers == null || _layerProps == null) return;

            listViewLayers.Items.Clear();

            foreach (var layer in layers)
            {
                var values = new List<string>();

                foreach (var prop in _layerProps)
                {
                    object val = prop.GetValue(layer);
                    values.Add(val != null ? val.ToString() : "");
                }

                var item = new ListViewItem(values[0]);
                for (int i = 1; i < values.Count; i++)
                    item.SubItems.Add(values[i]);

                listViewLayers.Items.Add(item);
            }
        }
    }
}
