using System;
using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Kasa sırasının hesabı (#850). Parası kalan müşteri çıkarken ilk boşalan gişeyi bekler; çabuk ödenen sevinir, uzun bekleyen sevinmez.
    /// Keyif hiç düşmez: kasiyer almak kasiyersizden kötü olmasın (#1129). Gişelerin kasiyeri yoksa sıra da yoktur. Salondaki görüntüsü CashLine'dadır.
    public class PayLine
    {
        /// Öneri: bir ödemenin süresi ve yetenek puanının kısalttığı, sevinci azaltmayan bekleyiş, vazgeçme süresi (saniye).
        public const float Pay = 3.2f, PerSkill = .3f, Calm = 3, Patience = CashLine.Patience;
        /// Öneri: beklemeden ödenen müşterinin kazandığı keyif.
        public const float Quick = 3;
        /// Sevincinin bu kadarını sırada kaybeden, öbür türlü memnun olsa da kapıda söylenir.
        public const float Annoying = .5f;
        public const string Why = "Long line at the cash desk";

        readonly float[] free, takes;

        /// skills: gişe başındaki kasiyerlerin yeteneği.
        public PayLine(IReadOnlyList<int> skills)
        {
            free = new float[skills.Count];
            takes = new float[skills.Count];
            for (int i = 0; i < takes.Length; i++) takes[i] = Pay - PerSkill * skills[i];
        }

        /// Sıraya giren müşteri.
        public int Joined { get; private set; }

        /// Ödeme yapan bir gişe var mı?
        public bool Open => free.Length > 0;
        /// waited: Join'in söylediği pay.
        public float Mood(float waited) => Open ? Quick * (1 - waited) : 0;

        /// now anında sıraya giren müşterinin sevincinden sıranın aldığı pay: 0 beklemedi, 1 çok bekledi.
        public float Join(float now)
        {
            if (free.Length == 0) return 0;
            int next = 0;
            for (int i = 1; i < free.Length; i++) if (free[i] < free[next]) next = i;

            Joined++;
            float start = Math.Max(now, free[next]), wait = start - now;
            if (wait < Patience) free[next] = start + takes[next]; // çok uzun sıraya girmez, söylenerek çıkar
            return Math.Clamp((wait - Calm) / (Patience - Calm), 0, 1);
        }
    }
}
