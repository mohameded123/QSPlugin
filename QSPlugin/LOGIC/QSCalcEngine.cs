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
            var layers = _dbManager.GetAll<LayerRecord>();
            var mainSlab = layers.FirstOrDefault(l => l.Category.Code == "MAIN_SLAB");

            foreach (var elem in elements)
            {
                var layer = elem.Layer;
                elem.Calc = layer.Category.Calculator.Calculate(elem, layer, mainSlab);
                Debug.WriteLine($"Calculated Element: {elem.Calc}");
                //_dbManager.Save(elem);
            }
        }


    }

}
