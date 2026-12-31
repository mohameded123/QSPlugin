using QSPlugin.MODELS;
using System;
using System.Collections.Generic;
using System.Linq;

namespace QSPlugin
{
    public class QSCalcEngine
    {
        private readonly DatabaseManager _dbManager;
        private List<LayerRecord> layers;

        public extractionunit ex_unit;

        // Problems found by the last CalculateAll, to be shown to the user
        public List<string> Warnings { get; } = new List<string>();

        public QSCalcEngine(DatabaseManager dbManager, extractionunit ex_unit)
        {
            _dbManager = dbManager;
            this.ex_unit = ex_unit;
            RefreshLayers();
        }

        public void RefreshLayers()
        {
            layers = _dbManager.GetAll<LayerRecord>();
        }

        // Calculates every element it can and returns those. The others are explained in Warnings.
        public List<QSElement> CalculateAll(List<QSElement> elements)
        {
            RefreshLayers();
            Warnings.Clear();
            var calculated = new List<QSElement>();

            foreach (var elem in elements)
            {
                try
                {
                    CalculateSingle(elem);
                    calculated.Add(elem);
                }
                catch (Exception ex)
                {
                    AddWarning($"Not calculated: {ex.Message}");
                    continue;
                }

                if (elem.Calc == 0)
                    AddWarning($"Quantity is 0: {elem.Name} on layer {elem.Layer.Name}");
            }

            return calculated;
        }

        // Safe to call more than once for the same element.
        public void CalculateSingle(QSElement elem)
        {
            if (elem?.Layer?.Category == null)
                throw new Exception($"Element {elem?.Name} has no layer or category");

            if (elem.RawMeasure.HasValue)
                elem.Length = ToMetres(elem.RawMeasure.Value, elem.Layer.is_area_based);

            double calc = elem.Layer.Category.Calculator.Calculate(elem, elem.Layer, FindMainSlab(elem.Layer));

            elem.Calc = elem.Layer.is_subtract && calc > 0 ? -calc : calc;
        }

        // The main slab of the floor the layer belongs to
        private LayerRecord FindMainSlab(LayerRecord layer)
        {
            var slabs = layers.Where(l => l.Category?.Code == "MAIN_SLAB"
                && l.Building == layer.Building && l.FloorName == layer.FloorName).ToList();

            bool needed = layer.Category.Code != "MAIN_SLAB" && (layer.IsSlabDeducted
                || (layer.Category.Code == "Oppenings" && layer.H_OR_THICKNESS == 0));
            if (needed && slabs.Count == 0)
                AddWarning($"No main slab in {layer.Building} / {layer.FloorName}: nothing was deducted for layer {layer.Name}");
            if (needed && slabs.Select(s => s.H_OR_THICKNESS).Distinct().Count() > 1)
                AddWarning($"Several main slab thicknesses in {layer.Building} / {layer.FloorName}: used {slabs[0].H_OR_THICKNESS} cm");

            return slabs.FirstOrDefault() ?? new LayerRecord();
        }

        private double ToMetres(double value, bool isArea)
        {
            double perMetre = ex_unit == extractionunit.mm ? 1000.0
                            : ex_unit == extractionunit.cm ? 100.0
                            : 1.0;
            return isArea ? value / (perMetre * perMetre) : value / perMetre;
        }

        private void AddWarning(string text)
        {
            if (!Warnings.Contains(text))
                Warnings.Add(text);
        }
    }
}
