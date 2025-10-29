using SQLite;
using System.ComponentModel.DataAnnotations.Schema;

namespace QSPlugin
{
    public class LayerRecord
    {
        [PrimaryKey]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public string Name { get; set; }
        public LayerCategory Category { get; set; }
        public double Thickness { get; set; }
        public double B { get; set; }
        public double H { get; set; }
        public string AutoCADHandle { get; set; }
        public bool IsSlabDeducted { get; set; } = false;



        public string BuildingName { get; set; } = "rb";
        public string FloorName { get; set; } = "fl1";
        public string QSCategory { get; set; } = "Slabs";
        public QSUnit Unit { get; set; } = QSUnit.m3;

        // ✅ Returns a clean base name (no ID suffix)
        public string GetBaseLayerName()
        {
            string baseName = Category?.Code ?? "UNKNOWN";

            switch (Category?.Code)
            {
                case "MAIN_SLAB":
                case "SLAB":
                    baseName += $"_T{Thickness}cm";
                    break;

                case "BEAM":
                    baseName += $"_B{B}x{H}cm";
                    break;
            }
            this.Name = SanitizeLayerName(baseName);
            return SanitizeLayerName(baseName);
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