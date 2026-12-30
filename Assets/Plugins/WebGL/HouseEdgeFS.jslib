mergeInto(LibraryManager.library, {
  HouseEdge_SyncPersistentData: function() {
    if (typeof JS_FileSystem_Sync === 'function') JS_FileSystem_Sync();
  }
});
