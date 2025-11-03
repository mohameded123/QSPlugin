using Autodesk.AutoCAD.DatabaseServices;
using QSPlugin.MODELS;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;


namespace QSPlugin
{
    public class QSCalcEngine
    {
        private readonly DatabaseManager _dbManager;
        //  private readonly Dictionary<LayerCategory, IQSCalculator> _calculators;
        public extractionunit ex_unit = extractionunit.mm;
        public List<LayerRecord> layers = new List<LayerRecord>();
        public QSCalcEngine(DatabaseManager dbManager, extractionunit ex_unit )
        {
            _dbManager = dbManager;
            this.ex_unit = ex_unit;
            // _calculators = LoadCalculators();
            layers = _dbManager.GetAll<LayerRecord>();

            foreach (LayerRecord layer in layers) {
                Debug.WriteLine("a77777aaaaaa " + layer.Name + "        " + layer.Category.Code?? "nocat found it is equals null");
            }

        }
        public void CalculateAll(List<QSElement> elements)
        {
            //var removed = multi_line_cleanup(elements);
            var mainSlab = layers.FirstOrDefault(l => l.Category.Code == "MAIN_SLAB");

            foreach (var elem in elements)
            {
                if(elem.Layer.is_multi_line_extraction)
                {
                    elem.Length = elem.Length/2;
                }
                var layer = elem.Layer;
                Unit_convert_to_m(layer , ex_unit);
                elem.Calc = layer.Category.Calculator.Calculate(elem, layer, mainSlab);
                Debug.WriteLine($"Calculated Element =  {layer.Category.Calculator.Calculate(elem, layer, mainSlab)}");
                //_dbManager.Save(elem);
            }
            //if (removed.Count > 0)
            //{
            //    Debug.WriteLine("🧹 Removed duplicates:");
            //    foreach (var e in removed)
            //        Console.WriteLine($"- {e}");
            //}
            //else
            //{
            //    Debug.WriteLine("✅ No duplicates found.");
            //}
        }
        public void CalculateSingle(QSElement elem)
        {
           
            var mainSlab = layers.FirstOrDefault(l => l.Category.Code == "MAIN_SLAB");

            if (elem == null || elem.Layer == null)
            {
                Debug.WriteLine("⚠️ Element or its layer is null, skipping calculation.");
                return;
            }

            // Handle multi-line extraction
            if (elem.Layer.is_multi_line_extraction)
            {
                elem.Length /= 2;
            }

            // Convert units
            Unit_convert_to_m(elem.Layer, ex_unit);

            // Perform calculation
            elem.Calc = elem.Layer.Category.Calculator.Calculate(elem, elem.Layer, mainSlab);

            Debug.WriteLine($"Calculated Element = {elem.Calc}");
        }

        private void Unit_convert_to_m(LayerRecord layer,extractionunit ex_unit)
        {
            throw new NotImplementedException();
        }

        //public List<QSElement> multi_line_cleanup(List<QSElement> elements)
        //{
        //    var removed = new List<QSElement>();

        //    if (elements == null || elements.Count == 0)
        //        return removed;

        //    var groupedByLayer = elements.GroupBy(e => e.Layer);
        //    var cleaned = new List<QSElement>();

        //    foreach (var group in groupedByLayer)
        //    {
        //        var layer = group.Key;

        //        if (layer != null && layer.is_multi_line_extraction)
        //        {
        //            const double tolerance = 1e-6;

        //            var distinctGroups = group
        //                .GroupBy(e => new
        //                {
        //                    L = Math.Round(e.Length, 6),
        //                    W = Math.Round(e.Width, 6),
        //                    H = Math.Round(e.Height, 6)
        //                });

        //            foreach (var g in distinctGroups)
        //            {
        //                int count = g.Count();
        //                if (count == 1)
        //                {
        //                    cleaned.Add(g.First());
        //                    continue;
        //                }

        //                int toRemove = count / 2; // remove half
        //                int toKeep = count - toRemove;

        //                var duplicates = g.ToList();

        //                // remove first half
        //                removed.AddRange(duplicates.Take(toRemove));

        //                var kept = duplicates.Skip(toRemove).ToList();

        //                // if odd → halve the length of the first kept element
        //                if (count % 2 != 0 && kept.Count > 0)
        //                {
        //                    var modified = kept[0];
        //                    modified.Length /= 2;
        //                    cleaned.Add(modified);
        //                    kept.RemoveAt(0);
        //                }

        //                // add remaining kept elements
        //                cleaned.AddRange(kept);
        //            }
        //        }
        //        else
        //        {
        //            cleaned.AddRange(group);
        //        }
        //    }

        //    // Replace contents of the original list
        //    elements.Clear();
        //    elements.AddRange(cleaned);

        //    return removed;
        //}



    }

}
