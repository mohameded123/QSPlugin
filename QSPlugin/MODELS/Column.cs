using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QSPlugin.MODELS
{
    public class Column
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public double B {  get; set; }
        public double H { get; set; }
        public string Building { get; set; }


        public Column(string name , double b , double h , string building) {
            Name = name;
            B = b;
            H = h;
            Id = name;
            Building = building;

        }


    }
}
