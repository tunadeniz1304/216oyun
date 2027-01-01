using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Casino
{
    /// Blender'da kurulmuş model (Tools/make_stage_props.py): noktalar, yumuşak yönler ve her üçgenin renk adı.
    /// Rengi kendinde taşımaz: MeshKit.Model her adı Palette rengine çevirir, oyuncu kumaşı ve ahşabı yine kendisi seçer.
    public class ModelFile
    {
        public Vector3[] points, normals;
        public string[] slots;
        /// Üçgenlerin noktaları, üçer üçer; colours[i] i. üçgenin slots içindeki sırası.
        public int[] corners;
        public byte[] colours;

        /// Önbellekte tutulacak en fazla model sayısı (~21 MiB'lık 150 modeli bellekte tutmamak için).
        public const int MaxCached = 32;
        static readonly Dictionary<string, ModelFile> loaded = new();
        static readonly LinkedList<string> order = new();

        /// Resources/Models içinden okur. Önbellek sınırını aşarsa en eski kullanılmayanı bırakır.
        public static ModelFile Get(string name)
        {
            if (loaded.TryGetValue(name, out var m))
            {
                order.Remove(name);
                order.AddLast(name);
                return m;
            }
            var file = Resources.Load<TextAsset>("Models/" + name);
            if (!file) { Debug.LogError("Model yok: " + name); return null; }
            var parsed = Read(file.bytes);
            Resources.UnloadAsset(file);
            if (loaded.Count >= MaxCached && order.First != null)
            {
                var oldest = order.First.Value;
                order.RemoveFirst();
                loaded.Remove(oldest);
            }
            loaded[name] = parsed;
            order.AddLast(name);
            return parsed;
        }

        /// Önbellekteki tüm ayrıştırılmış modelleri serbest bırakır.
        public static void ClearCache()
        {
            loaded.Clear();
            order.Clear();
        }

        public static ModelFile Read(byte[] data)
        {
            using var r = new BinaryReader(new MemoryStream(data));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "HEM1") throw new InvalidDataException("Model dosyası değil");
            var m = new ModelFile { slots = new string[r.ReadByte()] };
            for (int i = 0; i < m.slots.Length; i++) m.slots[i] = Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
            int n = r.ReadInt32(), t = r.ReadInt32();
            (m.points, m.normals, m.corners, m.colours) = (new Vector3[n], new Vector3[n], new int[t * 3], new byte[t]);
            for (int i = 0; i < n; i++)
            {
                m.points[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                m.normals[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()).normalized;
            }
            for (int i = 0; i < t; i++)
            {
                for (int k = 0; k < 3; k++) m.corners[i * 3 + k] = r.ReadUInt16();
                m.colours[i] = r.ReadByte();
            }
            return m;
        }
    }
}
