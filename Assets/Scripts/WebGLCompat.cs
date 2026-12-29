namespace Casino
{
    /// WebGL'de iş parçacığı yoktur: Task.Run ve Parallel.For tarayıcıyı kilitler (Unity 6000.7).
    /// O yüzden ağır hesap WebGL'de ana iş parçacığında, kareye yayılarak yapılır; öbür platformlarda davranış değişmez.
    public static class WebGLCompat
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool IsWebGL = true;
#else
        public const bool IsWebGL = false;
#endif
        /// Testler ve doğrulama WebGL yolunu buradan dener; oyun kodu değiştirmez.
        public static bool? Force;
        public static bool On => Force ?? IsWebGL;
    }
}
