using System;

namespace QSPlugin
{
    public enum QSUnit
    {
        m2,
        m3
    }

    [Serializable]
    public class QSElement
    {
        public string Id { get; set; }                       // e.g. "Slab1", "Beam3"
        public LayerRecord Layer { get; set; }               // Reference to LayerRecord
        public string AutoCADHandle { get; set; }

        public double Length { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Calc { get; set; }

       

        public QSElement()
        {
            Length = 0;
            Width = 0;
            Height = 0;
            Calc = 0;
           // BuildingName = string.Empty;
           // FloorName = string.Empty;
        }

        public override string ToString()
        {
            string layerName = Layer != null ? Layer.Name : "NoLayer";
            return $"{Id} | {layerName} | L={Length:F3}, W={Width:F3}, H={Height:F3}, Calc={Calc:F3}";
        }

        /// <summary>
        /// Converts this QSElement to a SQLite-friendly record (anonymous type or DTO).
        /// </summary>
        //public object ToSQLiteRecord()
        //{
        //    return new
        //    {
        //        Id = this.Id,
        //        LayerName = this.Layer?.Name,
        //        AutoCADHandle = this.AutoCADHandle,
        //        Length = this.Length,
        //        Width = this.Width,
        //        Height = this.Height,
        //        Calc = this.Calc,
        //        BuildingName = this.BuildingName,
        //        FloorName = this.FloorName,
        //        QSCategory = this.QSCategory,
        //        Unit = this.Unit.ToString()
        //    };
        //}
    }
}
