using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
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
                cbCategory.DataSource = CategoryRegistry.GetAll();
                cbCategory.DisplayMember = "Name";  // what shows in the dropdown
                cbCategory.ValueMember = "Code";    // the internal value (optional)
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

                B = double.TryParse(txtB.Text, out var b) ? b : 0,
                H_OR_THICKNESS = double.TryParse(txtH.Text, out var h) ? h : 0,
                IsSlabDeducted = chkIsSlabDeducted.Checked
            };
            x.is_area_based = chkIsAreaBased.Checked;
            x.is_multi_line_extraction = chkIsMultiLineExtraction.Checked;
            x.is_subtract = chkis_add_or_subtract.Checked;
            x.GetBaseLayerName();
            Debug.WriteLine("THE LAYER CAT CODE IS HELLO FROM THE UI ======   " + x.Category.Code);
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
                        {
                            value = Enum.Parse(targetType, listValue);
                        }
                        else if (targetType == typeof(LayerCategory))
                        {
                            var cat = CategoryRegistry.Get(listValue);
                            value = cat; // assign the LayerCategory object itself
                        }
                        else
                        {
                            value = Convert.ChangeType(listValue, targetType);
                        }
                    }
                    catch (Exception ex)
                    {
                    }
                }

                prop.SetValue(record, value);
                prop.SetValue(record, value);
            }
            Double t;

            Double.TryParse(txtB.Text, out t);
            record.B = t;
            Double.TryParse(txtH.Text, out t);
            record.H_OR_THICKNESS = t;
            record.is_area_based = chkIsAreaBased.Checked;
            record.is_multi_line_extraction = chkIsMultiLineExtraction.Checked;
            record.is_subtract = chkis_add_or_subtract.Checked;

            // 4️⃣ Regenerate layer name if category exists
            try
            {
                record.GetBaseLayerName();

            }
            catch { }

            return record;
        }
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
                    if (prop.PropertyType == typeof(LayerCategory))
                        values.Add(val != null ? (val as LayerCategory).Code : "");
                    else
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
