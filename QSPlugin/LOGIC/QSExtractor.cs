using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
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
                   
                    // Create QS Element
                    QSElement elem = new QSElement
                    {

                        Layer = layerRecord,
                        AutoCADHandle = ent.Handle.ToString(),
                    };



                    lenght_area_mapper(ent , ext_unit , elem);
                   
                    elements.Add(elem);
                    count++;
                }

                tr.Commit();
            }

            ed.WriteMessage($"\nExtracted {elements.Count} QS Elements.");
            return elements;
        }
        public  void lenght_area_mapper(Entity ent , extractionunit ext_unit , QSElement elem )
        {
            double length = GetEntityLength(ent, ext_unit);
            double area = GetEntityArea(ent, ext_unit);
            if (elem.Layer.is_area_based)
                elem.Length = area; // use area if it exists
            else
                elem.Length = length;


        }
        private int ParseLayerId(string layerName)
        {
            var match = System.Text.RegularExpressions.Regex.Match(layerName, @"_ID(\d+)$");
            return match.Success ? int.Parse(match.Groups[1].Value) : -1;
        }

        //private double GetEntityLength(Entity ent, extractionunit ex_unit)
        //{
        //    double length = 0;
        //    if (ent is Line line)
        //        length =  line.Length;

        //    if (ent is Polyline pline)
        //        length =  pline.Length;

        //    if (ent is Arc arc)
        //       length = arc.Length;
        //    return length;
        //}

        private double GetEntityLength(Entity ent, extractionunit ex_unit)
        {
            double length = 0;

            if (ent is Line line)
                length = line.Length;

            else if (ent is Polyline pline)
                length = pline.Length;

            else if (ent is Arc arc)
                length = arc.Length;

            else if (ent is Mline mline)
            {
                // Calculate total length of all line segments in the MLINE
                double totalLength = 0;
                for (int i = 1; i < mline.NumberOfVertices; i++)
                {
                    Point3d pt1 = mline.VertexAt(i - 1);
                    Point3d pt2 = mline.VertexAt(i);
                    totalLength += pt1.DistanceTo(pt2);
                }
                length = totalLength;
            }

            return length;
        }


        private double GetEntityArea(Entity ent, extractionunit ex_unit)
        {
            double area = 0;
            if (ent is Polyline pline && pline.Closed)
                area =  pline.Area;
            return area;
        }
    }
}