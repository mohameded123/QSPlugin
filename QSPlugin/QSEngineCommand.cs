using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using OfficeOpenXml;
using QSPlugin.LOGIC;
using QSPlugin.MODELS;
using QSPlugin.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Application = Autodesk.AutoCAD.ApplicationServices.Application;
using Column = QSPlugin.MODELS.Column;

[assembly: CommandClass(typeof(QSPlugin.QSEngineCommand))]

namespace QSPlugin
{
    public class QSEngineCommand : IExtensionApplication
    {
        // Core managers
        private DatabaseManager _dbManager;
        private LayerManager _layerManager;
        private QSExtractor _extractor;
        private QSCalcEngine _calcEngine;
        private AutoCADWatcher _watcher;

        // Forms
        private test _layerForm;

        // private LayerForm _layerForm;

        private QSForm _qsForm;

        // Data
        private List<QSElement> _elements;
        private List<QSElement> Extracted_elements;

        public List<Building> _buildings;

        public List<LayerRecord> layers;

        public Building building;
        public Level level;

        public static List<Column> columns;

        public LayerCat_Group layercat_group;
        public void Initialize()
        {

        }
        public void ID_db_sentisizer()
        {


            foreach (LayerRecord layer in layers)
            {
                layer.Name = layer.GetBaseLayerName();
                _dbManager.Update<LayerRecord>(layer);

            }


        }
        public QSEngineCommand()
        {

            _buildings = new List<Building>()
         {

             new Building(){
             Name = "RB" , Levels = new List<Level>(){ new Level() {name = "Ground" , levels = new List<double>() {13.4} }, new Level() { name = "First", levels = new List<double>() { 16.9 } } }
             },
             new Building(){
             Name = "LB" , Levels = new List<Level>(){ new Level() {name = "Ground" , levels = new List<double>() {13.4} }, new Level() { name = "First", levels = new List<double>() { 16.9 } } }
             } ,
              new Building(){
             Name = "GR01" , Levels = new List<Level>(){ new Level() {name = "Ground" , levels = new List<double>() {13.4} }, new Level() { name = "First", levels = new List<double>() { 16.9 } } }
             } ,
               new Building(){
             Name = "GR02" , Levels = new List<Level>(){ new Level() {name = "Ground" , levels = new List<double>() {13.4} }, new Level() { name = "First", levels = new List<double>() { 16.9 } } }
             } ,
                new Building(){
             Name = "GR03 part1" , Levels = new List<Level>(){ new Level() {name = "Ground" , levels = new List<double>() {13.4} }, new Level() { name = "First", levels = new List<double>() { 16.9 } } }
             },  new Building(){
             Name = "GR03 part2" , Levels = new List<Level>(){ new Level() {name = "Ground" , levels = new List<double>() {13.4} }, new Level() { name = "First", levels = new List<double>() { 16.9 } } }
             } , new Building(){
             Name = "PLAZA" , Levels = new List<Level>(){ new Level() {name = "BASEMENT" , levels = new List<double>() {13.4} }, new Level() { name = "GROUND", levels = new List<double>() { 16.9 } } }
             }



         };
            this.building = _buildings.FirstOrDefault();
            this.level = building.Levels.FirstOrDefault();

            _dbManager = new DatabaseManager();
            layers = _dbManager.GetAll<LayerRecord>().Where<LayerRecord>((l) => l.Building == building.Name && l.FloorName == level.name).ToList();

            _layerManager = new LayerManager(_dbManager);
            _extractor = new QSExtractor(_dbManager);
            _calcEngine = new QSCalcEngine(_dbManager, extractionunit.mm);
            layercat_group = LayerCat_Group.Slab;
            columns = _dbManager.GetAll<Column>();
            foreach (var col in columns)
            {
                Debug.WriteLine("column loaded at init :" + col.Name);
            }
            //  ID_db_sentisizer(); 

        }

        public void Terminate() { }

        // =============================================
        // 🔹 LAYER MANAGEMENT COMMANDS
        // =============================================

