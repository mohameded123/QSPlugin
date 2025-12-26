using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QSPlugin.MODELS
{
    internal class Snopshot
    {
        public int Id { get; set; }
        public String building { get; set; }
        public String floor { get; set; }
        public LayerCat_Group category_group{ get; set; }
        public Snopshot() { 
        }

        public string Name { get; set; }
        public bool Isbaseline { get; set; } = false;
        public DateTime CreatedAt { get; set; }

        public QSUnit sapshot_unit { get; set; } = QSUnit.m3;

        public string Notes { get; set; }

        public Double snapshot_value { get; set; }
        //  public long SizeInBytes { get; set; }
    }
}
