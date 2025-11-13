using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using QSPlugin;
using QSPlugin.LOGIC;
using QSPlugin.MODELS;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

public class AutoCADWatcher : IDisposable
{
    private readonly DatabaseManager _db;
    private readonly List<QSElement> _elements;  // in-memory list (filtered to current building + level)
    private readonly object _lock = new object();
    private bool _isWatching = false;
    private readonly QSCalcEngine _engine;

    private readonly Building _currentBuilding;

    private readonly Level _currentLevel;

    private readonly TimeSpan _modCooldown = TimeSpan.FromMilliseconds(400);
    private readonly Dictionary<string, DateTime> _recentMods = new Dictionary<string, DateTime>();
    private readonly HashSet<string> _recentHandles = new HashSet<string>();

    public bool IsWatching { get { return _isWatching; } set { _isWatching = value; } }

    public AutoCADWatcher(DatabaseManager db, QSCalcEngine qSCalcEngine, Building currentBuilding, Level currentLevel , List<QSElement> filterd_qslist)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _elements = filterd_qslist ?? throw new ArgumentNullException(nameof(filterd_qslist));
        _engine = qSCalcEngine ?? throw new ArgumentNullException(nameof(qSCalcEngine));
        _currentBuilding = currentBuilding;
        _currentLevel = currentLevel;
    }

    public void StartWatching()
    {
       // if (!_isWatching) return;
        try
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) throw new InvalidOperationException("No active AutoCAD document.");

            var db = doc.Database;
            db.ObjectAppended += Db_ObjectAppended;
            db.ObjectErased += Db_ObjectErased;
            db.ObjectModified += Db_ObjectModified;

            // ✅ Load only elements for current building + level
            if (_currentBuilding != null && _currentLevel != null)
            {
                var filtered = _db.GetAll<QSElement>()
                    .Where(e => e.Layer.Building == _currentBuilding.Name && e.Layer.FloorName == _currentLevel.name)
                    .ToList();

                lock (_lock)
                {
                    _elements.Clear();
                    _elements.AddRange(filtered);
                }

                WriteEditorMessage($"Loaded {_elements.Count} elements for Building={_currentBuilding.Name}, Level={_currentLevel.name}");
            }

            _isWatching = true;
            WriteEditorMessage("AutoCADWatcher started.");
        }
        catch (Exception ex)
        {
            WriteEditorMessage("Failed to start AutoCADWatcher: " + ex.Message);
        }
    }

    public void StopWatching()
    {
       // if (!_isWatching) return;
        try
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc != null)
            {
                var db = doc.Database;
                db.ObjectAppended -= Db_ObjectAppended;
                db.ObjectErased -= Db_ObjectErased;
                db.ObjectModified -= Db_ObjectModified;
            }

            _isWatching = false;
            WriteEditorMessage("AutoCADWatcher stopped.");
        }
        catch (Exception ex)
        {
            WriteEditorMessage("Failed to stop AutoCADWatcher: " + ex.Message);
        }
    }

    //private void Db_ObjectAppended(object sender, ObjectEventArgs e)
    //{


    //    try
    //    {
    //        if (!(e.DBObject is Entity ent)) return;
    //        var elem = CreateElementFromEntity(ent);
    //        if (elem == null) return;

    //        lock (_lock)
    //        {

    //            if (_elements.Any(x => x.AutoCADHandle == elem.AutoCADHandle))
    //                return;

    //            _elements.Add(elem);


    //        }

    //        Task.Run(() =>
    //        {


    //            try {
    //                //Debug.WriteLine($"saved element is {elem.Name}   {elem.Layer.Name}  {elem.Length}");
    //                _db.SaveOrUpdate(elem);

    //            }
    //            catch (Exception exDb) { WriteEditorMessage("DB save failed (append): " + exDb.Message); }
    //        });

    //        WriteEditorMessage($"Appended entity -> QSElement added: {elem.AutoCADHandle}");
    //    }
    //    catch (Exception ex)
    //    {
    //        WriteEditorMessage("ObjectAppended handler error: " + ex.Message);
    //    }
    //}

    //private void Db_ObjectAppended(object sender, ObjectEventArgs e)
    //{
    //    Debug.WriteLine("get added first");
    //    try
    //    {
    //        if (!(e.DBObject is Entity ent)) return;

    //        string handle = ent.Handle.ToString();
    //        if (_recentHandles.Contains(handle))
    //            return; // already handled

    //        _recentHandles.Add(handle);

    //        var elem = CreateElementFromEntity(ent);
    //        if (elem == null) return;

    //        lock (_lock)
    //        {
    //            if (_elements.Any(x => x.AutoCADHandle == elem.AutoCADHandle))
    //                return;

    //            _elements.Add(elem);
    //        }

    //        Task.Run(() =>
    //        {
    //            try { _db.SaveOrUpdate(elem); }
    //            catch (Exception exDb) { WriteEditorMessage("DB save failed (append): " + exDb.Message); }
    //        });

    //        WriteEditorMessage($"Appended entity -> QSElement added: {elem.AutoCADHandle}");

    //        // Optional cleanup: remove old handles periodically to prevent growth
    //        if (_recentHandles.Count > 1000)
    //            _recentHandles.Clear();
    //    }
    //    catch (Exception ex)
    //    {
    //        WriteEditorMessage("ObjectAppended handler error: " + ex.Message);
    //    }
    //}






    // private readonly Dictionary<string, DateTime> _recentAppends = new Dictionary<string, DateTime>();
    // private readonly TimeSpan _appendCooldown = TimeSpan.FromMilliseconds(500);


    public void lenght_area_mapper(Entity ent, extractionunit ext_unit, QSElement elem)
    {
        double length = GetEntityLength(ent, ext_unit);
        double area = GetEntityArea(ent, ext_unit);
        if (elem.Layer.is_area_based)
            elem.Length = area; // use area if it exists
        else
            elem.Length = length;


    }

    //private double GetEntityLength(Entity ent, extractionunit ex_unit)
    //{
    //    double length = 0;
    //    if (ent is Line line)
    //        length = line.Length;

    //    if (ent is Polyline pline)
    //        length = pline.Length;

    //    if (ent is Arc arc)
    //        length = arc.Length;
    //    return length;
    //}
    private double GetEntityLength(Entity ent, extractionunit ex_unit)
    {
        double length = 0;
        if (ent is Line line)
            length = line.Length;

        if (ent is Polyline pline)
            length = pline.Length;

        if (ent is Arc arc)
            length = arc.Length;
        if (ent is Autodesk.AutoCAD.DatabaseServices.Mline mline)
        {
            // ✅ Calculate MLINE length by summing distances between vertices
            double mlLength = 0;

            int count = mline.NumberOfVertices;
            for (int i = 0; i < count - 1; i++)
            {
                var p1 = mline.VertexAt(i);
                var p2 = mline.VertexAt(i + 1);
                mlLength += p1.DistanceTo(p2);
            }

            length = mlLength;
        }
        return length;
    }
    private double GetEntityArea(Entity ent, extractionunit ex_unit)
    {
        double area = 0;
        if (ent is Polyline pline && pline.Closed)
            area = pline.Area;
        return area;
    }


    private void Db_ObjectAppended(object sender, ObjectEventArgs e)
    {
        try
        {
            if (!(e.DBObject is Entity ent)) return;
            string handle = ent.Handle.ToString();

           

            lock (_lock)
            {
                // 🧹 Cleanup old entries every now and then (to avoid memory buildup)
                if (_recentMods.Count > 1000)
                {
                    var cutoff = DateTime.Now.AddSeconds(-5);
                    foreach (var key in _recentMods
                        .Where(kvp => kvp.Value < cutoff)
                        .Select(kvp => kvp.Key)
                        .ToList())
                    {
                        _recentMods.Remove(key);
                    }
                }

                // 🛑 Deduplicate: if this same handle fired again within 0.5s, ignore it
                if (_recentMods.TryGetValue(handle, out DateTime lastTime))
                {
                    if ((DateTime.Now - lastTime) < _modCooldown)
                    {
                        Debug.WriteLine($"⏩ Skipping duplicate append for {handle}");
                        return;
                    }
                }

                _recentMods[handle] = DateTime.Now;
            }

            var elem = CreateElementFromEntity(ent);
            if (elem == null)
            {
                Debug.WriteLine($"⚠️ CreateElementFromEntity returned null for {handle}");
                return;
            }

            lock (_lock)
            {
                // Double-check not already in memory
                if (_elements.Any(x => x.AutoCADHandle == elem.AutoCADHandle))
                {
                    Debug.WriteLine($"⚠️ Element already exists in _elements: {handle}");
                    return;
                }

                _elements.Add(elem);
            }

            Task.Run(() =>
            {
                try
                {
                    _db.SaveOrUpdate(elem);
                    Debug.WriteLine($"💾 Element saved for handle {handle}");
                }
                catch (Exception exDb)
                {
                    WriteEditorMessage("DB save failed (append): " + exDb.Message);
                }
            });

            WriteEditorMessage($"Appended entity -> QSElement added: {handle}");
        }
        catch (Exception ex)
        {
            WriteEditorMessage("ObjectAppended handler error: " + ex.Message);
        }
    }

    private void Db_ObjectErased(object sender, ObjectErasedEventArgs e)
    {
        try
        {
            if (!(e.DBObject is  Entity ent)) return;
            string handle = ent.Handle.ToString();

            QSElement found = null;
            lock (_lock)
            {
                found = _elements.FirstOrDefault(x => x.AutoCADHandle == handle);
                if (found != null)
                    _elements.Remove(found);
            }

            if (found != null)
            {
                Task.Run(() =>
                {
                    try
                    {
                        if (found.Id != 0)
                            _db.Delete(found);
                        else
                            DeleteElementByHandle(handle);
                    }
                    catch (Exception exDb)
                    {
                        WriteEditorMessage("DB delete failed (erase): " + exDb.Message);
                    }
                });

                WriteEditorMessage($"Entity erased -> QSElement removed: {handle}");
            }
        }
        catch (Exception ex)
        {
            WriteEditorMessage("ObjectErased handler error: " + ex.Message);
        }
    }

    //private void Db_ObjectModified(object sender, ObjectEventArgs e)
    //{
    //    Debug.WriteLine("get modifies first");

    //    try
    //    {
    //        if (!(e.DBObject is  Entity ent)) return;
    //        string handle = ent.Handle.ToString();

    //        QSElement found = null;
    //        lock (_lock)
    //        {
    //            found = _elements.FirstOrDefault(x => x.AutoCADHandle == handle);
    //        }

    //        if (found == null)
    //        {
    //            var newElem = CreateElementFromEntity(ent);
    //            if (newElem != null)
    //            {
    //                lock (_lock) {

    //                _engine.CalculateSingle(newElem);    
    //                _elements.Add(newElem);
    //                }
    //                Task.Run(() => { try { _db.Save(newElem); } catch (Exception exDb) { WriteEditorMessage("DB save(modified new) failed: " + exDb.Message); } });
    //            }
    //            return;
    //        }

    //        var (length, area) = GetEntityGeometries(ent);
    //        found.Length = (area != 0) ? area : length;
    //        found.AutoCADHandle = handle;

    //        var layerName = ent.Layer;
    //        var layerRecord = _db.GetAll<LayerRecord>().FirstOrDefault(l => l.Name == layerName || l.GetExportLayerNameWithId() == layerName);
    //        if (layerRecord != null) found.Layer = layerRecord;

    //        Task.Run(() =>
    //        {
    //            try {

    //                _engine.CalculateSingle(found);
    //                 _db.SaveOrUpdate(found);
    //            }
    //            catch (Exception exDb) { WriteEditorMessage("DB update failed (modified): " + exDb.Message); }
    //        });

    //        WriteEditorMessage($"Entity modified -> QSElement updated: {handle}");
    //    }
    //    catch (Exception ex)
    //    {
    //        WriteEditorMessage("ObjectModified handler error: " + ex.Message);
    //    }
    //}

    public void rename_element(QSElement elem, List<QSElement> allElements)
    {
        if (elem == null || elem.Layer == null || string.IsNullOrWhiteSpace(elem.Layer.Name))
            return;

        string currentLayer = elem.Layer.Name;

        // Filter only elements on the same layer
        var sameLayerElems = allElements
            .Where(e => e.Layer?.Name == currentLayer && e != elem)
            .OrderBy(e => e.Name)
            .ToList();

        int counter = sameLayerElems.Count + 1;

        // Assign the name in the same style: LAYER_001
        elem.Name = $"{currentLayer}_{counter:D3}";
    }

    private void Db_ObjectModified(object sender, ObjectEventArgs e)
    {
        try
        {
            if (!(e.DBObject is Entity ent)) return;
            string handle = ent.Handle.ToString();

            Debug.WriteLine($"🟡 MODIFIED fired for {handle} ({ent.GetType().Name}) on layer {ent.Layer}");

            lock (_lock)
            {
                // 🧹 Clean old entries
                if (_recentMods.Count > 1000)
                {
                    var cutoff = DateTime.Now.AddSeconds(-5);
                    foreach (var key in _recentMods
                        .Where(kvp => kvp.Value < cutoff)
                        .Select(kvp => kvp.Key)
                        .ToList())
                    {
                        _recentMods.Remove(key);
                    }
                }

                // 🛑 Skip duplicates within cooldown window
                if (_recentMods.TryGetValue(handle, out DateTime lastTime))
                {
                    if ((DateTime.Now - lastTime) < _modCooldown)
                    {
                        Debug.WriteLine($"⏩ Skipping duplicate modify for {handle}");
                        return;
                    }
                }

                _recentMods[handle] = DateTime.Now;
            }

            QSElement found;
            lock (_lock)
            {
                found = _elements.FirstOrDefault(x => x.AutoCADHandle == handle);
            }

            if (found == null)
            {
                // New entity case
                var newElem = CreateElementFromEntity(ent);
                if (newElem != null)
                {
                    lock (_lock)
                    {
                        _elements.Add(newElem);
                    }
                    Task.Run(() =>
                    {
                        try { _db.Save(newElem); }
                        catch (Exception exDb) { WriteEditorMessage("DB save (new on modify) failed: " + exDb.Message); }
                    });
                    Debug.WriteLine($"🟢 Added new element from modified event {handle}");
                }
                return;
            }

            // Existing element case
            var (length, area) = GetEntityGeometries(ent);
            found.Length = (area != 0) ? area : length;
            found.AutoCADHandle = handle;

            // Update layer (in case user moved entity to another layer)
            var layerName = ent.Layer;
            var layerRecord = _db.GetAll<LayerRecord>()
                .FirstOrDefault(l => l.Name == layerName || l.GetExportLayerNameWithId() == layerName);

            if (layerRecord != null)
                found.Layer = layerRecord;

            Task.Run(() =>
            {
                try
                {
                    _engine.CalculateSingle(found);
                    _db.SaveOrUpdate(found);
                    Debug.WriteLine($"💾 Element updated successfully for handle {handle}");
                }
                catch (Exception exDb)
                {
                    WriteEditorMessage("DB update failed (modified): " + exDb.Message);
                }
            });

            WriteEditorMessage($"Entity modified -> QSElement updated: {handle}");
        }
        catch (Exception ex)
        {
            WriteEditorMessage("ObjectModified handler error: " + ex.Message);
        }
    }


    private QSElement CreateElementFromEntity(Entity ent)
    {
        try
        {
            var elem = new QSElement
            {
                AutoCADHandle = ent.Handle.ToString(),
                Layer = MapLayerByAutoCADName(ent.Layer),
                
            };

            //var (length, area) = GetEntityGeometries(ent);
            //elem.Length = (area != 0) ? area : length;
            //elem.Width = 0;
            //elem.Height = 0;
            //elem.Calc = 0;

            lenght_area_mapper(ent, _engine.ex_unit, elem);
            _engine.CalculateSingle(elem);
           
            rename_element(elem, _elements);
            return elem;
        }
        catch(Exception ex)
        {
            throw new Exception(ex.Message);
          //  return null;
        }
    }

    private (double length, double area) GetEntityGeometries(Entity ent)
    {
        double length = 0, area = 0;
        try
        {
            if (ent is Line line) length = line.Length;
            else if (ent is Polyline pl) { length = pl.Length; if (pl.Closed) area = pl.Area; }
            else if (ent is Polyline2d pl2) length = pl2.Length;
            else if (ent is Arc arc) length = arc.Length;
        }
        catch { }
        return (length, area);
    }

    private LayerRecord MapLayerByAutoCADName(string acadLayerName)
    {
       
        if (string.IsNullOrWhiteSpace(acadLayerName)) return null;

        var layers = _db.GetAll<LayerRecord>()
            .Where(l => l.Building == _currentBuilding?.Name && l.FloorName == _currentLevel?.name)
            .ToList();

     
        var exact = layers.FirstOrDefault(l => l.Name == acadLayerName);

        if (exact != null) return exact;

        var baseName = StripIdSuffix(acadLayerName);
     

        exact = layers.FirstOrDefault(l => l.GetBaseLayerName() == baseName || l.Name == baseName);
       
        return exact;
    }

    private string StripIdSuffix(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        int idx = name.LastIndexOf("_ID", StringComparison.OrdinalIgnoreCase);
        return (idx > 0) ? name.Substring(0, idx) : name;
    }

    private void DeleteElementByHandle(string handle)
    {
        try
        {
            var all = _db.GetAll<QSElement>()
                .Where(e => e.Layer.Building == _currentBuilding?.Name && e.Layer.FloorName == _currentLevel?.name)
                .ToList();

            var found = all.FirstOrDefault(x => x.AutoCADHandle == handle);
            if (found != null)
                _db.Delete(found);
        }
        catch (Exception ex)
        {
            WriteEditorMessage("DeleteElementByHandle error: " + ex.Message);
        }
    }

    private void WriteEditorMessage(string msg)
    {
        try
        {
            var ed = Application.DocumentManager.MdiActiveDocument?.Editor;
            ed?.WriteMessage("\n[AutoCADWatcher] " + msg);
        }
        catch { }
    }

    public void Dispose()
    {
        StopWatching();
    }
}
