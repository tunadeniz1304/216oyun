namespace Casino
{
    /// WebGL'de persistentDataPath altına yazılanları IndexedDB'ye hemen işler (JS_FileSystem_Sync).
    /// Şablon autoSyncPersistentDataPath ile zaten senkronlar; bu, senkronun anında olması için yedek yoldur.
    public static class WebGLFiles
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void HouseEdge_SyncPersistentData();

        public static void Sync() => HouseEdge_SyncPersistentData();
#else
        public static void Sync() { }
#endif
    }
}
