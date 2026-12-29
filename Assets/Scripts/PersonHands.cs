using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Casino
{
    /// Elin biçimi: yumruk modelin kendisinden gelir, ötekiler Blender'da üretilen küçük ellerden.
    public enum HandShape { Fist, Relaxed, Flat, Pinch, Point }

    /// Hazır çizilmiş kişinin elleri (yalnız House Edge). Yalnız görüntüdür.
    /// Hands.bytes biçimi: "HND1", int biçim sayısı; her biçim için int nokta, int üçgen, float bilekYarıX, float bilekYarıZ,
    /// float ayrılmış; noktalar (3 float), normaller (3 float), üçgenler (3 uint16). Sıra: Relaxed, Flat, Pinch, Point; sağ el.
    public partial class PersonBody
    {
        public HandShape handL = HandShape.Fist, handR = HandShape.Fist;
        /// Dışarıdan o kare için geçici biçim; her PlaceHands sonunda sıfırlanır.
        public HandShape? askL, askR;
        bool shownL = true, shownR = true;
        GameObject handGoL, handGoR; MeshFilter handFilterL, handFilterR; MeshRenderer handRenderL, handRenderR;
        bool handOnL, handOnR; float rollL, rollR;
        Tycoon.HandReach reach;

        partial void PlaceHands()
        {
            if (!GameMode.HouseEdge || figure == null) { askL = null; askR = null; return; }
            HandShape l, r; ChooseHands(out l, out r);
            if (askL is { } al) l = al;
            if (askR is { } ar) r = ar;
            if (HoldsTray) l = HandShape.Flat; // tabağın altında düz avuç
            askL = null; askR = null;
            handL = l; handR = r;
            bool oldL = shownL, oldR = shownR;
            shownL = l == HandShape.Fist; shownR = r == HandShape.Fist;
            ShowHand(true, l); ShowHand(false, r);
            if (look.role == Role.Doorman) PlaceStopHand();
            if ((shownL != oldL || shownR != oldR) && drawnSkin) drawnSkin.sharedMesh = Worn(figure.Face(shownFace, shownL, shownR));
            GlPlaceGuestPhone();
        }

        /// Hangi elin hangi biçimde olacağı: işe (act) ve kısa harekete (gesture) göre.
        void ChooseHands(out HandShape l, out HandShape r)
        {
            l = HandShape.Relaxed; r = HandShape.Relaxed;
            switch (act)
            {
                case Act.Fight: case Act.Cheer: l = HandShape.Fist; r = HandShape.Fist; break;
                case Act.PlayTable: case Act.PlaySlot: l = HandShape.Flat; r = Reaching() ? HandShape.Pinch : HandShape.Relaxed; break;
                case Act.Deal: l = HandShape.Flat; r = HandShape.Pinch; break;
                case Act.Piano: l = HandShape.Flat; r = HandShape.Flat; break;
                case Act.Sing: l = HandShape.Relaxed; r = HandShape.Fist; break;
                case Act.Drink: l = HandShape.Relaxed; r = HandShape.Pinch; break;
                case Act.Tend:
                    if (AtDesk) { l = HandShape.Pinch; r = HandShape.Pinch; }
                    else if (AtBar) { l = HandShape.Relaxed; r = HandShape.Fist; }
                    break;
                case Act.Serve: l = HandShape.Flat; r = HandShape.Relaxed; break;
                case Act.Note: l = HandShape.Flat; r = HandShape.Pinch; break;
                case Act.Sweep: l = HandShape.Fist; r = HandShape.Fist; break;
                case Act.Fix: l = HandShape.Relaxed; r = HandShape.Fist; break;
                case Act.Post: l = HandShape.Relaxed; r = HandShape.Relaxed; break;
                case Act.Sad: l = HandShape.Relaxed; r = HandShape.Relaxed; break;
            }
            bool staff = look.role.IsStaff();
            if (!staff && HasGlass && act != Act.Drink && act is not (Act.Fight or Act.Cheer or Act.Sad) && gesture != Gesture.Win)
                l = HandShape.Pinch; // bardak solda durur
            if (act is not (Act.Sad or Act.Cheer))
            {
                if (look.role == Role.Janitor && act != Act.Sweep) r = HandShape.Fist; // süpürge sağ elde
                else if (look.role == Role.Technician) r = HandShape.Fist; // anahtar sağ elde
            }
            switch (gesture)
            {
                case Gesture.Win: l = HandShape.Fist; r = HandShape.Fist; break;
                case Gesture.Give: r = HandShape.Pinch; break;
                case Gesture.Take: if (act == Act.Drink) r = HandShape.Pinch; else l = HandShape.Pinch; break;
                case Gesture.Pay: r = HandShape.Pinch; break;
                case Gesture.Collect: r = HandShape.Pinch; break;
                case Gesture.Stop: r = HandShape.Flat; break;
                case Gesture.Part: l = HandShape.Flat; r = HandShape.Flat; break;
                case Gesture.Mix: r = HandShape.Fist; break;
            }
        }

        bool Reaching()
        {
            if (!reach && (act is Act.PlayTable or Act.PlaySlot)) reach = GetComponent<Tycoon.HandReach>();
            return reach && reach.enabled;
        }

        void MakeHand(bool left)
        {
            var go = new GameObject(left ? "HandL" : "HandR");
            go.transform.SetParent(left ? elL : elR, false);
            var f = go.AddComponent<MeshFilter>(); var r = go.AddComponent<MeshRenderer>();
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (left) { handGoL = go; handFilterL = f; handRenderL = r; } else { handGoR = go; handFilterR = f; handRenderR = r; }
            go.SetActive(false);
        }

        void ShowHand(bool left, HandShape shape)
        {
            if (shape == HandShape.Fist)
            {
                if (left) handOnL = false; else handOnR = false;
                var off = left ? handGoL : handGoR;
                if (off && off.activeSelf) off.SetActive(false);
                return;
            }
            bool wasOn = left ? handOnL : handOnR;
            if ((left ? handGoL : handGoR) == null) MakeHand(left);
            var go = left ? handGoL : handGoR;
            if (!go.activeSelf) go.SetActive(true);
            var info = figure.Hand(!left);
            var tr = go.transform;
            tr.localPosition = info.ok ? info.wrist : new Vector3(0, -.15f, 0);
            tr.localScale = Vector3.one; // ölçek figüre göre ağın kendisine işlenir: avuç medyan, bilek halkaya uyar
            float target = RollTarget(left, shape);
            float roll;
            if (!Application.isPlaying || !wasOn) roll = target;
            else
            {
                float dt = real ? Mathf.Min(Time.unscaledDeltaTime, .05f) : Sim.Dt;
                float cur = left ? rollL : rollR;
                float k = dt > 0f ? 1f - Mathf.Exp(-12f * dt) : 0f;
                roll = Mathf.LerpAngle(cur, target, k);
            }
            if (left) { rollL = roll; handOnL = true; } else { rollR = roll; handOnR = true; }
            if (left && HoldsTray) tr.rotation = TrayHand; else tr.localRotation = Quaternion.AngleAxis(roll, Vector3.up);
            var filter = left ? handFilterL : handFilterR; var render = left ? handRenderL : handRenderR;
            var mesh = PersonHand.Get(figure, shape, !left);
            if (mesh && filter.sharedMesh != mesh) filter.sharedMesh = mesh;
            var mat = drawnSkin ? drawnSkin.sharedMaterial : null;
            if (render.sharedMaterial != mat) render.sharedMaterial = mat;
            if (!render.enabled) render.enabled = true;
        }

        /// Eli ön kol ekseni (+y yerel) çevresinde çevirip avucu istenen dünya yönüne getiren açı.
        float RollTarget(bool left, HandShape shape)
        {
            var elbow = left ? elL : elR;
            var wantWorld = PalmWant(left, shape);
            var w = elbow.InverseTransformDirection(wantWorld);
            w.y = 0f; // ön kol eksenine dik düzlem
            if (w.sqrMagnitude < 1e-6f) return left ? rollL : rollR;
            w.Normalize();
            var palm = left ? Vector3.right : Vector3.left; // sıfır dönüşte sağ avuç -x'e, sol +x'e bakar
            float from = Mathf.Atan2(palm.x, palm.z) * Mathf.Rad2Deg, to = Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg;
            return Mathf.Clamp(Mathf.DeltaAngle(from, to), -110f, 110f);
        }

        // ---------- tepsi ----------
        /// Garson tepsiyi sol avucunun üstünde taşır (yalnız House Edge'in yeni gövdesi).
        bool HoldsTray => look.role == Role.Waiter && figure != null && GameMode.HouseEdge;

        /// Bilek geriye bükülür: avuç yukarı bakar, parmaklar ön kolun gittiği yöne yatay uzanır.
        Quaternion TrayHand
        {
            get
            {
                var up = transform.up; var ahead = Vector3.ProjectOnPlane(-elL.up, up);
                if (ahead.sqrMagnitude < 1e-4f) ahead = transform.forward;
                ahead.Normalize();
                return Quaternion.LookRotation(Vector3.Cross(up, -ahead), -ahead); // el ağında parmaklar -y, sol avuç +x
            }
        }

        /// Tabağın dibi, elin en yüksek noktasına değer: parmak tabaktan geçmez.
        void PlaceTray()
        {
            var info = figure.Hand(false); var hand = PersonHand.Get(figure, HandShape.Flat, false);
            float top = hand ? hand.bounds.max.x : .027f;
            // ShowHand'in eli koyduğu yerin aynısı
            var at = elL.localToWorldMatrix * Matrix4x4.TRS(info.ok ? info.wrist : new Vector3(0, -.15f, 0), Quaternion.Inverse(elL.rotation) * TrayHand, Vector3.one);
            tray.position = at.MultiplyPoint3x4(new Vector3(top + .001f, -.05f, 0));
            tray.rotation = transform.rotation * Quaternion.Euler(0, trayTurn, 0);
        }

        /// Poz kurulduktan sonra gövde döndüyse tepsi ve eldeki bardak ellerle gelir (Glance).
        public void CarryTray()
        {
            if (!HoldsTray) return;
            if (handOnL) handGoL.transform.rotation = TrayHand;
            PlaceTray(); PlaceGlass();
        }

        /// Sıradaki bardak sağ elin yanına gelsin diye tepsi avuçta yavaşça döner (derece).
        float trayTurn;
        void TurnTray(float dt)
        {
            if (!HoldsTray) return;
            int next = lifted; foreach (int i in LiftOrder) if (next < 0 && onTray[i] && onTray[i].activeSelf) next = i;
            if (next >= 0) trayTurn = Mathf.MoveTowardsAngle(trayTurn, (LiftOrder[0] - next) * GlassStep * Mathf.Rad2Deg, 80 * dt);
        }

        bool HoldingGlass(bool left)
        {
            if (left) return !look.role.IsStaff() && HasGlass && act != Act.Drink && act is not (Act.Fight or Act.Cheer or Act.Sad) && gesture != Gesture.Win;
            return act == Act.Drink || gesture == Gesture.Give || teaShare > 0;
        }

        /// Avucun dünyada bakması gereken yön: sarkan el gövdeye, düz/pinch/point aşağı; özel pozlar yukarı/karşıya.
        Vector3 PalmWant(bool left, HandShape shape)
        {
            var inward = left ? transform.right : -transform.right;
            if (shape == HandShape.Relaxed) return inward;
            if (shape == HandShape.Flat)
            {
                if (gesture == Gesture.Stop && !left) return Vector3.forward;
                if (gesture == Gesture.Part) return Vector3.forward;
                if (left && HoldsTray) return Vector3.up; // tepsi avuç yukarı
                return Vector3.down;
            }
            if (shape == HandShape.Pinch && HoldingGlass(left)) return inward;
            return Vector3.down;
        }
    }

    /// Blender'da üretilmiş eller: biçim başına bir geometri, kişi başına ölçeklenip ten rengine boyanmış kopya.
    public static class PersonHand
    {
        /// 179 figurun halkadan ölçülen el ölçeğinin medyanı; avuç ve parmaklar bunun üstüne çıkmaz.
        public const float MedianScale = .935f;
        sealed class Model { public Vector3[] pos, nor; public int[] tri; public float wristX, wristZ, fitX, fitZ, length; }
        static readonly Dictionary<HandShape, Model> models = new();
        static Vector3[] pos, nor;
        static Vector2[] uv;
        static int[] tri;
        static readonly Dictionary<(PersonFigure, HandShape, bool), Mesh> copies = new();
        static bool triedLoad;
        public static void Reset() { models.Clear(); triedLoad = false; copies.Clear(); }

        static void Load()
        {
            if (triedLoad) return; triedLoad = true; models.Clear();
            var file = Resources.Load<TextAsset>("Models/Hands");
            if (!file) { Debug.LogError("El modeli yok: Models/Hands"); return; }
            using var r = new BinaryReader(new MemoryStream(file.bytes));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "HND1") { Debug.LogError("El modeli bozuk: Models/Hands"); return; }
            int count = r.ReadInt32();
            HandShape[] order = { HandShape.Relaxed, HandShape.Flat, HandShape.Pinch, HandShape.Point };
            for (int s = 0; s < count && s < order.Length; s++)
            {
                int nv = r.ReadInt32(), nt = r.ReadInt32(); float wx = r.ReadSingle(), wz = r.ReadSingle(); r.ReadSingle();
                var m = new Model { pos = new Vector3[nv], nor = new Vector3[nv], tri = new int[nt * 3], wristX = wx, wristZ = wz };
                for (int i = 0; i < nv; i++) m.pos[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < nv; i++) m.nor[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < m.tri.Length; i++) m.tri[i] = r.ReadUInt16();
                float minY = 0f; for (int i = 0; i < nv; i++) if (m.pos[i].y < minY) minY = m.pos[i].y;
                m.length = Mathf.Max(.03f, -minY);
                float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue; bool any = false;
                for (int t = 0; t < m.tri.Length; t += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        var a = m.pos[m.tri[t + k]]; var b = m.pos[m.tri[t + (k + 1) % 3]];
                        if (a.y * b.y >= 0f) continue;
                        float u = -a.y / (b.y - a.y); float x = Mathf.Lerp(a.x, b.x, u), z = Mathf.Lerp(a.z, b.z, u);
                        if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z; any = true;
                    }
                m.fitX = any ? (x1 - x0) * .5f : m.wristX; m.fitZ = any ? (z1 - z0) * .5f : m.wristZ;
                models[order[s]] = m;
            }
            Resources.UnloadAsset(file);
        }

        static Model ModelOf(HandShape shape)
        {
            if (!triedLoad) Load();
            return models.TryGetValue(shape, out var m) ? m : null;
        }

        public static void Size(HandShape shape, out float wristHalfX, out float wristHalfZ)
        {
            var m = ModelOf(shape);
            if (m == null) { wristHalfX = .0214f; wristHalfZ = .0310f; return; }
            wristHalfX = m.wristX; wristHalfZ = m.wristZ;
        }

        public static Mesh Get(PersonFigure fig, HandShape shape, bool right)
        {
            var key = (fig, shape, right);
            if (copies.TryGetValue(key, out var have) && have) return have;
            var model = ModelOf(shape); if (model == null) return null;
            var info = fig.Hand(right);
            var refModel = ModelOf(HandShape.Relaxed); float refLen = refModel != null ? refModel.length : .10048f;
            float fist = info.ok ? info.fist : .07f;
            float fitX = Mathf.Max(.005f, model.fitX), fitZ = Mathf.Max(.005f, model.fitZ);
            float natural = 1f;
            if (info.ok) natural = (info.ringHalfX * 1.03f / fitX + info.ringHalfZ * 1.03f / fitZ) * .5f;
            // avuç ve parmaklar: medyan ölçeğin ya da yumruk boyunun 1.24 katının üstüne çıkmaz, .88 altına da inmez
            float upper = Mathf.Min(MedianScale, 1.24f * fist / refLen);
            float lower = Mathf.Min(.88f * fist / refLen, upper);
            float body = Mathf.Clamp(natural, lower, upper);
            float wristX = info.ok ? info.ringHalfX * 1.03f / fitX : body;
            float wristZ = info.ok ? info.ringHalfZ * 1.03f / fitZ : body;
            float ay = body * refLen / Mathf.Max(.03f, model.length);
            int n = model.pos.Length;
            if (pos == null || pos.Length < n) { pos = new Vector3[n]; nor = new Vector3[n]; uv = new Vector2[n]; }
            var u = fig.HandUV(right);
            for (int i = 0; i < n; i++)
            {
                var p = model.pos[i]; var nrm = model.nor[i];
                if (!right) { p.x = -p.x; nrm.x = -nrm.x; }
                uv[i] = u;
                float t = p.y >= 0f ? 0f : Mathf.Clamp01(-p.y / .030f); float s = t * t * (3f - 2f * t);
                float ax = Mathf.Lerp(wristX, body, s), az = Mathf.Lerp(wristZ, body, s);
                pos[i] = new Vector3(p.x * ax, p.y * ay, p.z * az);
                float dsdy = p.y < 0f && p.y > -.03f ? -(6f * t - 6f * t * t) / .03f : 0f;
                float dax = (body - wristX) * dsdy, daz = (body - wristZ) * dsdy;
                float axs = Mathf.Max(.05f, ax), azs = Mathf.Max(.05f, az), ays = Mathf.Max(.05f, ay);
                var nn = new Vector3(nrm.x / axs, (nrm.y - p.x * dax * nrm.x / axs - p.z * daz * nrm.z / azs) / ays, nrm.z / azs);
                nor[i] = nn.sqrMagnitude > 1e-10f ? nn.normalized : nrm;
            }
            var m = new Mesh { name = "hand " + shape + (right ? " R" : " L"), indexFormat = IndexFormat.UInt16 };
            m.SetVertices(pos, 0, n); m.SetNormals(nor, 0, n); m.SetUVs(0, uv, 0, n);
            if (right) m.SetTriangles(model.tri, 0);
            else
            {
                if (tri == null || tri.Length < model.tri.Length) tri = new int[model.tri.Length];
                for (int i = 0; i < model.tri.Length; i += 3) { tri[i] = model.tri[i]; tri[i + 1] = model.tri[i + 2]; tri[i + 2] = model.tri[i + 1]; }
                m.SetTriangles(tri, 0, model.tri.Length, 0);
            }
            return copies[key] = m;
        }
    }
}
