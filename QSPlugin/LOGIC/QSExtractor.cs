using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using QSPlugin.MODELS;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Xml.Linq;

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
                    lenght_area_mapper(ent, ext_unit, elem);
                    elements.Add(elem);
                    count++;
                }

                tr.Commit();
            }

            ed.WriteMessage($"\nExtracted {elements.Count} QS Elements.");

            //sort and rename before return

            Rename_elements(elements);


            return elements;
        }
        private void Rename_elements(List<QSElement> elements)
        {
            // Order elements by layer name
            elements = elements.OrderBy(e => e.Layer.Name).ToList();

            string currentLayer = null;
            int counter = 0;

            foreach (var elem in elements)
            {
                if(elem.Layer.is_Text_extraction)
                {
                    continue;
                }
                // When layer changes → reset counter
                if (elem.Layer.Name != currentLayer)
                {
                    currentLayer = elem.Layer.Name;
                    counter = 1;
                }
                else
                {
                    counter++;
                }

                // Assign name: LAYER_001
                elem.Name = $"{currentLayer}_{counter:D3}";
            }
        }
        public void lenght_area_mapper(Entity ent, extractionunit ext_unit, QSElement elem)
        {
            double length = GetEntityLength(ent, ext_unit);
            double area = GetEntityArea(ent, ext_unit);
       
             if(elem.Layer.is_Text_extraction)
            {
                if (ent is DBText dbText)
                {
                   
                         qs_elem_colmn_nameing(dbText.TextString , elem);
                    
                 
                }
                else if (ent is MText mText)
                {
                    // elem.Length = textValue;
                    qs_elem_colmn_nameing(mText.Text, elem);

                }

            }
            else if (elem.Layer.is_area_based)
            {
                //if (area == 0)
                //{

                //    area = 1;

                //}

                elem.Length = area;
            } // use area if it exists
            else
              elem.Length = length;

        }

        private void qs_elem_colmn_nameing(string textString , QSElement elem)
        {
            //var name = textString+"_"+ elem.Layer.from_level + "to" + elem.Layer.to_level ;
            var name = textString;
            elem.Name = name;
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
            {
                length = line.Length;
                Debug.WriteLine("Line: " + length);

            }
            if (ent is Polyline pline)
            {
                length = pline.Length;
                Debug.WriteLine("Polyline length: " + length);
            }
            if (ent is Arc arc)
                length = arc.Length;
            if (ent is Autodesk.AutoCAD.DatabaseServices.Mline mline)
            {
                // ✅ Calculate MLINE length by summing distances between vertices
                double mlLength = 0;

                int count = mline.NumberOfVertices;
                for (int i = 0; i < count - 1; i++)
                {
                    var p1 = mline.VertexAt(i);
                    var p2 = mline.VertexAt(i + 1);
                    mlLength += p1.DistanceTo(p2);
                }

                length = mlLength;
            }
            if (ent is Polyline3d pl)
            {
                length = pl.Length;
                Debug.WriteLine("Polyline3d " + length);

            }
            Debug.WriteLine("Final Length: " + length);
            return length;
        }

        private double GetEntityArea(Entity ent, extractionunit ex_unit)
        {
            double area = 0;
            if (ent is Polyline pline)
                area = pline.Area;
            if (ent is Circle circle)
                area = Math.PI * Math.Pow(circle.Radius, 2);
            if (ent is Region region)
            {
                area = region.Area;
            }
            if (ent is Hatch hatch)
            {
                area = hatch.Area;
                Debug.WriteLine("Hatch " + area);

            }
            Debug.WriteLine("Final area:  " + area);

            return area;
        }
    }
}