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
        public bool IsSlabDeducted { get; set; }=false;



        public string BuildingName { get; set; } = "rb";
        public string FloorName { get; set; } = "fl1";
        public string QSCategory { get; set; } = "Slabs";
        public QSUnit Unit { get; set; } = QSUnit.m3;


        //public void Idcreation()
        //{
        //    Id = Name + Category.ToString() + Thickness.ToString() + B.ToString() + H.ToString()+BuildingName+FloorName+QSCategory;

        //}
        //public enum building
        //{
        //    BuildingA,
        //    BuildingB,
        //    BuildingC
        //}

    }

    //public class LayerRecordDB
    //{
    //    [PrimaryKey]
    //    public string Name { get; set; }
    //    public string Category { get; set; }
    //    public double Thickness { get; set; }
    //    public double B { get; set; }
    //    public double H { get; set; }
    //    public string AutoCADHandle { get; set; }

    //    public LayerRecord ToLayerRecord()
    //    {
    //        LayerCategory category;
    //        if (!System.Enum.TryParse(Category, out category))
    //            category = LayerCategory.Slab;

    //        return new LayerRecord
    //        {
               
    //            Name = Name,
    //            Category = category,
    //            Thickness = Thickness,
    //            B = B,
    //            H = H , 
    //             AutoCADHandle = AutoCADHandle
    //        };
    //    }
    //}
}
