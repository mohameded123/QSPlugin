using Newtonsoft.Json;
using QSPlugin.MODELS;
using System;
using System.Collections.Generic;
using System.Linq;

namespace QSPlugin
{
    public class LayerCategory
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public LayerCat_Group Group { get; set; }
        //public string CalculatorType { get => CalculatorType; set { RestoreCalculator(); } } // e.g., "DefaultCalculator"

        [JsonIgnore] // prevent circular save
        public IQSCalculator Calculator { get; set; }

        public LayerCategory() { }

        public LayerCategory(string name, LayerCat_Group g, string code = null, IQSCalculator calculator = null)
        {
            this.Group = g;
            Name = name;
            Code = code ?? name;
            Calculator = calculator ?? new DefaultCalculator();
            //CalculatorType = Calculator.GetType().Name;
            //RestoreCalculator();
        }

        // 🔹 Rebuild calculator after loading from DB
        //public void RestoreCalculator()
        //{
        //    if (string.IsNullOrEmpty(CalculatorType))
        //    {
        //        Calculator = new DefaultCalculator();
        //        return;
        //    }

        //    // Find a type with the same name that implements IQSCalculator
        //    var type = AppDomain.CurrentDomain.GetAssemblies()
        //        .SelectMany(a => a.GetTypes())
        //        .FirstOrDefault(t => typeof(IQSCalculator).IsAssignableFrom(t) && t.Name == CalculatorType);

        //    if (type != null)
        //        Calculator = (IQSCalculator)Activator.CreateInstance(type);
        //    else
        //        Calculator = new DefaultCalculator();
        //}
        public override string ToString() => Name;

        // Only DefaultCalculator follows the unit of the layer, all the others return a volume
        public QSUnit ResultUnit(LayerRecord layer)
            => Calculator is DefaultCalculator ? layer.Unit : QSUnit.m3;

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
                    name = $"{Code}_T{record.H_OR_THICKNESS}cm";
                    break;

                case "BEAM":
                    name = $"{Code}_B{record.B}x{record.H_OR_THICKNESS}cm";
                    break;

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
            Register(new LayerCategory("Main Slab", LayerCat_Group.Slab, "MAIN_SLAB", new MainSlabCalculator()));
            Register(new LayerCategory("Slab", LayerCat_Group.Slab, "SLAB", new SlabCalculator()));
            Register(new LayerCategory("Beam", LayerCat_Group.Slab, "BEAM", new BeamCalculator()));
            Register(new LayerCategory("Oppenings", LayerCat_Group.Slab, "Oppenings", new Openingcaculator()));
            Register(new LayerCategory("Stair", LayerCat_Group.Slab, "Stair", new Stair_calculator()));
            Register(new LayerCategory("Landing", LayerCat_Group.Slab, "Landing", new MainSlabCalculator()));
            Register(new LayerCategory("Lowering", LayerCat_Group.Slab, "Lowering", new SlabCalculator()));
            Register(new LayerCategory("Slab_Wall", LayerCat_Group.Slab, "Slab_Wall", new Slab_Wall_Calculator()));
            Register(new LayerCategory("Column", LayerCat_Group.column_Wall, "Column", new Column_Calculator()));
            Register(new LayerCategory("PLAIN_CONCRETE", LayerCat_Group.PC_Fouudation, "PLAIN_CONCRETE", new DefaultCalculator()));
            Register(new LayerCategory("level_difference", LayerCat_Group.PC_Fouudation, "level_difference", new DefaultCalculator()));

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
            elem.Height = layer.H_OR_THICKNESS / 100.0;

            double calc = 0.0;
            if (layer.is_area_based)
                calc = elem.Length * elem.Height;
            else
                calc = elem.Length * elem.Width * elem.Height;

