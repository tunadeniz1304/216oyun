using UnityEngine;
using UnityEngine.InputSystem;
using KeyAct = Casino.Tycoon.KeyAct;
using Keymap = Casino.Tycoon.Keymap;

namespace Casino
{
    /// Kameranın kısa süre baktığı yakın görüntü.
    public struct CloseView { public Vector3 at; public float yaw, pitch, size; }

    /// Sabit açılı izometrik kamera: kaydırma, yakınlaştırma ve 90 derecelik dönüş.
    [RequireComponent(typeof(Camera))]
    public class IsoCamera : MonoBehaviour
    {
        public static IsoCamera I;
        public Camera cam; public Vector3 target; public float size = 8.2f; public int quarter;
        Vector3 smooth; float yaw = 45, smoothSize; Vector3 grab; bool dragging; public bool Dragging => dragging;
        public const float Pitch = 32, Dist = 45;
        public float Yaw => 45 + quarter * 90;

        /// 0: oyuncunun görüntüsü, 1: close. Arada açı, yükseklik ve yakınlık birlikte akar; sıfırdan büyükken oyuncu kamerayı oynatamaz (#832).
        [System.NonSerialized] public float closer; [System.NonSerialized] public CloseView close;

        void Awake() { I = this; cam = GetComponent<Camera>(); smoothSize = size; }

        void Start() { Frame(); smooth = target; smoothSize = size; }

        /// Salonun tamamını, arayüzün boş bıraktığı alana sığdırır.
        public void Frame()
        {
            Fit(); fitSize = size;
        }
        float fitSize;
        void Fit()
        {
            var r = World.I.data.room; var rot = Quaternion.Euler(Pitch, Yaw, 0); var inv = Quaternion.Inverse(rot); Vector2 lo = Vector2.one * 999, hi = -lo; const float pad = .5f;
            for (int i = 0; i < 4; i++) { var c = new Vector3(((i & 1) * 2 - 1) * (r.w / 2 + pad), 0, ((i & 2) - 1) * (r.d / 2 + pad)); foreach (float y in new[] { -.7f, World.WallH }) { if (y > 0 && (rot * Vector3.forward).x * c.x + (rot * Vector3.forward).z * c.z < -1) continue; Vector2 v = inv * (c + Vector3.up * y); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } }
            if (GameMode.HasStreet) foreach (float z in new[] { -3.2f, 3.2f }) { Vector2 v = inv * new Vector3(Street.RoadAt(r, false) - .8f, 0, z); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
            float top = .1f, bottom = Hud.I && Hud.I.DrawerOpen ? .3f : GameMode.Playing ? .2f : .1f, free = 1 - top - bottom;
            float side = GameMode.HouseEdge || GameMode.OldMenu ? 0 : Tycoon.SaveUI.MenuCover; // ana menünün kartı solda durur, salon kalan yere ortalanır (#1155)
            size = Mathf.Clamp(Mathf.Max((hi.y - lo.y) / 2 / free, (hi.x - lo.x) / 2 / cam.aspect * 1.02f / (1 - side)), 4, 24);
            var mid = (lo + hi) / 2; mid.y += (top - bottom) * size; mid.x -= side * size * cam.aspect; var o = rot * new Vector3(mid.x, mid.y, 0); var f = rot * Vector3.forward; target = o - f * (o.y / f.y);
        }

        public void Turn(int dir) { bool whole = size > fitSize * .85f; quarter += dir; if (whole) Frame(); World.I.room.CamYaw = Yaw; World.I.RefreshWalls(); }
        public void Zoom(float f) => size = Mathf.Clamp(size * f, 2.2f, 24);

        void LateUpdate()
        {
            var m = Mouse.current; var kb = Keyboard.current; float dt = Time.unscaledDeltaTime; bool ui = Hud.I && Hud.I.PointerOverUI;
            if (closer > 0) dragging = false;
            else if (m != null)
            {
                float w = m.scroll.ReadValue().y; if (Mathf.Abs(w) > .01f && !ui) { var before = Ground(m.position.ReadValue(), size); Zoom(Mathf.Pow(.88f, Mathf.Clamp(w, -3, 3))); target += before - Ground(m.position.ReadValue(), size); }
                if ((m.middleButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame) && !ui) { dragging = true; grab = Ground(m.position.ReadValue(), size); }
                if (dragging) { if (m.middleButton.isPressed || m.rightButton.isPressed) target += grab - Ground(m.position.ReadValue(), size); else dragging = false; }
            }
            bool blocked = (Tycoon.TycoonHud.I && Tycoon.TycoonHud.I.Blocks) || Tycoon.Game.I?.Find<Tycoon.Events>()?.Card != null ||
                Tycoon.VenueIntro.Playing || Tycoon.WhaleLuckyMoment.On || Tycoon.BossTributeScene.On || Tycoon.PatrolTutorial.On || Tycoon.FirstTimeHints.On;
            if (closer <= 0 && kb != null && !kb.ctrlKey.isPressed && !blocked && !(Hud.I && Hud.I.Typing))
            {
                var d = Vector2.zero; if (Keymap.Held(kb, KeyAct.CameraLeft)) d.x--; if (Keymap.Held(kb, KeyAct.CameraRight)) d.x++; if (Keymap.Held(kb, KeyAct.CameraUp)) d.y++; if (Keymap.Held(kb, KeyAct.CameraDown)) d.y--;
                var q = Quaternion.Euler(0, Yaw, 0); target += q * new Vector3(d.x, 0, d.y * 1.6f) * (size * 1.1f * dt);
            }
            var r = World.I.data.room; target.x = Mathf.Clamp(target.x, -r.w * .7f, r.w * .7f); target.z = Mathf.Clamp(target.z, South(r, Tycoon.Surroundings.I ? Tycoon.Surroundings.I.pier : null), r.d * .7f); target.y = 0;
            float k = 1 - Mathf.Exp(-14 * dt); smooth = Vector3.Lerp(smooth, target, dragging ? 1 : k); smoothSize = Mathf.Lerp(smoothSize, size, k); yaw = Mathf.Lerp(yaw, Yaw, 1 - Mathf.Exp(-9 * dt));
            var rot = Quaternion.Euler(Mathf.Lerp(Pitch, close.pitch, closer), Mathf.LerpAngle(yaw, close.yaw, closer), 0);
            transform.SetPositionAndRotation(Vector3.Lerp(smooth, close.at, closer) - rot * Vector3.forward * Dist, rot); cam.orthographicSize = Mathf.Lerp(smoothSize, close.size, closer);
        }

        /// Kameranın gidebildiği güney ucu. Sahilde gemi ve iskele de görülebilsin diye geminin durduğu yere kadar sürer (#1239).
        internal static float South(RoomData r, Tycoon.BoatLanding.Pier pier) => pier == null ? -r.d * .7f : Mathf.Min(-r.d * .7f, pier.berth.z);

        /// Hedef kamera konumuna göre ekrandaki noktanın zemindeki karşılığı.
        Vector3 Ground(Vector2 sp, float s)
        {
            var rot = Quaternion.Euler(Pitch, Yaw, 0); float nx = (sp.x / Screen.width - .5f) * 2 * s * cam.aspect, ny = (sp.y / Screen.height - .5f) * 2 * s; var o = target - rot * Vector3.forward * Dist + rot * new Vector3(nx, ny, 0); var f = rot * Vector3.forward; return o - f * (o.y / f.y);
        }
    }
}
