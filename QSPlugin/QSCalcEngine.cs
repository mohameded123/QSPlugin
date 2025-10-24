using System;
using System.Collections.Generic;
using System.Linq;

namespace QSPlugin
{
    public class QSCalcEngine
    {
        private readonly DatabaseManager _dbManager;

        public QSCalcEngine(DatabaseManager dbManager)
        {
            _dbManager = dbManager;
        }

        public void CalculateAll(List<QSElement> elements)
        {
            if (elements == null || elements.Count == 0)
                throw new Exception("No QS elements to calculate.");

            // Get all layers and find main slab
            var layers = _dbManager.GetAll<LayerRecord>();
            var mainSlab = layers.FirstOrDefault(l => l.Category == LayerCategory.MainSlab);

            if (mainSlab == null)
                throw new Exception("Main slab layer not found in database.");

            foreach (var elem in elements)
            {
                if (elem.Layer == null)
                    throw new Exception($"QSElement {elem.Id} has no assigned LayerRecord.");

                var layer = elem.Layer;
                double calc = 0;

                elem.Layer.Unit = QSUnit.m3; // All are in cubic meters by default

                switch (layer.Category)
                {
                    case LayerCategory.MainSlab:
                        // Height = main slab thickness
                        elem.Height = layer.Thickness;
                        calc = elem.Length * elem.Width * elem.Height;
                        break;

                    case LayerCategory.Slab:
                        // Height = mainSlabThickness - slabThickness
                        elem.Height = mainSlab.Thickness - layer.Thickness;
                        calc = elem.Length * elem.Width * elem.Height;
                        break;

                    case LayerCategory.Beam:
                        // Height = (H - MainSlabThickness) if IsSlabThicknessDeducted, else H
                        elem.Width = layer.B;
                        elem.Height = layer.IsSlabDeducted
                            ? layer.H - mainSlab.Thickness
                            : layer.H;
                        calc = elem.Length * elem.Width * elem.Height;
                        break;

                    default:
                        calc = elem.Length * elem.Width * elem.Height;
                        break;
                }

                elem.Calc = calc;

                // Save or update element in DB
                _dbManager.SaveOrUpdate(elem);
            }
        }
    }
}
