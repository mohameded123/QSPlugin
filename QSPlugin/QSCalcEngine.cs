using System.Collections.Generic;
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

        //private Dictionary<LayerCategory, IQSCalculator> LoadCalculators()
        //{
        //    var calculators = new Dictionary<LayerCategory, IQSCalculator>();

        //    var calculatorTypes = AppDomain.CurrentDomain.GetAssemblies()
        //        .SelectMany(a => a.GetTypes())
        //        .Where(t => typeof(IQSCalculator).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

        //    foreach (var type in calculatorTypes)
        //    {
        //        var attr = type.GetCustomAttribute<QSCategoryAttribute>();
        //        if (attr != null)
        //        {
        //            var instance = (IQSCalculator)Activator.CreateInstance(type);
        //            calculators[attr.Category] = instance;
        //        }
        //    }

        //    return calculators;
        //}

        public void CalculateAll(List<QSElement> elements)
        {
            var layers = _dbManager.GetAll<LayerRecord>();
            var mainSlab = layers.FirstOrDefault(l => l.Category.Code == "MAIN_SLAB");

            foreach (var elem in elements)
            {
                var layer = elem.Layer;
                elem.Calc = layer.Category.Calculator.Calculate(elem, layer, mainSlab);
                _dbManager.SaveOrUpdate(elem);
            }
        }


    }

}

//[AttributeUsage(AttributeTargets.Class)]
//public class QSCategoryAttribute : Attribute
//{
//    public string CategoryCode { get; }

//    public QSCategoryAttribute(string categoryCode)
//    {
//        CategoryCode = categoryCode;
//    }
//}

//[QSCategory("MAIN_SLAB")]
//public class MainSlabCalculator : IQSCalculator
//{
//    public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
//    {
//        elem.Height = layer.Thickness;
//        return elem.Length * elem.Width * elem.Height;
//    }
//}

//[QSCategory("SLAB")]
//public class SlabCalculator : IQSCalculator
//{
//    public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
//    {
//        elem.Height = mainSlab.Thickness - layer.Thickness;
//        return elem.Length * elem.Width * elem.Height;
//    }
//}

//[QSCategory("BEAM")]
//public class BeamCalculator : IQSCalculator
//{
//    public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
//    {
//        elem.Width = layer.B;
//        elem.Height = layer.IsSlabDeducted ? layer.H - mainSlab.Thickness : layer.H;
//        return elem.Length * elem.Width * elem.Height;
//    }
//}
//public class DefaultCalculator : IQSCalculator
//{
//    public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
//    {
//        return elem.Length * elem.Width * elem.Height;
//    }

//    public interface IQSCalculator
//    {
//        double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab);
//    }
//}
//public static class QSCalculatorRegistry
//{
//    private static Dictionary<string, IQSCalculator> _calculators = new Dictionary<string, IQSCalculator>();

//    static QSCalculatorRegistry()
//    {
//        var types = typeof(IQSCalculator).Assembly.GetTypes()
//            .Where(t => typeof(IQSCalculator).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

//        foreach (var type in types)
//        {
//            var attr = type.GetCustomAttribute<QSCategoryAttribute>();
//            if (attr != null)
//            {
//                var calculator = (IQSCalculator)Activator.CreateInstance(type);
//                _calculators[attr.CategoryCode.ToUpperInvariant()] = calculator;
//            }
//        }
//    }

//    public static IQSCalculator GetCalculator(LayerCategory category)
//    {
//        return _calculators.TryGetValue(category.Code.ToUpperInvariant(), out var calc)
//            ? calc
//            : new DefaultCalculator();
//    }
//}