using QSPlugin.LOGIC;
using QSPlugin.MODELS;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace QSPlugin.UI
{
    public partial class test : Form
    {
        public event EventHandler<LayerRecord> AddLayerRequested;
        public event EventHandler<LayerRecord> UpdateLayerRequested;
        public event EventHandler<LayerRecord> DeleteLayerRequested;

        public event EventHandler<Building> Onbuilding_Change;

        public event EventHandler<Level> OnLevel_Change;

        public event EventHandler<LayerCat_Group> OnLayerCat_Group_change;

        public List<Building> Buildings { get; set; }

        public Building building { get; set; }
        public Level level { get; set; }
        public LayerCat_Group layercat_group { get; set; }

        public event EventHandler show_column_scedulle;

        private PropertyInfo[] _layerProps; // cache LayerRecord properties
        private List<LayerCategory> _layerCategories;
        public test(List<Building> Buildings, Building building, Level level, LayerCat_Group lg)
        {
            this.Buildings = Buildings;

            InitializeComponent();
            // Wire form events
            this.Load += LayerForm_Load;
            this.building = building;
            this.level = level;

            layercat_group = lg;
            _layerCategories = CategoryRegistry.GetAll().Where(lc => lc.Group.Equals(layercat_group)).ToList();

        }
        public void refresh_layer_cat()
        {
            //var l = CategoryRegistry.GetAll().Where(lc => lc.Group.Equals(layercat_group)).ToList();
            //_layerCategories.Clear();
            //for (int i = 0; i < l.Count; i++) { 
            //_layerCategories.Add(l[i]);
            //}

            _layerCategories = CategoryRegistry.GetAll().Where(lc => lc.Group.Equals(layercat_group)).ToList();
            cbCategory.DataSource = _layerCategories;
            cbCategory.Text = "";
            cbCategory.SelectedItem = _layerCategories.FirstOrDefault();
            cbCategory.DisplayMember = "Name";  // what shows in the dropdown
            cbCategory.ValueMember = "Code";
        }
        private void LayerForm_Load(object sender, EventArgs e)
        {
            foreach (var l in CategoryRegistry.GetAll())

                if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                    return;
            try
            {
                cbCategory.DataSource = _layerCategories;

                cbCategory.DisplayMember = "Name";  // what shows in the dropdown
                cbCategory.ValueMember = "Code";    // the internal value (optional)

                cb_unit.DataSource=QSUnit.GetValues(typeof(QSUnit)).Cast<QSUnit>().ToList();
                cb_unit.SelectedItem = QSUnit.m3;

                // filling the lists raises the change events, which overwrite building and level
                Building startBuilding = building;
                Level startLevel = level;

                cb_Building.DataSource = Buildings;
                cb_Building.DisplayMember = "Name";

                //cb_Building.SelectedItem= Buildings.FirstOrDefault();


                cb_Building.SelectedItem = startBuilding;
                cb_level.DataSource = startBuilding.Levels;

                //cb_level.SelectedItem = (cb_Building.SelectedItem as Building).Levels.FirstOrDefault();
                cb_level.SelectedItem = startLevel;


                cb_level.DisplayMember = "name";

                cb_Building.SelectedIndexChanged += (s, ee) =>
                {
                    var selectedBuilding = cb_Building.SelectedItem as Building;
                    cb_level.DataSource = selectedBuilding?.Levels;
                    cb_level.DisplayMember = "name";
                };

                CB_QS_Group.DataSource = Enum.GetValues(typeof(LayerCat_Group)).Cast<LayerCat_Group>().ToList();
            }
            catch
            {
                // cbCategory.DataSource = null;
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

            this.btnAdd.Click += this.BtnAdd_Click;
            this.btnUpdate.Click += BtnUpdate_Click;
            this.btnDelete.Click += BtnDelete_Click;

            this.chkIsAreaBased.Checked = true;

            this.chkIsMultiLineExtraction.Checked = false; // default false
            this.chkis_add_or_subtract.Checked = false; // default false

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
            x.Building = (cb_Building.SelectedItem as Building).Name;
            x.FloorName = (cb_level.SelectedItem as Level).name;
            x.is_Text_extraction = chb_is_text_extraction.Checked;
            double fromLevel;
            double toLevel;
            Double.TryParse(txt_from_level.Text, out fromLevel);
            Double.TryParse(txt_to_level.Text, out toLevel);
            x.to_level = toLevel;
            x.from_level = fromLevel;
            x.Description = rtxt_Description.Text;
            x.Unit = (QSUnit)cb_unit.SelectedItem;
            
            x.is_snapshot = chk_is_snapshot.Checked;

            x.GetBaseLayerName();

            return x;
        }
        //private LayerRecord DeleteOrUpdateHelper()
        //{
        //    var record = new LayerRecord();
        //    var recordType = typeof(LayerRecord);
        //    var props = recordType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

        //    // 1️⃣ Extract data from ListView → Dictionary<ColumnName, Value>
        //    Dictionary<string, string> listViewData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        //    if (listViewLayers.SelectedItems.Count > 0)
        //    {
        //        var selected = listViewLayers.SelectedItems[0];
        //        for (int i = 0; i < listViewLayers.Columns.Count && i < selected.SubItems.Count; i++)
        //        {
        //            string columnName = listViewLayers.Columns[i].Text;
        //            string value = selected.SubItems[i].Text;
        //            listViewData[columnName] = value;
        //        }
        //    }
        //    // after building listViewData dictionary...
        //    var idProp = typeof(LayerRecord).GetProperty("Id");
        //    if (idProp != null && listViewData.TryGetValue("Id", out var idText) && !string.IsNullOrWhiteSpace(idText))
        //    {
        //        var idType = Nullable.GetUnderlyingType(idProp.PropertyType) ?? idProp.PropertyType;
        //        object parsed = null;
        //        if (idType == typeof(int) && int.TryParse(idText, out var ii)) parsed = ii;
        //        else if (idType == typeof(long) && long.TryParse(idText, out var ll)) parsed = ll;
        //        else if (idType == typeof(Guid) && Guid.TryParse(idText, out var gg)) parsed = gg;
        //        else parsed = idText; // fallback to raw string

        //        if (parsed != null) idProp.SetValue(record, parsed);
        //    }
        //    // 3️⃣ Populate record using ListView + UI controls (UI overrides ListView)
        //    foreach (var prop in props)
        //    {
        //        object value = null;
        //        var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

        //        // A. Start with ListView value if available
        //        if (listViewData.TryGetValue(prop.Name, out string listValue) && !string.IsNullOrWhiteSpace(listValue))
        //        {
        //            try
        //            {
        //                if (targetType.IsEnum)
        //                {
        //                    value = Enum.Parse(targetType, listValue);
        //                }
        //                else if (targetType == typeof(LayerCategory))
        //                {
        //                    var cat = CategoryRegistry.Get(listValue);
        //                    value = cat; // assign the LayerCategory object itself
        //                }
        //                else
        //                {
        //                    value = Convert.ChangeType(listValue, targetType);
        //                }
        //            }
        //            catch (Exception ex)
        //            {
        //            }
        //        }

        //        prop.SetValue(record, value);

        //    }
        //    Double t;

        //    Double.TryParse(txtB.Text, out t);
        //    record.B = t;
        //    Double.TryParse(txtH.Text, out t);
        //    record.H_OR_THICKNESS = t;
        //    record.is_area_based = chkIsAreaBased.Checked;
        //    record.is_multi_line_extraction = chkIsMultiLineExtraction.Checked;
        //    record.is_subtract = chkis_add_or_subtract.Checked;
        //    record.Building = (cb_Building.SelectedItem as Building).Name;
        //    record.FloorName = (cb_level.SelectedItem as Level).name;

        //    record.is_Text_extraction = chb_is_text_extraction.Checked;


        //    double fromLevel;
        //    double toLevel;
        //    Double.TryParse(txt_from_level.Text, out fromLevel);
        //    Double.TryParse(txt_to_level.Text, out toLevel);
        //    record.to_level = toLevel;
        //    record.from_level = fromLevel;
        //    record.Description = rtxt_Description.Text;

        //    // 4️⃣ Regenerate layer name if category exists
        //    try
        //    {
        //        record.GetBaseLayerName();

        //    }
        //    catch { }

        //    return record;
        //}

        private LayerRecord DeleteOrUpdateHelper()
        {
            var record = new LayerRecord();
            var type = typeof(LayerRecord);
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            // 1) Extract selected row from ListView
            var listViewData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (listViewLayers.SelectedItems.Count > 0)
            {
                var selected = listViewLayers.SelectedItems[0];

                for (int i = 0; i < listViewLayers.Columns.Count; i++)
                {
                    string col = listViewLayers.Columns[i].Text;
                    string val = selected.SubItems[i].Text;
                    listViewData[col] = val;
                }
            }

            // 2) Fill object *except* UI-controlled values
            foreach (var prop in props)
            {
                // ✅ Skip UI-overridden boolean properties
                if (prop.Name == nameof(LayerRecord.is_area_based) ||
                    prop.Name == nameof(LayerRecord.is_multi_line_extraction) ||
                    prop.Name == nameof(LayerRecord.is_subtract) ||
                    prop.Name == nameof(LayerRecord.IsSlabDeducted) ||
                    prop.Name == nameof(LayerRecord.is_Text_extraction))
                {
                    continue; // do NOT load from ListView
                }

                // ✅ Handle ID separately
                if (prop.Name == "Id")
                {
                    if (listViewData.TryGetValue("Id", out var idText) &&
                        int.TryParse(idText, out var id))
                    {
                        prop.SetValue(record, id);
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

                prop.SetValue(record, value);
            }

            // 3) ✅ Override with UI controls (these always override ListView)
            double.TryParse(txtB.Text, out var b); record.B = b;
            double.TryParse(txtH.Text, out var h); record.H_OR_THICKNESS = h;

            record.is_area_based = chkIsAreaBased.Checked;
            record.is_multi_line_extraction = chkIsMultiLineExtraction.Checked;
            record.is_subtract = chkis_add_or_subtract.Checked;
            record.IsSlabDeducted = chkIsSlabDeducted.Checked;
            record.is_Text_extraction = chb_is_text_extraction.Checked;

            record.Building = (cb_Building.SelectedItem as Building)?.Name;
            record.FloorName = (cb_level.SelectedItem as Level)?.name;

            double.TryParse(txt_from_level.Text, out var fromLevel); record.from_level = fromLevel;
            double.TryParse(txt_to_level.Text, out var toLevel); record.to_level = toLevel;

            record.Description = rtxt_Description.Text;
            record.Unit = (QSUnit)cb_unit.SelectedItem;

            record.snap_date = dateTimePicker1.Value;
            //  record.is_snapshot = chk_is_snapshot.Checked;

            record.snap_date = record.is_snapshot ? dateTimePicker1.Value : DateTime.MinValue;


            // 4) Re-generate layer name (optional)
            try { record.GetBaseLayerName(); } catch { }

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

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }

        private void cb_Building_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!(cb_Building.SelectedItem is Building selected)) return;
            building = selected;
            Onbuilding_Change?.Invoke(this, selected);
        }

        private void cb_level_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!(cb_level.SelectedItem is Level selected)) return;
            level = selected;
            OnLevel_Change?.Invoke(this, selected);
        }

        private void label7_Click(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void listViewLayers_SelectedIndexChanged(object sender, EventArgs e)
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
            }

            cbCategory.SelectedItem = record.Category;
            chkIsSlabDeducted.Checked = record.IsSlabDeducted;
            chkIsAreaBased.Checked = record.is_area_based;
            chkIsMultiLineExtraction.Checked = record.is_multi_line_extraction;
            chkis_add_or_subtract.Checked = record.is_subtract;


            txtB.Text = record.B.ToString();
            txtH.Text = record.H_OR_THICKNESS.ToString();

            txt_from_level.Text = record.from_level.ToString();
            txt_to_level.Text = record.to_level.ToString();


            rtxt_Description.Text = record.Description;

            chb_is_text_extraction.Checked = record.is_Text_extraction;
            cb_unit.SelectedItem = record.Unit;
        }

        private void CB_QS_Group_SelectedIndexChanged(object sender, EventArgs e)
        {
            var selected = (CB_QS_Group.SelectedItem);
            layercat_group = (LayerCat_Group)selected;
            if (selected != null)
            {

                refresh_layer_cat();



                cbCategory.SelectedItem = _layerCategories.FirstOrDefault<LayerCategory>();
                // cbCategory.DataSource = _layerCategories;
                OnLayerCat_Group_change.Invoke(this, (LayerCat_Group)selected);

            }

        }

        private void btn_show_columns_Click(object sender, EventArgs e)
        {
            show_column_scedulle.Invoke(this, new EventArgs());
        }

        private void label10_Click(object sender, EventArgs e)
        {

        }

        private void cb_unit_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void btn_create_snapshot_Click(object sender, EventArgs e)
        {

        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {

        }
    }
}
