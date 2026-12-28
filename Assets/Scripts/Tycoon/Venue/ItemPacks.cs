using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Casino.Tycoon
{
    /// Yeni bir eşya paketi: eşyanın kartı, sayıları, İngilizce adı ve açılma şartı tek dosyada.
    /// Paket sınıfının herkese açık, parametresiz kurucusu olmalı. Projedeki bütün paketler kendiliğinden bulunur.
    public abstract class ItemPack
    {
        /// Eşyanın anahtarı ve kayıttaki tür adı. Paketler bu anahtara göre sıralanır.
        public abstract string Key { get; }
        /// Eşyanın İngilizce adı. Kartta, dükkânda ve metinlerde bu ad kullanılır.
        public abstract string EnglishName { get; }
        /// Hangi mekândan itibaren satılır? 1, 2, 3; 0: dükkânda yok.
        public abstract int Venue { get; }
        /// Kaç stil yıldızında açılır? 0: yıldız şartı yok. Stil yıldızını VenueStats.StyleStars sayar.
        public virtual int Stars => 0;
        /// Kaçıncı gecede açılır? 0: gece şartı yok. Gece numarası Game.Night'tır.
        public virtual int Night => 0;
        /// Ne işe yaradığı, tek İngilizce cümle: dükkân kartının kutusunda ve eşya panelinde yazar. null: yalnız değerleri yazar.
        public virtual string Does => null;
        /// Catalog kartı: kategori, ölçüler, renkler, seçenekler ve model.
        public abstract ItemDef MakeCard();
        /// ItemStats sayıları: fiyat, gecelik gider, cazibe, konfor, güvenlik, gizlilik, bozulma.
        public abstract ItemStat MakeStats();
    }

    /// Projedeki eşya paketleri. Sıra her bilgisayarda aynıdır: önce anahtar, eşitse sınıf adı.
    public static class ItemPacks
    {
        static ItemPack[] all = Discover(typeof(ItemPacks).Assembly);
        static int version;

        /// O an geçerli paketler, sıralı.
        public static ItemPack[] All => all;
        /// Paket listesi değişince artar; Catalog, ItemStats ve ItemNames önbelleklerini tazeler.
        public static int Version => version;

        /// Paket eşyasının ne işe yaradığı (ItemPack.Does). Paketten gelmiyorsa ya da cümlesi yoksa null.
        public static string Does(string key) => Array.Find(all, p => p.Key == key)?.Does;

        /// Bir derlemedeki bütün eşya paketleri, sıralı.
        public static ItemPack[] Discover(Assembly assembly)
        {
            var list = new List<ItemPack>();
            foreach (var t in assembly.GetTypes())
                if (!t.IsAbstract && !t.ContainsGenericParameters && t.IsSubclassOf(typeof(ItemPack)) && t.GetConstructor(Type.EmptyTypes) != null)
                    list.Add((ItemPack)Activator.CreateInstance(t));
            return Sort(list);
        }

        /// Paketleri her bilgisayarda aynı sıraya dizer: anahtar (ordinal), eşitse sınıfın tam adı.
        public static ItemPack[] Sort(IEnumerable<ItemPack> packs)
        {
            var list = packs.OrderBy(p => p.Key, StringComparer.Ordinal).ThenBy(p => p.GetType().FullName, StringComparer.Ordinal).ToArray();
            for (int i = 1; i < list.Length; i++)
                if (list[i].Key == list[i - 1].Key) throw new InvalidOperationException("Duplicate item pack key: " + list[i].Key);
            return list;
        }

        /// Deneme ve araçlar için: oyunun kendi paketleri yerine verilenleri kullanır. Oyun kendiliğinden çağırmaz.
        public static void Use(params ItemPack[] packs) { all = Sort(packs ?? new ItemPack[0]); version++; }

        /// Kendiliğinden bulunan paketlere geri döner.
        public static void Reset() { all = Discover(typeof(ItemPacks).Assembly); version++; }
    }
}
