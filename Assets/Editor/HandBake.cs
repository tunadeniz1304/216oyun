using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Casino.EditorTools
{
    public static class HandBake
    {
        [MenuItem("Casino/El Ölçülerini Hazırla")]
        static void Bake() => Debug.Log(Run());

        public static string Run()
        {
            const string path = "Assets/Resources/Models/PeopleHands.bytes";
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            void V(Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
            void Side(PersonFigure.HandData h, Vector3[] ring)
            {
                V(h.wrist); V(h.axis); w.Write(h.ringHalfX); w.Write(h.ringHalfZ); w.Write(h.fist);
                w.Write((byte)h.colour); w.Write(h.triangles); w.Write(h.ok);
                w.Write(checked((ushort)ring.Length));
                foreach (var v in ring) V(v);
            }

            w.Write(0x31304850);
            var files = Directory.GetFiles("Assets/Resources/Models/People", "*.bytes");
            foreach (string file in files.OrderBy(x => x, System.StringComparer.Ordinal))
            {
                var asset = Resources.Load<TextAsset>("Models/People/" + Path.GetFileNameWithoutExtension(file));
                try
                {
                    var p = PersonFigure.Read(asset, -1, null);
                    w.Write(asset.name); w.Write(p.sourceCount); w.Write(p.TriangleCount);
                    Side(p.handL, p.HandRing(false)); Side(p.handR, p.HandRing(true));
                    w.Write(checked((ushort)p.marks.Length));
                    foreach (int mark in p.marks) { w.Write(checked((ushort)(mark >> 2))); w.Write((byte)(mark & 3)); }
                }
                finally { Resources.UnloadAsset(asset); }
            }
            w.Flush();
            File.WriteAllBytes(path, stream.ToArray());
            AssetDatabase.ImportAsset(path);
            PersonFigure.ForgetBake();
            return $"{files.Length} kişi, {stream.Length} bayt: {path}";
        }
    }
}
