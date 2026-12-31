namespace QSPlugin.MODELS
{
    public class Column
    {
        // The same column name can exist in several buildings, so the key is both.
        public string Id
        {
            get => $"{Building}|{Name}";
            set { } // derived, needed only so the database layer sees a normal property
        }
        public string Name { get; set; }
        public double B { get; set; }
        public double H { get; set; }
        public string Building { get; set; }

    }
}
