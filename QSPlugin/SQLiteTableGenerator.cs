//using System;
//using System.Linq;
//using System.Reflection;
//using System.Text;

//namespace QSPlugin
//{
//    public static class SQLiteTableGenerator
//    {
//        public static string GenerateCreateTableSQL<T>()
//        {
//            var type = typeof(T);
//            var tableName = type.Name;
//            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

//            var sb = new StringBuilder();
//            sb.AppendLine($"CREATE TABLE IF NOT EXISTS {tableName} (");

//            foreach (var prop in properties)
//            {
//                string columnName = prop.Name;
//                string columnType = GetSQLiteType(prop.PropertyType);
//                bool isLast = prop == properties.Last();

//                // Detect primary key
//                if (columnName.Equals("Id", StringComparison.OrdinalIgnoreCase) ||
//                    columnName.Equals($"{tableName}Id", StringComparison.OrdinalIgnoreCase))
//                {
//                    sb.AppendLine($"    {columnName} INTEGER PRIMARY KEY AUTOINCREMENT{(isLast ? "" : ",")}");
//                }
//                else
//                {
//                    sb.AppendLine($"    {columnName} {columnType}{(isLast ? "" : ",")}");
//                }
//            }

//            sb.AppendLine(");");
//            return sb.ToString();
//        }

//        private static string GetSQLiteType(Type type)
//        {
//            if (type == typeof(int) || type == typeof(long)) return "INTEGER";
//            if (type == typeof(float) || type == typeof(double) || type == typeof(decimal)) return "REAL";
//            if (type == typeof(bool)) return "INTEGER";
//            if (type == typeof(string)) return "TEXT";
//            if (type == typeof(DateTime)) return "TEXT";
//            return "TEXT";
//        }
//    }
//}
