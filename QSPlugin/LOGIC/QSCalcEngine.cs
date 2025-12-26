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
        private string building = "";
        private string level = "";
        
        public QSCalcEngine(DatabaseManager dbManager, extractionunit ex_unit, string building, string level)
        {
            _dbManager = dbManager;
            this.ex_unit = ex_unit;
            // _calculators = LoadCalculators();
            layers = _dbManager.GetAll<LayerRecord>();
            this.building = building;
            this.level = level;

        }
        public void CalculateAll(List<QSElement> elements)
        {
            //var removed = multi_line_cleanup(elements);
            //var mainSlab = layers.FirstOrDefault(l => l.Category.Code == "MAIN_SLAB");
            //if (elements[0].Layer.Category.Group.Equals(LayerCat_Group.Slab))
            //{
            var mainSlab = layers.Exists(l => l.Category.Code == "MAIN_SLAB" && l.Building == building && l.FloorName == level) ?
                layers.FirstOrDefault(l => {
            

                    return l.Category.Code == "MAIN_SLAB" && l.Building == building && l.FloorName == level; }) :
                    new LayerRecord();
            // }
            Debug.Print($"Found MAIN_SLAB Layer: name = {mainSlab.Name}  , building = {mainSlab.Building}  ,  level = {mainSlab.FloorName} t = {mainSlab.H_OR_THICKNESS} ");

            foreach (var elem in elements)
            {
                this.CalculateSingle(elem );
            }

        }

        private Exception Exception(string v)
        {
            throw new NotImplementedException();
        }

        public void CalculateSingle(QSElement elem )
        {

            var mainSlab = layers.Exists(l => l.Category.Code == "MAIN_SLAB" && l.Building == building && l.FloorName == level) ?
             layers.FirstOrDefault(l => {


                 return l.Category.Code == "MAIN_SLAB" && l.Building == building && l.FloorName == level;
             }) :
                 new LayerRecord();

            Unit_convert_to_m(elem);

           // var mainSlab = layers.FirstOrDefault(l => l.Category.Code == "MAIN_SLAB");

            if (elem == null || elem.Layer == null)
            {

                return;
            }

            // Handle multi-line extraction
            //if (elem.Layer.is_multi_line_extraction)
            //{
            //    elem.Length /= 2d;
            //}

            // Convert units
            // Unit_convert_to_m(elem.Layer, ex_unit);

            // Perform calculation
            elem.Calc = elem.Layer.Category.Calculator.Calculate(elem, elem.Layer, mainSlab);
        }
        private void Unit_convert_to_m(QSElement elem)
        {
            if (elem.Layer.is_area_based)
            {
                switch (ex_unit)
                {
                    case extractionunit.mm: elem.Length /= 1000000.0; break;
                    case extractionunit.cm: elem.Length /= 10000.0; break;
                }
            }
            else
            {
                switch (ex_unit)
                {
                    case extractionunit.mm: elem.Length /= 1000.0; break;
                    case extractionunit.cm: elem.Length /= 100.0; break;


                }

            }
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
