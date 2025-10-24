namespace QSPlugin
{
    public enum LayerCategory
    {
        MainSlab,
        Slab,
        Beam,
        Column,
        Wall,
        Openings, 
        Landing,
        Stairs,
        DropPanel
    }
    public static class LayerCategoryExtensions
    {
        /// <summary>
        /// Generates a layer name based on the category and its dimensions.
        /// </summary>
        /// <param name="category">The layer category enum.</param>
        /// <param name="record">The layer record with dimensions.</param>
        /// <returns>A formatted layer name string.</returns>
        public static void GenerateLayerName(this LayerCategory category, LayerRecord record)
        {
            string name = string.Empty;

            switch (category)
            {
                case LayerCategory.MainSlab:
                case LayerCategory.Slab:
                    name = $"{category}_T{record.Thickness}cm";
                    break;

                case LayerCategory.Beam:
                    name = $"{category}_B{record.B}x{record.H}cm";
                    break;

                case LayerCategory.Stairs:
                    name = $"{category}_W{record.B}cm"; // Assuming W is stored in B or add separate W field
                    break;

                default:
                    name = category.ToString();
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

            record.Name= name;
        }
    }
}