        [CommandMethod("LAYERSMANAGER")]
        public void OpenLayerForm()
        {

            if (_layerForm == null || _layerForm.IsDisposed)
            {
                _layerForm = new test(_buildings, building, level, this.layercat_group);

                //_layerForm = new LayerForm();

                _layerForm.AddLayerRequested += OnAddLayer;
                _layerForm.UpdateLayerRequested += OnUpdateLayer;
                _layerForm.DeleteLayerRequested += OnDeleteLayer;
                _layerForm.Onbuilding_Change += (s, b) =>
                {
                    building = b;
                    level = b.Levels.FirstOrDefault(); // the level list also goes back to its first item
                    refresh_layers();
                    ResetWatcher();
                };
                _layerForm.OnLevel_Change += (s, l) =>
                {
                    level = l;
                    refresh_layers();
                    ResetWatcher();
                };
                _layerForm.OnLayerCat_Group_change += (s, l) =>
                {
                    this.layercat_group = l;
                    refresh_layers();
                };
                _layerForm.show_column_scedulle += this.show_column_schedule;

            }

            // _layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());
            Application.ShowModelessDialog(_layerForm);
            _layerForm.RefreshLayerList(layers);

        }
        // The live sync follows the building and level chosen in the layers window
        private void ResetWatcher()
        {
            bool wasWatching = _watcher != null && _watcher.IsWatching;
            _watcher?.StopWatching();
            _watcher = new AutoCADWatcher(_dbManager, _calcEngine, building, level);

            if (!wasWatching) return;
            try
            {
                _watcher.StartWatching();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Live sync stopped: " + ex.Message);
                _qsForm?.SetWatching(false);
            }
        }

        public void refresh_layers()
        {
        
            layers = _dbManager.GetAll<LayerRecord>().Where<LayerRecord>((ll) => {  return ll.Building == building.Name && ll.FloorName == level.name && ll.Category?.Group == layercat_group; }).ToList();

            _layerForm.RefreshLayerList(layers);


        }
        public void show_column_schedule(object sender, EventArgs e)
        {

            var c_f = new Column_definition_form(this.building.Name, columns);
            c_f.on_add_column += (s, col) =>
            {
                try
                {
                    _dbManager.Save<Column>(col);
                    columns = _dbManager.GetAll<Column>();
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show("Error adding column: " + ex.Message);
                }
                
                c_f.RefreshColumnsList(columns);
            };
            c_f.on_update_column += (s, col) =>
            {
                try
                {
                    _dbManager.Update<Column>(col);
                    columns = _dbManager.GetAll<Column>();
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show("Error updating column: " + ex.Message);
                }
                c_f.RefreshColumnsList(columns);
            };
            c_f.on_delete_column += (s, col) =>
            {
                try
                {
                    _dbManager.Delete<Column>(col);
                    columns = _dbManager.GetAll<Column>();
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show("Error deleting column: " + ex.Message);
                }
                c_f.RefreshColumnsList(columns);
            };
              //c_f.ShowDialog();
            Application.ShowModelessDialog(c_f);

            c_f.RefreshColumnsList(columns);


        }
        private void OnAddLayer(object sender, LayerRecord record)
        {
            try
            {
                _layerManager.AddLayer(record);
                //_dbManager.Save<LayerRecord>(record);
                refresh_layers();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Error adding layer: " + ex.Message);
            }
        }

