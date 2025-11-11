using QSPlugin.LOGIC;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QSPlugin.MODELS
{
    public class Str_Arch_Item
    {
        public int Id { get; set; } 
        public LayerCat_Group CategoryGroup { get; set; }
        public Building Building { get; set; }
        public Level FloorName { get; set; }

    }
}
