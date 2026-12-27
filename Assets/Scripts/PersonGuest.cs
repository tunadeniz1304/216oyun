using System.Reflection;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Müşterinin küçük hareketleri (görev E, yalnız House Edge ve hazır çizilmiş kişiler): masada, slota, barda, ayakta ve kuyrukta.
    /// Kısa hareketler zaman çizelgesiyle gelir; kişi başına sıra ve aralık değişir. Yalnız görüntüdür.
    public partial class PersonBody
    {
        // ---------- sabit adlar ----------
        public const string LifeCardCheck = "card_check", LifeChips = "chips", LifeTableTap = "table_tap", LifeChinRest = "chin_rest", LifeCrossArms = "cross_arms", LifeLeanBack = "lean_back", LifeTalk = "talk";
        public const string LifeKneeTap = "knee_tap", LifeLeanScreen = "lean_screen", LifePray = "pray", LifeAnnoyedLook = "annoyed_look", LifePullBack = "pull_back";
        public const string LifeGlassTurn = "glass_turn", LifeArmCounter = "arm_counter", LifeCrossLegs = "cross_legs", LifeArmRest = "arm_rest", LifePhoneLook = "phone_look";
        public const string LifeWatchCheck = "watch_check", LifePoint = "point", LifePhoto = "photo", LifeHeadScratch = "head_scratch";
        public const string LifeRubHands = "rub_hands", LifeShiftFeet = "shift_feet", LifeRubArms = "rub_arms", LifeStompFeet = "stomp_feet";

        const int GL_CardCheck = 1, GL_Chips = 2, GL_TableTap = 3, GL_ChinRest = 4, GL_LeanBack = 5, GL_CrossArms = 6, GL_Talk = 7;
        const int GL_KneeTap = 8, GL_LeanScreen = 9, GL_Pray = 10, GL_AnnoyedLook = 11, GL_PullBack = 12;
        const int GL_GlassTurn = 13, GL_ArmCounter = 14, GL_CrossLegs = 15, GL_ArmRest = 16, GL_PhoneLook = 17;
        const int GL_WatchCheck = 18, GL_Point = 19, GL_Photo = 20, GL_HeadScratch = 21;
        const int GL_RubHands = 22, GL_ShiftFeet = 23, GL_RubArms = 24, GL_StompFeet = 25;

        static readonly string[] GuestLifeNames =
        {
            null, LifeCardCheck, LifeChips, LifeTableTap, LifeChinRest, LifeLeanBack, LifeCrossArms, LifeTalk,
            LifeKneeTap, LifeLeanScreen, LifePray, LifeAnnoyedLook, LifePullBack,
            LifeGlassTurn, LifeArmCounter, LifeCrossLegs, LifeArmRest, LifePhoneLook,
            LifeWatchCheck, LifePoint, LifePhoto, LifeHeadScratch, LifeRubHands, LifeShiftFeet, LifeRubArms, LifeStompFeet
        };

        static readonly int[] GL_Table = { GL_Chips, GL_TableTap, GL_ChinRest, GL_CrossArms, GL_LeanBack };
        static readonly int[] GL_CardTable = { GL_CardCheck, GL_Chips, GL_TableTap, GL_ChinRest, GL_CrossArms, GL_LeanBack };
        static readonly int[] GL_Slot = { GL_KneeTap, GL_LeanScreen, GL_Pray, GL_AnnoyedLook, GL_PullBack };
        static readonly int[] GL_Bar = { GL_GlassTurn, GL_ArmCounter, GL_Talk, GL_PhoneLook };
        static readonly int[] GL_Lounge = { GL_Talk, GL_CrossLegs, GL_PhoneLook, GL_ArmRest };
        static readonly int[] GL_Stand = { GL_PhoneLook, GL_WatchCheck, GL_CrossArms, GL_Point, GL_HeadScratch };
        static readonly int[] GL_Tourist = { GL_PhoneLook, GL_WatchCheck, GL_CrossArms, GL_Point, GL_HeadScratch, GL_Photo };
        static readonly int[] GL_Queue = { GL_RubHands, GL_ShiftFeet, GL_RubArms, GL_StompFeet };

        // ---------- durum ----------
        int glMove, glKind, glBagKind, glBagPos, glBagLen, glLastMove;
        float glStart, glDur, glCancelAt, glNextStart, glLastT, glTalkYaw;
        bool glReady, glStarted, glCancel, glTourist, glAgentChecked;
        float glSide;
        uint glRng, glPeekHash;
        readonly int[] glBag = new int[8];
        Agent glAgent; Tycoon.HandReach glReach;
        PlacedItem glCardItem; int glCardSeat = -1; Transform glCard0, glCard1;
        Vector3 glCard0At, glCard1At; bool glCardAtReady;
        bool glWasHand, glWantPeek, glPeekDone, glHandPeek;
        int glHandSeq, glPeekMiss; float glPeekDelay, glLandedAt;
        PersonBody glTalkTo, glAttnFrom; float glAttnStart, glAttnUntil;
        Transform glChips, glPhone;
        float glFaceFront, glPress; bool glFaceReady, glPhoneOn;

        // Aynı anda iki kişi aynı hareketi yapmasın: sabit boyutlu kayıt, her karede nesne üretmez.
        static readonly PersonBody[] GLBusy = new PersonBody[64];
        static readonly int[] GLBusyMove = new int[64];
        static readonly int[] GLBusyKey = new int[64];
        static readonly float[] GLBusyReal = new float[64];
        static readonly int[] GLBusySerial = new int[64]; static int GLSerialCounter;
        static FieldInfo glTableAgent, glTableKind, glTableTopWorld; static bool glTableChecked;
        bool glTableTopRead; float glTableTopWorldCached;

        /// Bar tezgâhının üstü (dünya yüksekliği, Agent.SetUseAct doldurur) ve masa üstü (dünya yüksekliği; boşsa .66).
        public float barTop, tableTop;

        static void GlFindFields()
        {
            if (glTableChecked) return; glTableChecked = true;
            const BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            glTableKind = typeof(PersonBody).GetField("tableKind", f);
            glTableAgent = typeof(Agent).GetField("tableType", f);
            glTableTopWorld = typeof(PersonBody).GetField("tableTopWorld", f);
        }

        string glTableTypeSet;
        /// Masanın türü: "blackjack", "poker", "rulet", "hilo", "barbut"... Boşsa genel masa hareketleri. D görevi ya da PlacedItem doldurur.
        public string tableType
        {
            get
            {
                if (!string.IsNullOrEmpty(glTableTypeSet)) return glTableTypeSet;
                if (!glAgent && !glAgentChecked) { glAgent = GetComponent<Agent>(); glAgentChecked = true; }
                if (glAgent && glAgent.seat != null && glAgent.seat.item && glAgent.seat.item.data != null && !string.IsNullOrEmpty(glAgent.seat.item.data.type))
                    return glAgent.seat.item.data.type;
                GlFindFields();
                if (glTableKind != null && glTableKind.GetValue(this) is string k && k.Length > 0) return k;
                if (glTableAgent != null && glAgent && glTableAgent.GetValue(glAgent) is string b && b.Length > 0) return b;
                return null;
            }
            set => glTableTypeSet = value;
        }
        /// Masa üstünün dünya yüksekliği: doğrudan verilmişse ya da PlacedItem (D görevi) söylediyse.
        float GlTableWorld()
        {
            if (tableTop > 0f) return tableTop;
            if (!glAgent && !glAgentChecked) { glAgent = GetComponent<Agent>(); glAgentChecked = true; }
            if (glAgent && glAgent.seat != null && glAgent.seat.item && glAgent.seat.item.data != null)
            {
                float ts = glAgent.seat.item.data.scale > 0f ? glAgent.seat.item.data.scale : 1f;
                return glAgent.seat.item.transform.position.y + .66f * ts;
            }
            if (!glTableTopRead)
            {
                glTableTopRead = true; GlFindFields();
                if (glTableTopWorld != null && glTableTopWorld.GetValue(this) is float w) glTableTopWorldCached = w;
            }
            return glTableTopWorldCached;
        }
        float GlTableTopLocal()
        {
            float sc = Max(.001f, transform.lossyScale.y), w = GlTableWorld();
            return w > 0f ? (w - transform.position.y) / sc : .66f;
        }
        float GlTableEdge()
        {
            float sc = Max(.001f, transform.lossyScale.y), w = GlTableWorld();
            if (glAgent && glAgent.seat != null && glAgent.seat.item && glAgent.seat.item.data != null)
            {
                float ts = glAgent.seat.item.data.scale > 0f ? glAgent.seat.item.data.scale : 1f;
                return .2f * ts / sc;
            }
            return w > 0f ? .2f * (w / .66f) / sc : .2f;
        }
        float GlBarTopLocal()
        {
            float sc = Max(.001f, transform.lossyScale.y);
            return barTop > 0f ? barTop / sc : Shapes.BarTop;
        }
        float GlBarEdge()
        {
            float sc = Max(.001f, transform.lossyScale.y), w = barTop > 0f ? barTop : Shapes.BarTop * sc;
            return .25f * (w / Shapes.BarTop) / sc;
        }

        /// O an yapılan küçük hareketin sabit adı, boşta null.
        public string LifeNow => glMove != 0 && !glCancel && gesture == Gesture.None && !HasGlass ? GuestLifeNames[glMove] : null;
        /// Küçük hareket sürerken gösterilen eşyalar (galeri ve testler).
        public bool ChipsShown => glChips && glChips.gameObject.activeSelf;
        public bool GuestPhoneShown => glPhone && glPhone.gameObject.activeSelf;

        void GlEnsure()
        {
            if (glReady) return; glReady = true;
            string fig = look.figure ?? "";
            glRng = (GaitHashOf(fig + "~guestlife") ^ (uint)(seed * 977f)) | 1u;
            glPeekHash = GaitHashOf(fig + "~peek") ^ (uint)(seed * 131f);
            glTourist = fig.StartsWith("tourist_");
            glSide = (GaitHashOf(fig + "~side") & 1u) == 0 ? 1f : -1f;
            glLastMove = 0; glBagKind = 0;

            var (m, s) = PersonMesh.Get("guest chips", ChipsModel);
            glChips = Mats.Spawn("Chips", m, s, elR).transform;
            glChips.localPosition = new Vector3(0f, -.185f, .035f); glChips.localRotation = Quaternion.Euler(0f, 0f, -12f);
            glChips.gameObject.SetActive(false);

            (m, s) = PersonMesh.Get("phone", Phone);
            glPhone = Mats.Spawn("Phone", m, s, torso).transform; // yeri ve dönüşü poz uygulandıktan sonra avuçtan hesaplanır
            glPhone.gameObject.SetActive(false);
        }

        static void ChipsModel(MeshKit k)
        {
            // Üç fiş parmak arasında: hafif kaymış küçük yığın
            k.Cylinder(new Vector3(0f, 0f, 0f), .02f, .007f, Pal.Red, 12, .0015f);
            k.Cylinder(new Vector3(.003f, .008f, -.002f), .02f, .007f, Pal.Blue, 12, .0015f);
            k.Cylinder(new Vector3(-.002f, .016f, .003f), .02f, .007f, Pal.Red, 12, .0015f);
            k.Cylinder(new Vector3(-.002f, .022f, .003f), .009f, .001f, Pal.White, 10, .0005f);
        }

        void GlRestart(float now)
        {
            glRng = (GaitHashOf((look.figure ?? "") + "~guestlife") ^ (uint)(seed * 977f)) | 1u;
            glMove = 0; glCancel = false; glBagKind = 0; glBagPos = 0; glLastMove = 0;
            glNextStart = now + 1.5f + Next01(ref glRng) * 9f; // ilk hareket 1.5-10.5 sn sonra
            glTalkTo = null;
            glHandPeek = false; glWasHand = false; glWantPeek = false; glPeekDone = false; glHandSeq = 0; glPeekMiss = 0;
        }

        float GlRest() => 5f + Next01(ref glRng) * 9f; // iki hareket arası 5-14 sn

        bool GlReachOn()
        {
            if (!glReach) glReach = GetComponent<Tycoon.HandReach>();
            return glReach && glReach.enabled;
        }

        bool GlInQueue()
        {
            if (!glAgent && !glAgentChecked) { glAgent = GetComponent<Agent>(); glAgentChecked = true; }
            if (glAgent && glAgent.waitAt != null) return true;
            if (name == "InLine") return true; // FrontQueue kişileri (FrontQueue.cs)
            var w = World.I;
            return w && w.data != null && w.data.room.w > 0f && transform.position.x < -w.data.room.w * .5f - .05f;
        }

        int GlKind()
        {
            switch (act)
            {
                case Act.PlayTable:
                    if (!seated) return 0;
                    {
                        string type = tableType;
                        return type == "poker" || type == "blackjack" ? 2 : 1;
                    }
                case Act.PlaySlot: return 3;
                case Act.Drink: return 4;
                case Act.Sit: return 5;
                case Act.Idle: case Act.Look:
                    if (seated) return 0;
                    if (GlInQueue()) return 7;
                    return glTourist ? 8 : 6;
            }
            return 0;
        }

        bool GlAllowed(int id, int kind)
        {
            switch (id)
            {
                case GL_CardCheck: return kind == 2;
                case GL_Chips: case GL_TableTap: case GL_ChinRest: case GL_CrossArms: case GL_LeanBack: return kind is 1 or 2;
                case GL_Talk: return kind is 1 or 2 or 4 or 5;
                case GL_KneeTap: case GL_LeanScreen: case GL_Pray: case GL_AnnoyedLook: case GL_PullBack: return kind == 3;
                case GL_GlassTurn: case GL_ArmCounter: return kind == 4;
                case GL_CrossLegs: case GL_ArmRest: return kind == 5;
                case GL_PhoneLook: return kind is 4 or 5 or 6 or 8;
                case GL_WatchCheck: case GL_Point: case GL_HeadScratch: return kind is 6 or 8;
                case GL_Photo: return kind == 8;
                case GL_RubHands: case GL_ShiftFeet: case GL_RubArms: case GL_StompFeet: return kind == 7;
            }
            return kind == 6 || kind == 8;
        }

        void GlFillBag(int kind)
        {
            int n = 0;
            switch (kind)
            {
                case 1: for (int i = 0; i < GL_Table.Length; i++) glBag[n++] = GL_Table[i]; break;
                case 2: for (int i = 0; i < GL_CardTable.Length; i++) glBag[n++] = GL_CardTable[i]; break;
                case 3: for (int i = 0; i < GL_Slot.Length; i++) glBag[n++] = GL_Slot[i]; break;
                case 4: for (int i = 0; i < GL_Bar.Length; i++) glBag[n++] = GL_Bar[i]; break;
                case 5: for (int i = 0; i < GL_Lounge.Length; i++) glBag[n++] = GL_Lounge[i]; break;
                case 6: for (int i = 0; i < GL_Stand.Length; i++) glBag[n++] = GL_Stand[i]; break;
                case 7: for (int i = 0; i < GL_Queue.Length; i++) glBag[n++] = GL_Queue[i]; break;
                case 8: for (int i = 0; i < GL_Tourist.Length; i++) glBag[n++] = GL_Tourist[i]; break;
            }
            for (int i = n - 1; i > 0; i--)
            {
                int j = (int)(Next01(ref glRng) * (i + 1));
                if (j > i) j = i; if (j < 0) j = 0;
                int t = glBag[i]; glBag[i] = glBag[j]; glBag[j] = t;
            }
            if (n > 1 && glBag[0] == glLastMove) { int t = glBag[0]; glBag[0] = glBag[1]; glBag[1] = t; }
            glBagKind = kind; glBagPos = 0; glBagLen = n;
        }

        int GlNextId(int kind)
        {
            if (glBagKind != kind) GlFillBag(kind);
            bool liveCards = glCardItem && glCardItem.Bets != null && (glCardItem.Bets.Deal != null || glCardItem.Bets.Poker != null);
            for (int pass = 0; pass < 2; pass++)
                for (int tries = 0; tries < glBagLen; tries++)
                {
                    if (glBagPos >= glBagLen) GlFillBag(kind);
                    int id = glBag[glBagPos++];
                    if (!GlAllowed(id, kind)) continue;
                    if (id == GL_CardCheck && liveCards) continue; // gerçek kart masasında yalnız kartlar dağıtılınca bakılır
                    if (pass == 0 && GlTaken(id)) continue;
                    return id;
                }
            return 0;
        }

        static float GlDurOf(int id) => id switch
        {
            GL_CardCheck => 2.8f, GL_Chips => 3.8f, GL_TableTap => 3.4f, GL_ChinRest => 4.0f, GL_CrossArms => 4.0f, GL_LeanBack => 3.8f, GL_Talk => 3.2f,
            GL_KneeTap => 2.4f, GL_LeanScreen => 2.8f, GL_Pray => 2.8f, GL_AnnoyedLook => 2.2f, GL_PullBack => 1.9f,
            GL_GlassTurn => 2.8f, GL_ArmCounter => 3.0f, GL_CrossLegs => 3.4f, GL_ArmRest => 2.8f, GL_PhoneLook => 3.2f,
            GL_WatchCheck => 2.2f, GL_Point => 2.4f, GL_Photo => 3.0f, GL_HeadScratch => 2.2f,
            GL_RubHands => 2.6f, GL_ShiftFeet => 2.5f, GL_RubArms => 2.6f, GL_StompFeet => 2.2f,
            _ => 2.5f
        };

        int GlSlot()
        {
            int free = -1; int frame = Time.frameCount;
            for (int i = 0; i < GLBusy.Length; i++)
            {
                if (ReferenceEquals(GLBusy[i], this)) return i;
                if (GLBusy[i] == null && free < 0) free = i;
                else if (free < 0 && GLBusyKey[i] != frame && GLBusyKey[i] != 0) free = i;
            }
            if (free >= 0) return free;
            return ((GetHashCode() & 0x7fffffff) % GLBusy.Length);
        }

        bool GlTaken(int id)
        {
            int frame = Time.frameCount; float now = Time.realtimeSinceStartup;
            for (int i = 0; i < GLBusy.Length; i++)
            {
                var b = GLBusy[i];
                if (b == null || ReferenceEquals(b, this)) continue;
                if (GLBusyKey[i] == frame && GLBusyMove[i] == id && !b.glCancel && now - GLBusyReal[i] < .25f && GLSerialCounter - GLBusySerial[i] < 64) return true;
            }
            return false;
        }

        void GlKeepBusy()
        {
            int slot = GlSlot();
            if (glMove != 0 && !glCancel)
            {
                GLBusy[slot] = this; GLBusyMove[slot] = glMove; GLBusyKey[slot] = Time.frameCount; GLBusyReal[slot] = Time.realtimeSinceStartup; GLBusySerial[slot] = GLSerialCounter;
            }
            else { GLBusyMove[slot] = 0; GLBusyKey[slot] = 0; GLBusySerial[slot] = 0; }
        }

        void GlClearBusy()
        {
            int slot = GlSlot();
            GLBusyMove[slot] = 0; GLBusyKey[slot] = 0; GLBusySerial[slot] = 0;
        }

        void GlCancel(float now)
        {
            glCancel = true; glCancelAt = now;
            if (glTalkTo && glTalkTo.glAttnFrom == this) glTalkTo.glAttnFrom = null;
            glTalkTo = null;
            GlClearBusy();
        }

        void GlEnd(float endAt)
        {
            glMove = 0; glCancel = false; glHandPeek = false; glNextStart = endAt + GlRest();
            if (glTalkTo && glTalkTo.glAttnFrom == this) glTalkTo.glAttnFrom = null;
            glTalkTo = null;
        }

        /// Oturan müşterinin kart masası, sandalye numarası ve kendi iki kartını bir kez önbelleğe alır.
        void GlSyncCardSeat()
        {
            if (!glAgent && !glAgentChecked) { glAgent = GetComponent<Agent>(); glAgentChecked = true; }
            var seat = act == Act.PlayTable && seated && glAgent ? glAgent.seat : null;
            var item = seat?.item;
            bool same = item == glCardItem && (item == null || (glCardSeat >= 0 && glCardSeat < item.seats.Count && item.seats[glCardSeat] == seat));
            if (same) return;
            glCardItem = item; glCardSeat = -1; glCard0 = glCard1 = null; glCardAtReady = false;
            glWasHand = false; glWantPeek = false; glPeekDone = false;
            if (!item || item.Bets == null || (item.Bets.Deal == null && item.Bets.Poker == null)) return;
            for (int i = 0; i < item.seats.Count; i++) if (item.seats[i] == seat) { glCardSeat = i; break; }
            if (glCardSeat < 0 || glCardSeat >= item.Bets.Count) return;
            var model = item.transform.Find("Model");
            if (!model) return;
            string n0 = Tycoon.TableBets.Cards(glCardSeat, 0), n1 = Tycoon.TableBets.Cards(glCardSeat, 1);
            glCard0 = model.Find(n0); glCard1 = model.Find(n1);
            if (item.built != null && item.built.partMeshes != null)
            {
                bool f0 = false, f1 = false;
                var list = item.built.partMeshes;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].kind == n0) { glCard0At = list[i].pos; f0 = true; }
                    else if (list[i].kind == n1) { glCard1At = list[i].pos; f1 = true; }
                }
                glCardAtReady = f0 && f1;
            }
        }

        /// Blackjack ve pokerde kartlar dağıtıldıktan sonra, el bitmeden önce kartına bakma zamanını açar.
        bool GlUpdateCardPeek(float now, float prevT, int kind, bool blocked)
        {
            GlSyncCardSeat();
            if (kind != 2 || !glCardItem || glCardSeat < 0 || glCardItem.Bets is not { } bets || glCardSeat >= bets.Count)
            {
                glWasHand = false; glWantPeek = false; glPeekDone = false;
                return false;
            }
            bool bj = bets.Deal != null, pk = bets.Poker != null;
            bool inHand = (bj || pk) && bets.HandPlaying && bets.InHand(glCardSeat);
            if (inHand && !glWasHand)
            {
                glHandSeq++; glPeekDone = false;
                uint h = (glPeekHash ^ ((uint)glHandSeq * 2654435761u)) | 1u;
                glWantPeek = glPeekMiss >= 2 || Next01(ref h) < .58f; // yaklaşık her iki elin birinde, en çok 2 el atlar
                glPeekMiss = glWantPeek ? 0 : glPeekMiss + 1;
                glPeekDelay = Next01(ref h) * .4f; glLandedAt = -1f; // herkes aynı karede başlamasın: pay, kartlar inip el fişi bırakınca işler
            }
            else if (!inHand && glWasHand)
            {
                glWantPeek = false; glPeekDone = false;
                if (glMove == GL_CardCheck && glHandPeek && !glCancel) GlCancel(Min(prevT, now));
            }
            glWasHand = inHand;
            if (!inHand || !glWantPeek || glPeekDone) return false;

            bool landed = glCard0 && glCard1 && glCard0.gameObject.activeSelf && glCard1.gameObject.activeSelf
                && (!glCardAtReady || ((glCard0.localPosition - glCard0At).sqrMagnitude < .0004f && (glCard1.localPosition - glCard1At).sqrMagnitude < .0004f));
            float ht = bets.HandTime;
            if (landed && !blocked && glLandedAt < 0f) glLandedAt = ht;
            float endAt = pk ? Tycoon.TablePoker.Seconds - .18f : Tycoon.TableCards.Seconds - .06f;
            if (landed && ht >= glLandedAt + glPeekDelay && ht < endAt - .42f)
            {
                if (glMove != 0 && glMove != GL_CardCheck && !glCancel) GlCancel(Min(prevT, now));
                if (glMove == 0 && !blocked)
                {
                    glMove = GL_CardCheck; glKind = kind; glStart = now;
                    glDur = Clamp(endAt - ht, .55f, 1.05f);
                    glCancel = false; glLastMove = GL_CardCheck; glHandPeek = true; glPeekDone = true;
                }
            }
            return true;
        }

        PersonBody FindGuestNeighbor()
        {
            if (!glAgent && !glAgentChecked) { glAgent = GetComponent<Agent>(); glAgentChecked = true; }
            var seat = glAgent ? glAgent.seat : null; if (seat == null) return null;
            var seats = seat.item.seats; if (seats == null) return null;
            Vector3 me = seat.Pos; float best = 1.8f * 1.8f; PersonBody found = null;
            for (int i = 0; i < seats.Count; i++)
            {
                var o = seats[i]; if (o == null || o == seat || o.user == null) continue;
                var b = o.user.body; if (!b || ReferenceEquals(b, this) || b.figure == null || b.look.role.IsStaff()) continue;
                float d = (o.Pos - me).sqrMagnitude;
                if (d > .0001f && d < best) { best = d; found = b; }
            }
            return found;
        }

        void GlStart(float now, int kind)
        {
            int id = GlNextId(kind);
            if (id == 0) { glNextStart = now + .5f; return; }
            glMove = id; glKind = kind; glStart = now; glDur = GlDurOf(id); glCancel = false; glLastMove = id;
            if (id == GL_Talk)
            {
                glTalkTo = FindGuestNeighbor();
                if (glTalkTo)
                {
                    Vector3 loc = transform.InverseTransformPoint(glTalkTo.transform.position);
                    float yaw = Atan2(loc.x, loc.z) * Rad2Deg;
                    if (Abs(yaw) > 120f) yaw = Sign(yaw) * 55f;
                    glTalkYaw = Clamp(yaw, -60f, 60f);
                    glTalkTo.glAttnFrom = this; glTalkTo.glAttnStart = glTalkTo.t; glTalkTo.glAttnUntil = glTalkTo.t + glDur;
                }
                else glTalkYaw = glSide * 55f;
            }
        }

        /// Vücudun kendi ölçüsündeki noktayı torso yereline çevirir (gövde eğilmesini hesaba katar).
        Vector3 GlTorsoToBody(in Pose p, Vector3 t)
            => new Vector3(0, HipHeight + p.y + FigureLift(p), p.z) + Quaternion.Euler(p.hips) * Quaternion.Euler(p.torso) * t;

        /// Yüzün ön yüzeyi (ağız/çene hizası), figürün kendi köşelerinden bir kez ölçülür.
        float GlFaceFrontNow()
        {
            if (!glFaceReady)
            {
                glFaceReady = true; float most = 0f;
                if (figure != null)
                {
                    float hy = head.localPosition.y;
                    for (int i = 0; i < 5; i++) { float f = figure.Front(0f, hy + .03f + i * .02f); if (f > most) most = f; }
                }
                glFaceFront = most > .02f ? most : .18f;
            }
            return glFaceFront;
        }

        /// Bar müşterisinin sağ eli: bardak tezgâhta kenardan .15 içeride durur, içerken ağza kalkar.
        /// Bardağı tutan kol, küçük hareketler ya da gövde eğilmesi yüzünden tezgâhın içine kaymasın.
        void GlBarSip(ref Pose o, float cyc)
        {
            float g = Bump(Repeat(cyc, 7), 0f, .7f, 1.7f, 2.3f), top = GlBarTopLocal(), edge = GlBarEdge();
            Vector3 rest = new(.10f, top + .07f, edge + .13f), at = rest;
            if (g > 0f)
            {
                Quaternion tr = Quaternion.Euler(o.hips) * Quaternion.Euler(o.torso), hr = tr * Quaternion.Euler(o.head);
                Vector3 hip = new(0f, HipHeight + o.y + FigureLift(o), o.z);
                Vector3 mouth = hip + tr * head.localPosition + hr * new Vector3(0f, .109f, .174f);
                Quaternion gr = Quaternion.Euler(-38f * g, 0f, 0f);
                Vector3 drink = mouth - gr * new Vector3(0f, .055f, 0f) - new Vector3(0f, 0f, .03f) + gr * new Vector3(0f, .035f, 0f);
                at = Vector3.Lerp(rest, drink, g);
                at.z = Lerp(rest.z, drink.z, Clamp01((g - .45f) / .55f)); // önce tezgâhta dik kalkar, sonra ağza çekilir
            }
            GlAim(ref o, true, at, 1f);
        }

        /// Poz uygulandıktan sonra (PlaceHands) telefonu tutan avucun gerçek dünya yerinden yerleştirir.
        void GlPlaceGuestPhone()
        {
            if (!glPhone || !glPhoneOn) return;
            if (glMove == GL_PhoneLook)
            {
                Transform holder = glKind == 4 ? elL : elR;
                Vector3 palm = holder.TransformPoint(Palm);
                Vector3 face = head.TransformPoint(new Vector3(0f, .109f, .174f));
                Vector3 h = face - palm; h -= Vector3.up * Vector3.Dot(h, Vector3.up);
                if (h.sqrMagnitude < 1e-6f) h = -transform.forward;
                Vector3 hf = h.normalized;
                float th = 50f * Deg2Rad, s = Sin(th), c = Cos(th);
                Vector3 Y = Vector3.up * s - hf * c, Z = hf * s + Vector3.up * c; // uzun kenar yukarı, ekran yüze dönük
                glPhone.position = palm + Y * .025f + Z * .026f; // alt yarı avuçta, telefon avucun içinden geçmez
                glPhone.rotation = Quaternion.LookRotation(Z, Y);
            }
            else if (glMove == GL_Photo)
            {
                Vector3 pr = elR.TransformPoint(Palm), pl = elL.TransformPoint(Palm), mid = (pr + pl) * .5f;
                Vector3 yAxis = pr - pl; yAxis -= Vector3.up * Vector3.Dot(yAxis, Vector3.up);
                if (yAxis.sqrMagnitude < 1e-6f) yAxis = transform.right; yAxis.Normalize();
                Vector3 face = head.TransformPoint(new Vector3(0f, .109f, .174f));
                Vector3 zAxis = face - mid; zAxis -= Vector3.up * Vector3.Dot(zAxis, Vector3.up);
                if (zAxis.sqrMagnitude < 1e-6f) zAxis = -transform.forward; zAxis.Normalize();
                glPhone.position = mid + zAxis * .020f; // iki avucun ortası, düzlem düşey, ekran yüze döner
                glPhone.rotation = Quaternion.LookRotation(zAxis, yAxis);
            }
        }

        void GlProps()
        {
            bool chips = glMove == GL_Chips && !glCancel, phone = glPhoneOn;
            if (glChips)
            {
                if (glChips.gameObject.activeSelf != chips) glChips.gameObject.SetActive(chips);
                if (chips) glChips.localPosition = new Vector3(0f, -.185f + Sin(t * 11f) * .006f, .035f);
            }
            if (glPhone && glPhone.gameObject.activeSelf != phone) glPhone.gameObject.SetActive(phone);
        }

        void GlHideProps()
        {
            if (glChips && glChips.gameObject.activeSelf) glChips.gameObject.SetActive(false);
            if (glPhone && glPhone.gameObject.activeSelf) glPhone.gameObject.SetActive(false);
        }

        void GlAttention(ref Pose o, bool blocked)
        {
            if (!(glAttnFrom && t < glAttnUntil) || blocked) return;
            float dur = glAttnUntil - glAttnStart; if (dur <= .01f) return;
            float k = Bump(t - glAttnStart, 0f, .3f, dur - .35f, dur);
            if (k <= 0f) return;
            Vector3 loc = transform.InverseTransformPoint(glAttnFrom.transform.position);
            float yaw = Clamp(Atan2(loc.x, loc.z) * Rad2Deg, -58f, 58f);
            o.head.y = Lerp(o.head.y, yaw, k * .92f);
            o.head.x += 3f * k;
            o.torso = new Vector3(o.torso.x, Lerp(o.torso.y, yaw * .16f, k), o.torso.z);
        }

        partial void GuestLife(ref Pose o, float cyc)
        {
            if (figure == null || !GameMode.HouseEdge || look.role.IsStaff()) return;
            GLSerialCounter++;
            GlEnsure();
            if (!glStarted) { glStarted = true; glLastT = t; GlRestart(t); }
            else if (t < glLastT - .0005f) { glLastT = t; GlRestart(t); }
            else if (t - glLastT > 5f) { glLastT = t; GlRestart(t); }
            float prevT = glLastT; glLastT = t;

            bool blocked = dancing || teaShare > 0 || gesture != Gesture.None || HasGlass || GlReachOn();
            int kind = GlKind();
            if (kind is 1 or 2) o.y += .02f; // masa başında gövde hafif yüksek: dirsekler kenardan geçmesin
            if (glMove != 0)
            {
                if (glCancel)
                {
                    if (t - glCancelAt >= .2f) GlEnd(glCancelAt + .2f);
                }
                else if (blocked || !GlAllowed(glMove, kind))
                {
                    GlCancel(Min(prevT, t));
                }
                else if (t - glStart >= glDur)
                {
                    GlEnd(glStart + glDur);
                }
            }
            bool holdForPeek = GlUpdateCardPeek(t, prevT, kind, blocked);
            if (glMove == 0 && kind != 0 && !blocked && !holdForPeek && t >= glNextStart) GlStart(t, kind);

            if (kind is 1 or 2 && gesture == Gesture.None) GlTableRest(ref o);
            if (glMove != 0)
            {
                int mk = glCancel ? glKind : kind;
                float local = glCancel ? glCancelAt - glStart : Min(t - glStart, glDur);
                float fade = glCancel ? Clamp01(1f - (t - glCancelAt) / .2f) : 1f;
                float env = glMove == GL_CardCheck && glHandPeek
                    ? Bump(local, 0f, Min(.18f, glDur * .24f), Max(glDur * .26f, glDur - Min(.22f, glDur * .24f)), glDur)
                    : Bump(local, 0f, .28f, glDur - .32f, glDur);
                float k = env * fade;
                glPhoneOn = !glCancel && (glMove == GL_PhoneLook && k >= .85f || glMove == GL_Photo && k >= .97f); // el yerine varınca, fotoğrafta iki el birleşince görünür
                if (k > .0005f)
                {
                    var p = o;
                    GlPose(ref p, glMove, mk, local, glDur);
                    o = Mix(o, p, k);
                }
                if (!glCancel && (k > .0005f || glMove == GL_CardCheck)) GlHands(glMove, kind);
                GlProps();
                GlKeepBusy();
            }
            else { glPhoneOn = false; GlHideProps(); GlClearBusy(); }
            GlAttention(ref o, blocked);
            if (kind == 4 && (glMove == 0 || glMove == GL_Talk) && !blocked && gesture == Gesture.None && !HasGlass) GlBarSip(ref o, cyc);
        }

        static Vector3 GlHandPoint(Vector3 elLocal, float x, float y, float b)
            => Quaternion.Euler(x, y, 0f) * (elLocal + Quaternion.Euler(b, 0f, 0f) * Palm);

        /// Çizilmiş kişinin kendi omuz/dirsek uzunluğuyla hedefe el götürür: Reach başlangıcından Newton düzeltmesi.
        void GlAim(ref Pose p, bool right, Vector3 at, float k)
        {
            Transform shT = right ? shR : shL, elT = right ? elR : elL;
            Vector3 shLocal = shT.localPosition, elLocal = elT.localPosition;
            Vector3 d = Quaternion.Inverse(Quaternion.Euler(p.hips) * Quaternion.Euler(p.torso)) * (at - new Vector3(0, HipHeight + p.y + FigureLift(p), p.z)) - shLocal;
            float far = d.magnitude; if (far < .0001f) return;
            float maxR = Max(.03f, elLocal.magnitude + Palm.magnitude - .003f), minR = Max(.02f, Abs(elLocal.magnitude - Palm.magnitude) + .02f);
            if (far > maxR) { d *= maxR / far; far = maxR; }
            else if (far < minR) { d *= minR / far; far = minR; }
            float r = Clamp(far, .06f, UpperArm + ToHand - .004f);
            float bend = PI - Acos(Clamp((UpperArm * UpperArm + ToHand * ToHand - r * r) / (2 * UpperArm * ToHand), -1, 1));
            float ahead = Atan2(ToHand * Sin(bend), UpperArm + ToHand * Cos(bend)), up = Acos(Clamp(-d.y / far, -1, 1));
            float qx = (ahead - up) * Rad2Deg, qy = Atan2(d.x, d.z) * Rad2Deg, qb = -bend * Rad2Deg;
            for (int i = 0; i < 5; i++)
            {
                Vector3 h0 = GlHandPoint(elLocal, qx, qy, qb), e = h0 - d;
                if (e.sqrMagnitude < 1e-8f) break;
                Vector3 c0 = (GlHandPoint(elLocal, qx + .5f, qy, qb) - h0) / .5f;
                Vector3 c1 = (GlHandPoint(elLocal, qx, qy + .5f, qb) - h0) / .5f;
                Vector3 c2 = (GlHandPoint(elLocal, qx, qy, qb + .5f) - h0) / .5f;
                Vector3 rhs = -e;
                float det = Vector3.Dot(c0, Vector3.Cross(c1, c2));
                if (Abs(det) < 1e-6f) break;
                Vector3 dq = new(Vector3.Dot(rhs, Vector3.Cross(c1, c2)) / det, Vector3.Dot(c0, Vector3.Cross(rhs, c2)) / det, Vector3.Dot(c0, Vector3.Cross(c1, rhs)) / det);
                qx = Clamp(qx + Clamp(dq.x, -60f, 60f), -175f, 30f);
                qy = Clamp(qy + Clamp(dq.y, -60f, 60f), -115f, 115f);
                qb = Clamp(qb + Clamp(dq.z, -60f, 60f), -175f, -3f);
            }
            Vector3 sh = new(qx, qy, 0f), el = new(qb, 0f, 0f);
            if (k < 1f)
            {
                if (right) { p.shR = Vector3.Lerp(p.shR, sh, k); p.elR = Vector3.Lerp(p.elR, el, k); }
                else { p.shL = Vector3.Lerp(p.shL, sh, k); p.elL = Vector3.Lerp(p.elL, el, k); }
            }
            else if (right) { p.shR = sh; p.elR = el; }
            else { p.shL = sh; p.elL = el; }
        }

        /// Masada boşta duran iki el de masa kenarının üstünde, ön kollar kenardan yukarıda.
        void GlTableRest(ref Pose o)
        {
            float top = GlTableTopLocal(), edge = GlTableEdge();
            Vector3 at = new(.10f, top + .07f, edge + .20f);
            GlAim(ref o, false, new Vector3(-at.x, at.y, at.z), 1f);
            GlAim(ref o, true, at, 1f);
        }

        void GlHands(int id, int kind)
        {
            switch (id)
            {
                case GL_CardCheck:
                    if (glSide >= 0f) { askL = HandShape.Flat; askR = HandShape.Pinch; }
                    else { askL = HandShape.Pinch; askR = HandShape.Flat; }
                    break;
                case GL_Chips: askL = HandShape.Relaxed; askR = HandShape.Pinch; break;
                case GL_TableTap: askL = HandShape.Relaxed; askR = HandShape.Point; break;
                case GL_ChinRest: askL = HandShape.Relaxed; askR = HandShape.Relaxed; break;
                case GL_CrossArms: askL = kind is 1 or 2 ? HandShape.Flat : HandShape.Relaxed; askR = kind is 1 or 2 ? HandShape.Flat : HandShape.Relaxed; break;
                case GL_LeanBack: askL = HandShape.Flat; askR = HandShape.Flat; break;
                case GL_Talk: if (kind == 4) askL = HandShape.Flat; else askR = HandShape.Flat; break;
                case GL_KneeTap: askL = HandShape.Relaxed; askR = HandShape.Flat; break;
                case GL_LeanScreen: askL = HandShape.Flat; askR = HandShape.Relaxed; break;
                case GL_Pray: askL = HandShape.Relaxed; askR = HandShape.Relaxed; break;
                case GL_PullBack: askL = HandShape.Relaxed; askR = HandShape.Fist; break;
                case GL_GlassTurn: askL = HandShape.Relaxed; askR = HandShape.Pinch; break;
                case GL_ArmCounter: case GL_ArmRest: askL = HandShape.Relaxed; askR = HandShape.Relaxed; break;
                case GL_PhoneLook: if (kind == 4) { askL = HandShape.Pinch; askR = HandShape.Pinch; } else { askL = HandShape.Relaxed; askR = HandShape.Pinch; } break;
                case GL_Photo: askL = HandShape.Pinch; askR = glPress > .35f ? HandShape.Point : HandShape.Pinch; break;
                case GL_WatchCheck: askL = HandShape.Relaxed; askR = HandShape.Point; break;
                case GL_Point: askL = HandShape.Relaxed; askR = HandShape.Point; break;
                case GL_HeadScratch: askL = HandShape.Relaxed; askR = HandShape.Relaxed; break;
                case GL_RubHands: case GL_RubArms: askL = HandShape.Relaxed; askR = HandShape.Relaxed; break;
            }
        }

        /// Kartın oyuncuya yakın kenarını hedefler; uzaksa yalnız yatay mesafeyi kol boyuna kısar, yükseklik masa üstünde kalır.
        Vector3 GlCardPeekTarget(in Pose p, bool right, float tt, float te, float lift)
        {
            float sc = Max(.001f, transform.lossyScale.y);
            float y = tt + .052f / sc + lift;
            Vector3 at;
            if (glCard0 && glCard1)
            {
                Vector3 wMid = (glCard0.position + glCard1.position) * .5f;
                Vector3 loc = transform.InverseTransformPoint(wMid);
                at = new Vector3(loc.x + (right ? .025f : -.025f) / sc, y, Max(te + .10f, loc.z - .048f / sc));
            }
            else at = new Vector3(right ? .05f : -.05f, y, te + .18f);

            Transform shT = right ? shR : shL, elT = right ? elR : elL;
            Vector3 hip = new(0f, HipHeight + p.y + FigureLift(p), p.z);
            Vector3 sh = hip + Quaternion.Euler(p.hips) * Quaternion.Euler(p.torso) * shT.localPosition;
            float maxR = Max(.05f, elT.localPosition.magnitude + Palm.magnitude - .008f);
            float dy = at.y - sh.y, hMax2 = maxR * maxR - dy * dy;
            if (hMax2 > .0004f)
            {
                float dx = at.x - sh.x, dz = at.z - sh.z, h2 = dx * dx + dz * dz;
                if (h2 > hMax2) { float f = Sqrt(hMax2 / h2); at.x = sh.x + dx * f; at.z = sh.z + dz * f; }
            }
            return at;
        }

        void GlPose(ref Pose p, int id, int kind, float u, float dur)
        {
            float hy = HipHeight + p.y; // kalça eklemi gövdenin kendi ölçüsünde
            bool table = kind is 1 or 2;
            float tt = table ? GlTableTopLocal() : .66f, te = table ? GlTableEdge() : .2f;
            switch (id)
            {
                // ---------- masa ----------
                case GL_CardCheck:
                    {
                        bool right = glSide >= 0f;
                        float sc = Max(.001f, transform.lossyScale.y);
                        p.torso.x = 15f; p.head = new Vector3(26f, right ? 5f : -5f, 0f);
                        float envLift = Bump(u, Min(.25f, dur * .20f), Min(.7f, dur * .42f), Max(dur * .58f, dur - Min(.8f, dur * .30f)), Max(dur * .72f, dur - Min(.4f, dur * .14f)));
                        float lift = (.008f + .036f * envLift) / sc;
                        Vector3 peek = GlCardPeekTarget(p, right, tt, te, lift);
                        Vector3 rest = new(right ? -.14f : .14f, tt + .068f / sc, te + .16f);
                        GlAim(ref p, right, peek, 1f);
                        GlAim(ref p, !right, rest, 1f);
                    }
                    break;
                case GL_Chips:
                    {
                        float bob = .5f - .5f * Cos(u * 7f); // el inip kalkar: en az 8 cm
                        p.torso.x = 14f; p.head = new Vector3(14f + bob * 4f, 10f, 0f);
                        GlAim(ref p, false, new Vector3(-.15f, tt + .06f, te + .16f), 1f);
                        GlAim(ref p, true, new Vector3(.13f, tt + .05f + bob * .085f, te + .14f), 1f);
                    }
                    break;
                case GL_TableTap:
                    {
                        float beat = .5f + .5f * Sin(u * 9f);
                        p.torso.x = 15f; p.head = new Vector3(16f, -4f, 0f);
                        GlAim(ref p, false, new Vector3(-.15f, tt + .06f, te + .16f), 1f);
                        GlAim(ref p, true, new Vector3(.14f, tt + .05f + beat * .06f, te + .14f), 1f);
                        p.head.x += beat * 3f;
                    }
                    break;
                case GL_ChinRest:
                    {
                        p.y += .03f; p.torso.x = 18f; p.head = new Vector3(6f, -8f, 12f); // baş ele yatık
                        Vector3 chin = head.localPosition + Quaternion.Euler(p.head) * new Vector3(0f, .02f, .155f);
                        chin.y -= .024f; // avuç çenenin gerçekten altında
                        GlAim(ref p, false, GlTorsoToBody(p, chin), 1f);
                        GlAim(ref p, true, new Vector3(.15f, tt + .075f, te + .16f), 1f);
                    }
                    break;
                case GL_LeanBack:
                    {
                        p.torso.x = -13f; p.head = new Vector3(13f, 0f, 0f); // 13 derece geri, baş dik
                        // Önce eller kenarın üstünden geriye çekilir, kenar geride kalınca kucağa iner; dönüşte tersi.
                        Vector3 retL = new(-.12f, tt + .05f, te - .03f), retR = new(.12f, tt + .05f, te - .03f);
                        Vector3 lapL = new(-.11f, hy + .07f, .12f), lapR = new(.11f, hy + .07f, .12f);
                        float w = 0f;
                        if (!glCancel)
                        {
                            float down = SmoothStep(0f, 1f, Clamp01((u - .24f) / .36f)); // geri çekilme en çok .6 sn
                            float up = SmoothStep(0f, 1f, Clamp01((u - (dur - 1f)) / .6f));
                            w = down * (1f - up);
                        }
                        GlAim(ref p, false, Vector3.Lerp(retL, lapL, w), 1f);
                        GlAim(ref p, true, Vector3.Lerp(retR, lapR, w), 1f);
                    }
                    break;
                case GL_CrossArms:
                    if (table)
                    {
                        p.torso.x = 18f; p.head = new Vector3(3f, 0f, 0f); // gövde öne, ön kollar üst üste
                        GlAim(ref p, false, new Vector3(.11f, tt + .055f, te + .10f), 1f);
                        GlAim(ref p, true, new Vector3(-.11f, tt + .085f, te + .115f), 1f);
                    }
                    else
                    {
                        p.torso.x = 2f; p.head.x = 4f;
                        GlAim(ref p, false, new Vector3(.12f, hy + .30f, .20f), 1f);
                        GlAim(ref p, true, new Vector3(-.12f, hy + .30f, .20f), 1f);
                    }
                    break;
                case GL_Talk:
                    {
                        float beat = Sin(u * 5f);
                        p.torso = new Vector3(p.torso.x, glTalkYaw * .18f, 0f);
                        p.head = new Vector3(p.head.x + 4f, glTalkYaw, 0f);
                        if (table)
                        {
                            p.torso.x = 12f; p.head.x = 8f;
                            GlAim(ref p, false, new Vector3(-.15f, tt + .06f, te + .16f), 1f);
                            GlAim(ref p, true, new Vector3(.15f + beat * .03f, tt + .12f + .04f * Max(0f, beat), te + .13f), 1f);
                        }
                        else if (kind == 4)
                        {
                            p.head.x = 6f;
                            GlAim(ref p, false, new Vector3(-.15f - beat * .03f, hy + .28f + .04f * Max(0f, beat), .29f), 1f);
                        }
                        else
                        {
                            GlAim(ref p, false, new Vector3(-.14f, hy + .12f, .25f), 1f);
                            GlAim(ref p, true, new Vector3(.16f + beat * .03f, hy + .34f + .04f * Max(0f, beat), .28f), 1f);
                        }
                    }
                    break;

                // ---------- slot ----------
                case GL_KneeTap:
                    p.torso.x = 9f; p.head = new Vector3(14f, 6f, 0f);
                    {
                        float tap = Max(0f, Sin(u * 12f));
                        GlAim(ref p, false, new Vector3(-.10f, hy + .10f, .28f), 1f);
                        GlAim(ref p, true, new Vector3(.09f, hy + .03f + tap * .018f, .26f), 1f);
                    }
                    break;
                case GL_LeanScreen:
                    p.torso.x = 16f; p.head = new Vector3(-2f, 0f, 0f);
                    GlAim(ref p, false, new Vector3(-.08f, hy + .33f, .33f), 1f);
                    GlAim(ref p, true, new Vector3(.13f, hy + .12f + Sin(u * 2f) * .01f, .28f), 1f);
                    break;
                case GL_Pray:
                    p.torso.x = 11f; p.head = new Vector3(18f, 0f, 0f);
                    GlAim(ref p, false, new Vector3(-.015f, hy + .47f + Sin(u * 2f) * .005f, .29f), 1f);
                    GlAim(ref p, true, new Vector3(.015f, hy + .47f, .29f), 1f);
                    break;
                case GL_AnnoyedLook:
                    p.torso = new Vector3(6f, 12f * glSide, 0f);
                    p.head = new Vector3(-2f, 62f * glSide, 0f);
                    p.shL.z = -11f; p.shR.z = 11f;
                    break;
                case GL_PullBack:
                    p.torso.x = -6f; p.z -= .025f; p.head.x = 2f;
                    GlAim(ref p, false, new Vector3(-.12f, hy + .14f, .24f), 1f);
                    GlAim(ref p, true, new Vector3(.15f, hy + .33f, .20f + Sin(u * 2f) * .01f), 1f);
                    break;

                // ---------- bar ve oturma ----------
                case GL_GlassTurn:
                    {
                        float sw = Sin(u * 3f), sw2 = Sin(u * 6f), bt = GlBarTopLocal(), be = GlBarEdge();
                        p.torso.x = 12f; p.y += .006f; p.head = new Vector3(14f, 8f, 0f);
                        GlAim(ref p, true, new Vector3(.10f + sw * .015f, bt + .07f + sw2 * .005f, be + .137f), 1f);
                        p.elR = new Vector3(p.elR.x, sw * 30f, 0f); // bileği çevirir, bardak döner
                        GlAim(ref p, false, new Vector3(-.11f, bt + .07f, be + .14f), 1f);
                    }
                    break;
                case GL_ArmCounter:
                    p.torso.x = 12f; p.y += .006f; p.head = new Vector3(4f, 16f * glSide, 0f);
                    {
                        float bt = GlBarTopLocal(), be = GlBarEdge();
                        GlAim(ref p, true, new Vector3(.17f, bt + .07f, be + .137f), 1f);
                        GlAim(ref p, false, new Vector3(-.15f, bt + .07f, be + .14f), 1f);
                    }
                    break;
                case GL_ArmRest:
                    p.torso.x = 6f; p.head = new Vector3(0f, 16f * glSide, 0f);
                    GlAim(ref p, true, new Vector3(.15f, hy + .10f, .17f), 1f);
                    GlAim(ref p, false, new Vector3(-.15f, hy + .14f, .21f), 1f);
                    break;
                case GL_CrossLegs:
                    p.legR = new Vector3(-102f, 7f, -22f); p.knR = new Vector3(68f, 0f, 0f);
                    p.legL = new Vector3(-82f, -5f, 2f); p.knL = new Vector3(74f, 0f, 0f);
                    p.hips = new Vector3(0f, 0f, 3f); p.torso.x = 4f;
                    break;
                case GL_PhoneLook:
                    {
                        p.head = new Vector3(25f, 0f, 0f); // baş 20 derece kadar aşağı, gözler görünür
                        p.torso = new Vector3(kind == 4 ? 6f : 0f, 0f, 0f); // barda öne eğik: bardağı tutan el tezgâhta kalsın
                        float headY = head.localPosition.y, faceF = GlFaceFrontNow();
                        Vector3 hold = new(kind == 4 ? -.02f : .02f, headY - (kind == 4 ? .115f : .152f), faceF + .108f);
                        if (kind == 4)
                        {
                            p.y += .004f;
                            GlAim(ref p, false, GlTorsoToBody(p, hold), 1f);
                            GlAim(ref p, true, new Vector3(.10f, GlBarTopLocal() + .07f, GlBarEdge() + .14f), 1f);
                        }
                        else
                        {
                            Vector3 faceT = head.localPosition + Quaternion.Euler(25f, 0f, 0f) * new Vector3(0f, .109f, .174f);
                            Vector3 h = faceT - hold; h.y = 0f; if (h.sqrMagnitude < 1e-6f) h = Vector3.back;
                            Vector3 hf = h.normalized; float th = 50f * Deg2Rad, s = Sin(th), c = Cos(th);
                            Vector3 Y = Vector3.up * s - hf * c, Z = hf * s + Vector3.up * c, X = Vector3.Cross(Y, Z);
                            Vector3 delta = new Vector3(.07f, -.075f, -.030f) - new Vector3(0f, -.025f, -.026f);
                            Vector3 sup = hold + X * delta.x + Y * delta.y + Z * delta.z; // alttan destek, bilek telefonun önünde değil
                            GlAim(ref p, true, GlTorsoToBody(p, hold), 1f);
                            GlAim(ref p, false, GlTorsoToBody(p, sup), 1f);
                        }
                    }
                    break;

                // ---------- ayakta ----------
                case GL_WatchCheck:
                    p.torso.x = 3f; p.head = new Vector3(17f, -14f, 0f);
                    {
                        float wy = hy + .34f;
                        GlAim(ref p, false, new Vector3(-.07f, wy, .26f), 1f);
                        GlAim(ref p, true, new Vector3(-.01f + Sin(u * 7f) * .008f, wy + .02f, .24f), 1f);
                    }
                    break;
                case GL_Point:
                    p.torso = new Vector3(4f, glSide * 14f, 0f);
                    p.head = new Vector3(0f, glSide * 42f, 0f);
                    GlAim(ref p, true, new Vector3(glSide * .28f, hy + .42f + Sin(u * 3f) * .02f, .28f), 1f);
                    break;
                case GL_Photo:
                    {
                        glPress = Bump(u, dur * .5f - .28f, dur * .5f - .06f, dur * .5f + .06f, dur * .5f + .28f);
                        p.torso = new Vector3(0f, 0f, 0f); p.head = new Vector3(0f, 0f, 0f); // telefon dik, gözler üstünden bakar
                        float headY = head.localPosition.y, py = headY + .07f, pz = GlFaceFrontNow() + .10f;
                        float rx = Lerp(.032f, .017f, glPress); // ortada sağ el parmak basar
                        GlAim(ref p, true, GlTorsoToBody(p, new Vector3(rx, py, pz)), 1f);
                        GlAim(ref p, false, GlTorsoToBody(p, new Vector3(-.032f, py, pz)), 1f);
                    }
                    break;
                case GL_HeadScratch:
                    {
                        float sc = Sin(u * 9f);
                        p.head = new Vector3(4f, 6f, -6f);
                        GlAim(ref p, true, new Vector3(.205f + sc * .008f, hy + .62f, .02f), 1f);
                    }
                    break;

                // ---------- kuyruk ----------
                case GL_RubHands:
                    {
                        float r = Sin(u * 11f), r2 = Cos(u * 11f);
                        p.torso.x = 8f; p.head = new Vector3(12f, 0f, 0f);
                        p.shL.z = -12f; p.shR.z = 12f;
                        GlAim(ref p, false, new Vector3(-.02f + r * .025f, hy + .30f + r2 * .012f, .24f), 1f);
                        GlAim(ref p, true, new Vector3(.02f - r * .025f, hy + .30f - r2 * .012f, .24f), 1f);
                    }
                    break;
                case GL_ShiftFeet:
                    {
                        float s = Sin(u * 2.4f);
                        p.hips = new Vector3(0f, 0f, 9f * s);
                        p.legL = new Vector3(-14f * s, -3f, -3f * s); p.knL = new Vector3(18f * s, 0f, 0f);
                        p.legR = new Vector3(4f * s, 3f, 0f); p.knR = new Vector3(6f * Max(0f, -s), 0f, 0f);
                        p.torso.x = 4f; p.torso.z = -5f * s;
                    }
                    break;
                case GL_RubArms:
                    {
                        float r = Sin(u * 9f), r2 = Cos(u * 9f);
                        p.torso.x = 9f; p.head = new Vector3(8f, 0f, 0f);
                        p.shL.z = -10f; p.shR.z = 10f;
                        GlAim(ref p, false, new Vector3(.09f - r * .02f, hy + .32f + r2 * .012f, .19f), 1f);
                        GlAim(ref p, true, new Vector3(-.09f + r * .02f, hy + .32f - r2 * .012f, .19f), 1f);
                    }
                    break;
                case GL_StompFeet:
                    {
                        float s = Sin(u * 6f), upR = Max(0f, s), upL = Max(0f, -s);
                        p.hips = new Vector3(0f, 0f, 3f * s);
                        p.legR = new Vector3(-18f * upR, 5f, 0f); p.knR = new Vector3(32f * upR, 0f, 0f);
                        p.legL = new Vector3(-18f * upL, -5f, 0f); p.knL = new Vector3(32f * upL, 0f, 0f);
                        p.torso.x = 5f;
                    }
                    break;
            }
        }
    }
}
