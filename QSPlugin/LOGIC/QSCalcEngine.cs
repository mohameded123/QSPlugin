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
        public QSCalcEngine(DatabaseManager dbManager)
        {
            _dbManager = dbManager;
            // _calculators = LoadCalculators();
        }
        public void CalculateAll(List<QSElement> elements)
        {
            var removed = multi_line_cleanup(elements);
            var layers = _dbManager.GetAll<LayerRecord>();
            var mainSlab = layers.FirstOrDefault(l => l.Category.Code == "MAIN_SLAB");

            foreach (var elem in elements)
            {
                var layer = elem.Layer;
                elem.Calc = layer.Category.Calculator.Calculate(elem, layer, mainSlab);
                Debug.WriteLine($"Calculated Element =  {layer.Category.Calculator.Calculate(elem, layer, mainSlab)}");
                //_dbManager.Save(elem);
            }
            if (removed.Count > 0)
            {
                Debug.WriteLine("🧹 Removed duplicates:");
                foreach (var e in removed)
                    Console.WriteLine($"- {e}");
            }
            else
            {
                Debug.WriteLine("✅ No duplicates found.");
            }
        }
        //public void multi_line_cleanup(List<QSElement> elements)
        //{
        //    if (elements == null || elements.Count == 0)
        //        return;

        //    // Group elements by their layer
        //    var groupedByLayer = elements.GroupBy(e => e.Layer);

        //    var cleaned = new List<QSElement>();

        //    foreach (var group in groupedByLayer)
        //    {
        //        var layer = group.Key;

        //        // If layer allows multi-line extraction → remove duplicates
        //        if (layer != null && layer.is_multi_line_extraction)
        //        {
        //            const double tolerance = 1e-6; // for floating-point comparison

        //            var distinct = group
        //                .GroupBy(e => new
        //                {
        //                    L = Math.Round(e.Length, 6),
        //                    W = Math.Round(e.Width, 6),
        //                    H = Math.Round(e.Height, 6)
        //                })
        //                .Select(g => g.First())
        //                .ToList();

        //            cleaned.AddRange(distinct);
        //        }
        //        else
        //        {
        //            // Keep all elements for layers without multi-line extraction
        //            cleaned.AddRange(group);
        //        }
        //    }

        //    // Replace the original list contents
        //    elements.Clear();
        //    elements.AddRange(cleaned);
        //}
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
        //                var first = g.First();
        //                cleaned.Add(first);

        //                // All others in this group are duplicates
        //                removed.AddRange(g.Skip(1));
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
        public List<QSElement> multi_line_cleanup(List<QSElement> elements)
        {
            var removed = new List<QSElement>();

            if (elements == null || elements.Count == 0)
                return removed;

            var groupedByLayer = elements.GroupBy(e => e.Layer);
            var cleaned = new List<QSElement>();

            foreach (var group in groupedByLayer)
            {
                var layer = group.Key;

                if (layer != null && layer.is_multi_line_extraction)
                {
                    const double tolerance = 1e-6;

                    var distinctGroups = group
                        .GroupBy(e => new
                        {
                            L = Math.Round(e.Length, 6),
                            W = Math.Round(e.Width, 6),
                            H = Math.Round(e.Height, 6)
                        });

                    foreach (var g in distinctGroups)
                    {
                        int count = g.Count();
                        if (count == 1)
                        {
                            cleaned.Add(g.First());
                            continue;
                        }

                        int toRemove = count / 2; // remove half
                        int toKeep = count - toRemove;

                        var duplicates = g.ToList();

                        // remove first half
                        removed.AddRange(duplicates.Take(toRemove));

                        var kept = duplicates.Skip(toRemove).ToList();

                        // if odd → halve the length of the first kept element
                        if (count % 2 != 0 && kept.Count > 0)
                        {
                            var modified = kept[0];
                            modified.Length /= 2;
                            cleaned.Add(modified);
                            kept.RemoveAt(0);
                        }

                        // add remaining kept elements
                        cleaned.AddRange(kept);
                    }
                }
                else
                {
                    cleaned.AddRange(group);
                }
            }

            // Replace contents of the original list
            elements.Clear();
            elements.AddRange(cleaned);

            return removed;
        }




    }

}
