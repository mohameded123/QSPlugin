using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace QSPlugin
{
    public class DatabaseManager
    {
        private readonly string _dbPath;
        private readonly string _connectionString;

        public DatabaseManager()
        {
            _dbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "QSPlugin", "layers.db");
            Directory.CreateDirectory(Path.GetDirectoryName(_dbPath));
            _connectionString = $"Data Source={_dbPath};Version=3;";
            InitializeDatabase();
        }

        // ✅ Automatically create tables based on model classes
        private void InitializeDatabase()
        {
            bool createNew = !File.Exists(_dbPath);
            if (createNew)
                SQLiteConnection.CreateFile(_dbPath);

            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                // Automatically generate CREATE TABLE for your models
                ExecuteNonQuery(conn, SQLiteTableGenerator.GenerateCreateTableSQL<LayerRecord>());
                ExecuteNonQuery(conn, SQLiteTableGenerator.GenerateCreateTableSQL<QSElement>());
            }
        }

        private void ExecuteNonQuery(SQLiteConnection conn, string sql)
        {
            // MessageBox.Show("SQL:\n" + sql); // 👈 Add this
            using (var cmd = new SQLiteCommand(sql, conn))
                cmd.ExecuteNonQuery();
        }

        // ✅ Generic Save or Update (auto-generated SQL)
        //public void SaveOrUpdate<T>(T item)
        //{
        //    using (var conn = new SQLiteConnection(_connectionString))
        //    {
        //        conn.Open();

        //        var type = typeof(T);
        //        var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        //        // Find primary key property (commonly "Id")
        //        var idProp = props.FirstOrDefault(p => string.Equals(p.Name, "Id", StringComparison.OrdinalIgnoreCase));
        //        if (idProp == null)
        //            throw new InvalidOperationException($"Class {type.Name} must have an 'Id' property.");

        //        // Get current Id value
        //        object idValue = idProp.GetValue(item);

        //        // ✅ Type-adaptive check for new or existing record
        //        bool isNew = false;
        //        if (idValue == null)
        //        {
        //            isNew = true;
        //        }
        //        else
        //        {
        //            Type idType = Nullable.GetUnderlyingType(idProp.PropertyType) ?? idProp.PropertyType;

        //            if (idType == typeof(int))
        //                isNew = (int)idValue == 0;
        //            else if (idType == typeof(long))
        //                isNew = (long)idValue == 0L;
        //            else if (idType == typeof(Guid))
        //                isNew = (Guid)idValue == Guid.Empty;
        //            else if (idType == typeof(string))
        //                isNew = string.IsNullOrWhiteSpace(idValue.ToString());
        //            else
        //                isNew = idValue.Equals(Activator.CreateInstance(idType));
        //        }

        //        // Prepare lists of columns & parameters
        //        var columns = new List<string>();
        //        var parameters = new List<string>();
        //        var commandParams = new List<SQLiteParameter>();

        //        foreach (var prop in props)
        //        {
        //            if (prop == idProp) continue; // Skip Id for insert

        //            object value = prop.GetValue(item);
        //            if (prop.PropertyType.IsEnum)
        //                value = value?.ToString(); // Store enums as text
        //            else if (value == null)
        //                value = DBNull.Value;

        //            columns.Add(prop.Name);
        //            parameters.Add($"@{prop.Name}");
        //            commandParams.Add(new SQLiteParameter($"@{prop.Name}", value));
        //        }

        //        if (isNew)
        //        {
        //            // --- INSERT ---
        //            string insertQuery =
        //                $"INSERT INTO {type.Name} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", parameters)}); " +
        //                "SELECT last_insert_rowid();";

        //            using (var cmd = new SQLiteCommand(insertQuery, conn))
        //            {
        //                cmd.Parameters.AddRange(commandParams.ToArray());
        //                long newId = (long)cmd.ExecuteScalar();
        //                idProp.SetValue(item, Convert.ChangeType(newId, idProp.PropertyType));
        //            }
        //        }
        //        else
        //        {
        //            // --- UPDATE ---
        //            var setClauses = columns.Select(c => $"{c}=@{c}");
        //            string updateQuery =
        //                $"UPDATE {type.Name} SET {string.Join(", ", setClauses)} WHERE Id=@Id;";

        //            using (var cmd = new SQLiteCommand(updateQuery, conn))
        //            {
        //                cmd.Parameters.AddRange(commandParams.ToArray());
        //                cmd.Parameters.AddWithValue("@Id", idValue ?? DBNull.Value);
        //                cmd.ExecuteNonQuery();
        //            }
        //        }
        //    }
        //}
        public void SaveOrUpdate<T>(T obj)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                var type = typeof(T);
                string tableName = type.Name;

                var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                .Where(p => p.CanRead && p.CanWrite)
                                .ToList();

                // Find Id property
                var idProp = props.FirstOrDefault(p =>
                    string.Equals(p.Name, "Id", StringComparison.OrdinalIgnoreCase));
                if (idProp == null)
                    throw new InvalidOperationException($"Class {type.Name} must have an 'Id' property.");

                object idValue = idProp.GetValue(obj);

                // Determine if new record
                bool isNew = idValue == null ||
                             idValue.Equals(Activator.CreateInstance(
                                 Nullable.GetUnderlyingType(idProp.PropertyType) ?? idProp.PropertyType));

                var values = new Dictionary<string, object>();

                foreach (var prop in props)
                {
                    if (prop == idProp) continue;

                    object val = prop.GetValue(obj);

                    if (val == null)
                    {
                        values[prop.Name] = DBNull.Value;
                        continue;
                    }

                    Type propType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

                    // 🟩 Handle enums
                    if (propType.IsEnum)
                    {
                        values[prop.Name] = val.ToString();
                        continue;
                    }

                    // 🟩 Handle LayerCategory
                    if (val is LayerCategory cat)
                    {
                        values[prop.Name] = cat.Code;
                        continue;
                    }

                    // 🟩 Handle One-to-One relationships (child object)
                    if (!propType.IsPrimitive && propType != typeof(string) && propType != typeof(DateTime)
                        && !propType.IsEnum && !typeof(System.Collections.IEnumerable).IsAssignableFrom(propType))
                    {
                        var fkIdProp = propType.GetProperty("Id");
                        if (fkIdProp != null)
                        {
                            object fkIdValue = fkIdProp.GetValue(val);
                            if (fkIdValue == null || fkIdValue.Equals(0))
                            {
                                SaveOrUpdate(val); // recursively save child
                                fkIdValue = fkIdProp.GetValue(val);
                            }
                            values[prop.Name] = fkIdValue;
                        }
                        else
                        {
                            values[prop.Name] = Newtonsoft.Json.JsonConvert.SerializeObject(val);
                        }
                        continue;
                    }

                    // 🟩 Handle Lists (One-to-Many)
                    if (typeof(System.Collections.IEnumerable).IsAssignableFrom(propType) && propType != typeof(string))
                    {
                        // Save later after parent has ID
                        continue;
                    }

                    // 🟩 Default simple value
                    values[prop.Name] = val;
                }

                // --- SQL build ---
                string columns = string.Join(", ", values.Keys.Select(k => $"[{k}]"));
                string parameters = string.Join(", ", values.Keys.Select(k => $"@{k}"));

                using (var tran = conn.BeginTransaction())
                {
                    if (isNew)
                    {
                        // INSERT
                        string insertSql = $@"
INSERT INTO [{tableName}] ({columns})
VALUES ({parameters});
SELECT last_insert_rowid();";

                        using (var cmd = new SQLiteCommand(insertSql, conn, tran))
                        {
                            foreach (var kvp in values)
                                cmd.Parameters.AddWithValue("@" + kvp.Key, kvp.Value);

                            long newId = (long)cmd.ExecuteScalar();
                            idProp.SetValue(obj, Convert.ChangeType(newId, idProp.PropertyType));
                        }
                    }
                    else
                    {
                        // UPDATE
                        var setClauses = values.Keys.Select(k => $"[{k}] = @{k}");
                        string updateSql = $@"
UPDATE [{tableName}]
SET {string.Join(", ", setClauses)}
WHERE Id = @Id;";

                        using (var cmd = new SQLiteCommand(updateSql, conn, tran))
                        {
                            foreach (var kvp in values)
                                cmd.Parameters.AddWithValue("@" + kvp.Key, kvp.Value);

                            cmd.Parameters.AddWithValue("@Id", idValue ?? DBNull.Value);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    tran.Commit();
                }

                // 🟩 Handle One-to-Many after parent saved
                foreach (var prop in props)
                {
                    var propType = prop.PropertyType;
                    if (typeof(System.Collections.IEnumerable).IsAssignableFrom(propType) && propType != typeof(string))
                    {
                        var list = prop.GetValue(obj) as System.Collections.IEnumerable;
                        if (list == null) continue;

                        foreach (var child in list)
                        {
                            var childType = child.GetType();
                            var fk = childType.GetProperties()
                                .FirstOrDefault(p => p.PropertyType == type);

                            if (fk != null)
                            {
                                fk.SetValue(child, obj);
                            }

                            SaveOrUpdate(child);
                        }
                    }
                }
            }
        }


        public List<T> GetAll<T>() where T : new()
        {
            var result = new List<T>();

            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                string tableName = typeof(T).Name;
                string query = $"SELECT * FROM [{tableName}]";

                using (var cmd = new SQLiteCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

                    while (reader.Read())
                    {
                        var obj = new T();

                        foreach (var prop in props)
                        {
                            string columnName = prop.Name;

                            if (!ColumnExists(reader, columnName))
                            {
                                var fkColumn = columnName;
                                if (ColumnExists(reader, fkColumn))
                                    columnName = fkColumn;
                                else
                                    continue;
                            }

                            object rawValue = reader[columnName];
                            if (rawValue == DBNull.Value) continue;

                            Type propType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

                            // 🔹 Handle foreign key (1:1)
                            //if (columnName.EndsWith("Id") && !propType.IsPrimitive && propType != typeof(string))
                            //{
                            //    long fkValue = Convert.ToInt64(rawValue);
                            //    var relatedEntity = LoadById(propType, fkValue, conn);
                            //    prop.SetValue(obj, relatedEntity);
                            //}

                            // 🔹 Handle foreign key (detect like Save)
                            //if (!propType.IsPrimitive && propType != typeof(string) && propType != typeof(DateTime))
                            //{
                            //    // Try direct foreign key column (like "LayerId" or "Layer")
                            //    string fkColumn = "Id";

                            //    long fkValue = -1;
                            //    bool foundFk = false;

                            //    if (ColumnExists(reader, fkColumn))
                            //    {
                            //        fkValue = Convert.ToInt64(reader[fkColumn]);
                            //        foundFk = true;
                            //    }
                            //    else if (ColumnExists(reader, columnName))
                            //    {
                            //        // Sometimes the column itself IS the FK (e.g., stored as integer with same name)
                            //        var value = reader[columnName];
                            //        if (value != DBNull.Value)
                            //        {
                            //            fkValue = Convert.ToInt64(value);
                            //            foundFk = true;
                            //        }
                            //    }

                            //    if (foundFk && fkValue > 0)
                            //    {
                            //        try
                            //        {
                            //            var relatedEntity = LoadById(propType, fkValue, conn);
                            //            if (relatedEntity != null)
                            //                prop.SetValue(obj, relatedEntity);
                            //        }
                            //        catch
                            //        {
                            //            // fallback: skip if not resolvable
                            //        }
                            //    }
                            //    else
                            //    {
                            //        //// fallback: maybe the FK is stored by name (like string reference)
                            //        //if (propType == typeof(LayerRecord))
                            //        //{
                            //        //    var allLayers = _cacheLayers ?? (_cacheLayers = GetAll<LayerRecord>());
                            //        //    var match = allLayers.FirstOrDefault(l => l.Name == rawValue.ToString());
                            //        //    if (match != null)
                            //        //        prop.SetValue(obj, match);
                            //        //}
                            //    }
                            //}



                            // 🔹 Detect potential foreign key
                            if (!propType.IsPrimitive && propType != typeof(string) && !propType.IsEnum && propType != typeof(DateTime))
                            {
                                object relatedEntity = null;

                                // Try matching direct object by name or by "NameId"
                                string fkColumn = prop.Name;
                                string fkColumnId ="Id";
                                  if (propType == typeof(LayerCategory))
                                {
                                   
                                    var cat = CategoryRegistry.Get(rawValue as string);
                                    prop.SetValue(obj, cat);
                                }

                               else if (ColumnExists(reader, fkColumn))
                                {
                                    // if stored as JSON (complex object)
                                    var raw = reader[fkColumn];
                                    if (raw != DBNull.Value && raw is string strVal && strVal.TrimStart().StartsWith("{"))
                                    {
                                        relatedEntity = Newtonsoft.Json.JsonConvert.DeserializeObject(strVal, propType);
                                    }
                                    else
                                    {
                                        // maybe FK stored as numeric Id inside same column
                                        if (long.TryParse(raw.ToString(), out long idVal))
                                            relatedEntity = LoadById(propType, idVal, conn);
                                    }
                                }
                                else if (ColumnExists(reader, fkColumnId))
                                {
                                    // standard FK format: SomeObjectId
                                    object raw = reader[fkColumnId];
                                    if (raw != DBNull.Value)
                                    {
                                        long idVal = Convert.ToInt64(raw);
                                        relatedEntity = LoadById(propType, idVal, conn);
                                    }
                                }

                                if (relatedEntity != null)
                                    prop.SetValue(obj, relatedEntity);

                                continue;
                            }


                            // 🔹 Handle Enum
                            else if (propType.IsEnum)
                            {
                                prop.SetValue(obj, Enum.Parse(propType, rawValue.ToString()));
                            }
                            // 🔹 Handle LayerCategory
                            else if (propType == typeof(LayerCategory))
                            {
                               
                                var cat = CategoryRegistry.Get(rawValue as string);
                                prop.SetValue(obj, cat);
                            }
                            // 🔹 Regular scalar property
                            else
                            {
                                

                                object value = Convert.ChangeType(rawValue, propType);
                                prop.SetValue(obj, value);
                            }
                        }

                        result.Add(obj);
                    }
                }

                // ✅ After parent load → load child collections
                foreach (var parent in result)
                {
                    var parentType = typeof(T);
                    var parentProps = parentType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

                    foreach (var prop in parentProps)
                    {
                        var propType = prop.PropertyType;

                        if (typeof(System.Collections.IEnumerable).IsAssignableFrom(propType) &&
                            propType != typeof(string))
                        {
                            // Is it a List<TChild>?
                            var genericArg = propType.IsGenericType ? propType.GetGenericArguments()[0] : null;
                            if (genericArg == null) continue;

                            // find the child table
                            string childTable = genericArg.Name;

                            // find FK property in child (like ParentId)
                            var fkProp = genericArg.GetProperties()
                                .FirstOrDefault(p => p.PropertyType == parentType || p.Name == parentType.Name + "Id");

                            if (fkProp == null) continue;

                            // get parent's Id value
                            var parentIdProp = parentType.GetProperty("Id");
                            if (parentIdProp == null) continue;

                            var parentId = parentIdProp.GetValue(parent);
                            if (parentId == null) continue;

                            // 🔹 load children from DB
                            string fkColumnName = fkProp.Name == parentType.Name
                                ? parentType.Name + "Id"
                                : fkProp.Name;

                            string childQuery = $"SELECT * FROM [{childTable}] WHERE [{fkColumnName}] = @ParentId";

                            var children = new List<object>();
                            using (var childCmd = new SQLiteCommand(childQuery, conn))
                            {
                                childCmd.Parameters.AddWithValue("@ParentId", parentId);
                                using (var childReader = childCmd.ExecuteReader())
                                {
                                    while (childReader.Read())
                                    {
                                        var child = Activator.CreateInstance(genericArg);
                                        var childProps = genericArg.GetProperties(BindingFlags.Public | BindingFlags.Instance);

                                        foreach (var cprop in childProps)
                                        {
                                            string columnName = cprop.Name;
                                            if (!ColumnExists(childReader, columnName))
                                            {
                                                var fkColumn = columnName + "Id";
                                                if (ColumnExists(childReader, fkColumn))
                                                    columnName = fkColumn;
                                                else
                                                    continue;
                                            }

                                            object rawValue = childReader[columnName];
                                            if (rawValue == DBNull.Value) continue;

                                            Type propType2 = Nullable.GetUnderlyingType(cprop.PropertyType) ?? cprop.PropertyType;

                                            if (propType2.IsEnum)
                                            {
                                                cprop.SetValue(child, Enum.Parse(propType2, rawValue.ToString()));
                                            }
                                            else if (propType2 == typeof(LayerCategory))
                                            {
                                                var cat = CategoryRegistry.Get(rawValue as string);
                                                cprop.SetValue(child, cat);
                                            }
                                            else
                                            {
                                                cprop.SetValue(child, Convert.ChangeType(rawValue, propType2));
                                            }
                                        }

                                        children.Add(child);
                                    }
                                }
                            }

                            // convert List<object> → List<TChild>
                            var listType = typeof(List<>).MakeGenericType(genericArg);
                            var typedList = (IList)Activator.CreateInstance(listType);
                            foreach (var child in children)
                                typedList.Add(child);

                            prop.SetValue(parent, typedList);
                        }
                    }
                }
            }

            return result;
        }



        private bool ColumnExists(SQLiteDataReader reader, string columnName)
        {
            for (int i = 0; i < reader.FieldCount; i++)
                if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private object LoadById(Type entityType, long id, SQLiteConnection conn)
        {
            string tableName = entityType.Name;
            string query = $"SELECT * FROM [{tableName}] WHERE Id = @Id LIMIT 1;";

            using (var cmd = new SQLiteCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;

                    var obj = Activator.CreateInstance(entityType);
                    var props = entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

                    foreach (var prop in props)
                    {
                        if (!ColumnExists(reader, prop.Name))
                            continue;

                        object value = reader[prop.Name];
                        if (value == DBNull.Value) continue;

                        Type propType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                        if (propType.IsEnum)
                            value = Enum.Parse(propType, value.ToString());
                       
                        else if (prop.PropertyType == typeof( LayerCategory))
                        {
                         
                            value = CategoryRegistry.Get(value as string);

                        }
                        else
                            value = Convert.ChangeType(value, propType);

                        prop.SetValue(obj, value);
                    }

                    return obj;
                }
            }
        }
        public void Update<T>(T record)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                var type = typeof(T);
                var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                .Where(p => p.CanRead && p.CanWrite)
                                .ToList();

                // ✅ Find Id property
                var idProp = props.FirstOrDefault(p =>
                    string.Equals(p.Name, "Id", StringComparison.OrdinalIgnoreCase));
                if (idProp == null)
                    throw new InvalidOperationException($"Class {type.Name} must have an 'Id' property.");

                var idValue = idProp.GetValue(record);
                if (idValue == null)
                    throw new InvalidOperationException("Cannot update record without a valid Id.");

                // ✅ Build update statement dynamically
                var setClauses = new List<string>();
                var parameters = new Dictionary<string, object>();

                foreach (var p in props)
                {
                    if (p == idProp)
                        continue;

                    string paramName = "@" + p.Name;
                    setClauses.Add($"[{p.Name}] = {paramName}");

                    object value = p.GetValue(record);

                    if (value == null)
                    {
                        value = DBNull.Value;
                    }
                    else if (p.PropertyType == typeof(LayerCategory))
                    {
                        // ✅ store only the category code
                        var cat = value as LayerCategory;
                        value = cat?.Code;
                    }
                    else if (p.PropertyType.IsEnum)
                    {
                        // ✅ store enums as string
                        value = value.ToString();
                    }

                    parameters[paramName] = value;
                }

                string sql = $@"UPDATE [{type.Name}] 
                        SET {string.Join(", ", setClauses)} 
                        WHERE Id = @Id;";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    foreach (var kvp in parameters)
                        cmd.Parameters.AddWithValue(kvp.Key, kvp.Value);

                    cmd.Parameters.AddWithValue("@Id", idValue);

                    cmd.ExecuteNonQuery();
                }
            }
        }
        public void Delete<T>(T record)
        {
            if (record == null)
                throw new ArgumentNullException(nameof(record));

            Type type = typeof(T);
            var idProp = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                             .FirstOrDefault(p => string.Equals(p.Name, "Id", StringComparison.OrdinalIgnoreCase));

            if (idProp == null)
                throw new InvalidOperationException($"Type {type.Name} does not define an 'Id' property.");

            object idValue = idProp.GetValue(record);

            if (idValue == null)
                throw new InvalidOperationException("Id is null - cannot delete record without Id.");

            // Convert Id into a comparable DB-friendly type
            object finalId = ConvertIdToComparableValue(idValue, idProp.PropertyType);
            if (finalId == null)
                throw new InvalidOperationException("Id is empty or not valid for deletion.");

            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                string tableName = $"[{type.Name}]";
                string idColumnName = $"[{idProp.Name}]";

                string sql = $"DELETE FROM {tableName} WHERE {idColumnName} = @Id;";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    // Handle all types of Id correctly
                    if (finalId is Guid guid)
                        cmd.Parameters.AddWithValue("@Id", guid.ToString());
                    else
                        cmd.Parameters.AddWithValue("@Id", finalId);

                    

                    int rows = cmd.ExecuteNonQuery();

                    if (rows == 0)
                        throw new InvalidOperationException($"Delete executed but no rows were affected — record with Id '{idValue}' not found.");
                }
            }
        }


        private object ConvertIdToComparableValue(object idValue, Type idPropType)
        {
            if (idValue == null) return null;

            // unwrap Nullable<T>
            var targetType = Nullable.GetUnderlyingType(idPropType) ?? idPropType;

            try
            {
                if (targetType == typeof(int))
                {
                    if (idValue is int) return (int)idValue;
                    if (int.TryParse(idValue.ToString(), out var i)) return i;
                    return null;
                }
                if (targetType == typeof(long))
                {
                    if (idValue is long) return (long)idValue;
                    if (long.TryParse(idValue.ToString(), out var l)) return l;
                    return null;
                }
                if (targetType == typeof(Guid))
                {
                    if (idValue is Guid) return (Guid)idValue;
                    if (Guid.TryParse(idValue.ToString(), out var g)) return g;
                    return null;
                }
                if (targetType == typeof(string))
                {
                    var s = idValue.ToString();
                    return string.IsNullOrWhiteSpace(s) ? null : s;
                }

                // Fallback for other numeric types: try Convert.ChangeType carefully
                if (targetType.IsPrimitive)
                {
                    return Convert.ChangeType(idValue, targetType);
                }

                // last resort: use string
                var str = idValue.ToString();
                return string.IsNullOrWhiteSpace(str) ? null : str;
            }
            catch
            {
                return null;
            }
        }

        //// ✅ Generic Replace(insert or update even without Id)
        //public void Save<T>(T obj)
        //{
        //    using (var conn = new SQLiteConnection(_connectionString))
        //    {
        //        conn.Open();

        //        Type type = typeof(T);
        //        string tableName = type.Name;

        //        var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
        //                        .Where(p => p.CanRead && p.CanWrite)
        //                        .ToList();

        //        // 🔹 Convert object properties into a dictionary (column → value)
        //        var values = new Dictionary<string, object>();

        //        foreach (var prop in props)
        //        {
        //            object val = prop.GetValue(obj);

        //            if (val == null)
        //            {
        //                values[prop.Name] = DBNull.Value;
        //                continue;
        //            }

        //            Type propType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

        //            // 🔸 Handle Enum → store as text
        //            if (propType.IsEnum)
        //            {
        //                values[prop.Name] = val.ToString();
        //            }
        //            // 🔸 Handle relationships: LayerCategory, or other complex objects
        //            // 🔹 Handle LayerCategory directly
        //            if (val is LayerCategory cat)
        //            {
        //                values[prop.Name] = cat.Code; // store only the code

        //               
        //                continue;
        //            }

        //            // 🔹 Handle complex objects and relationships
        //            else if (!propType.IsPrimitive && propType != typeof(string) && propType != typeof(DateTime) && !propType.IsValueType)
        //            {
        //                var fkProp = propType.GetProperty("Id");

        //                if (fkProp != null)
        //                {
        //                    object fkValue = fkProp.GetValue(val);
        //                    if (fkValue == null || fkValue.Equals(0))
        //                    {
        //                        Save(val);
        //                        fkValue = fkProp.GetValue(val);
        //                    }
        //                    values[prop.Name] = fkValue;
        //                }
        //                else
        //                {
        //                    // If no Id, serialize to JSON or skip
        //                    values[prop.Name] = Newtonsoft.Json.JsonConvert.SerializeObject(val);
        //                }
        //            }
        //            else
        //            {
        //                values[prop.Name] = val;
        //            }
        //        }

        //        // 🔹 Identify Id property (auto increment handling)
        //        var idProp = props.FirstOrDefault(p => string.Equals(p.Name, "Id", StringComparison.OrdinalIgnoreCase));
        //        bool idIsAutoIncrement = false;
        //        object idValue = null;

        //        if (idProp != null)
        //        {
        //            idValue = idProp.GetValue(obj);
        //            var idType = Nullable.GetUnderlyingType(idProp.PropertyType) ?? idProp.PropertyType;

        //            if (idType == typeof(int) || idType == typeof(long))
        //                idIsAutoIncrement = true;
        //        }

        //        // Skip Id if it's auto-increment and not set
        //        if (idProp != null && idIsAutoIncrement)
        //        {
        //            long numericId = 0;
        //            if (idValue != null)
        //            {
        //                try { numericId = Convert.ToInt64(idValue); } catch { numericId = 0; }
        //            }

        //            if (numericId == 0)
        //                values.Remove(idProp.Name);
        //        }

        //        // 🔹 Build dynamic INSERT statement
        //        string columns = string.Join(", ", values.Keys.Select(k => $"[{k}]"));
        //        string parameters = string.Join(", ", values.Keys.Select(k => $"@{k}"));


        //        string insertSql = $@"
        //INSERT OR REPLACE INTO [{tableName}]
        //({columns})
        //VALUES ({parameters});
        //";

        //        using (var tran = conn.BeginTransaction())
        //        using (var cmd = new SQLiteCommand(insertSql, conn, tran))
        //        {
        //            foreach (var kvp in values)
        //                cmd.Parameters.AddWithValue("@" + kvp.Key, kvp.Value);

        //            cmd.ExecuteNonQuery();

        //            // 🔹 Update auto-generated Id
        //            if (idProp != null && idIsAutoIncrement)
        //            {
        //                long numericId = 0;
        //                if (idValue != null)
        //                {
        //                    try { numericId = Convert.ToInt64(idValue); } catch { numericId = 0; }
        //                }

        //                if (numericId == 0)
        //                {
        //                    using (var idCmd = new SQLiteCommand("SELECT last_insert_rowid()", conn, tran))
        //                    {
        //                        object newIdObj = idCmd.ExecuteScalar();
        //                        if (newIdObj != null && long.TryParse(newIdObj.ToString(), out long newId))
        //                        {
        //                            object converted = Convert.ChangeType(newId, Nullable.GetUnderlyingType(idProp.PropertyType) ?? idProp.PropertyType);
        //                            idProp.SetValue(obj, converted);
        //                        }
        //                    }
        //                }
        //            }

        //            tran.Commit();
        //        }
        //    }
        //}

        public void Save<T>(T obj)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                Type type = typeof(T);
                string tableName = type.Name;

                var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                .Where(p => p.CanRead && p.CanWrite)
                                .ToList();

                var values = new Dictionary<string, object>();

                foreach (var prop in props)
                {
                    object val = prop.GetValue(obj);

                    if (val == null)
                    {
                        values[prop.Name] = DBNull.Value;
                        continue;
                    }

                    Type propType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

                    // 🔹 Handle Enum
                    if (propType.IsEnum)
                    {
                        values[prop.Name] = val.ToString();
                        continue;
                    }

                    // 🔹 Handle LayerCategory
                    if (val is LayerCategory cat)
                    {
                        values[prop.Name] = cat.Code;
                        continue;
                    }

                    // ✅ Handle 1️⃣ → Many (List<TChild>)
                    if (typeof(System.Collections.IEnumerable).IsAssignableFrom(propType) && propType != typeof(string))
                    {
                        var list = val as System.Collections.IEnumerable;
                        if (list != null)
                        {
                            // Delay saving children until parent has ID
                            // We'll handle this *after* parent save
                        }
                        continue;
                    }

                    // 🔹 Handle complex 1:1 objects
                    else if (!propType.IsPrimitive && propType != typeof(string) && propType != typeof(DateTime) && !propType.IsValueType)
                    {
                        var fkProp = propType.GetProperty("Id");

                        if (fkProp != null)
                        {
                            object fkValue = fkProp.GetValue(val);
                            if (fkValue == null || fkValue.Equals(0))
                            {
                                Save(val);
                                fkValue = fkProp.GetValue(val);
                            }
                            values[prop.Name] = fkValue;
                        }
                        else
                        {
                            values[prop.Name] = Newtonsoft.Json.JsonConvert.SerializeObject(val);
                        }
                    }
                    else
                    {
                        values[prop.Name] = val;
                    }
                }

                // 🔹 Handle auto-increment ID
                var idProp = props.FirstOrDefault(p => string.Equals(p.Name, "Id", StringComparison.OrdinalIgnoreCase));
                bool idIsAutoIncrement = false;
                object idValue = null;

                if (idProp != null)
                {
                    idValue = idProp.GetValue(obj);
                    var idType = Nullable.GetUnderlyingType(idProp.PropertyType) ?? idProp.PropertyType;

                    if (idType == typeof(int) || idType == typeof(long))
                        idIsAutoIncrement = true;
                }

                if (idProp != null && idIsAutoIncrement)
                {
                    long numericId = 0;
                    if (idValue != null)
                    {
                        try { numericId = Convert.ToInt64(idValue); } catch { numericId = 0; }
                    }

                    if (numericId == 0)
                        values.Remove(idProp.Name);
                }

                // 🔹 Build and execute INSERT
                string columns = string.Join(", ", values.Keys.Select(k => $"[{k}]"));
                string parameters = string.Join(", ", values.Keys.Select(k => $"@{k}"));

                string insertSql = $@"
