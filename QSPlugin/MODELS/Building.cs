using System;
using System.Collections.Generic;

namespace QSPlugin.LOGIC
{
    public class Building
    {
        public String Id { get; set; }
        public String Name { get; set; }
        public List<Level> Levels { get; set; }
        //public List<LayerRecord> Layers { get; set; }
        public Building()
        {
        }
    }
}
