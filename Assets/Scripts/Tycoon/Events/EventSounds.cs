using System;

namespace Casino.Tycoon
{
    /// Hangi olay hangi sesle gelir: gözü kapalı oyuncu da ne olduğunu anlasın. Anlık olayların sesleri birbirine benzemez.
    /// Yeni olay yazan satırını buraya ekler; eklemezse kısa "talk" sesi çalar. Seslerin kendisi SoundKit içinde.
    public static class EventSounds
    {
        const string Usual = "talk";

        static readonly (string id, string sound)[] all =
        {
            // salonda ikonla gelenler
            ("1.1", "hiccup"), ("1.2", "fight"), ("1.4", "queue"), ("1.5", "litter"), ("1.6", "scuffle"),
            ("2.1", "broken"), ("2.2", "wobble"), ("2.5", "water"),
            ("4.1", "shady"), ("4.3", "alarm"), ("5.2", "radio"),
            ("6.2", "vip"), ("6.3", "jackpot"),
            // kartlar: konuşan nasıl geldi?
            ("1.3", "fight"), ("2.6", "knock"), ("2.8", "knock"),
            ("5.1", "whistle"), ("5.3", "radio"), ("5.5", "knock"),
            ("6.1", "knock"), ("6.5", "shutter"), ("6.7", "cheer"), ("7.1", "pound"), ("7.2", "pound"), ("7.3", "knock"), ("7.4", "glassbreak"), ("7.5", "sledgehammer"),
            ("9.1", "cheer"), ("9.2", "shutter"), ("9.4", "vip"),
            ("10.2", "knock"), ("10.3", "knock"),
            // eskiden hepsi "talk" ile gelenler (#695): her biri kendi konusunun sesi
            ("3.1", "ask"), ("3.2", "drawer"), ("3.3", "psst"), ("3.4", "scuffle"), ("3.5", "toolbox"),
            ("6.4", "coins"), ("6.6", "pen"), ("6.8", "dice"), ("8.6", "patrol"),
            ("9.3", "page"), ("9.6", "hotelbell"), ("9.8", "knock"), ("9.9", "cheer"), ("9.10", "chips"), ("9.11", "cheer"), ("9.12", "shutter"), ("10.1", "tear"), ("1.7", "ask"),
            // rakip telefonları: zil çalar, ardından her olayın kendi ipucu sesi duyulur
            ("8.1", "coins"), ("8.2", "psst"), ("8.3", "shady"), ("8.4", "chips"), ("8.5", "tea"), ("8.7", "shutter"), ("8.8", "shady"), ("8.9", "chips"),
            // geç oyun zinciri ve ikili ikilemler (#1287)
            ("11.1", "vip"), ("11.2", "dice"), ("11.3", "knock"), ("12.1", "water"), ("12.2", "alarm"),
        };

        static string Listed(string id) { int i = Array.FindIndex(all, x => x.id == id); return i < 0 ? null : all[i].sound; }

        /// null: olay kendi sesini çalıyor (5.4 baskının sireni).
        public static string Of(GameEvent e)
        {
            if (e.Id == "5.4") return null;
            if (e is CardEvent { Phone: true }) return "ring";
            return Listed(e.Id) ?? Usual;
        }

        /// Olayın kendi konusuyla eşlenen ses: telefonlu rakip kartlarında zilden ayrı duyulur.
        public static string Cue(GameEvent e) => e == null || e.Id == "5.4" ? null : Listed(e.Id) ?? Of(e);

        /// Baskın anı (#836): sokaktaki araba sirenini kendisi çaldıysa ikincisi çalınmaz.
        internal static void Raid(bool carAtDoor) { if (!carAtDoor) Sfx.Play("siren"); }
        /// Necmi defterini açıp okur.
        internal static void Notebook() => Sfx.Play("page");

        /// Kart seçimi sonrası sonuç sesi: başarı ve başarısızlık için ayrı, net geri bildirim (#1280).
        public static string ResultSound(Outcome outcome) => outcome is Outcome.Failed or Outcome.Again ? "no" : "win";
        internal static void Result(Outcome outcome) => Sfx.Play(ResultSound(outcome));

        internal static void Play(GameEvent e)
        {
            if (Of(e) is not { } sound) return;
            string cue = Cue(e);
            if (BackRoom.Calls(e)) { sound = "ring"; BackRoom.Ring(e.G); } // haber telefondan gelir, ardından olayın kendi sesi (#977)
            bool extra = cue != null && cue != sound;
            Sfx.Duck(extra ? 2.2f : 1.5f);
            Sfx.Play(sound);
            if (extra) Sfx.After(cue, 1.15f);
        }
    }
}
