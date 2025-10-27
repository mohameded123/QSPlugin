using System;
using System.Collections.Generic;
using System.Linq;

namespace QSPlugin
{
    public class LayerCategory
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Group { get; set; } // optional, for grouping later (e.g. "Structure")
        public IQSCalculator Calculator { get; }
        public LayerCategory(string name, string code = null, IQSCalculator calculator = null)
        {
            Name = name;
            Code = code ?? name;
            Calculator = calculator ?? new DefaultCalculator();
        }

        public override string ToString() => Name;

        public override bool Equals(object obj)
            => obj is LayerCategory other && Code.Equals(other.Code, StringComparison.OrdinalIgnoreCase);

        public override int GetHashCode()
            => Code.ToLowerInvariant().GetHashCode();

        public void GenerateLayerName(LayerRecord record)
        {
            string name = string.Empty;

            switch (this.Code)
            {
                case "MAIN_SLAB":
                case "SLAB":
                    name = $"{Code}_T{record.Thickness}cm";
                    break;

                case "BEAM":
                    name = $"{Code}_B{record.B}x{record.H}cm";
                    break;

                //case LayerCategory.Stairs:
                //    name = $"{category}_W{record.B}cm"; // Assuming W is stored in B or add separate W field
                //    break;

                default:
                    name = Code.ToString();
                    break;
            }

            // sanitize: replace invalid characters
            name = name.Replace(" ", "_")
                       .Replace("/", "_")
                       .Replace("\\", "_")
                       .Replace(":", "_")
                       .Replace("*", "_")
                       .Replace("?", "_")
                       .Replace("<", "_")
                       .Replace(">", "_")
                       .Replace("|", "_");

            record.Name = name;
        }
    }
    public static class CategoryRegistry
    {
        private static Dictionary<string, LayerCategory> _categories = new Dictionary<string, LayerCategory>();

        static CategoryRegistry()
        {
            // Default categories (you can later load from DB)
            Register(new LayerCategory("Main Slab", "MAIN_SLAB", new MainSlabCalculator()));
            Register(new LayerCategory("Slab", "SLAB", new SlabCalculator()));
            Register(new LayerCategory("Beam", "BEAM", new BeamCalculator()));
        }

        public static void Register(LayerCategory category)
        {
            _categories[category.Code.ToUpperInvariant()] = category;
        }

        public static LayerCategory Get(string code)
        {
            _categories.TryGetValue(code.ToUpperInvariant(), out var cat);
            return cat;
        }

        public static List<LayerCategory> GetAll() => _categories.Values.ToList();
    }


    //public static class LayerCategoryExtensions
    //{
    //    /// <summary>
    //    /// Generates a layer name based on the category and its dimensions.
    //    /// </summary>
    //    /// <param name="category">The layer category enum.</param>
    //    /// <param name="record">The layer record with dimensions.</param>
    //    /// <returns>A formatted layer name string.</returns>
    //    public static void GenerateLayerName(this LayerCategory category, LayerRecord record)
    //    {
    //        string name = string.Empty;

    //        switch (category)
    //        {
    //            case LayerCategory.MainSlab:
    //            case LayerCategory.Slab:
    //                name = $"{category}_T{record.Thickness}cm";
    //                break;

    //            case LayerCategory.Beam:
    //                name = $"{category}_B{record.B}x{record.H}cm";
    //                break;

    //            case LayerCategory.Stairs:
    //                name = $"{category}_W{record.B}cm"; // Assuming W is stored in B or add separate W field
    //                break;

    //            default:
    //                name = category.ToString();
    //                break;
    //        }

    //        // sanitize: replace invalid characters
    //        name = name.Replace(" ", "_")
    //                   .Replace("/", "_")
    //                   .Replace("\\", "_")
    //                   .Replace(":", "_")
    //                   .Replace("*", "_")
    //                   .Replace("?", "_")
    //                   .Replace("<", "_")
    //                   .Replace(">", "_")
    //                   .Replace("|", "_");

    //        record.Name= name;
    //    }
    //}

    public interface IQSCalculator
    {
        double Calculate(QSElement element, LayerRecord layer, LayerRecord mainSlab);
    }
    public class MainSlabCalculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            elem.Height = layer.Thickness;
            return elem.Length * elem.Width * elem.Height;
        }
    }

    public class SlabCalculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            elem.Height = mainSlab.Thickness - layer.Thickness;
            return elem.Length * elem.Width * elem.Height;
        }
    }

    public class BeamCalculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            elem.Width = layer.B;
            elem.Height = layer.IsSlabDeducted
                ? layer.H - mainSlab.Thickness
                : layer.H;
            return elem.Length * elem.Width * elem.Height;
        }
    }
    public class DefaultCalculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            elem.Height = elem.Height == 0 ? layer.Thickness : elem.Height;
            return elem.Length * elem.Width * elem.Height;
        }
    }
}
