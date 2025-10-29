using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System;
using System.Diagnostics;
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
                
            }
        public void AddLayer(LayerRecord record)
        {

            // Step 1️⃣ — If the record is new, save it to the DB first
            if (record.Id == 0)
            {
               
                
                _dbManager.Save(record);
                // get the last inserted record ID
                record.Id = _dbManager.GetAll<LayerRecord>().Last().Id;
               // Debug.WriteLine("ksom 7 yaty           " + record.Name);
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
            Debug.WriteLine("HELLO FROM ADD LAYER  THIS IS BEFORE UPDATE  THE LAYR CAT CODE IS  :        " + record.Category.Code);
            // Step 5️⃣ — Update DB with handle and name
            _dbManager.Update(record);
        }
        public string RenameLayerRobust(LayerRecord record)
        {
            Debug.WriteLine($"fk my lifw    {record.Name}");
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;

            using (DocumentLock docLock = doc.LockDocument())
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

                ObjectId layerId = ObjectId.Null;

                // 1️⃣ Try by handle first
                if (!string.IsNullOrEmpty(record.AutoCADHandle))
                {
                    try
                    {
                        Handle handle = new Handle(Convert.ToInt64(record.AutoCADHandle, 16));
                        layerId = db.GetObjectId(false, handle, 0);
                    }
                    catch
                    {
                        layerId = ObjectId.Null;
                    }
                }

                // 2️⃣ If not found, try by name (with ID suffix)
                if (layerId == ObjectId.Null)
                {
                    string layerName =record.GetExportLayerNameWithId();
                    if (lt.Has(layerName))
                        layerId = lt[layerName];
                    else
                        return null; // no match found
                }

                // 3️⃣ Open layer for write
                LayerTableRecord lyr = tr.GetObject(layerId, OpenMode.ForWrite) as LayerTableRecord;
                if (lyr == null)
                    return null;

                string oldName = lyr.Name;

                // 4️⃣ Build new name using consistent format
                string newNameBase = record.GetExportLayerNameWithId();

                if (string.Equals(oldName, newNameBase, StringComparison.Ordinal))
                    return oldName; // no rename needed

                // 5️⃣ Ensure uniqueness (avoid collision)
                string candidate = newNameBase;
                int suffix = 1;
                while (lt.Has(candidate))
                {
                    candidate = $"{newNameBase}_{suffix}";
                    suffix++;
                    if (suffix > 1000)
                        break;
                }

                if (lt.Has(candidate))
                    return null; // failed to find unique name

                // 6️⃣ Rename
                lyr.Name = candidate;
                tr.Commit();

                // 7️⃣ Update DB
              //  record.Name = candidate;
               // _dbManager.Update(record);

                return candidate;
            }
        }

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

                    ObjectId layerId = ObjectId.Null;

                    // 1️⃣ Try to find by AutoCAD handle first
                    if (!string.IsNullOrEmpty(record.AutoCADHandle))
                    {
                        try
                        {
                            Handle handle = new Handle(Convert.ToInt64(record.AutoCADHandle, 16));
                            layerId = db.GetObjectId(false, handle, 0);
                        }
                        catch
                        {
                            // invalid handle string
                            layerId = ObjectId.Null;
                        }
                    }

                    // 2️⃣ If not found, try by layer name (with ID suffix)
                    if (layerId == ObjectId.Null)
                    {
                        string layerName = record.GetExportLayerNameWithId();
                        if (lt.Has(layerName))
                            layerId = lt[layerName];
                        else
                        {
                            failReason = "Layer not found in drawing.";
                            return false;
                        }
                    }

                    // 3️⃣ Get layer and validate
                    LayerTableRecord lyr = tr.GetObject(layerId, OpenMode.ForWrite) as LayerTableRecord;
                    if (lyr == null)
                    {
                        failReason = "Layer not found or invalid.";
                        return false;
                    }

                    // Prevent deleting the current layer
                    if (db.Clayer == layerId)
                    {
                        failReason = "Layer is current. Change current layer before deleting.";
                        return false;
                    }

                    // 4️⃣ Erase from AutoCAD
                    lyr.Erase();
                    tr.Commit();
                }

                //// 5️⃣ Remove from DB after successful deletion from AutoCAD
                //_dbManager.Delete<LayerRecord>(record);

                return true;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception ex)
            {
                failReason = $"AutoCAD error: {ex.Message}";
                return false;
            }
            catch (System.Exception ex)
            {
                failReason = $"Unexpected error: {ex.Message}";
                return false;
            }
        }


    }
}
