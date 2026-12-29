using System.Collections;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Slot gövdeleri (#508): yedi makinelik sıra oyunun uzaklığından ve yakından, her gövdeye yakından bakış, dükkân resmi, kayıttan sonra aynı sıra.
    /// Resimler Builds/slot_body_*.png.
    public static partial class SlotGallery
    {
        public static void Bodies() => PlayGallery.Run("SLOT GOVDE", Row);

        static IEnumerator View(PlacedItem p, float at, float size, int quarter, string name)
        {
            var c = p.transform.TransformPoint(new Vector3(at, 0, 0)); IsoCamera.I.quarter = quarter; IsoCamera.I.target = c + Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * .9f; IsoCamera.I.size = size;
            // kamera yerine otursun: yavaş karede süre yetmez
            for (int i = 0; i < 400; i++) { var t = IsoCamera.I.transform; var at3 = IsoCamera.I.target - t.forward * IsoCamera.Dist; if (i > 5 && Mathf.Abs(IsoCamera.I.cam.orthographicSize - size) < .01f && (t.position - at3).sqrMagnitude < .001f && Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, IsoCamera.I.Yaw)) < .1f) break; yield return 1; }
            Shot("body_" + name);
        }

        static IEnumerator Row()
        {
            for (var e = Enter(1, 7); e.MoveNext();) yield return e.Current;
            var p = W.items.Values.First(i => i.data.type == "slot"); int id = p.data.id;
            Check(p.seats.Count == 7 && p.Screens.Count == 7, "yedi makine yok");
            // sıranın önü kameraya baksın: yerel -z, ekranda sol alta ya da sağ alta
            int front = Mathf.RoundToInt(p.data.rot / 90) & 3;
            Size(1600, 900); IsoCamera.I.quarter = front; IsoCamera.I.Frame(); yield return Rest(1.5f); Shot("body_hall");
            for (var e = View(p, 0, 8.2f, front, "far"); e.MoveNext();) yield return e.Current;
            for (var e = View(p, 0, 3f, front, "row"); e.MoveNext();) yield return e.Current;
            for (var e = View(p, 0, 3f, front + 3, "row_other_side"); e.MoveNext();) yield return e.Current;
            for (int i = 0; i < 3; i++) for (var e = View(p, p.seats[i].spec.pos.x, 1.15f, front, "close_" + i); e.MoveNext();) yield return e.Current;
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds/slot_body_shop.png"), ThumbGallery.Png(ThumbStudio.Pics["slot"]));

            // aynı sıra karışık oyunlarla
            var d = p.data.Clone(); d.variant = 4; W.Remove(id); p = W.Add(d); id = p.data.id; yield return 60;
            for (var e = View(p, 0, 8.2f, front, "mixed_far"); e.MoveNext();) yield return e.Current;
            for (var e = View(p, 0, 3f, front, "mixed_row"); e.MoveNext();) yield return e.Current;

            // dükkânın üçlü sırası (FixedSize her sırayı bu boya getirir). Kaydet, sürdür: aynı yerde aynı sıra
            d.len = Catalog.Get("slot").len.def; W.Remove(id); p = W.Add(d); id = p.data.id; yield return 5;
            var was = p.data.Clone(); int verts = p.built.mesh.vertexCount;
            G.Save(); GameRunner.I.Continue(); yield return 20; // menüden geçilmez: orası oyuncunun Serbest Mod salonunu açar
            Check(W.items.TryGetValue(id, out var back), $"kayıttan sonra sıra yok: {W.items.Count} eşya, {G?.Phase}"); if (!back) yield break;
            Check((was.x, was.z, was.rot, was.len, was.variant) == (back.data.x, back.data.z, back.data.rot, back.data.len, back.data.variant) && back.built.mesh.vertexCount == verts, $"kayıttan sonra sıra değişti: {verts} {back.built.mesh.vertexCount} {JsonUtility.ToJson(was)} {JsonUtility.ToJson(back.data)}");
            p = back;

            // gece: her gövdenin başında biri otururken
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Hud.I.SetSpeed(3);
            while (G.Phase == Phase.Night && !Enumerable.Range(0, 3).All(i => Sits(p, i))) yield return 1;
            Check(G.Phase == Phase.Night, "ilk üç makine dolmadı"); Hud.I.SetSpeed(1); if (G.Phase != Phase.Night) yield break;
            for (var e = View(p, p.seats[1].spec.pos.x, 1.6f, front, "players"); e.MoveNext();) yield return e.Current;
            for (var e = View(p, 0, 3f, front, "night"); e.MoveNext();) yield return e.Current;
        }
    }
}
