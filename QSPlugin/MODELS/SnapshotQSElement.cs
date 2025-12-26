using DocumentFormat.OpenXml.Office2013.WebExtension;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QSPlugin.MODELS
{
    internal class SnapshotQSElement
    {
        public int Id { get; set; }                       // e.g. "Slab1", "Beam3"
        
        public Snapshot snapshot { get; set; }

        public QSElement original_elem  { get; set; }

        public string Name { get; set; }
        public string Description { get; set; }

        public Snapshot_Layerrecord Layer { get; set; }               // Reference to LayerRecord
        public string AutoCADHandle { get; set; }
        public double Length { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Calc { get; set; } = 0;

        public int count { get; set; } = 1;
        public SnapshotQSElement()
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