INSERT OR REPLACE INTO [{tableName}]
({columns})
VALUES ({parameters});
";

                using (var tran = conn.BeginTransaction())
                using (var cmd = new SQLiteCommand(insertSql, conn, tran))
                {
                    foreach (var kvp in values)
                        cmd.Parameters.AddWithValue("@" + kvp.Key, kvp.Value);

                    cmd.ExecuteNonQuery();

                    // 🔹 Handle auto ID after insert
                    if (idProp != null && idIsAutoIncrement)
                    {
                        long numericId = 0;
                        if (idValue != null)
                        {
                            try { numericId = Convert.ToInt64(idValue); } catch { numericId = 0; }
                        }

                        if (numericId == 0)
                        {
                            using (var idCmd = new SQLiteCommand("SELECT last_insert_rowid()", conn, tran))
                            {
                                object newIdObj = idCmd.ExecuteScalar();
                                if (newIdObj != null && long.TryParse(newIdObj.ToString(), out long newId))
                                {
                                    object converted = Convert.ChangeType(newId, Nullable.GetUnderlyingType(idProp.PropertyType) ?? idProp.PropertyType);
                                    idProp.SetValue(obj, converted);
                                }
                            }
                        }
                    }

                    tran.Commit();
                }

                // ✅ AFTER SAVING PARENT → handle 1-to-many child lists
                foreach (var prop in props)
                {
                    var propType = prop.PropertyType;
                    if (typeof(System.Collections.IEnumerable).IsAssignableFrom(propType) && propType != typeof(string))
                    {
                        var list = prop.GetValue(obj) as System.Collections.IEnumerable;
                        if (list == null) continue;

                        foreach (var item in list)
                        {
                            var child = item;
                            var childType = child.GetType();

                            // Find FK property that refers to the parent (same type)
                            var fk = childType.GetProperties()
                                .FirstOrDefault(p => p.PropertyType == type);

                            if (fk != null)
                            {
                                fk.SetValue(child, obj);
                            }

                            // Save each child
                            Save(child);
                        }
                    }
                }
            }
        }

    }
}

