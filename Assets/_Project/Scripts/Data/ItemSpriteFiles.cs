using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Data
{
    /// <summary>itm_ dosya adındaki varyant türü (örn. itm_rug_vegas_a).</summary>
    public enum ItemSpriteVariantKind
    {
        Plain = 0,
        Quality = 1,
        Theme = 2,
        Version = 3
    }

    /// <summary>
    /// Ayrıştırılmış bir itm_ eşya sprite dosya adı. Saf veridir; Unity
    /// tiplerine dokunmaz, böylece dosya adı mantığı Unity olmadan test
    /// edilebilir. Desen: itm_&lt;stem&gt;_&lt;varyant&gt;_a.png; varyantsız
    /// ailelerde itm_&lt;stem&gt;_a.png (broken_furniture, toolbox...),
    /// çöp yığınında itm_trash_pile_v1_a.png / v2 (Version).
    /// </summary>
    [Serializable]
    public struct ItemSpriteFile
    {
        /// <summary>Klasörsüz, .png uzantılı dosya adı.</summary>
        public string FileName;
        public string Stem;
        public ItemSpriteVariantKind VariantKind;
        public ItemQuality Quality;
        public ThemeKind Theme;

        /// <summary>Version varyantında "v1"/"v2"; yoksa boş.</summary>
        public string Version;
    }

    /// <summary>
    /// itm_ dosya adlarının saf ayrıştırıcısı ve çözümleyicisi. Elle stem
    /// listesi tutmaz: ContentAssetGenerator, Items klasöründeki gerçek
    /// dosya adlarından dizin kurar (BuildIndex) ve sprite bağlamayı
    /// buradaki çözümleme kurallarıyla yapar:
    /// tema varyantı (varsa) &gt; istenen kalite &gt; standart &gt; ucuz &gt;
    /// lüks &gt; herhangi bir tema &gt; varyantsız (plain) &gt; sürüm (v1...).
    /// Tema dosyaları standart kalitenin temalı yeniden çizimidir
    /// (ART_REQUESTS Batch 2E), bu yüzden tema istenirse kalitenin önüne
    /// geçer; tema istenmezse kalite zinciri aynen işler.
    /// </summary>
    public static class ItemSpriteFiles
    {
        public const string Prefix = "itm_";
        public const string Suffix = "_a";

        public static readonly ThemeKind[] AllThemes =
        {
            ThemeKind.Coffeehouse, ThemeKind.NeonClub,
            ThemeKind.RetroLasVegas, ThemeKind.PalaceLuxury
        };

        public static string QualityToken(ItemQuality quality)
        {
            switch (quality)
            {
                case ItemQuality.Cheap: return "cheap";
                case ItemQuality.Luxury: return "luxury";
                default: return "standard";
            }
        }

        public static bool TryParseQualityToken(string token, out ItemQuality quality)
        {
            quality = ItemQuality.Standard;
            if (string.Equals(token, "cheap", StringComparison.OrdinalIgnoreCase))
            {
                quality = ItemQuality.Cheap;
                return true;
            }
            if (string.Equals(token, "standard", StringComparison.OrdinalIgnoreCase))
            {
                quality = ItemQuality.Standard;
                return true;
            }
            if (string.Equals(token, "luxury", StringComparison.OrdinalIgnoreCase))
            {
                quality = ItemQuality.Luxury;
                return true;
            }
            return false;
        }

        /// <summary>Tema dosya adı belirteci: coffeehouse / neonclub / vegas / palace.</summary>
        public static string ThemeToken(ThemeKind theme)
        {
            switch (theme)
            {
                case ThemeKind.Coffeehouse: return "coffeehouse";
                case ThemeKind.NeonClub: return "neonclub";
                case ThemeKind.RetroLasVegas: return "vegas";
                case ThemeKind.PalaceLuxury: return "palace";
                default: return "";
            }
        }

        public static bool TryParseThemeToken(string token, out ThemeKind theme)
        {
            theme = ThemeKind.None;
            if (string.Equals(token, "coffeehouse", StringComparison.OrdinalIgnoreCase))
            {
                theme = ThemeKind.Coffeehouse;
                return true;
            }
            if (string.Equals(token, "neonclub", StringComparison.OrdinalIgnoreCase))
            {
                theme = ThemeKind.NeonClub;
                return true;
            }
            if (string.Equals(token, "vegas", StringComparison.OrdinalIgnoreCase))
            {
                theme = ThemeKind.RetroLasVegas;
                return true;
            }
            if (string.Equals(token, "palace", StringComparison.OrdinalIgnoreCase))
            {
                theme = ThemeKind.PalaceLuxury;
                return true;
            }
            return false;
        }

        public static string FileNameForQuality(string stem, ItemQuality quality)
        {
            return Prefix + stem + "_" + QualityToken(quality) + Suffix + ".png";
        }

        public static string FileNameForTheme(string stem, ThemeKind theme)
        {
            string token = ThemeToken(theme);
            if (string.IsNullOrEmpty(token)) return null;
            return Prefix + stem + "_" + token + Suffix + ".png";
        }

        public static string FileNameForPlain(string stem)
        {
            return Prefix + stem + Suffix + ".png";
        }

        /// <summary>
        /// Yol ya da dosya adını ayrıştırır ("itm_rug_vegas_a.png",
        /// "Assets/.../itm_rug_vegas_a.png"). itm_ ile başlamayan ya da
        /// _a ile bitmeyen adlar eşya sprite'ı sayılmaz.
        /// </summary>
        public static bool TryParse(string pathOrFileName, out ItemSpriteFile file)
        {
            file = default(ItemSpriteFile);
            if (string.IsNullOrEmpty(pathOrFileName)) return false;

            string name = pathOrFileName;
            int slash = Math.Max(name.LastIndexOf('/'), name.LastIndexOf('\\'));
            if (slash >= 0) name = name.Substring(slash + 1);
            name = name.Trim();
            if (name.Length == 0) return false;

            string withoutExt = name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                ? name.Substring(0, name.Length - 4)
                : name;
            if (!withoutExt.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return false;
            if (!withoutExt.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase)) return false;

            string core = withoutExt.Substring(Prefix.Length,
                withoutExt.Length - Prefix.Length - Suffix.Length);
            if (core.Length == 0) return false;

            file.FileName = name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                ? name
                : name + ".png";
            file.Quality = ItemQuality.Standard;
            file.Theme = ThemeKind.None;
            file.Version = "";

            int lastUnderscore = core.LastIndexOf('_');
            if (lastUnderscore > 0)
            {
                string token = core.Substring(lastUnderscore + 1);
                string stem = core.Substring(0, lastUnderscore);
                ItemQuality quality;
                ThemeKind theme;
                if (TryParseQualityToken(token, out quality))
                {
                    file.Stem = stem;
                    file.VariantKind = ItemSpriteVariantKind.Quality;
                    file.Quality = quality;
                    return true;
                }
                if (TryParseThemeToken(token, out theme))
                {
                    file.Stem = stem;
                    file.VariantKind = ItemSpriteVariantKind.Theme;
                    file.Theme = theme;
                    return true;
                }
                if (IsVersionToken(token))
                {
                    file.Stem = stem;
                    file.VariantKind = ItemSpriteVariantKind.Version;
                    file.Version = token.ToLowerInvariant();
                    return true;
                }
            }

            file.Stem = core;
            file.VariantKind = ItemSpriteVariantKind.Plain;
            return true;
        }

        private static bool IsVersionToken(string token)
        {
            if (string.IsNullOrEmpty(token) || token.Length < 2) return false;
            if (token[0] != 'v' && token[0] != 'V') return false;
            for (int i = 1; i < token.Length; i++)
            {
                if (!char.IsDigit(token[i])) return false;
            }
            return true;
        }

        /// <summary>
        /// Dosya adlarından stem -&gt; dosyalar dizini kurar. Yinelenen
        /// dosya adları teklenir; her liste dosya adına göre sıralıdır
        /// (belirlenimci sonuç için). itm_ olmayan adlar atlanır.
        /// </summary>
        public static Dictionary<string, List<ItemSpriteFile>> BuildIndex(IEnumerable<string> fileNames)
        {
            var index = new Dictionary<string, List<ItemSpriteFile>>(StringComparer.Ordinal);
            if (fileNames == null) return index;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in fileNames)
            {
                ItemSpriteFile file;
                if (!TryParse(raw, out file)) continue;
                if (!seen.Add(file.FileName)) continue;
                List<ItemSpriteFile> list;
                if (!index.TryGetValue(file.Stem, out list))
                {
                    list = new List<ItemSpriteFile>();
                    index.Add(file.Stem, list);
                }
                list.Add(file);
            }
            foreach (List<ItemSpriteFile> list in index.Values)
            {
                list.Sort(delegate (ItemSpriteFile a, ItemSpriteFile b)
                {
                    return string.Compare(a.FileName, b.FileName, StringComparison.Ordinal);
                });
            }
            return index;
        }

        public static string FindExactQualityFileName(
            Dictionary<string, List<ItemSpriteFile>> index, string stem, ItemQuality quality)
        {
            List<ItemSpriteFile> list;
            if (index == null || string.IsNullOrEmpty(stem) || !index.TryGetValue(stem, out list)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].VariantKind == ItemSpriteVariantKind.Quality && list[i].Quality == quality)
                {
                    return list[i].FileName;
                }
            }
            return null;
        }

        public static string FindExactThemeFileName(
            Dictionary<string, List<ItemSpriteFile>> index, string stem, ThemeKind theme)
        {
            if (theme == ThemeKind.None) return null;
            List<ItemSpriteFile> list;
            if (index == null || string.IsNullOrEmpty(stem) || !index.TryGetValue(stem, out list)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].VariantKind == ItemSpriteVariantKind.Theme && list[i].Theme == theme)
                {
                    return list[i].FileName;
                }
            }
            return null;
        }

        public static bool HasExactStandardFile(
            Dictionary<string, List<ItemSpriteFile>> index, string stem)
        {
            return FindExactQualityFileName(index, stem, ItemQuality.Standard) != null;
        }

        /// <summary>
        /// Stem için istenen kalite/tema dosyasını çözer (yoksa standart'a
        /// ve ardından diğer yedeklere düşer). Stem dizinde yoksa null.
        /// </summary>
        public static string ResolveFileName(
            Dictionary<string, List<ItemSpriteFile>> index, string stem,
            ItemQuality quality, ThemeKind theme)
        {
            List<ItemSpriteFile> list;
            if (index == null || string.IsNullOrEmpty(stem) || !index.TryGetValue(stem, out list) || list.Count == 0)
            {
                return null;
            }

            string exact;
            if (theme != ThemeKind.None)
            {
                exact = FindExactThemeFileName(index, stem, theme);
                if (exact != null) return exact;
            }

            exact = FindExactQualityFileName(index, stem, quality);
            if (exact != null) return exact;

            exact = FindExactQualityFileName(index, stem, ItemQuality.Standard);
            if (exact != null) return exact;

            exact = FindExactQualityFileName(index, stem, ItemQuality.Cheap);
            if (exact != null) return exact;

            exact = FindExactQualityFileName(index, stem, ItemQuality.Luxury);
            if (exact != null) return exact;

            for (int t = 0; t < AllThemes.Length; t++)
            {
                exact = FindExactThemeFileName(index, stem, AllThemes[t]);
                if (exact != null) return exact;
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].VariantKind == ItemSpriteVariantKind.Plain) return list[i].FileName;
            }

            string bestVersion = null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].VariantKind != ItemSpriteVariantKind.Version) continue;
                if (bestVersion == null
                    || string.Compare(list[i].Version, bestVersion, StringComparison.Ordinal) < 0)
                {
                    bestVersion = list[i].Version;
                }
            }
            if (bestVersion != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].VariantKind == ItemSpriteVariantKind.Version
                        && string.Equals(list[i].Version, bestVersion, StringComparison.OrdinalIgnoreCase))
                    {
                        return list[i].FileName;
                    }
                }
            }

            return null;
        }

        /// <summary>Standart kalite çözümü (yoksa yedek zinciri); katalog bütünlük denetimi bunu kullanır.</summary>
        public static string ResolveStandardFileName(
            Dictionary<string, List<ItemSpriteFile>> index, string stem)
        {
            return ResolveFileName(index, stem, ItemQuality.Standard, ThemeKind.None);
        }
    }
}
