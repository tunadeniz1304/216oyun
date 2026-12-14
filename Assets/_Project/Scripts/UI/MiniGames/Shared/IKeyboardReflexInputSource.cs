namespace HouseEdge.UI
{
    // Klavye girdisi soyutlaması (D-08): refleks ekranları yalnızca bu arayüze bakar.
    // Fare/pointer bu arayüzde yoktur. Input System adaptörü ayrı dosyadadır.
    public interface IKeyboardReflexInputSource
    {
        // Kenar tetikli onay tuşu (tek fiziksel basışta bir kez true döner).
        bool ConsumeConfirmPressed();
        // Son çağrıdan beri yazılan harfler/sayılar (dizi oyunları için).
        string ConsumeTypedText();
        void Reset();
    }
}
