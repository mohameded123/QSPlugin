using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using QSPlugin;
using QSPlugin.LOGIC;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Keeps the saved quantities of one floor in step with the drawing.
/// The drawing events only note which objects changed. The work is done when AutoCAD is idle, so the
/// final shape is always the one measured, whatever happened in between (several edits, erase, undo).
/// </summary>
public class AutoCADWatcher : IDisposable
{
    private readonly DatabaseManager _db;
    private readonly QSCalcEngine _engine;
    private readonly Building _currentBuilding;
    private readonly Level _currentLevel;

    private Document _doc; // the drawing being watched, not necessarily the active one
    private readonly HashSet<ObjectId> _pending = new HashSet<ObjectId>();

    public bool IsWatching => _doc != null;

    public AutoCADWatcher(DatabaseManager db, QSCalcEngine engine, Building currentBuilding, Level currentLevel)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _currentBuilding = currentBuilding ?? throw new ArgumentNullException(nameof(currentBuilding));
        _currentLevel = currentLevel ?? throw new ArgumentNullException(nameof(currentLevel));
    }

    public void StartWatching()
    {
        if (IsWatching) return;

        Document doc = Application.DocumentManager.MdiActiveDocument;
        if (doc == null) throw new InvalidOperationException("No active AutoCAD document.");
        if (!doc.IsNamedDrawing) throw new InvalidOperationException("Save the drawing first.");

        _doc = doc;
        doc.Database.ObjectAppended += OnObjectChanged;
        doc.Database.ObjectModified += OnObjectChanged;
        doc.Database.ObjectErased += OnObjectErased;
        Application.DocumentManager.DocumentToBeDestroyed += OnDocumentToBeDestroyed;
        Application.Idle += OnIdle;

        WriteEditorMessage($"Live sync started for Building={_currentBuilding.Name}, Level={_currentLevel.name}");
    }

    public void StopWatching()
    {
        if (!IsWatching) return;

        ProcessPending();

        Application.Idle -= OnIdle;
        Application.DocumentManager.DocumentToBeDestroyed -= OnDocumentToBeDestroyed;
        _doc.Database.ObjectAppended -= OnObjectChanged;
        _doc.Database.ObjectModified -= OnObjectChanged;
        _doc.Database.ObjectErased -= OnObjectErased;

        WriteEditorMessage("Live sync stopped.");
        _pending.Clear();
        _doc = null;
    }

    private void OnObjectChanged(object sender, ObjectEventArgs e)
    {
        if (e.DBObject is Entity) _pending.Add(e.DBObject.ObjectId);
    }

    // Also raised when an erase is undone
    private void OnObjectErased(object sender, ObjectErasedEventArgs e)
    {
        if (e.DBObject is Entity) _pending.Add(e.DBObject.ObjectId);
    }

    private void OnDocumentToBeDestroyed(object sender, DocumentCollectionEventArgs e)
    {
        if (e.Document == _doc) StopWatching();
    }

    private void OnIdle(object sender, EventArgs e) => ProcessPending();

    private void ProcessPending()
    {
        if (_pending.Count == 0) return;

        var ids = _pending.ToList();
        _pending.Clear();

        try
        {
            string drawing = _doc.Name;
            var layers = _db.GetAll<LayerRecord>();
            var saved = _db.GetAll<QSElement>()
                .Where(x => string.Equals(x.Drawing, drawing, StringComparison.OrdinalIgnoreCase))
                .ToLookup(x => x.AutoCADHandle);
            var changed = new List<QSElement>();
            int removed = 0;

            _engine.RefreshLayers();

            using (var tr = _doc.TransactionManager.StartOpenCloseTransaction())
            {
                foreach (var id in ids)
                {
                    try
                    {
                        string handle = id.Handle.ToString();
                        QSElement old = saved[handle].FirstOrDefault();
                        QSElement elem = id.IsErased ? null : Measure((Entity)tr.GetObject(id, OpenMode.ForRead), tr, layers, old);

                        if (elem != null)
                        {
                            changed.Add(elem);
                        }
                        else if (old != null)
                        {
                            // erased, or moved to a layer that is not a QS layer
                            _db.Delete(old);
                            removed++;
                        }
                    }
                    catch (Autodesk.AutoCAD.Runtime.Exception ex)
                        when (ex.ErrorStatus == Autodesk.AutoCAD.Runtime.ErrorStatus.WasOpenForWrite)
                    {
                        _pending.Add(id); // a command is still working on it: try again at the next idle
                    }
                    catch (Exception ex)
                    {
                        WriteEditorMessage("Object skipped: " + ex.Message);
                    }
                }

                tr.Commit();
            }

            if (changed.Count > 0) _db.SaveExtracted(changed);
            if (changed.Count + removed > 0)
                WriteEditorMessage($"Quantities updated: {changed.Count}, removed: {removed}");
        }
        catch (Exception ex)
        {
            WriteEditorMessage("Live sync error: " + ex.Message);
        }
    }

    // Returns null when the object has no quantity
    private QSElement Measure(Entity ent, Transaction tr, List<LayerRecord> layers, QSElement old)
    {
        int layerId = LayerRecord.ExtractIdFromLayerName(ent.Layer);
        LayerRecord layer = layers.FirstOrDefault(l => l.Id == layerId);
        if (layer == null) return null;

        if (old == null)
        {
            // New objects: only those of the floor being worked on, drawn in model or paper space
            // (objects inside block definitions are not quantities)
            if (layer.Building != _currentBuilding.Name || layer.FloorName != _currentLevel.name) return null;
            var owner = tr.GetObject(ent.OwnerId, OpenMode.ForRead) as BlockTableRecord;
            if (owner == null || !owner.IsLayout) return null;
        }

        var elem = new QSElement
        {
            Name = old?.Layer?.Id == layer.Id ? old.Name : $"{layer.Name}_{ent.Handle}",
            Layer = layer,
            AutoCADHandle = ent.Handle.ToString(),
            Drawing = _doc.Name,
        };
        QSExtractor.Measure(ent, elem);
        _engine.CalculateSingle(elem);
        return elem;
    }

    private void WriteEditorMessage(string msg)
    {
        try
        {
            _doc?.Editor.WriteMessage("\n[Live sync] " + msg);
        }
        catch { }
    }

    public void Dispose() => StopWatching();
}