        private void OnUpdateLayer(object sender, LayerRecord record)
        {
            try
            {
                // Saved lengths cannot be turned into areas or labels, so those objects must be measured again
                var quantities = _dbManager.GetAll<QSElement>().Where(q => q.Layer?.Id == record.Id
                    && (q.Layer.is_area_based != record.is_area_based || q.Layer.is_Text_extraction != record.is_Text_extraction)).ToList();
                if (quantities.Count > 0 && MessageBox.Show(
                        $"You changed how layer {record.Name} is measured. Its {quantities.Count} saved quantities will be deleted, and you will need to extract them again.\n\nContinue?",
                        "Update layer", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                _layerManager.RenameLayerRobust(record);
                foreach (var quantity in quantities)
                    _dbManager.Delete(quantity);
                _dbManager.Update<LayerRecord>(record);
                // _layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());
                refresh_layers();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Error updating layer: " + ex.Message);
            }
        }

        private void OnDeleteLayer(object sender, LayerRecord record)
        {
            try
            {
                var quantities = _dbManager.GetAll<QSElement>().Where(q => q.Layer?.Id == record.Id).ToList();
                string question = $"Delete layer {record.Name}?";
                if (quantities.Count > 0)
                    question += $"\n\nIts {quantities.Count} saved quantities will be deleted too.";
                if (MessageBox.Show(question, "Delete layer", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                if (!_layerManager.DeleteLayer(record, out string failReason))
                {
                    MessageBox.Show("Layer not deleted. " + failReason);
                    return;
                }

                foreach (var quantity in quantities)
                    _dbManager.Delete(quantity);
                _dbManager.Delete<LayerRecord>(record);
                //_layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());
                refresh_layers();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Error deleting layer: " + ex.Message);
            }
            //  _layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());
        }

        // =============================================
        // 🔹 QS EXTRACTION & EXPORT COMMANDS
        // =============================================

        [CommandMethod("QSSTART")]
        public void StartQS()
        {

            _elements = new List<QSElement>();

            if (_watcher == null)
                ResetWatcher();

            _qsForm = new QSForm(_watcher.IsWatching, _calcEngine.ex_unit);
            _qsForm.StartExtractionRequested += OnStartExtraction;
            _qsForm.FinishExtractionRequested += OnFinishExtraction;

            _qsForm.On_extraction_unit_change += (o, ex_unit) =>
            {
                this._calcEngine.ex_unit = ex_unit;
            };

            _qsForm.On_toggle_watcher += this.on_toogle_watching;
            _qsForm.Show();
            //Application.ShowModelessDialog(_qsForm);
        }
       

        private void OnStartExtraction(object sender, extractionunit e)
        {
            try
            {
                // Quantities are stored per drawing file, so the file must have a name
                if (!Application.DocumentManager.MdiActiveDocument.IsNamedDrawing)
                {
                    MessageBox.Show("Save the drawing first, then extract.");
                    return;
                }

                Application.ShowAlertDialog("Select the objects you want to extract QS data for.");
                Extracted_elements = _extractor.ExtractQSElements();

                MessageBox.Show($"{Extracted_elements.Count} objects extracted successfully!",
                    "Extraction Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Extraction failed: " + ex.Message);
            }
        }
        private void OnFinishExtraction(object sender, extractionunit e)
        {
            try
            {
                _calcEngine.ex_unit = e;
                var notes = new List<string>();

                if (Extracted_elements != null && Extracted_elements.Count > 0)
                {
                    var calculated = _calcEngine.CalculateAll(Extracted_elements);
                    notes.AddRange(_calcEngine.Warnings);

                    ReplaceRenamedDrawing(calculated);
                    _dbManager.SaveExtracted(calculated);

                    // Those that failed stay, so Finish can be pressed again after fixing the cause
                    Extracted_elements = Extracted_elements.Except(calculated).ToList();

                    int other = calculated.Count(q => !IsInCurrentView(q));
                    if (other > 0)
                        notes.Add($"{other} saved quantities belong to another building, level or group and are not in this Excel file");
                }

                int removed = RemoveMissingObjects();
                if (removed > 0)
                    notes.Add($"{removed} quantities removed: their objects are no longer on a QS layer in this drawing");

                _elements = _dbManager.GetAll<QSElement>().Where(IsInCurrentView).ToList();
                if (_elements.Count > 0)
                {
                    // Layer sizes, the main slab or the column schedule may have changed since these were saved
                    var before = _elements.ToDictionary(q => q.Id, q => q.Calc);
                    foreach (var elem in _calcEngine.CalculateAll(_elements))
                        if (elem.Calc != before[elem.Id])
                            _dbManager.Save(elem);
                    notes.AddRange(_calcEngine.Warnings);
                }

                string message = _elements.Count > 0
                    ? $"{_elements.Count} quantities exported to Excel:\n{ExportToExcel(_elements)}"
                    : $"No quantities for {building.Name} / {level.name} / {layercat_group}. Extract first.";

                notes = notes.Distinct().ToList();
                if (notes.Count > 0)
                    message += "\n\nPlease check:\n- " + string.Join("\n- ", notes.Take(15));
                if (notes.Count > 15)
                    message += $"\n... and {notes.Count - 15} more";

                MessageBox.Show(message, "QS", MessageBoxButtons.OK,
                    notes.Count > 0 || _elements.Count == 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Error in finishing QS: " + ex.Message);
            }
        }

        private bool IsInCurrentView(QSElement q)
            => q.Layer?.Category != null && q.Layer.Building == building.Name
               && q.Layer.FloorName == level.name && q.Layer.Category.Group == layercat_group;

        // A drawing saved under a new name (a revision) contains the same objects again.
        // Without this check they would be counted twice.
        private void ReplaceRenamedDrawing(List<QSElement> measured)
        {
            var saved = _dbManager.GetAll<QSElement>().Where(q => q.Layer != null && !string.IsNullOrEmpty(q.Drawing)).ToList();
            var byHandle = measured.ToDictionary(q => q.AutoCADHandle);

            var copies = saved.Where(q => q.AutoCADHandle != null
                    && byHandle.TryGetValue(q.AutoCADHandle, out var m)
                    && q.Layer.Id == m.Layer.Id
                    && !string.Equals(q.Drawing, m.Drawing, StringComparison.OrdinalIgnoreCase))
                .GroupBy(q => q.Drawing, StringComparer.OrdinalIgnoreCase);

            foreach (var copy in copies)
            {
                var answer = MessageBox.Show(
                    $"{copy.Count()} of these objects were already measured in another file:\n{copy.Key}\n\n" +
                    "Is this drawing a new version of that file?\n\n" +
                    "Yes: this file replaces the old one.\nNo: keep both, they will be added together.",
                    "Same objects in two drawings", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (answer != DialogResult.Yes) continue;

                // Hand everything measured in the old file over to the new one. SaveExtracted then updates the
                // objects just measured, and RemoveMissingObjects drops those erased in the new version.
                foreach (var old in saved.Where(q => string.Equals(q.Drawing, copy.Key, StringComparison.OrdinalIgnoreCase)))
                {
                    old.Drawing = measured[0].Drawing;
                    _dbManager.Save(old);
                }
            }
        }

        // Deletes the quantities of objects that were erased, or moved off the QS layers, since they were measured
        private int RemoveMissingObjects()
        {
            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null || !doc.IsNamedDrawing) return 0;

            var layerIds = new HashSet<int>(_dbManager.GetAll<LayerRecord>().Select(l => l.Id));
            var saved = _dbManager.GetAll<QSElement>()
                .Where(q => string.Equals(q.Drawing, doc.Name, StringComparison.OrdinalIgnoreCase)).ToList();
            int removed = 0;

            using (var tr = doc.TransactionManager.StartOpenCloseTransaction())
            {
                foreach (var q in saved)
                {
                    var handle = new Handle(Convert.ToInt64(q.AutoCADHandle, 16));
                    bool exists = doc.Database.TryGetObjectId(handle, out ObjectId id) && !id.IsErased
                        && tr.GetObject(id, OpenMode.ForRead) is Entity ent
                        && layerIds.Contains(LayerRecord.ExtractIdFromLayerName(ent.Layer));
                    if (exists) continue;

                    _dbManager.Delete(q);
                    removed++;
                }
                tr.Commit();
            }

            return removed;
        }

        // =============================================
        // 🔹 EXPORT TO EXCEL
        // =============================================

        private string ExportToExcel(List<QSElement> elements)
        {
            string filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "QS_Export_" +$"{this.building.Name+this.level.name}"+ DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx"
            );

            ExcelPackage.License.SetNonCommercialPersonal("My Name");

            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("QS Data");
                string[] headers = {
            "Id", "elem_name" , "Layer Name", "Handle", "Length", "Width", "Height", "Calc",
            "Building", "Floor", "Category", "Description", "Unit", "Drawing"
        };

                for (int i = 0; i < headers.Length; i++)
                    ws.Cells[1, i + 1].Value = headers[i];

                int row = 2;
                foreach (var e in elements)
                {
                    ws.Cells[row, 1].Value = e.Id;
                    ws.Cells[row, 2].Value = e.Name;
                    ws.Cells[row, 3].Value = e.Layer.Name;
                    ws.Cells[row, 4].Value = e.AutoCADHandle;
                    ws.Cells[row, 5].Value = e.Length;
                    ws.Cells[row, 6].Value = e.Width;
                    ws.Cells[row, 7].Value = e.Height;
                    ws.Cells[row, 8].Value = e.Calc;
                    ws.Cells[row, 9].Value = e.Layer.Building;
                    ws.Cells[row, 10].Value = e.Layer.FloorName;
                    ws.Cells[row, 11].Value = e.Layer.Category.Name;
                    ws.Cells[row, 12].Value = e.Layer.Description;
                    ws.Cells[row, 13].Value = e.Layer.Category.ResultUnit(e.Layer).ToString();
                    ws.Cells[row, 14].Value = e.Drawing;
                    row++;
                }

                ws.Cells.AutoFitColumns();
                package.SaveAs(new FileInfo(filePath));
            }

            return filePath;
        }

        // =============================================watcher         // 🔹 AUTO CAD WATCHER COMMANDS

        //private void InitWatcher()
        //{
        //    _db = new DatabaseManager();
        //    _elements = _db.GetAll<QSElement>(); // or new List<QSElement>() if you prefer
        //    _watcher = new AutoCADWatcher(_db, _elements);
        //    UpdateWatcherButtonText();
        //}

        private void on_toogle_watching(object sender, bool e)
        {
            try
            {
                if (e)
                    _watcher.StartWatching();
                else
                    _watcher.StopWatching();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Watcher toggle error: " + ex.Message);
            }

            _qsForm.SetWatching(_watcher.IsWatching);
        }

        //private void UpdateWatcherButtonText()
        //{
        //    if (btnToggleWatcher == null) return;
        //    btnToggleWatcher.Text = _watcher != null && _watcher.IsWatching ? "Stop Live Sync" : "Start Live Sync";
        //}

    }
}
