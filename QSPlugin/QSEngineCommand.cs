using Autodesk.AutoCAD.Runtime;
using OfficeOpenXml;
using QSPlugin.LOGIC;
using QSPlugin.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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

        // Forms
        private test _layerForm;

       // private LayerForm _layerForm;

        private QSForm _qsForm;

        // Data
        private List<QSElement> _elements;
        public List<Building> _buildings;
        public void Initialize() {
        
         
        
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
             }

         };
        }

        public void Terminate() { }

        // =============================================
        // 🔹 LAYER MANAGEMENT COMMANDS
        // =============================================

        [CommandMethod("LAYERSMANAGER")]
        public void OpenLayerForm()
        {
            _dbManager = new DatabaseManager();
            _layerManager = new LayerManager(_dbManager);

            if (_layerForm == null || _layerForm.IsDisposed)
            {
                //HERRRRRRRRRRRRRRRRRRRRRRREEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE
              
                _layerForm = new test(_buildings);

                //_layerForm = new LayerForm();

                _layerForm.AddLayerRequested += OnAddLayer;
                _layerForm.UpdateLayerRequested += OnUpdateLayer;
                _layerForm.DeleteLayerRequested += OnDeleteLayer;
            }

            // _layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());
            Application.ShowModelessDialog(_layerForm);
            _layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());

        }
        private void OnAddLayer(object sender, LayerRecord record)
        {
            try
            {
                _layerManager.AddLayer(record);
                //_dbManager.Save<LayerRecord>(record);
                _layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());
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
                _layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());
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
                _layerForm.RefreshLayerList(_dbManager.GetAll<LayerRecord>());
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
            _dbManager = new DatabaseManager();
            _extractor = new QSExtractor(_dbManager);
            _calcEngine = new QSCalcEngine(_dbManager);
            _elements = new List<QSElement>();

            _qsForm = new QSForm();
            _qsForm.StartExtractionRequested += OnStartExtraction;
            _qsForm.FinishExtractionRequested += OnFinishExtraction;
            _qsForm.Show();
            //Application.ShowModelessDialog(_qsForm);
        }

        private void OnStartExtraction(object sender, EventArgs e)
        {
            try
            {
                Application.ShowAlertDialog("Select the objects you want to extract QS data for.");
                _elements = _extractor.ExtractQSElements();

                MessageBox.Show($"{_elements.Count} objects extracted successfully!",
                    "Extraction Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Extraction failed: " + ex.Message);
            }
        }
        private void OnFinishExtraction(object sender, EventArgs e)
        {
            try
            {
                if (_elements == null || _elements.Count == 0)
                {
                    MessageBox.Show("No elements to process. Extract first.", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _calcEngine.CalculateAll(_elements);

                foreach (var elem in _elements)
                {
                    try
                    {
                        _dbManager.Save<QSElement>(elem);
                        Debug.WriteLine("iwas here  after saving qselem");
                    }
                    catch (System.Exception ee)
                    {
                        throw new System.Exception("Error saving element ID " + elem.Id + ": " + ee.Message);

                    }
                }
                string path = ExportToExcel(_elements);

                MessageBox.Show("QS data saved and exported to Excel successfully:\n" + path,
                  "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Error in finishing QS: " + ex.Message);
            }
        }

        // =============================================
        // 🔹 EXPORT TO EXCEL
        // =============================================

        private string ExportToExcel(List<QSElement> elements)
        {
            string filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "QS_Export_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx"
            );

            ExcelPackage.License.SetNonCommercialPersonal("My Name");

            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("QS Data");
                string[] headers = {
            "Id", "Layer Name", "Handle", "Length", "Width", "Height", "Calc",
            "Building", "Floor", "Category", "Unit"
        };

                for (int i = 0; i < headers.Length; i++)
                    ws.Cells[1, i + 1].Value = headers[i];

                int row = 2;
                foreach (var e in elements)
                {
                    ws.Cells[row, 1].Value = e.Id;
                    ws.Cells[row, 2].Value = e.Layer.Name;
                    ws.Cells[row, 3].Value = e.AutoCADHandle;
                    ws.Cells[row, 4].Value = e.Length;
                    ws.Cells[row, 5].Value = e.Width;
                    ws.Cells[row, 6].Value = e.Height;
                    ws.Cells[row, 7].Value = e.Calc;
                  //  ws.Cells[row, 8].Value = e.Layer.Building.Name?? "sds";
                    ws.Cells[row, 9].Value = e.Layer.FloorName;
                    ws.Cells[row, 10].Value = e.Layer.QSCategory;
                    ws.Cells[row, 11].Value = e.Layer.Unit.ToString();
                    row++;
                }

                ws.Cells.AutoFitColumns();
                package.SaveAs(new FileInfo(filePath));
            }

            return filePath;
        }

    }
}
