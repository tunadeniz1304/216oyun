using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Casino
{
    /// Eski arayüz yazıları Türkçe duruyor. House Edge açıkken İngilizcesi, eski modlarda kendisi görünür.
    /// Yeni yazılar doğrudan İngilizce yazılır, buraya girmez. Hud.Text, Btn ve Toast çeviriyi kendisi yapar.
    public static class Lang
    {
        static bool english = true;
        /// Değişince salondaki basılı yazılar da değişir.
        public static bool English { get => english; set { if (english == value) return; english = value; Mats.Relabel(); } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => English = true;

        /// Çevirisi yoksa yazı olduğu gibi döner. Araya değer girecekse: Lang.T("{0} ile çakışıyor", ad)
        public static string T(string tr, params object[] args)
        {
            if (tr == null) return null; string s = English && Words.TryGetValue(tr, out var en) ? en : tr; if (args.Length == 0) return s;
            for (int i = 0; i < args.Length; i++) if (args[i] is string a) args[i] = T(a); return string.Format(s, args);
        }

        /// Başka dosyadan sözcük eklemek için (eşya adları gibi).
        public static void Add(params (string tr, string en)[] words) { foreach (var (tr, en) in words) Words[tr] = en; }

        /// $1,500
        public static string Money(float v) { float r = Mathf.Round(v); return (r < 0 ? "-$" : "$") + Mathf.Abs(r).ToString("#,0", CultureInfo.InvariantCulture); }

        /// Ondalık sayıyı her yerel ayarda noktalı yazar.
        public static string Dec(float v, string fmt = "0.##") => v.ToString(fmt, CultureInfo.InvariantCulture);

        static readonly Dictionary<string, string> Words = new()
        {
            // alt ve üst düğmeler
            ["Eşyalar"] = "Items", ["Salon"] = "Hall", ["İnsanlar"] = "People", ["Duvarları indir"] = "Lower walls", ["Ses"] = "Sound", ["Yardım"] = "Help", ["Ana menü"] = "Main menu", ["Geri al (Ctrl+Z)"] = "Undo (Ctrl+Z)", ["İleri al (Ctrl+Y)"] = "Redo (Ctrl+Y)",
            ["Kamerayı sola çevir (Z)"] = "Turn camera left (Z)", ["Kamerayı sağa çevir (X)"] = "Turn camera right (X)", ["Salonu sığdır (F)"] = "Fit the hall (F)",
            // eşya kutusu
            ["Masalar"] = "Tables", ["Makineler"] = "Machines", ["Oturma"] = "Seating", ["Bar ve Kasa"] = "Bar and cashier", ["Sahne"] = "Stage", ["Dekor"] = "Decor", ["Duvar Süsü"] = "Wall decor", ["Bölmeler"] = "Partitions",
            ["Sola çevir"] = "Rotate left", ["Sağa çevir"] = "Rotate right", ["Taşı"] = "Move", ["Kopyala"] = "Copy", ["Sil"] = "Delete",
            // sağ panel
            ["Eğim"] = "Tilt", ["Yön"] = "Direction", ["Sola"] = "Left", ["Sağa"] = "Right", ["Satarsan"] = "Sells for", ["Fiyat"] = "Price", ["Uzunluk"] = "Length", ["Genişlik"] = "Width", ["Oturacak yer"] = "Seats", ["Genel boy"] = "Scale", ["Yerden yükseklik"] = "Height from floor",
            ["Kumaş"] = "Cloth", ["Ahşap"] = "Wood", ["Çerçeve"] = "Frame", ["Tabure"] = "Stool", ["Sandalye"] = "Chair", ["Zemin"] = "Floor", ["Duvar rengi"] = "Wall colour", ["Duvar ahşabı"] = "Wall wood",
            // ipuçları
            ["sola"] = "left", ["sağa çevir"] = "rotate right", ["Sürükle"] = "Drag", ["taşı"] = "move", ["sil"] = "delete", ["vazgeç"] = "cancel", ["Sol tık"] = "Click", ["koy"] = "place", ["Shift + tık"] = "Shift + click", ["art arda koy"] = "place several", ["Bırakmak için yer seç"] = "Choose where to put it",
            // uyarılar
            ["Kasada bu kadar para yok"] = "Not enough cash", ["Buraya sığmıyor"] = "It does not fit here", ["Bir duvarın üstüne getir"] = "Move it onto a wall", ["Bu duvara sığmıyor"] = "It does not fit on this wall", ["Kapının önünü kapatıyor"] = "It blocks the door", ["Giriş kapısını kapatıyor"] = "It blocks the entrance", ["Başka bir süsle çakışıyor"] = "It overlaps another decoration", ["Salona sığmıyor"] = "It does not fit in the hall",
            ["{0} ile çakışıyor"] = "It overlaps: {0}", ["{0}, yine de çevrildi. Biraz kaydırabilirsin."] = "{0}. Rotated anyway, you can move it a little.", ["Izgaraya oturtma açık"] = "Snap to grid: on", ["Izgaraya oturtma kapalı: serbest yerleştirme"] = "Snap to grid: off",
            // konuşanlar (StoryUI), EventTexts'teki adlarla aynı
            ["Müfettiş"] = "Inspector", ["Beyaz Takımlı"] = "Man in white", ["Komiser Haydar"] = "Commissioner Haydar", ["Tefeci Rıza"] = "Rıza", ["Limandan biri"] = "Man from the harbor", ["Emekli Öğretmen"] = "Retired teacher",
            // yardım
            ["Nasıl oynanır?"] = "How to play",
        };
    }
}
