using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yalnız deneme: yeni görünüşleri F1 menüsünden salona çağırır. İşe alma ve davranış burada değil.
    public class LookTest : GameSystem
    {
        static Crowd C => Crowd.I;

        public override void Dev(DevMenu m)
        {
            m.Button("Show 5 new staff", ShowStaff);
            m.Button("Show 6 guest types", () => { foreach (GuestType t in Enum.GetValues(typeof(GuestType))) if (t != GuestType.None) Walk(C.Send(Role.Visitor, Look.For(t)), Act.Look); });
            m.Button("Show 12 gamblers and locals", () => { for (int i = 0; i < 12; i++) Walk(C.Send(Role.Visitor, Look.For(i % 3 == 2 ? GuestType.Local : GuestType.Gambler)), Act.Look); });
            m.Button("Show 8 event faces", () => { foreach (Face f in Enum.GetValues(typeof(Face))) Walk(C.Send(Role.Visitor, Look.Of(f)), Act.Look); });
            m.Button("Send them home", () => { foreach (var a in C.all.ToArray()) if (a.worker == null && a.role is >= Role.Janitor and <= Role.Manager or Role.Visitor) a.SendOut(); });
        }

        static void ShowStaff()
        {
            for (var r = Role.Janitor; r <= Role.Manager; r++)
                Walk(C.Send(r), r switch { Role.Janitor => Act.Sweep, Role.Technician => Act.Fix, Role.Doorman => Act.Post, _ => Act.Look });
        }

        /// Rastgele bir yere yürür, orada hareketini yapar, sonra yer değiştirir.
        static void Walk(Agent a, Act act) => a.brain = x =>
        {
            var nav = World.I.nav;
            if (!nav.RandomFree(nav.Region(C.DoorInside), out var p) || !x.GoNear(p, act, UnityEngine.Random.Range(5f, 9f))) x.Halt(Act.Idle, 1);
        };
    }
}
