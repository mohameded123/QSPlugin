using QSPlugin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static DefaultCalculator;

namespace QSPlugin
{
    public class QSCalcEngine
    {+
        private readonly DatabaseManager _dbManager;
        private readonly Dictionary<LayerCategory, IQSCalculator> _calculators;
        7
        public QSCalcEngine(DatabaseManager dbManager)
        {
            _dbManager = dbManager;
            _calculators = LoadCalculators();
        }

        private Dictionary<LayerCategory, IQSCalculator> LoadCalculators()
        {
            var calculators = new Dictionary<LayerCategory, IQSCalculator>();

            var calculatorTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(IQSCalculator).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

            foreach (var type in calculatorTypes)
            {
                var attr = type.GetCustomAttribute<QSCategoryAttribute>();
                if (attr != null)
                {
                    var instance = (IQSCalculator)Activator.CreateInstance(type);
                    calculators[attr.Category] = instance;
                }
            }

            return calculators;
        }

        public void CalculateAll(List<QSElement> elements)
        {
            if (elements == null || elements.Count == 0)
                throw new Exception("No QS elements to calculate.");

            var layers = _dbManager.GetAll<LayerRecord>();
            var mainSlab = layers.FirstOrDefault(l => l.Category == LayerCategory.MainSlab)
                ?? throw new Exception("Main slab layer not found.");

            foreach (var elem in elements)
            {
                if (elem.Layer == null)
                    throw new Exception($"QSElement {elem.Id} has no assigned LayerRecord.");

                elem.Layer.Unit = QSUnit.m3;

                var category = elem.Layer.Category;
                var calculator = _calculators.ContainsKey(category)
                    ? _calculators[category]
                    : new DefaultCalculator();

                elem.Calc = calculator.Calculate(elem, elem.Layer, mainSlab);
                _dbManager.SaveOrUpdate(elem);
            }
        }
    }

}

[AttributeUsage(AttributeTargets.Class)]
public class QSCategoryAttribute : Attribute
{
    public LayerCategory Category { get; }

    public QSCategoryAttribute(LayerCategory category)
    {
        Category = category;
    }
}
[QSCategory(LayerCategory.MainSlab)]
public class MainSlabCalculator : IQSCalculator
{
    public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
    {
        elem.Height = layer.Thickness;
        return elem.Length * elem.Width * elem.Height;
    }
}

[QSCategory(LayerCategory.Slab)]
public class SlabCalculator : IQSCalculator
{
    public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
    {
        elem.Height = mainSlab.Thickness - layer.Thickness;
        return elem.Length * elem.Width * elem.Height;
    }
}

[QSCategory(LayerCategory.Beam)]
public class BeamCalculator : IQSCalculator
{
    public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
    {
        elem.Width = layer.B;
        elem.Height = layer.IsSlabDeducted ? layer.H - mainSlab.Thickness : layer.H;
        return elem.Length * elem.Width * elem.Height;
    }
}
public class DefaultCalculator : IQSCalculator
{
    public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
    {
        return elem.Length * elem.Width * elem.Height;
    }

    public interface IQSCalculator
    {
        double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab);
    }
}
