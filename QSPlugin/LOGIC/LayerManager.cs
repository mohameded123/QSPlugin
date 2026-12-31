using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System;
using System.Linq;

namespace QSPlugin
{
    public class LayerManager
    {
        //private short GetColorIndexForCategory(LayerCategory cat)
        //{
        //    switch (cat)
        //    {
        //        case LayerCategory.MainSlab:
        //            return 159;
        //        case LayerCategory.Slab:
        //            return 3;
        //        case LayerCategory.Beam:
        //            return 1;
        //        case LayerCategory.DropPanel:
        //            return 2;
        //        case LayerCategory.Stairs:
        //            return 4;
        //        case LayerCategory.Landing:
        //            return 5;
        //        case LayerCategory.Openings:
        //            return 7;
        //        default:
        //            return 8;
        //    }
        //}


        private readonly DatabaseManager _dbManager;

        public LayerManager(DatabaseManager dbManager)
        {
            _dbManager = dbManager;


            // sync_layers();



        }
        public void sync_layers()
        {

            var layers = _dbManager.GetAll<LayerRecord>();
            var doc = Application.DocumentManager.MdiActiveDocument;
            var db = doc.Database;

            using (DocumentLock docLock = doc.LockDocument())
            {
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                    foreach (var layer in layers)
                    {
                        bool layerExists = false;

                        //// 1. Check by stored handle (if exists)
                        //if (!string.IsNullOrEmpty(layer.AutoCADHandle))
                        //{
                        //    try
                        //    {
                        //        Handle handle = new Handle(Convert.ToInt64(layer.AutoCADHandle, 16));
                        //        ObjectId id = db.GetObjectId(false, handle, 0);

                        //        if (id != ObjectId.Null && id.IsValid)
                        //        {
                        //            layerExists = true;
                        //            continue; // Layer found by handle, skip creation
                        //        }
                        //    }
                        //    catch
                        //    {
                        //        // Handle parsing error or invalid handle
                        //        layerExists = false;
                        //    }
                        //}

                        // 2. If not found by handle, check by layer name
                        if (!layerExists)
                        {
                            if (lt.Has(layer.GetExportLayerNameWithId()))
                            {
                                layerExists = true;

                                // Update AutoCADHandle in database if missing
                                ObjectId existingId = lt[layer.GetExportLayerNameWithId()];
                                using (LayerTableRecord existingLayer = tr.GetObject(existingId, OpenMode.ForRead) as LayerTableRecord)
                                {
                                    if (existingLayer != null && string.IsNullOrEmpty(layer.AutoCADHandle))
                                    {
                                        layer.AutoCADHandle = existingLayer.Handle.ToString();
                                        _dbManager.SaveOrUpdate<LayerRecord>(layer);
                                    }
                                }
                                continue; // Layer found by name, skip creation
                            }
                        }

                        // 3. If still not found, create a new layer
                        //if (!layerExists)
                        //{
                        //    if (!lt.IsWriteEnabled)
                        //        lt.UpgradeOpen();

                        //    var newLayer = new LayerTableRecord
                        //    {
                        //        Name = layer.Name
                        //    };

                        //    // Add new layer to AutoCAD
                        //    ObjectId newLayerId = lt.Add(newLayer);
                        //    tr.AddNewlyCreatedDBObject(newLayer, true);

                        //    // Save the handle to the database layer record
                        //    layer.AutoCADHandle = newLayer.Handle.ToString();
                        //    _dbManager.SaveOrUpdate<LayerRecord>(layer);
                        //}
                        // 3. If still not found, create a new layer
                        if (!layerExists)
                        {
                            if (!lt.IsWriteEnabled)
                                lt.UpgradeOpen();

                            // ✅ Always build export name (with _ID)
                            string exportName = layer.GetExportLayerNameWithId();

                            var newLayer = new LayerTableRecord
                            {
                                Name = exportName
                            };

                            // Add new layer to AutoCAD
                            ObjectId newLayerId = lt.Add(newLayer);
                            tr.AddNewlyCreatedDBObject(newLayer, true);

                            // ✅ Save handle + export name to DB
                            layer.AutoCADHandle = newLayer.Handle.ToString();
                            layer.Name = exportName;

                            _dbManager.SaveOrUpdate(layer);
                        }

                    }

                    tr.Commit();

                }
            }
        }
        public void AddLayer(LayerRecord record)
        {

            // Step 1️⃣ — If the record is new, save it to the DB first
            if (record.Id == 0)
            {


                _dbManager.Save(record);
                // get the last inserted record ID
                record.Id = _dbManager.GetAll<LayerRecord>().Last().Id;

            }

            // Step 2️⃣ — Generate the final AutoCAD layer name including ID
            string finalLayerName = record.GetExportLayerNameWithId();


            // Step 3️⃣ — Open AutoCAD and create the layer if it doesn’t exist
            var doc = Application.DocumentManager.MdiActiveDocument;
            var db = doc.Database;

            using (DocumentLock docLock = doc.LockDocument())
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

                if (!lt.Has(finalLayerName))
                {
                    lt.UpgradeOpen();

                    var newLayer = new LayerTableRecord
                    {
                        Name = finalLayerName
                    };

                    lt.Add(newLayer);
                    tr.AddNewlyCreatedDBObject(newLayer, true);

                    // Step 4️⃣ — Store the handle
                    record.AutoCADHandle = newLayer.Handle.ToString();
                }
                else
                {
                    // Layer already exists — get handle
                    record.AutoCADHandle = lt[finalLayerName].Handle.ToString();
                }

                tr.Commit();
            }

