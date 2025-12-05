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

                    refresh_layers();
                    _layerForm.RefreshLayerList(layers);

                    refresh_layers();
                    _layerForm.RefreshLayerList(layers);
                    Debug.WriteLine("command ui props synch check" + this.building.Name);
                    var all = _dbManager.GetAll<QSElement>()
                  .Where(e => e.Layer.Building == building?.Name && e.Layer.FloorName == level?.name)
                  .ToList();

                    if (level == null && building.Levels.Count > 0)
                    {
                        level = building.Levels[0];
                    }
                    _calcEngine = new QSCalcEngine(_dbManager, extractionunit.mm, this.building.Name, this.level.name);

                    _watcher = new AutoCADWatcher(_dbManager, _calcEngine, this.building, this.level, all);

                };
                _layerForm.OnLevel_Change += (s, l) =>
                {
                    level = l;
                    refresh_layers();
                    _layerForm.RefreshLayerList(layers);

                    var all = _dbManager.GetAll<QSElement>()
                     .Where(e => e.Layer.Building == building?.Name && e.Layer.FloorName == level?.name)
                     .ToList();

                    _calcEngine = new QSCalcEngine(_dbManager, extractionunit.mm, this.building.Name, this.level.name);


                    _watcher = new AutoCADWatcher(_dbManager, _calcEngine, this.building, this.level, all);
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
        public void refresh_layers()
        {
        
            layers = _dbManager.GetAll<LayerRecord>().Where<LayerRecord>((ll) => {  return ll.Building == building.Name && ll.FloorName == level.name && ll.Category.Group.Equals(layercat_group); }).ToList();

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
                _layerManager.RenameLayerRobust(record);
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
                string failedReason;
                _layerManager.DeleteLayer(record, out failedReason);
                MessageBox.Show(failedReason + "   " + record.Id + "  " + record.Name + "  " + record.AutoCADHandle);
                MessageBox.Show("Deleting from " + record.Name);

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

            _qsForm = new QSForm(_watcher.IsWatching);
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
                Application.ShowAlertDialog("Select the objects you want to extract QS data for.");
                Extracted_elements = _extractor.ExtractQSElements(e);

                MessageBox.Show($"{_elements.Count} objects extracted successfully!",
                    "Extraction Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Extraction failed: " + ex.Message);
            }
        }
        private void OnFinishExtraction(object sender, extractionunit e)
        {
            //try
            //{
                if (Extracted_elements == null || Extracted_elements.Count == 0)
                {
                    MessageBox.Show("No elements to process. Extract first.", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _elements = _dbManager.GetAll<QSElement>()
                    .Where(ei => ei.Layer.Building == building?.Name && ei.Layer.FloorName == level?.name && ei.Layer.Category.Group.Equals(this.layercat_group))
                    .ToList();
                   ExportToExcel(_elements);
                    return;
                }

                _calcEngine.CalculateAll(Extracted_elements);

                foreach (var elem in Extracted_elements)
                {
                    try
                    {
                        _dbManager.Save<QSElement>(elem);

                    }
                    catch (System.Exception ee)
                    {
                        throw new System.Exception("Error saving element ID " + elem.Id + ": " + ee.Message);

                    }
                }
                _elements = _dbManager.GetAll<QSElement>()
                    .Where(ei => ei.Layer.Building == building?.Name && ei.Layer.FloorName == level?.name &&ei.Layer.Category.Group.Equals(this.layercat_group))
                    .ToList();
                string path = ExportToExcel(_elements);

                MessageBox.Show("QS data saved and exported to Excel successfully:\n" + path,
                  "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            //}
            //catch (System.Exception ex)
            //{
            //    MessageBox.Show("Error in finishing QS: " + ex.Message);
            //}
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
            "Building", "Floor", "Category", "Unit"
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
                    ws.Cells[row, 11].Value = e.Layer.QSCategory;
                    ws.Cells[row, 12].Value = e.Layer.Description;
                    ws.Cells[row, 13].Value = e.Layer.Unit.ToString();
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
            _watcher.IsWatching = e;


            try
            {
                //if (_watcher == null) InitWatcher();

                if (_watcher.IsWatching)
                {
                    _watcher.StartWatching();
                }
                else
                {

                    _watcher.StopWatching();
                }

                //UpdateWatcherButtonText();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Watcher toggle error: " + ex.Message);
            }
        }

        //private void UpdateWatcherButtonText()
        //{
        //    if (btnToggleWatcher == null) return;
        //    btnToggleWatcher.Text = _watcher != null && _watcher.IsWatching ? "Stop Live Sync" : "Start Live Sync";
        //}

    }
}
