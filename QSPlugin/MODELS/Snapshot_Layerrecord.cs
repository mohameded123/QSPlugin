using DocumentFormat.OpenXml.Office2013.WebExtension;
using SQLite;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QSPlugin.MODELS
{
    internal class Snapshot_Layerrecord
    {

        [PrimaryKey]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public Snapshot snapshot { get; set; }

        public LayerRecord original_layerrecord { get; set; }
        public string Name { get; set; }
        public LayerCategory Category { get; set; }
        // public double Thickness { get; set; }
        public double B { get; set; }
        public double H_OR_THICKNESS { get; set; }
        public string AutoCADHandle { get; set; }
        public bool IsSlabDeducted { get; set; } = false;
        public String Building { get; set; }
        public String FloorName { get; set; }
        public string QSCategory { get; set; } = "Slabs";
        public QSUnit Unit { get; set; } = QSUnit.m3;

        public double from_level { get; set; }
        public double to_level { get; set; }
        public string Description { get; set; }

        public bool is_aheight_element { get; set; } = false;
        public bool is_subtract { get; set; } = false; // default to area-based calculation to  extract area
        public bool is_area_based { get; set; } = true; // default to area-based calculation to  extract area
        public bool is_multi_line_extraction { get; set; } = false; // default to single line extraction

        public bool is_Text_extraction { get; set; } = false;
        // ✅ Returns a clean base name (no ID suffix)
        //public LayerRecord(Building b, Level l)
        //{
        //    Building = b;
        //    if (l == null)
        //        FloorName = Building.Levels[0];
        //    else
        //        FloorName = l;
        //}
        public string GetBaseLayerName()
        {
            string baseName = Category?.Code ?? "UNKNOWN";

            switch (Category?.Code)
            {
                case "MAIN_SLAB":
                case "SLAB":
                    baseName += $"_T{H_OR_THICKNESS}cm_{Description}";
                    break;

                case "BEAM":
                    baseName += $"_B{B}x{H_OR_THICKNESS}cm_{Description}";
                    break;
                case "WALL":
                    baseName += $"_T{H_OR_THICKNESS}cm_{Description}";
                    break;
                case "COLUMN":
                    baseName += $"from{from_level}_to{to_level}cm_{Description}";
                    break;
                case "PLAIN_CONCRETE":
                    baseName += $"_T{H_OR_THICKNESS}cm_{Description}";
                    break;
                default:
                    baseName += $"{B}X{H_OR_THICKNESS}_{Description}";
                    break;
            }
            this.Name = SanitizeLayerName(baseName);
            return SanitizeLayerName(baseName);
        }
        public static int ExtractIdFromLayerName(string layerName)
        {
            if (string.IsNullOrWhiteSpace(layerName))
                return 0;

            // Find "_ID" in the name
            int idIndex = layerName.LastIndexOf("_ID", StringComparison.OrdinalIgnoreCase);
            if (idIndex < 0)
                return 0; // No "_ID" found

            // Extract the numeric part after "_ID"
            string idPart = layerName.Substring(idIndex + 3); // skip "_ID"
            if (int.TryParse(idPart, out int id))
                return id;

            return 0;
        }
        // ✅ Returns name to use in AutoCAD (with ID appended)
        public string GetExportLayerNameWithId()
        {
            return $"{GetBaseLayerName()}_ID{Id}";
        }

        // ✅ Removes invalid AutoCAD characters
        private string SanitizeLayerName(string name)
        {
            return name
                .Replace(" ", "_")
                .Replace("/", "_")
                .Replace("\\", "_")
                .Replace(":", "_")
                .Replace("*", "_")
                .Replace("?", "_")
                .Replace("<", "_")
                .Replace(">", "_")
                .Replace("|", "_");
        }
    }
}
