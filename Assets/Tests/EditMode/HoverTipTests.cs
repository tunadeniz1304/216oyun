using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// İpucu kutusu: hangi yazı çıkar, kutu ekranda kalır mı (#894).
    public class HoverTipTests
    {
        static readonly Vector2 Screen = new(1920, 1080);

        static VisualElement In(VisualElement parent, string tip = null) { var e = new VisualElement { tooltip = tip }; parent.Add(e); return e; }

        [Test]
        public void En_yakin_ipucu_cikar()
        {
            var host = new VisualElement(); var card = In(host, "Card"); var button = In(card, "Sell"); var icon = In(button);
            Assert.AreEqual("Sell", TycoonHud.TipOwner(icon, host).tooltip);
            Assert.AreEqual("Sell", TycoonHud.TipOwner(button, host).tooltip);
            Assert.AreEqual("Card", TycoonHud.TipOwner(In(card, ""), host).tooltip, "boş ipucu üsttekini kapatmamalı");
        }

        [Test]
        public void Ipucu_yoksa_kutu_acilmaz()
        {
            var host = new VisualElement();
            Assert.IsNull(TycoonHud.TipOwner(In(In(host)), host));
            Assert.IsNull(TycoonHud.TipOwner(host, host));
            Assert.IsNull(TycoonHud.TipOwner(null, host));
        }

        [Test]
        public void Katin_kendi_ipucu_cikar_disindaki_cikmaz()
        {
            var doc = new VisualElement { tooltip = "Outside" }; var host = In(doc);
            var inner = In(host);
            Assert.IsNull(TycoonHud.TipOwner(inner, host));
            host.tooltip = "Host";
            Assert.AreEqual("Host", TycoonHud.TipOwner(inner, host).tooltip);
        }

        [Test]
        public void Ekrandaki_kutu_yerinde_kalir() =>
            Assert.AreEqual(Vector2.zero, TycoonHud.Inside(new Rect(100, 100, 380, 60), Screen));

        [Test]
        public void Tasan_kutu_ekrana_girer([Values(-50, 700, 1900)] float x, [Values(-30, 500, 1070)] float y)
        {
            var box = new Rect(x, y, 380, 120); box.position += TycoonHud.Inside(box, Screen);
            Assert.That(box.xMin, Is.GreaterThanOrEqualTo(8)); Assert.That(box.xMax, Is.LessThanOrEqualTo(Screen.x - 8));
            Assert.That(box.yMin, Is.GreaterThanOrEqualTo(8)); Assert.That(box.yMax, Is.LessThanOrEqualTo(Screen.y - 8));
        }

        [Test]
        public void Sigmayan_kutunun_basi_gorunur()
        {
            var box = new Rect(300, 400, 380, 2000);
            Assert.AreEqual(8, box.yMin + TycoonHud.Inside(box, Screen).y);
        }
    }
}
