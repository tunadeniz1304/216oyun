using System.Linq;
using Casino.Tycoon;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.EditorTools
{
    /// Fareyi bir elemanın üstüne getirir ve çeker (#894). Batchmode'da fare olmadığı için olaylar elle gönderilir.
    /// Kullanımı: `HoverStep.On(kök, "yazı")`, birkaç kare bekle, `TycoonHud.I.ShownTip` oku, `HoverStep.Off()`.
    public static class HoverStep
    {
        static VisualElement over;

        /// Görünen yazısı, ipucu ya da adı ("gauge Heat") bu olan eleman. Tam eşleşen, yalnız içinde geçenden önce gelir.
        public static VisualElement Find(VisualElement root, string text)
        {
            var seen = root.Query<VisualElement>().ToList().Where(Seen).ToList();
            return seen.Find(e => e.tooltip == text) ?? seen.Find(e => e is Label l && l.text == text) ?? seen.Find(e => e.name == text)
                ?? seen.Find(e => e.tooltip?.Contains(text) == true) ?? seen.Find(e => e is Label l && l.text.Contains(text));
        }

        /// Yazıyla bulur, fareyi üstüne getirir. Eleman yoksa ya da ortası başka bir şeyin altındaysa false.
        public static bool On(VisualElement root, string text) => On(Find(root, text));
        public static bool On(VisualElement e)
        {
            Off();
            if (e?.panel == null) return false;
            var top = e.panel.Pick(e.worldBound.center); // farenin gerçekten değdiği eleman
            if (top == null || !(top == e || e.Contains(top) || top.Contains(e))) return false; // Contains elemanın kendisini saymaz
            over = top;
            for (var v = top; v != null; v = v.parent) Send(PointerEnterEvent.GetPooled(), v);
            Send(PointerOverEvent.GetPooled(), top);
            return true;
        }

        public static void Off()
        {
            if (over?.panel != null)
            {
                Send(PointerOutEvent.GetPooled(), over);
                for (var v = over; v != null; v = v.parent) Send(PointerLeaveEvent.GetPooled(), v);
            }
            over = null;
        }

        static void Send(EventBase e, VisualElement to) { using (e) { e.target = to; to.SendEvent(e); } }

        static bool Seen(VisualElement e)
        {
            if (!(e.worldBound.width > 0 && e.worldBound.height > 0)) return false;
            for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return false;
            return true;
        }
    }
}
