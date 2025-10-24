using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using System;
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

        public List<QSElement> ExtractQSElements()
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
                    LayerRecord layerRecord = layers.FirstOrDefault(l => l.Name == ent.Layer);
                    if (layerRecord == null)
                    {
                        ed.WriteMessage($"\nLayer '{ent.Layer}' not found in database. Skipped.");
                        continue;
                    }

                    // Extract geometric data
                    double length = GetEntityLength(ent);
                    double area = GetEntityArea(ent);

                    // Create QS Element
                    QSElement elem = new QSElement
                    {
                        Id = $"{ent.Layer}_{count}",
                        Layer = layerRecord,
                        AutoCADHandle = ent.Handle.ToString(),
                        //BuildingName = "DefaultBuilding",
                        //FloorName = "DefaultFloor",
                        //QSCategory = layerRecord.Category.ToString(),
                        //Unit = QSUnit.m3 // default, can be updated later
                    };

                    // Apply logic from your prompt:
                    if (area != 0)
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

        private double GetEntityLength(Entity ent)
        {
            if (ent is Line line)
                return line.Length;

            if (ent is Polyline pline)
                return pline.Length;

            if (ent is Arc arc)
                return arc.Length;

            return 0;
        }

        private double GetEntityArea(Entity ent)
        {
            if (ent is Polyline pline && pline.Closed)
                return pline.Area;

            //if (ent is Region region)
            //{
            //    using (var props = region.GetAreaProp(null))
            //        return props.Area;
            //}

            return 0;
        }
    }
}
