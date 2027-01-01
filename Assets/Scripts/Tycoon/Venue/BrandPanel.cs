using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Mekân penceresinin "Look" sekmesi (#683): tabela, amblem, fiş, salon ışığı ve bina önü. Seçim hemen salonda görünür, para alınmaz.
    public static class BrandPanel
    {
        /// Oyuncu şu an ad yazıyor: harfler kamerayı ve kısayolları oynatmasın.
        public static bool Typing { get; private set; }

        public static void Draw(VisualElement body)
        {
            Typing = false;
            var left = TycoonHud.Box("br-col first", body);
            var right = TycoonHud.Box("br-col", body);

            // ---------- tabela ----------
            var sign = Card(left, "Sign");
            VisualElement options = null;
            var preview = new SignPreview();
            void Again() { preview.MarkDirtyRepaint(); options.style.display = Branding.Current.sign == "" ? DisplayStyle.None : DisplayStyle.Flex; }
            sign.Add(NameField(Again));
            sign.Add(preview);
            options = TycoonHud.Box("br-options", sign);
            Words(options, "Letters", new[] { "Neon tube", "Light bulbs" }, () => Branding.Current.font, (s, i) => s.font = i, Again);
            Colours(options, "Neon", Branding.Neons, () => Branding.Current.neon, (s, i) => s.neon = i, Again);
            Again();

            // ---------- amblem ve fiş ----------
            var mark = Card(left, "Emblem and chips");
            Row(mark, "Emblem", out var emblems);
            Pick(emblems, Emblem.Names.Length, () => Branding.Current.emblem, (s, i) => s.emblem = i, i =>
            {
                var b = Choice("br-emblem", Emblem.Name(i));
                b.Add(i == 0 ? Hud.Text("None", "br-none") : new EmblemIcon(i));
                return b;
            });
            Colours(mark, "Chips", Branding.ChipColours, () => Branding.Current.chips, (s, i) => s.chips = i);
            mark.Add(Hud.Text("On chips, cards, staff and the door mat. They move with you to the next venue.", "vs-note"));

            // ---------- ışık ----------
            var light = Card(right, "Hall light");
            Words(light, null, Array.ConvertAll(Branding.Lights, l => l.name), () => Branding.Current.light, (s, i) => s.light = i);
            light.Add(Hud.Text("Strongest at night.", "vs-note"));

            // ---------- bina önü ----------
            var front = Card(right, "Outside");
            Colours(front, "Awning", Branding.Awnings, () => Branding.Current.awning, (s, i) => s.awning = i);
            Colours(front, "Door mat", Branding.MatColours, () => Branding.Current.mat, (s, i) => s.mat = i);
            Words(front, "Plants", new[] { "Off", "On" }, () => Branding.Current.pots ? 1 : 0, (s, i) => s.pots = i == 1);
            Words(front, "Rope", new[] { "Off", "On" }, () => HasRope ? 1 : 0, (s, i) => s.rope = i == 1 ? 1 : 2);
            front.Add(Hud.Text($"At night a line forms outside. It grows with your reputation, up to {FrontQueue.Most} people.", "vs-note"));

            right.Add(Hud.Text("All of this is free and only changes how the place looks.", "br-free"));
        }
        /// Kahvehanenin kapısında kordon yoktur, ötekilerde vardır.
        static bool HasRope => Branding.Current.rope == 1 || Branding.Current.rope == 0 && Game.I.Venue.tier > 1;

        // ---------- parçalar ----------
        static VisualElement Card(VisualElement col, string title)
        {
            var card = TycoonHud.Box("br-card", col);
            card.Add(Hud.Text(title, "vs-name"));
            return card;
        }
        static void Row(VisualElement card, string name, out VisualElement list)
        {
            var row = TycoonHud.Box("br-row", card);
            if (name != null) row.Add(Hud.Text(name, "br-label"));
            list = TycoonHud.Box("br-list", row);
        }
        static VisualElement Choice(string cls, string name)
        {
            var b = TycoonHud.Box("br-pick " + cls, null, true);
            b.name = name;
            if (cls != "br-word") b.tooltip = name; // renk karesinde ve amblemde ad yalnız ipucunda yazar (#1332)
            return b;
        }
        /// Yan yana düğmeler; seçilen çerçevelidir. Pencere baştan çizilmez: yazılan ad ve kaydırma yeri durur.
        static void Pick(VisualElement list, int count, Func<int> now, Action<HouseStyle, int> set, Func<int, VisualElement> make, Action after = null)
        {
            void Mark() { for (int i = 0; i < count; i++) list[i].EnableInClassList("on", i == now()); }
            for (int n = 0; n < count; n++)
            {
                int i = n;
                var b = make(i);
                b.RegisterCallback<ClickEvent>(_ =>
                {
                    if (now() == i) return;
                    Sfx.Play("click");
                    Branding.Set(s => set(s, i));
                    Mark();
                    after?.Invoke();
                });
                list.Add(b);
            }
            Mark();
        }
        static void Words(VisualElement card, string name, string[] words, Func<int> now, Action<HouseStyle, int> set, Action after = null)
        {
            Row(card, name, out var list);
            Pick(list, words.Length, now, set, i => { var b = Choice("br-word", words[i]); b.Add(Hud.Text(words[i], "br-text")); return b; }, after);
        }
        static void Colours(VisualElement card, string name, (string name, Pal colour)[] options, Func<int> now, Action<HouseStyle, int> set, Action after = null)
        {
            Row(card, name, out var list);
            Pick(list, options.Length, now, set, i =>
            {
                var b = Choice("br-colour", options[i].name);
                bool plain = i == 0 && options[0].colour == Pal.LightGray; // mekânın kendi hâli renk değil, sözle yazılır
                if (plain) { b.AddToClassList("br-word"); b.Add(Hud.Text(options[i].name, "br-text")); }
                else
                {
                    var ink = TycoonHud.Box("br-ink", b);
                    var col = Palette.Get(options[i].colour);
                    ink.style.backgroundColor = col;
                    if (i == now())
                    {
                        var tick = new Icon(Ico.Check, 16);
                        float lum = col.r * 0.299f + col.g * 0.587f + col.b * 0.114f;
                        tick.style.color = lum > 0.62f ? (Color)new Color32(0x16, 0x1E, 0x28, 255) : Color.white;
                        ink.Add(tick);
                    }
                }
                return b;
            }, after);
        }

        static VisualElement NameField(Action again)
        {
            var row = TycoonHud.Box("br-row", null);
            row.Add(Hud.Text("Name", "br-label"));
            var field = new TextField { maxLength = Branding.NameLength, value = Branding.Current.sign, name = "br-name" };
            field.AddToClassList("br-field");
            field.textEdition.placeholder = Game.I.Venue.name;
            field.textEdition.hidePlaceholderOnFocus = false;
            bool waiting = false;
            var mine = Branding.Current;
            IVisualElementScheduledItem later = null;
            // her harfte salon baştan kurulmasın: yazma durunca ya da pencere kapanınca
            void Apply()
            {
                if (!waiting) return;
                waiting = false;
                if (mine != Branding.Current) return; // o arada başka kayıt açıldı
                string text = field.value;
                Branding.Set(s => s.sign = text);
                again();
            }
            field.RegisterValueChangedCallback(e =>
            {
                string clean = Branding.Clean(e.newValue);
                if (clean != e.newValue) field.SetValueWithoutNotify(clean);
                waiting = true;
                later?.Pause();
                later = field.schedule.Execute(Apply).StartingIn(350);
            });
            field.RegisterCallback<FocusInEvent>(_ => Typing = true);
            field.RegisterCallback<FocusOutEvent>(_ => { Typing = false; Apply(); });
            field.RegisterCallback<DetachFromPanelEvent>(_ => { Typing = false; Apply(); });
            row.Add(field);
            return row;
        }

        /// Tabelanın penceredeki örneği: kapının üstündekiyle aynı çizgiler.
        class SignPreview : VisualElement
        {
            public SignPreview() { AddToClassList("br-preview"); pickingMode = PickingMode.Ignore; generateVisualContent += Paint; }
            void Paint(MeshGenerationContext c)
            {
                var s = Branding.Current;
                string text = s.sign == "" ? Game.I.Venue.name : s.sign;
                var p = c.painter2D;
                var r = contentRect;
                float step = Mathf.Min(34, (r.width - 24) / text.Length), w = step * .66f, h = step * 1.08f;
                Color ink = s.sign == "" ? new Color(.55f, .6f, .66f) : Palette.Get(Branding.At(Branding.Neons, s.neon).colour);
                p.strokeColor = p.fillColor = ink;
                p.lineWidth = 3;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                for (int i = 0; i < text.Length; i++)
                {
                    var corner = r.center + new Vector2((i - (text.Length - 1) / 2f) * step - w / 2, h / 2);
                    foreach (var line in Glyphs.Of(text[i]))
                    {
                        Vector2 At(int n) => corner + new Vector2(line[n].x * w, -line[n].y * h);
                        if (s.font == 0 || s.sign == "")
                        {
                            p.BeginPath();
                            p.MoveTo(At(0));
                            for (int n = 1; n < line.Length; n++) p.LineTo(At(n));
                            p.Stroke();
                            continue;
                        }
                        for (int n = 0; n + 1 < line.Length; n++)
                        {
                            int dots = Mathf.Max(1, Mathf.RoundToInt((At(n + 1) - At(n)).magnitude / 6.5f));
                            for (int d = 0; d <= dots; d++) { p.BeginPath(); p.Arc(Vector2.Lerp(At(n), At(n + 1), d / (float)dots), 2.1f, 0, 360); p.Fill(); }
                        }
                    }
                }
            }
        }

        class EmblemIcon : VisualElement
        {
            readonly int kind;
            public EmblemIcon(int kind) { this.kind = kind; AddToClassList("br-mark"); pickingMode = PickingMode.Ignore; generateVisualContent += Paint; }
            void Paint(MeshGenerationContext c)
            {
                var p = c.painter2D;
                p.fillColor = resolvedStyle.color;
                float k = contentRect.width / 2.1f;
                Vector2 At(Vector2 v) => contentRect.center + new Vector2(v.x, -v.y) * k;
                foreach (var o in Emblem.Of(kind).flats)
                {
                    p.BeginPath();
                    p.MoveTo(At(o[0]));
                    for (int i = 1; i < o.Length; i++) p.LineTo(At(o[i]));
                    p.ClosePath();
                    p.Fill();
                }
                foreach (var d in Emblem.Of(kind).dots) { p.BeginPath(); p.Arc(At(d), d.z * k, 0, 360); p.Fill(); }
            }
        }
    }
}
