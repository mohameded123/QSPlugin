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

                default:
                    name = Code.ToString();
                    break;
            }

            // ✅ Append record ID if available
            if (record.Id != null && !string.IsNullOrEmpty(record.Id.ToString()))
            {
                name += $"_{record.Id}";
            }

            // ✅ Sanitize: replace invalid characters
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
