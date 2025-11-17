namespace QSPlugin.MODELS
{
    public class Column
    {
        public string Id { get; set; }
        public string Name
        {
            get => Id;
            set
            {
                
                Id = value; // only if Id is also a string (otherwise this causes another error)
            }
        }
        public double B { get; set; }
        public double H { get; set; }
        public string Building { get; set; }

    }
}
