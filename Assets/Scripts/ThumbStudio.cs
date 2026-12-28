using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Casino
{
    /// Katalog kartlarının resimlerini gerçek modellerden çeker.
    public class ThumbStudio : MonoBehaviour
    {
        public static readonly Dictionary<string, Texture2D> Pics = new(); public static event System.Action<string> Ready;
        public static readonly Color Back = new(.905f, .925f, .945f);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ClearStatics() { Pics.Clear(); Ready = null; }

        /// Örtü ve tabelalardaki yazı dille, eşyaların rengi mekânla değişir (#555): biri değişince resimler yeniden çekilir.
        bool done, english; int look; void Update() { if (done && (english != Lang.English || look != Tycoon.VenueColours.Look)) StartCoroutine(Start()); }

        IEnumerator Start()
        {
            done = false; english = Lang.English; look = Tycoon.VenueColours.Look; const int W = 220, H = 160; var at = new Vector3(0, -300, 0); var g = new GameObject("ThumbCam"); g.transform.SetParent(transform); var cam = g.AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(Back.r, Back.g, Back.b, 0); /* saydam: zemini kart verir (#829) */ cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.allowHDR = false; cam.allowMSAA = true;
            var ex = cam.GetUniversalAdditionalCameraData(); ex.renderPostProcessing = false; ex.renderShadows = false; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; yield return null; yield return null;
            foreach (var def in Catalog.All)
            {
                var d = Tycoon.VenueColours.Dress(def.NewData()); if (def.key == "slot") d.len = 2; var b = Catalog.Build(d); var root = new GameObject("Thumb"); root.transform.position = at; root.transform.SetParent(transform); Mats.Spawn("m", b.mesh, b.subs, root.transform); foreach (var (kind, mesh, subs, p) in b.partMeshes) if (!Tycoon.TableBets.IsLive(kind)) Mats.Spawn("p", mesh, subs, root.transform, p);
                var rot = def.wall ? Quaternion.Euler(8, 24, 0) : Quaternion.Euler(30, 32, 0); var bo = b.mesh.bounds;
                foreach (var part in b.partMeshes)
                    if (part.kind == "fan") bo.Encapsulate(new Bounds(part.pos + part.mesh.bounds.center, part.mesh.bounds.size));
                Vector2 lo = Vector2.one * 99, hi = -lo; var inv = Quaternion.Inverse(rot);
                for (int i = 0; i < 8; i++) { var c = inv * (bo.center + Vector3.Scale(bo.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); lo = Vector2.Min(lo, c); hi = Vector2.Max(hi, c); }
                var mid = rot * new Vector3((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, 0); cam.transform.SetPositionAndRotation(at + mid - rot * Vector3.forward * 25, rot); cam.orthographicSize = Mathf.Max((hi.y - lo.y) / 2, (hi.x - lo.x) / 2 * H / W) * 1.08f; cam.Render();
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false); var old = RenderTexture.active; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = old; Pics.TryGetValue(def.key, out var before); Pics[def.key] = t; DestroyImmediate(root); Ready?.Invoke(def.key); if (before) Destroy(before); yield return null;
            }
            cam.targetTexture = null; rt.Release(); Destroy(g); done = true;
        }
    }
}
