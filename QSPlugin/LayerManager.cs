using System;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Colors;
using System.Data;

namespace QSPlugin
{
    public class LayerManager
    {
        private short GetColorIndexForCategory(LayerCategory cat)
        {
            switch (cat)
            {
                case LayerCategory.MainSlab:
                    return 159;
                case LayerCategory.Slab:
                    return 3;
                case LayerCategory.Beam:
                    return 1;
                case LayerCategory.DropPanel:
                    return 2;
                case LayerCategory.Stairs:
                    return 4;
                case LayerCategory.Landing:
                    return 5;
                case LayerCategory.Openings:
                    return 7;
                default:
                    return 8;
            }
        }
        public LayerManager(DatabaseManager _dbManager )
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

                        // 1. Check by stored handle (if exists)
                        if (!string.IsNullOrEmpty(layer.AutoCADHandle))
                        {
                            try
                            {
                                Handle handle = new Handle(Convert.ToInt64(layer.AutoCADHandle, 16));
                                ObjectId id = db.GetObjectId(false, handle, 0);

                                if (id != ObjectId.Null && id.IsValid)
                                {
                                    layerExists = true;
                                    continue; // Layer found by handle, skip creation
                                }
                            }
                            catch
                            {
                                // Handle parsing error or invalid handle
                                layerExists = false;
                            }
                        }

                        // 2. If not found by handle, check by layer name
                        if (!layerExists)
                        {
                            if (lt.Has(layer.Name))
                            {
                                layerExists = true;

                                // Update AutoCADHandle in database if missing
                                ObjectId existingId = lt[layer.Name];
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
                        if (!layerExists)
                        {
                            if (!lt.IsWriteEnabled)
                                lt.UpgradeOpen();

                            var newLayer = new LayerTableRecord
                            {
                                Name = layer.Name
                            };

                            // Add new layer to AutoCAD
                            ObjectId newLayerId = lt.Add(newLayer);
                            tr.AddNewlyCreatedDBObject(newLayer, true);

                            // Save the handle to the database layer record
                            layer.AutoCADHandle = newLayer.Handle.ToString();
                            _dbManager.SaveOrUpdate<LayerRecord>(layer);
                        }
                    }

                    tr.Commit();

                }
            }

        }

        public void add_layer(LayerRecord record)
        {
            //usedColorIndex = 0;
            //Document doc = Application.DocumentManager.MdiActiveDocument;
            //Database db = doc.Database;

            //using (Transaction tr = db.TransactionManager.StartTransaction())
            //{
            //    LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            //    if (!lt.Has(layerName))
            //    {
            //        lt.UpgradeOpen();
            //        LayerTableRecord ltr = new LayerTableRecord();
            //        ltr.Name = layerName;
            //        ltr.Color = Color.FromColorIndex(ColorMethod.ByAci, GetColorIndexForCategory(category));
            //        lt.Add(ltr);
            //        tr.AddNewlyCreatedDBObject(ltr, true);
            //        usedColorIndex = GetColorIndexForCategory(category);
            //    }
            //    else
            //    {
            //        LayerTableRecord existing = (LayerTableRecord)tr.GetObject(lt[layerName], OpenMode.ForRead);
            //        usedColorIndex = existing.Color.ColorIndex;
            //    }

            //    tr.Commit();
            //}
            
          
            var doc = Application.DocumentManager.MdiActiveDocument;
            var db = doc.Database;
            using (DocumentLock docLock = doc.LockDocument())
            {
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                                  
                   
                        if (!lt.Has(record.Name))
                        {
                            lt.UpgradeOpen();
                            var newLayer = new LayerTableRecord
                            {
                                Name = record.Name
                            };
                            lt.Add(newLayer);

                            tr.AddNewlyCreatedDBObject(newLayer, true);
                        record.AutoCADHandle = lt[record.Name].Handle.ToString();
                    }
                    

                    tr.Commit();
                    
                }
            }
            
        }

        //public void SetCurrentLayer(string layerName)
        //{
        //    Document doc = Application.DocumentManager.MdiActiveDocument;
        //    Database db = doc.Database;

        //    using (Transaction tr = db.TransactionManager.StartTransaction())
        //    {
        //        LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
        //        if (lt.Has(layerName))
        //        {
        //            db.Clayer = lt[layerName];
        //        }
        //        tr.Commit();
        //    }
        //}

        public string RenameLayerRobust(LayerRecord record)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            using (DocumentLock docLock = doc.LockDocument())
            {
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

                    if (string.IsNullOrEmpty(record.AutoCADHandle))
                        return null;

                    // Parse the stored handle
                    Handle handle = new Handle(Convert.ToInt64(record.AutoCADHandle, 16));
                    ObjectId layerId = db.GetObjectId(false, handle, 0);

                    if (layerId == ObjectId.Null)
                        return null;

                    LayerTableRecord lyr = tr.GetObject(layerId, OpenMode.ForWrite) as LayerTableRecord;
                    if (lyr == null)
                        return null;

                    string oldName = lyr.Name;
                    string newNameBase = record.Name;

                    if (string.Equals(oldName, newNameBase, StringComparison.Ordinal))
                        return oldName;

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
                        return null;

                    lyr.Name = candidate;
                    tr.Commit();

                    return candidate;
                }
            }
        }
        public bool DeleteLayer(LayerRecord record, out string failReason)
        {
            failReason = null;

            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;

            if (string.IsNullOrEmpty(record.AutoCADHandle))
            {
                failReason = "Invalid or missing AutoCAD handle.";
                return false;
            }

            try
            {
                using (DocumentLock docLock = doc.LockDocument())
                {
                    using (Transaction tr = db.TransactionManager.StartTransaction())
                    {
                        // Parse handle from hex string
                        Handle handle = new Handle(Convert.ToInt64(record.AutoCADHandle, 16));
                        ObjectId layerId = db.GetObjectId(false, handle, 0);

                        if (layerId == ObjectId.Null)
                        {
                            failReason = "Layer not found in drawing.";
                            return false;
                        }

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

                        // Attempt to erase
                        lyr.Erase();
                        tr.Commit();
                        return true;
                    }
                }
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
