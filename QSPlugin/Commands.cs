using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using System;

namespace QSPlugin
{
    public class Commands : IExtensionApplication
    {
        public void Initialize()
        {
            Application.DocumentManager.MdiActiveDocument.Editor.WriteMessage(
                "\n✅ QS Plugin loaded successfully. Type QSLAYER to start."
            );
        }

        public void Terminate()
        {
            // Nothing special on terminate
        }

        [CommandMethod("QSLAYER")]
        public void CreateQSLayersCommand()
        {
            try
            {
                Document doc = Application.DocumentManager.MdiActiveDocument;
                Editor ed = doc.Editor;

                // Step 1: Show input dialog (WinForms)
                using (QSLayerForm form = new QSLayerForm())
                {
                    Application.ShowModalDialog(form);

                    if (!form.IsConfirmed)
                    {
                        ed.WriteMessage("\n⛔ Operation canceled by user.");
                        return;
                    }

                    // Step 2: Get inputs
                    string category = form.SelectedCategory;
                    double? thickness = form.Thickness;
                    double? breadth = form.Breadth;
                    double? height = form.Height;
                    double? width = form.Width;
                    bool subtractMainSlab = form.SubtractMainSlab;
                    bool isNegative = form.IsNegative;

                    // Step 3: Create layer name
                    string layerName = GenerateLayerName(category, thickness, breadth, height, width);

                    // Step 4: Create the layer in AutoCAD
                    LayerManager layerManager = new LayerManager();
                    DatabaseManager dbManager = new DatabaseManager();

                    layerManager.CreateQSLayers(); // ensures base QS layers exist
                    layerManager.SetCurrentLayer(layerName);

                    // Step 5: Record in database
                    dbManager.InsertLayerRecord(layerName, category, thickness, breadth, height, width, 0, isNegative, subtractMainSlab);

                    ed.WriteMessage($"\n✅ Layer '{layerName}' created successfully and stored in the database.");
                }
            }
            catch (System.Exception ex)
            {
                Application.DocumentManager.MdiActiveDocument.Editor.WriteMessage($"\n❌ Error: {ex.Message}");
            }
        }

        private string GenerateLayerName(string category, double? thickness, double? breadth, double? height, double? width)
        {
            switch (category.ToLower())
            {
                case "slab":
                case "main slab":
                case "drop panel":
                case "landing":
                    return $"{category}_{thickness}";

                case "beam":
                    return $"{category}_{breadth}x{height}";

                case "stairs":
                    return $"{category}_{width}";

                case "openings":
                    return $"{category}_{thickness}";

                default:
                    return $"{category}_GEN";
            }
        }
    }
}
