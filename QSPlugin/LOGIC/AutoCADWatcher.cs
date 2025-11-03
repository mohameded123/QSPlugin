using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using QSPlugin;
using QSPlugin.LOGIC;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

public class AutoCADWatcher : IDisposable
{
    private readonly DatabaseManager _db;
    private readonly List<QSElement> _elements;  // in-memory list (filtered to current building + level)
    private readonly object _lock = new object();
    private bool _isWatching = false;
    private readonly QSCalcEngine _engine;
    private readonly Building _currentBuilding;
    private readonly Level _currentLevel;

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

    private void Db_ObjectAppended(object sender, ObjectEventArgs e)
    {

      
        try
        {
            if (!(e.DBObject is Entity ent)) return;
            var elem = CreateElementFromEntity(ent);
            if (elem == null) return;

            lock (_lock)
            {
               
                if (_elements.Any(x => x.AutoCADHandle == elem.AutoCADHandle))
                    return;
                _engine.CalculateSingle(elem);
                _elements.Add(elem);
              

            }

            Task.Run(() =>
            {
                Debug.WriteLine("iam here saving the new element " + elem.AutoCADHandle);

                try { _db.SaveOrUpdate(elem); }
                catch (Exception exDb) { WriteEditorMessage("DB save failed (append): " + exDb.Message); }
            });

            WriteEditorMessage($"Appended entity -> QSElement added: {elem.AutoCADHandle}");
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

    private void Db_ObjectModified(object sender, ObjectEventArgs e)
    {
        try
        {
            if (!(e.DBObject is  Entity ent)) return;
            string handle = ent.Handle.ToString();

            QSElement found = null;
            lock (_lock)
            {
                found = _elements.FirstOrDefault(x => x.AutoCADHandle == handle);
            }

            if (found == null)
            {
                var newElem = CreateElementFromEntity(ent);
                if (newElem != null)
                {
                    lock (_lock) {
                        
                    _engine.CalculateSingle(newElem);    
                    _elements.Add(newElem);
                    }
                    Task.Run(() => { try { _db.Save(newElem); } catch (Exception exDb) { WriteEditorMessage("DB save(modified new) failed: " + exDb.Message); } });
                }
                return;
            }

            var (length, area) = GetEntityGeometries(ent);
            found.Length = (area != 0) ? area : length;
            found.AutoCADHandle = handle;

            var layerName = ent.Layer;
            var layerRecord = _db.GetAll<LayerRecord>().FirstOrDefault(l => l.Name == layerName || l.GetExportLayerNameWithId() == layerName);
            if (layerRecord != null) found.Layer = layerRecord;

            Task.Run(() =>
            {
                try {
                    
                    _engine.CalculateSingle(found);
                     _db.SaveOrUpdate(found);
                }
                catch (Exception exDb) { WriteEditorMessage("DB update failed (modified): " + exDb.Message); }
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
                //Building = _currentBuilding,
                //Level = _currentLevel
            };

            var (length, area) = GetEntityGeometries(ent);
            elem.Length = (area != 0) ? area : length;
            elem.Width = 0;
            elem.Height = 0;
            elem.Calc = 0;

            return elem;
        }
        catch
        {
            return null;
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
            .Where(l => l.Building == _currentBuilding?.Id && l.FloorName == _currentLevel?.name)
            .ToList();

        var exact = layers.FirstOrDefault(l => l.Name == acadLayerName);
        if (exact != null) return exact;

        var baseName = StripIdSuffix(acadLayerName);
        return layers.FirstOrDefault(l => l.GetBaseLayerName() == baseName || l.Name == baseName);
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
