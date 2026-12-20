using System;
using System.Collections.Generic;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Stil kimliğinden değer arama katmanı (Unity'siz, EditMode'da test edilir). M13-B:
    /// <c>SurfaceStyleCatalog</c> bunu <c>SurfaceStyleSet</c> ile kullanır. Çözüm kuralı
    /// <see cref="VenueSurfaceStyles.Resolve(string)"/> ile aynıdır: bilinen kimlik kanonik
    /// hâline çevrilir, bilinmeyen/boş/null kimlik varsayılan stile düşer; varsayılan
    /// kayıtlı değilse sonuç <c>null</c>'dır (çağıran kimliksiz çizim yapmaz).
    /// </summary>
    public sealed class SurfaceStyleLookup<T> where T : class
    {
        private readonly Dictionary<string, T> _byId = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Kayıt sırasıyla (id, değer) çiftleri; null değer/boş kimlik atlanır, yinelenen kimlikte ilk kayıt kazanır.</summary>
        public SurfaceStyleLookup(IEnumerable<KeyValuePair<string, T>> entries)
        {
            if (entries == null) return;
            foreach (KeyValuePair<string, T> entry in entries)
            {
                if (entry.Value == null || string.IsNullOrWhiteSpace(entry.Key)) continue;
                string key = entry.Key.Trim();
                if (!_byId.ContainsKey(key)) _byId.Add(key, entry.Value);
            }
        }

        public int Count { get { return _byId.Count; } }

        /// <summary>Verilen kimlik (kanonik ya da değil) için kayıt var mı; varsayılana düşmeden.</summary>
        public bool Contains(string styleId)
        {
            return !string.IsNullOrWhiteSpace(styleId) && _byId.ContainsKey(styleId.Trim());
        }

        /// <summary>Kimlikten değer; bilinmeyen kimlik varsayılana düşer (varsayılan kayıtlı değilse null).</summary>
        public T Get(string styleId)
        {
            T value;
            return _byId.TryGetValue(VenueSurfaceStyles.Resolve(styleId), out value) ? value : null;
        }

        /// <summary>Tam eşleşme (varsayılana düşmeden).</summary>
        public bool TryGetExact(string styleId, out T value)
        {
            value = null;
            return !string.IsNullOrWhiteSpace(styleId) && _byId.TryGetValue(styleId.Trim(), out value);
        }

        /// <summary><see cref="VenueSurfaceStyles.KnownStyleIds"/> içinde olup kayıtlı olmayan kimlikler (boş liste = tam).</summary>
        public List<string> MissingKnownStyleIds()
        {
            var missing = new List<string>();
            IReadOnlyList<string> known = VenueSurfaceStyles.KnownStyleIds;
            for (int i = 0; i < known.Count; i++)
            {
                if (!_byId.ContainsKey(known[i])) missing.Add(known[i]);
            }
            return missing;
        }

        /// <summary>Kayıtlı olup <see cref="VenueSurfaceStyles.IsKnown"/> olmayan kimlikler (erişilemez set; uyarı için).</summary>
        public List<string> UnknownRegisteredIds()
        {
            var unknown = new List<string>();
            foreach (string key in _byId.Keys)
            {
                if (!VenueSurfaceStyles.IsKnown(key)) unknown.Add(key);
            }
            unknown.Sort(StringComparer.Ordinal);
            return unknown;
        }
    }
}
