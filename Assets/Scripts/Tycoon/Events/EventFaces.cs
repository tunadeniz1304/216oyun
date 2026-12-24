using UnityEngine;

namespace Casino.Tycoon
{
    /// Kartta konuşanın görünüşü. Aynı konuşan hep aynı yüzle gelir.
    public static class EventFaces
    {
        public static Look Of(Speaker s)
        {
            // zarı sabit tohumla atıp geri koyar: oyunun görüntü zarı kaymaz
            var before = Random.state;
            Random.InitState(1000 + (int)s);
            var look = s switch
            {
                Speaker.Necmi => Look.Of(Who.Necmi),
                Speaker.Haydar => Look.Of(Who.Haydar),
                Speaker.Riza => Look.Of(Who.Riza),
                Speaker.Hasan => Look.Of(Who.Hasan),
                Speaker.PalaceBoss => Look.Of(Face.PalaceBoss),
                Speaker.VelvetBoss => Look.Of(Face.VelvetBoss),
                Speaker.HarbourBoss => Look.Of(Face.HarbourBoss),
                Speaker.TaxInspector => Look.Of(Face.TaxInspector),
                Speaker.Landlord => Look.Of(Face.Landlord),
                Speaker.Neighbour => Look.Of(Face.Neighbour),
                Speaker.Journalist => Look.Of(Face.Journalist),
                Speaker.Gang or Speaker.RizasMen => Look.Of(Face.Gang),
                Speaker.Staff => Look.For(Role.Dealer),
                Speaker.Celebrity => Look.For(GuestType.Whale),
                Speaker.Stranger => Look.For(GuestType.Gambler),
                Speaker.TourGuide => Look.For(GuestType.Tourist),
                Speaker.HotelManager => Look.For(Role.Manager),
                _ => Look.For(Role.Guest)
            };
            Random.state = before;
            look.build = Build.None; // karttaki yüzler eski modelde kalır
            return look;
        }
    }
}