            // Step 5️⃣ — Update DB with handle and name
            _dbManager.Update(record);
        }
        // Finds the layer by the id at the end of its name. Handles are not used because the same handle
        // is a different object in every other drawing.
        private static ObjectId FindLayer(Transaction tr, LayerTable lt, LayerRecord record)
        {
            foreach (ObjectId id in lt)
            {
                var layer = (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead);
                if (record.Id != 0 && LayerRecord.ExtractIdFromLayerName(layer.Name) == record.Id)
                    return id;
            }
            return ObjectId.Null;
        }

        public void RenameLayerRobust(LayerRecord record)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;

            using (DocumentLock docLock = doc.LockDocument())
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                ObjectId layerId = FindLayer(tr, lt, record);
                if (layerId == ObjectId.Null)
                    return; // the layer is not in this drawing

                string newName = record.GetExportLayerNameWithId();
                var layer = (LayerTableRecord)tr.GetObject(layerId, OpenMode.ForRead);
                if (layer.Name != newName)
                {
                    layer.UpgradeOpen();
                    layer.Name = newName;
                }

                tr.Commit();
            }
        }

        // False when the layer is in the drawing but cannot be deleted
        public bool DeleteLayer(LayerRecord record, out string failReason)
        {
            failReason = null;

            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;

            try
            {
                using (DocumentLock docLock = doc.LockDocument())
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                    ObjectId layerId = FindLayer(tr, lt, record);
                    if (layerId == ObjectId.Null)
                        return true; // not in this drawing, nothing to erase

                    if (db.Clayer == layerId)
                    {
                        failReason = "It is the current layer. Change the current layer first.";
                        return false;
                    }

                    // Purge removes from the list every id that is still in use
                    var unused = new ObjectIdCollection { layerId };
                    db.Purge(unused);
                    if (unused.Count == 0)
                    {
                        failReason = "There are still objects on it in this drawing. Erase them or move them to another layer first.";
                        return false;
                    }

                    tr.GetObject(layerId, OpenMode.ForWrite).Erase();
                    tr.Commit();
                }

                return true;
            }
            catch (System.Exception ex)
            {
                failReason = ex.Message;
                return false;
            }
        }
    }
}