// ✅ SQLite Table Generator (Reflection-based)
public static class SQLiteTableGenerator
{
    public static string GenerateCreateTableSQL<T>()
    {
        var type = typeof(T);
        var tableName = type.Name;
        var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        var sb = new StringBuilder();
        sb.AppendLine($"CREATE TABLE IF NOT EXISTS {tableName} (");

        var columnDefs = new List<string>();

        foreach (var p in props)
        {
            string columnName = p.Name;
            string columnType = GetSQLiteType(p.PropertyType);
            bool isPrimaryKey = columnName.Equals("Id", StringComparison.OrdinalIgnoreCase);

            var columnDef = $"    {columnName} {columnType}";
            if (isPrimaryKey)
                columnDef += " PRIMARY KEY";

            columnDefs.Add(columnDef);
        }

        // ✅ Join columns safely with commas (no trailing comma)
        sb.AppendLine(string.Join(",\n", columnDefs));
        sb.AppendLine(");");

        return sb.ToString();
    }


    private static string GetSQLiteType(Type type)
    {
        if (type == typeof(int) || type == typeof(long)) return "INTEGER";
        if (type == typeof(float) || type == typeof(double) || type == typeof(decimal)) return "REAL";
        if (type == typeof(bool)) return "INTEGER";
        if (type == typeof(string)) return "TEXT";
        if (type == typeof(DateTime)) return "TEXT";
        return "TEXT";
    }
}

