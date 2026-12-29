using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// Stall: tuvalet kabini. Kimse vakit geçirmek için seçmez, yalnız RoomVisits gönderir.
    public enum SeatKind { Table, Slot, Lounge, Bar, Stand, Dealer, Cashier, Bartender, Pianist, Singer, Stall, Guard }

    /// Bir eşyanın kaydedilen hali. Oyundaki her şey bu birkaç sayıdan yeniden üretilir.
    [Serializable]
    public class ItemData
    {
        public int id;
        public string type;
        public float x, z, rot;
        public float len, wid, scale = 1;
        public int colA, colB, variant, seats = -1;
        // duvar süsleri: host < 0 ise dış duvar (-1..-4), > 0 ise bölme duvarın id'si
        public int host, side;
        public float u, h;
        // hikâye modu: hile açık mı, defter değeri ve son fiyatlandığı hali
        public bool rig; public int rule; public float book, basis;
        // yalnız House Edge: kutuyla taşınan eşyaya eski mekânda ödenen fiyat; satınca bundan fazlası gelmez (#1160). 0: hiç taşınmadı
        public float paid;
        // yalnız House Edge: yıpranma (0 yeni, 100 bitik) ve bozuk mu (Tycoon/Venue/Wear.cs). Dayanıklılık değil yıpranma yazılır: alanı olmayan eski kayıtta 0 okunur, eşya yeni sayılır
        public int wear; public bool broken;
        public ItemData Clone() => (ItemData)MemberwiseClone();
        public bool SameShape(ItemData o) => type == o.type && len == o.len && wid == o.wid && colA == o.colA && colB == o.colB && variant == o.variant && seats == o.seats;
        public bool Same(ItemData o) => SameShape(o) && id == o.id && x == o.x && z == o.z && rot == o.rot && scale == o.scale && host == o.host && side == o.side && u == o.u && h == o.h && rig == o.rig && rule == o.rule;
        public string ShapeKey => $"{type}|{len:F2}|{wid:F2}|{colA}|{colB}|{variant}|{seats}";
    }

    [Serializable] public class RoomData { public float w = 16, d = 12; public int wall = 0, wood = 0, floor = 0, look = 0; public float book, basis; }

    [Serializable]
    public class PeopleData
    {
        public int guests = 14, waiters = 1, guards = 2;
        public float speed = 1.1f, step = 1, arms = 1, bounce = 1, height = 1, head = 1;
    }

    /// Salona eklenen bir oda (yalnız House Edge). x, z, w, d duvarların içinde kalan yer, door salona açılan kapının x'i.
    [Serializable] public class RoomZone { public string room; public float x, z, w, d, door; public int edge; /* hangi kenarda: 0 ön, 1 arka, 2 sağ (#986); door o kenar boyunca */ public int opens; /* yapımı biten sabah (#992); 0: hep açık */ public int level; /* 1-3, alanı olmayan eski kayıtta 0: ilk basamak (#684) */ }

    /// Salonda ya da bir odada değiştirilmiş zemin karesi ve duvar parçası (yalnız House Edge, Tycoon/Venue/Decor.cs). room: odanın adı, salonda boş.
    [Serializable] public class FloorTile { public string room = ""; public int x, z, floor; }
    [Serializable] public class WallPaint { public string room = ""; public int wall, i, color; }

    [Serializable]
    public class LayoutData
    {
        public int nextId = 1;
        public RoomData room = new();
        public PeopleData people = new();
        public List<ItemData> items = new();
        public List<RoomZone> rooms = new();
        /// Yapılan tadilatların adları (RenovationKind). Yalnız House Edge doldurur.
        public List<string> works = new();
        public List<FloorTile> tiles = new();
        public List<WallPaint> paints = new();
        /// Zemine ve duvara bugüne kadar verilen para. Geri alınca eski hâline döner, fark kasaya gelir (Shop).
        public int decor;
        /// Karton kutudaki eşyalar (yalnız House Edge, Tycoon/Venue/Storage.cs). Salonda sayılmazlar; numaraları, ayarları ve yıpranmaları olduğu gibi durur.
        public List<ItemData> box = new();
    }

    public struct SeatSpec { public Vector3 pos; public float yaw, height; public SeatKind kind; }
    public struct LightSpec { public Vector3 pos; public Color color; public float range, intensity; }
    public class PartSpec { public string kind; public MeshKit kit; public Vector3 pos; }

    /// Bir eşya şeklinin üretim sonucu (aynı şekiller önbellekten paylaşılır).
    public class Built
    {
        public MeshKit kit = new();
        public Mesh mesh; public int[] subs;
        public List<PartSpec> parts = new();
        /// Oynanan masada (TableBets): kasanın fişleri, kart kutusu, bahis konan örtü (x, z; bahis yeri sabitse boş).
        public Vector3 bank, shoe; public Rect layout;
        public List<(string kind, Mesh mesh, int[] subs, Vector3 pos)> partMeshes = new();
        public List<LightSpec> lights = new();
        public List<SeatSpec> seats = new();
        public Vector2 footC, footS = Vector2.one;   // yerleşim alanı (x,z)
        public List<Rect> nav;                        // yürümeyi kapatan alanlar; null = yerleşim alanı
        public float height = 1;
        public int maxSeats;
    }

    public class Dim
    {
        public string label; public float min, max, step, def;
        public Dim(string label, float min, float max, float step, float def) { this.label = label; this.min = min; this.max = max; this.step = step; this.def = def; }
    }

    public class Swatch
    {
        public string label; public Pal[] options; public int def;
        public Swatch(string label, Pal[] options, int def = 0) { this.label = label; this.options = options; this.def = def; }
    }

    public class ItemDef
    {
        public string key, name, cat;
        public bool wall, flat, seatsAdjustable, partition;
        /// Yalnız House Edge'de var: eski modların kataloğunda görünmez.
        public bool houseEdge;
        /// Elektrikle çalışan oyun makinesi mi: slot, roket, mayın, video poker. Dükkânda "Machines" sekmesindekiler.
        public bool Machine => cat == "Makineler";
        public float hDef = 1.7f;
        public Dim len, wid;
        public Swatch a, b;
        public string variantLabel; public string[] variants; public int variantDef;
        public Action<Shape> build;

        public ItemData NewData() => new()
        {
            type = key, len = len?.def ?? 0, wid = wid?.def ?? 0, colA = a?.def ?? 0, colB = b?.def ?? 0, variant = variantDef, h = hDef,
            seats = seatsAdjustable && GameMode.HouseEdge ? Tycoon.FixedSize.AllSeats : -1 // House Edge'de masa alabildiği kadar koltukla gelir
        };
    }

    /// Şekil üreticilerin kullandığı bağlam.
    public class Shape
    {
        public MeshKit k; public Built o; public ItemData d; public ItemDef def; public Pal A, B;
        public float L => d.len; public float W => d.wid;
        public void Foot(float w, float dp, float cx = 0, float cz = 0) { o.footC = new Vector2(cx, cz); o.footS = new Vector2(w, dp); }
        public void Seat(Vector3 p, float yaw, float h, SeatKind kind) => o.seats.Add(new SeatSpec { pos = p, yaw = yaw, height = h, kind = kind });
        public void Light(Vector3 p, Pal c, float range = 3.2f, float intensity = 2.2f) => o.lights.Add(new LightSpec { pos = p, color = Palette.Get(c), range = range, intensity = intensity });
        public MeshKit Part(string kind, Vector3 pos) { var p = new PartSpec { kind = kind, kit = new MeshKit(), pos = pos }; o.parts.Add(p); return p.kit; }
        public int SeatCount(int auto, int max) { o.maxSeats = max; return d.seats < 0 ? Mathf.Min(auto, max) : Mathf.Min(d.seats, max); }
    }
}
