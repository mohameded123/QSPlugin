using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using QSPlugin.MODELS;
using System.Collections.Generic;
using System.Linq;

namespace QSPlugin
{
    public class QSExtractor
    {
        private readonly DatabaseManager _dbManager;

        public QSExtractor(DatabaseManager dbManager)
        {
            _dbManager = dbManager;
        }

        public List<QSElement> ExtractQSElements(extractionunit ext_unit)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;
            Database db = doc.Database;

            // Ask user to select objects
            PromptSelectionResult selRes = ed.GetSelection();
            if (selRes.Status != PromptStatus.OK)
            {
                ed.WriteMessage("\nNo objects selected.");
                return new List<QSElement>();
            }

            List<QSElement> elements = new List<QSElement>();
            List<LayerRecord> layers = _dbManager.GetAll<LayerRecord>();

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                int count = 1;

                foreach (SelectedObject selObj in selRes.Value)
                {
                    if (selObj == null) continue;
                    Entity ent = tr.GetObject(selObj.ObjectId, OpenMode.ForRead) as Entity;
                    if (ent == null) continue;

                    // Validate layer
                    //LayerRecord layerRecord = layers.FirstOrDefault(l => l.Name == ent.Layer);

                    // string layerName = ent.Layer ;
                    // int id = ParseLayerId(layerName);
                    int id = LayerRecord.ExtractIdFromLayerName(ent.Layer);
                    LayerRecord layerRecord = layers.FirstOrDefault(l => l.Id == id);

                    if (layerRecord == null)
                    {
                        ed.WriteMessage($"\nLayer '{ent.Layer}' not found in database. Skipped.");
                        continue;
                    }

                    // Extract geometric data
                    double length = GetEntityLength(ent , ext_unit);
                    double area = GetEntityArea(ent, ext_unit);

                    // Create QS Element
                    QSElement elem = new QSElement
                    {

                        Layer = layerRecord,
                        AutoCADHandle = ent.Handle.ToString(),
                    };

                    // Apply logic from your prompt:
                    //if (area != 0)
                    //    elem.Length = area; // use area if it exists
                    //else
                    //    elem.Length = length;
                    if (elem.Layer.is_area_based)
                        elem.Length = area; // use area if it exists
                    else
                        elem.Length = length;

                    elements.Add(elem);
                    count++;
                }

                tr.Commit();
            }

            ed.WriteMessage($"\nExtracted {elements.Count} QS Elements.");
            return elements;
        }
        public  void lenght_area_mapper()
        {

        }
        private int ParseLayerId(string layerName)
        {
            var match = System.Text.RegularExpressions.Regex.Match(layerName, @"_ID(\d+)$");
            return match.Success ? int.Parse(match.Groups[1].Value) : -1;
        }

        private double GetEntityLength(Entity ent, extractionunit ex_unit)
        {
            double length = 0;
            if (ent is Line line)
                length =  line.Length;

            if (ent is Polyline pline)
                length =  pline.Length;

            if (ent is Arc arc)
               length = arc.Length;
            //switch (ex_unit)
            //{
            //    case extractionunit.mm: length = length / 1000;

            //        break;

            //    case extractionunit.cm:
            //        length = length / 100;

            //        break;

            //   default: ; break;

            //}
            return length;
        }

        private double GetEntityArea(Entity ent, extractionunit ex_unit)
        {
            double area = 0;
            if (ent is Polyline pline && pline.Closed)
                area =  pline.Area;

            //switch (ex_unit)
            //{
            //    case extractionunit.mm:
            //        area = area / 1000000;

            //        break;

            //    case extractionunit.cm:
            //        area = area / 10000;

            //        break;

            //    default:; break;

            //}
            return area;
        }
    }
}