            return calc;
        }
    }
    public class Column_Calculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            elem.Height = layer.to_level - layer.from_level;

            if (layer.is_Text_extraction)
            {
                // Column sizes come from the schedule of the layer's building
                string name = NormalizeName(elem.Name);
                Column col = QSEngineCommand.columns.FirstOrDefault(c =>
                    c.Building == layer.Building && NormalizeName(c.Name) == name);
                if (col == null)
                    throw new Exception($"Column '{elem.Name}' is not in the column schedule of building '{layer.Building}'");

                elem.Length = col.B / 100.0;
                elem.Width = col.H / 100.0;
                return elem.Length * elem.Width * elem.Height;
            }

            if (layer.is_area_based)
                return elem.Length * elem.Height; // Length holds the area in m2

            elem.Width = layer.B / 100.0;
            return elem.Length * elem.Width * elem.Height;
        }

        private static string NormalizeName(string name)
            => string.Concat((name ?? "").Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
    }
    public class SlabCalculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            double calc = 0.0;
            elem.Height = (layer.IsSlabDeducted
              ? layer.H_OR_THICKNESS - mainSlab.H_OR_THICKNESS
              : layer.H_OR_THICKNESS) / 100d;



            if (layer.is_area_based)
                calc = (elem.Length) * (elem.Height);
            else
                calc = elem.Length * elem.Width * elem.Height;
            if (layer.is_subtract)
            {
                if (calc > 0d)
                    calc = calc * -1.0;

            }


            return calc;
        }
    }
    public class BeamCalculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            double calc = 0d;
            elem.Width = layer.B / 100d;
            elem.Height = (layer.IsSlabDeducted
                ? layer.H_OR_THICKNESS - mainSlab.H_OR_THICKNESS
                : layer.H_OR_THICKNESS) / 100d;
            if (layer.is_area_based)
            {
                calc = elem.Length * elem.Height;
            }
            else
                calc = elem.Length * elem.Width * elem.Height;
            if (layer.is_subtract)
            {
                if (calc > 0)
                    calc = calc * -1d;

            }
            return calc;

        }
    }
    public class Openingcaculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            elem.Width = layer.B / 100d;

            // No thickness entered = opening through the main slab
            double thickness = layer.IsSlabDeducted
                ? layer.H_OR_THICKNESS - mainSlab.H_OR_THICKNESS
                : (layer.H_OR_THICKNESS != 0d ? layer.H_OR_THICKNESS : mainSlab.H_OR_THICKNESS);
            elem.Height = Math.Abs(thickness) / 100d;

            double calc = layer.is_area_based
                ? elem.Length * elem.Height
                : elem.Length * elem.Width * elem.Height;

            return -calc; // an opening is always a deduction
        }
    }

    public class Stair_calculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            double calc = 0d;
            elem.Width = layer.B / 100d;
            elem.Height = layer.H_OR_THICKNESS / 100d; // waist thickness, used when the stair is measured by length

            if (layer.is_area_based)
            {
                calc = elem.Length * elem.Width;
            }
            else
                calc = elem.Length * elem.Width * elem.Height;
            if (layer.is_subtract)
            {
                if (calc > 0)
                    calc = calc * -1d;

            }
            return calc;

        }
    }

    public class Slab_Wall_Calculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            double calc = 0;
            elem.Width = layer.B / 100;
            elem.Height = (layer.IsSlabDeducted) ? (layer.to_level - layer.from_level - mainSlab.H_OR_THICKNESS / 100) : (layer.to_level - layer.from_level);
            if (layer.is_area_based)
            {
                calc = elem.Length * elem.Height;
            }
            else
                calc = elem.Length * elem.Width * elem.Height;
            if (layer.is_subtract)
            {
                if (calc > 0)
                    calc = calc * -1d;

            }
            return calc;
        }
    }
    public class DefaultCalculator : IQSCalculator
    {
        public double Calculate(QSElement elem, LayerRecord layer, LayerRecord mainSlab)
        {
            //elem.Height = (elem.Height == 0 ? layer.H_OR_THICKNESS : elem.Height) / 100d;
            //return elem.Length * (elem.Width / 100d) * elem.Height;
            double calc = 0d;
            elem.Width = layer.B / 100d;
            elem.Height = (layer.IsSlabDeducted
                ? layer.H_OR_THICKNESS - mainSlab.H_OR_THICKNESS
                : layer.H_OR_THICKNESS) / 100d;
            if(layer.Unit == QSUnit.m3)
            {
                if (layer.is_area_based)
                {
                    calc = elem.Length *( (elem.Height!=0d)?elem.Height:elem.Width);
                }
                else
                    calc = elem.Length * elem.Width * elem.Height;
                if (layer.is_subtract)
                {
                    if (calc > 0)
                        calc = calc * -1d;

                }
                //if(layer.is_Text_extraction)
                //{
                //    calc = elem.Length * elem.Width * elem.Height;
                //}
            } 
            if(layer.Unit == QSUnit.m2)
            {
                if (layer.is_area_based)
                {
                    calc = elem.Length;
                }
                else
                    calc = elem.Length * ((elem.Height != 0d) ? elem.Height : elem.Width);
                if (layer.is_subtract)
                {
                    if (calc > 0)
                        calc = calc * -1d;
                }
            }
            if(layer.Unit == QSUnit.m)
            {
                
                    calc = elem.Length;
               
                if (layer.is_subtract)
                {
                    if (calc > 0)
                        calc = calc * -1d;
                }
            }
            if (layer.Unit == QSUnit.count)
            {
                calc = elem.count;
            }
            return calc;
        }
    }
}
