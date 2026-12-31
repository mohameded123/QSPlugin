using System;

namespace QSPlugin
{
    public enum QSUnit
    {
        m2,
        m3,
        m,
        count
    }

    [Serializable]
    public class QSElement
    {
        public int Id { get; set; }                       // e.g. "Slab1", "Beam3"
        public string Name { get; set; }
        public string Description { get; set; }

        public LayerRecord Layer { get; set; }               // Reference to LayerRecord
        public string AutoCADHandle { get; set; }
        public string Drawing { get; set; }                 // full path of the DWG: handles are only unique inside one drawing
        public double Length { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Calc { get; set; } = 0;

        public int count { get; set; } = 1;

        // Length or area exactly as measured, in drawing units. A field, so it is not stored in the database.
        // Null for elements loaded from the database: their Length is already in metres.
        [NonSerialized]
        public double? RawMeasure;

        public QSElement()
        {
            Length = 0;
            Width = 0;
            Height = 0;
            Calc = 0;

        }

        public override string ToString()
        {
            string layerName = Layer != null ? Layer.Name : "NoLayer";
            return $"{Id} | {layerName} | L={Length:F3}, W={Width:F3}, H={Height:F3}, Calc={Calc:F3}";
        }
    }
}
