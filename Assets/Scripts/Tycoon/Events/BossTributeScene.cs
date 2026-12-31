using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Babanin harac defteri masada: karanlik atmosferde FPS kamera modu, tek el kumar/blof sahnesi.
    public class BossTributeScene : MonoBehaviour
    {
        public static BossTributeScene I;
        public static bool On => I != null && I.stagePhase != StagePhase.Idle;

        enum StagePhase { Idle, Entering, Playing, Reveal, Exiting }

        static readonly Vector3 StageOrigin = new(0f, -240f, 0f);
        static readonly Vector3 FpsOffset = new(0f, 0.44f, -0.60f);
        const float TransitionDuration = 0.65f;

        StagePhase stagePhase = StagePhase.Idle;
        BossTribute owner;
        BossHandGame game;
        bool? pendingForceBluff;

        // Sahne nesneleri
        GameObject stageRoot;
        Transform figurePivot, handPivot, ringPivot, ledgerPivot;
        readonly Transform[] playerCardTransforms = new Transform[2];
        readonly Transform[] bossCardTransforms = new Transform[2];
        float animTime, revealTime;

        static readonly Vector3 HandBasePos = new(0.20f, 0.01f, 0.22f);
        static readonly Vector3 DealOrigin = new(0.18f, 0.028f, 0.20f);
        static readonly Vector3[] PlayerCardTargets = { new(-0.045f, 0.002f, -0.22f), new(0.045f, 0.002f, -0.22f) };
        static readonly float[] PlayerCardYaws = { -4f, 5f };
        static readonly Vector3[] BossCardTargets = { new(-0.045f, 0.003f, 0.16f), new(0.045f, 0.003f, 0.16f) };
        static readonly float[] BossCardYaws = { 3f, -4f };

        // Kamera ve isik yedekleri
        Camera cam;
        Vector3 savedCamPos;
        Quaternion savedCamRot;
        bool savedOrtho;
        float savedFov, savedNear, savedFar;
        Color savedBg;
        bool savedIsoEnabled, savedMoodEnabled, savedSunEnabled, savedFog;
        AmbientMode savedAmbientMode;
        Color savedAmbientSky, savedAmbientEq, savedAmbientGround;
        float transitionT;
        Vector2 lookOffset;

        // UI
        VisualElement uiLayer, uiRoot, bossCardsBox, actionsBox;
        Label statusLabel, stakeLabel;
        UIDocument uiDoc;
        BossMove? pendingMove;
        readonly System.Collections.Generic.Dictionary<BossMove, (VisualElement btn, Label lbl, string baseText)> moveButtons = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureInstance()
        {
            if (I != null) return;
            var go = new GameObject("BossTributeScene");
            DontDestroyOnLoad(go);
            I = go.AddComponent<BossTributeScene>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
        }

        public static void StartFromDev(BossTribute system, bool? forceBluff = null)
        {
            EnsureInstance();
            I.Begin(system, forceBluff);
        }

        public void Begin(BossTribute system, bool? forceBluff = null)
        {
            if (stagePhase != StagePhase.Idle) return;
            owner = system;
            pendingForceBluff = forceBluff;

            int seed = Environment.TickCount ^ (Game.I != null ? Game.I.Night * 397 : 17);
            game = new BossHandGame(new System.Random(seed), pendingForceBluff);

            BuildStage();
            CaptureAndEnterDarkness();
            BuildUI();

            stagePhase = StagePhase.Entering;
            transitionT = 0f;
            animTime = 0f;
            revealTime = 0f;
            lookOffset = Vector2.zero;
        }

        void BuildStage()
        {
            DestroyStage();
            stageRoot = new GameObject("BossTributeStage");
            stageRoot.transform.position = StageOrigin;

            SpawnModel("boss_table", "Table", Vector3.zero, 0f);
            SpawnModel("boss_lamp", "Lamp", new Vector3(0f, 0.78f, 0.04f), 0f);
            ledgerPivot = SpawnModel("boss_ledger", "Ledger", new Vector3(-0.24f, 0.002f, 0.06f), -14f).transform;
            figurePivot = SpawnModel("boss_figure", "BossFigure", new Vector3(0f, -0.32f, 0.68f), 0f).transform;

            // Masadaki fis yiginlari (baba, orta pot, oyuncu)
            SpawnModel("boss_chips", "BossChips", new Vector3(0.24f, 0.001f, 0.34f), 22f);
            SpawnModel("boss_chips", "PotChips", new Vector3(0.0f, 0.001f, 0.01f), -35f);
            SpawnModel("boss_chips", "PlayerChips", new Vector3(-0.18f, 0.001f, -0.20f), 115f);

            var handGo = SpawnModel("boss_hand", "BossHand", HandBasePos, 8f);
            handPivot = handGo.transform;

            // Yuzuk parmagi proksimal bogumuna oturtulur
            var ringGo = SpawnModel("boss_ring", "BossRing", new Vector3(0.011f, 0.014f, -0.081f), 0f, handPivot);
            ringGo.transform.localRotation = Quaternion.Euler(4.2f, 0f, 0f);
            ringPivot = ringGo.transform;

            // Oyuncunun 2 acik karti (baslangicta babanin elinden dagitilir)
            for (int i = 0; i < 2; i++)
            {
                var pc = SpawnModel("boss_card", "PlayerCard" + i, DealOrigin, PlayerCardYaws[i]);
                playerCardTransforms[i] = pc.transform;
            }

            // Babanin 2 kapali karti (yuzu asagi: Z ekseninde 180 derece)
            for (int i = 0; i < 2; i++)
            {
                var c = SpawnModel("boss_card", "BossCard" + i, DealOrigin, BossCardYaws[i]);
                c.transform.localRotation = Quaternion.Euler(0f, BossCardYaws[i], 180f);
                bossCardTransforms[i] = c.transform;
            }

            // Masanin tepesinden vuran tek sicak sari spot isik
            var lightGo = new GameObject("OverheadSpotLight");
            lightGo.transform.SetParent(stageRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.75f, 0.04f);
            lightGo.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -1f, 0.05f));
            var spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.77f, 0.42f);
            spot.intensity = 4.2f;
            spot.range = 6.0f;
            spot.spotAngle = 58f;
            spot.innerSpotAngle = 24f;
            spot.shadows = LightShadows.Soft;
            spot.shadowBias = 0.004f;
            spot.shadowNormalBias = 0.02f;
        }

        static GameObject SpawnModel(string modelName, string objName, Vector3 localPos, float yaw, Transform parent = null)
        {
            var kit = new MeshKit();
            var mf = ModelFile.Get(modelName);
            if (mf != null)
            {
                kit.Model(mf, slot => Enum.TryParse<Pal>(slot, out var pal) ? pal : Pal.WoodDark);
            }
            var root = parent != null ? parent : I.stageRoot.transform;
            var go = Mats.Spawn(objName, kit, root, localPos, shadows: true);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        void CaptureAndEnterDarkness()
        {
            cam = IsoCamera.I ? IsoCamera.I.cam : Camera.main;
            if (cam != null)
            {
                savedCamPos = cam.transform.position;
                savedCamRot = cam.transform.rotation;
                savedOrtho = cam.orthographic;
                savedFov = cam.fieldOfView;
                savedNear = cam.nearClipPlane;
                savedFar = cam.farClipPlane;
                savedBg = cam.backgroundColor;

                cam.orthographic = false;
                cam.fieldOfView = 46f;
                cam.nearClipPlane = 0.04f;
                cam.farClipPlane = 25f;
                cam.backgroundColor = Color.black;
            }

            if (IsoCamera.I != null) { savedIsoEnabled = IsoCamera.I.enabled; IsoCamera.I.enabled = false; }
            if (Mood.I != null) { savedMoodEnabled = Mood.I.enabled; Mood.I.enabled = false; }
            if (RenderSettings.sun != null) { savedSunEnabled = RenderSettings.sun.enabled; RenderSettings.sun.enabled = false; }

            savedAmbientMode = RenderSettings.ambientMode;
            savedAmbientSky = RenderSettings.ambientSkyColor;
            savedAmbientEq = RenderSettings.ambientEquatorColor;
            savedAmbientGround = RenderSettings.ambientGroundColor;
            savedFog = RenderSettings.fog;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientSkyColor = Color.black;
            RenderSettings.ambientEquatorColor = Color.black;
            RenderSettings.ambientGroundColor = Color.black;
            RenderSettings.fog = false;

            Sim.Paused = true;
            if (TycoonHud.I != null) TycoonHud.I.SetPhotoHidden(true);
            if (Hud.I != null) Hud.I.SetPhotoHidden(true);
        }

        void RestoreEnvironment()
        {
            if (cam != null)
            {
                cam.transform.SetPositionAndRotation(savedCamPos, savedCamRot);
                cam.orthographic = savedOrtho;
                cam.fieldOfView = savedFov;
                cam.nearClipPlane = savedNear;
                cam.farClipPlane = savedFar;
                cam.backgroundColor = savedBg;
            }

            if (IsoCamera.I != null) IsoCamera.I.enabled = savedIsoEnabled;
            if (Mood.I != null) Mood.I.enabled = savedMoodEnabled;
            if (RenderSettings.sun != null) RenderSettings.sun.enabled = savedSunEnabled;

            RenderSettings.ambientMode = savedAmbientMode;
            RenderSettings.ambientSkyColor = savedAmbientSky;
            RenderSettings.ambientEquatorColor = savedAmbientEq;
            RenderSettings.ambientGroundColor = savedAmbientGround;
            RenderSettings.fog = savedFog;

            Sim.Paused = false;
            if (TycoonHud.I != null) TycoonHud.I.SetPhotoHidden(false);
            if (Hud.I != null) Hud.I.SetPhotoHidden(false);
        }

        /// Kayit yuklenirken veya oyundan cikarken mini oyunu gecissiz ve temiz kapatir.
        public static void ForceClose()
        {
            if (I == null) return;
            if (I.stagePhase != StagePhase.Idle)
            {
                I.CloseUI();
                I.RestoreEnvironment();
                I.DestroyStage();
                I.stagePhase = StagePhase.Idle;
            }
            I.owner = null;
            I.game = null;
            I.pendingForceBluff = null;
        }

        void BuildUI()
        {
            CloseUI();
            uiDoc = FindFirstObjectByType<UIDocument>();
            if (uiDoc == null) return;

            uiLayer = TycoonHud.Box("root", uiDoc.rootVisualElement);
            var hudSheet = Resources.Load<StyleSheet>("UI/Hud");
            if (hudSheet != null) uiLayer.styleSheets.Add(hudSheet);
            var coreSheet = Resources.Load<StyleSheet>("UI/Tycoon/Core");
            if (coreSheet != null) uiLayer.styleSheets.Add(coreSheet);
            var sheet = Resources.Load<StyleSheet>("UI/Tycoon/BossTribute");
            if (sheet != null) uiLayer.styleSheets.Add(sheet);
            var font = Resources.Load<Font>("UI/Inter-SemiBold");
            if (font != null) uiLayer.style.unityFontDefinition = FontDefinition.FromFont(font);

            uiRoot = TycoonHud.Box("bt-root", uiLayer);

            // Ust bilgi
            var top = TycoonHud.Box("bt-top", uiRoot);
            var badge = TycoonHud.Box("bt-badge", top);
            badge.Add(Hud.Text("THE BOSS'S LEDGER", "bt-title"));
            int baseCost = owner != null ? owner.BaseProtection : DebtNumbers.Protection[0];
            stakeLabel = Hud.Text($"Win: 50% off tribute  |  Lose: {Lang.Money(baseCost * 3)} (3x tribute)", "bt-sub");
            badge.Add(stakeLabel);

            // Alt panel: kartlar + hamleler
            var bottom = TycoonHud.Box("bt-bottom", uiRoot);

            var playerBox = TycoonHud.Box("bt-cards", bottom);
            playerBox.Add(MakeCardVisual(game.PlayerHand[0], false));
            playerBox.Add(MakeCardVisual(game.PlayerHand[1], true));

            var center = TycoonHud.Box("bt-center", bottom);
            string intro = game.BossMoveChoice == BossAction.Raise
                ? "The Boss drops the ledger on the felt and pushes the bet up. Watch his hands."
                : "The Boss taps the ledger and checks. One hand decides the venue tribute.";
            statusLabel = Hud.Text(intro, "bt-status");
            center.Add(statusLabel);

            actionsBox = TycoonHud.Box("bt-actions", center);
            pendingMove = null;
            moveButtons.Clear();
            AddMoveButton(BossMove.Call, "Call", true);
            AddMoveButton(BossMove.Bluff, "Raise (Bluff)", false);
            AddMoveButton(BossMove.Fold, "Fold", false);

            bossCardsBox = TycoonHud.Box("bt-cards", bottom);
            bossCardsBox.Add(MakeBackCard(false));
            bossCardsBox.Add(MakeBackCard(true));
        }

        void AddMoveButton(BossMove move, string text, bool main)
        {
            var b = new VisualElement();
            b.AddToClassList("bt-btn");
            if (main) b.AddToClassList("bt-btn-main");
            var lbl = Hud.Text(text, "bt-btn-label");
            b.Add(lbl);
            moveButtons[move] = (b, lbl, text);
            b.RegisterCallback<ClickEvent>(_ =>
            {
                Sfx.Play("click");
                OnMoveClick(move);
            });
            actionsBox.Add(b);
        }

        void OnMoveClick(BossMove move)
        {
            if (stagePhase != StagePhase.Playing || game == null) return;
            // Yanlis tiklamayla 3x ceza yememek icin iki adimli onay
            if (pendingMove != move)
            {
                pendingMove = move;
                foreach (var kv in moveButtons)
                {
                    bool asked = kv.Key == move;
                    kv.Value.btn.EnableInClassList("bt-btn-ask", asked);
                    kv.Value.lbl.text = asked ? $"Confirm {kv.Value.baseText}?" : kv.Value.baseText;
                }
                if (statusLabel != null)
                {
                    int baseCost = owner != null ? owner.BaseProtection : DebtNumbers.Protection[0];
                    statusLabel.text = move == BossMove.Fold
                        ? $"Click again to Fold and pay {Lang.Money(baseCost)}."
                        : $"Click again to confirm {moveButtons[move].baseText} (loss costs {Lang.Money(baseCost * 3)}).";
                }
                return;
            }
            pendingMove = null;
            Choose(move);
        }

        void AddActionButton(string text, bool main, Action onClick)
        {
            var b = new VisualElement();
            b.AddToClassList("bt-btn");
            if (main) b.AddToClassList("bt-btn-main");
            b.Add(Hud.Text(text, "bt-btn-label"));
            b.RegisterCallback<ClickEvent>(_ =>
            {
                Sfx.Play("click");
                onClick();
            });
            actionsBox.Add(b);
        }

        static VisualElement MakeCardVisual(PlayingCard card, bool last)
        {
            var box = new VisualElement();
            box.AddToClassList("bt-card");
            if (last) box.AddToClassList("bt-card-last");
            var lbl = Hud.Text(card.Label, "bt-card-text");
            if (card.IsRed) lbl.AddToClassList("bt-card-red");
            box.Add(lbl);
            return box;
        }

        static VisualElement MakeBackCard(bool last)
        {
            var box = new VisualElement();
            box.AddToClassList("bt-card");
            box.AddToClassList("bt-card-back");
            if (last) box.AddToClassList("bt-card-last");
            box.Add(Hud.Text("?", "bt-card-back-text"));
            return box;
        }

        void Choose(BossMove move)
        {
            if (stagePhase != StagePhase.Playing || game == null) return;
            var result = game.Play(move);

            // Babanin kartlarini UI'da ac; 3B sahnede LateUpdate icinde cevrilir
            if (bossCardsBox != null)
            {
                bossCardsBox.Clear();
                bossCardsBox.Add(MakeCardVisual(game.BossHand[0], false));
                bossCardsBox.Add(MakeCardVisual(game.BossHand[1], true));
            }
            revealTime = 0f;

            if (owner != null) owner.ApplyResult(result);

            string outcomeTag = result switch
            {
                BossDuelResult.Won => "YOU WIN — Venue tribute halved (50% off).",
                BossDuelResult.Lost => "YOU LOSE — Tribute tripled!",
                _ => "FOLDED — Standard tribute paid."
            };
            if (statusLabel != null) statusLabel.text = $"{game.Summary}\n{outcomeTag}";

            if (actionsBox != null)
            {
                actionsBox.Clear();
                AddActionButton("Back to Hall", true, BeginExit);
            }

            stagePhase = StagePhase.Reveal;
        }

        void BeginExit()
        {
            if (stagePhase == StagePhase.Exiting || stagePhase == StagePhase.Idle) return;
            CloseUI();
            stagePhase = StagePhase.Exiting;
            transitionT = 0f;
        }

        void LateUpdate()
        {
            if (stagePhase == StagePhase.Idle || cam == null) return;

            float dt = Time.unscaledDeltaTime;
            animTime += dt;

            // Defterin masaya yerlesmesi
            if (ledgerPivot != null)
            {
                float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(animTime / 0.45f));
                ledgerPivot.localPosition = Vector3.Lerp(new Vector3(-0.34f, 0.14f, 0.28f), new Vector3(-0.24f, 0.002f, 0.06f), settle);
            }

            // Babanin govdesinde hafif nefes alma idle hareketi
            if (figurePivot != null)
            {
                float breath = Mathf.Sin(animTime * 1.35f);
                figurePivot.localPosition = new Vector3(0f, -0.32f + breath * 0.0035f, 0.68f);
                figurePivot.localRotation = Quaternion.Euler(breath * 0.6f, 0f, 0f);
            }

            // Kart dagitma animasyonu (ilk 0.85 sn icinde 4 kart sirayla masaya kayar)
            for (int i = 0; i < 2; i++)
            {
                if (playerCardTransforms[i] != null)
                {
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((animTime - i * 0.18f) / 0.28f));
                    Vector3 pos = Vector3.Lerp(DealOrigin, PlayerCardTargets[i], u);
                    pos.y += Mathf.Sin(u * Mathf.PI) * 0.032f;
                    playerCardTransforms[i].localPosition = pos;
                }
                if (bossCardTransforms[i] != null && stagePhase != StagePhase.Reveal)
                {
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((animTime - (0.36f + i * 0.18f)) / 0.26f));
                    Vector3 pos = Vector3.Lerp(DealOrigin, BossCardTargets[i], u);
                    pos.y += Mathf.Sin(u * Mathf.PI) * 0.028f;
                    bossCardTransforms[i].localPosition = pos;
                }
            }

            // Kart acma animasyonu (Reveal fazinda babanin 2 karti sirayla doner)
            if (stagePhase == StagePhase.Reveal)
            {
                revealTime += dt;
                for (int i = 0; i < 2; i++)
                {
                    if (bossCardTransforms[i] == null) continue;
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((revealTime - i * 0.10f) / 0.35f));
                    Vector3 p = BossCardTargets[i];
                    p.y += Mathf.Sin(u * Mathf.PI) * 0.042f;
                    bossCardTransforms[i].localPosition = p;
                    bossCardTransforms[i].localRotation = Quaternion.Euler(0f, BossCardYaws[i], Mathf.Lerp(180f, 0f, u));
                }
            }

            // El idle, kart dagitma hareketi ve yuzuk cevirme blof ipucu
            if (ringPivot != null && handPivot != null && game != null)
            {
                float dealBlend = 1f - Mathf.Clamp01((animTime - 0.72f) / 0.22f);
                Vector3 dealOffset = Vector3.zero;
                Vector3 dealTilt = Vector3.zero;
                if (dealBlend > 0.001f)
                {
                    float wave = Mathf.Sin(animTime * 11f);
                    dealOffset = new Vector3(-0.08f * dealBlend, 0.025f * dealBlend, -0.05f * dealBlend) * (0.5f + 0.5f * wave);
                    dealTilt = new Vector3(6f * wave * dealBlend, -12f * dealBlend, 0f);
                }

                float idleBreath = Mathf.Sin(animTime * 1.35f) * 0.0018f;
                if (game.Tell == BossTell.RingTwist && stagePhase == StagePhase.Playing)
                {
                    // Blof ipucu: yuzugu parmaginda cevirir, eli hafifce kipirdar
                    ringPivot.localRotation = Quaternion.Euler(4.2f, 0f, Mathf.Sin(animTime * 4.8f) * 58f);
                    handPivot.localPosition = HandBasePos + dealOffset + new Vector3(Mathf.Sin(animTime * 2.4f) * 0.0045f, idleBreath, Mathf.Cos(animTime * 1.9f) * 0.002f);
                    handPivot.localRotation = Quaternion.Euler(
                        dealTilt.x + Mathf.Sin(animTime * 2.4f) * 1.5f,
                        8f + dealTilt.y + Mathf.Sin(animTime * 3.2f) * 2.0f,
                        Mathf.Sin(animTime * 4.8f) * 3.5f);
                }
                else
                {
                    ringPivot.localRotation = Quaternion.Euler(4.2f, 0f, 0f);
                    handPivot.localPosition = HandBasePos + dealOffset + new Vector3(0f, idleBreath, 0f);
                    handPivot.localRotation = Quaternion.Euler(dealTilt.x, 8f + dealTilt.y, 0f);
                }
            }

            Vector3 targetFpsPos = StageOrigin + FpsOffset;
            // FPS hafif bakis acisi: mouse konumuyla masaya/ele/deftere bakis
            if (stagePhase is StagePhase.Playing or StagePhase.Reveal && Mouse.current != null && Screen.width > 0 && Screen.height > 0)
            {
                var mp = Mouse.current.position.ReadValue();
                float nx = Mathf.Clamp(mp.x / Screen.width * 2f - 1f, -1f, 1f);
                float ny = Mathf.Clamp(mp.y / Screen.height * 2f - 1f, -1f, 1f);
                lookOffset = Vector2.Lerp(lookOffset, new Vector2(nx * 18f, -ny * 10f), 1f - Mathf.Exp(-8f * dt));
            }
            Quaternion targetFpsRot = Quaternion.Euler(27f + lookOffset.y, lookOffset.x, 0f);

            if (stagePhase == StagePhase.Entering)
            {
                transitionT = Mathf.Clamp01(transitionT + dt / TransitionDuration);
                float s = Mathf.SmoothStep(0f, 1f, transitionT);
                cam.transform.SetPositionAndRotation(Vector3.Lerp(savedCamPos, targetFpsPos, s), Quaternion.Slerp(savedCamRot, targetFpsRot, s));
                if (transitionT >= 1f) stagePhase = StagePhase.Playing;
            }
            else if (stagePhase is StagePhase.Playing or StagePhase.Reveal)
            {
                cam.transform.SetPositionAndRotation(targetFpsPos, targetFpsRot);
                if (stagePhase == StagePhase.Reveal && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                    BeginExit();
            }
            else if (stagePhase == StagePhase.Exiting)
            {
                transitionT = Mathf.Clamp01(transitionT + dt / TransitionDuration);
                float s = Mathf.SmoothStep(0f, 1f, transitionT);
                cam.transform.SetPositionAndRotation(Vector3.Lerp(targetFpsPos, savedCamPos, s), Quaternion.Slerp(targetFpsRot, savedCamRot, s));
                if (transitionT >= 1f)
                {
                    RestoreEnvironment();
                    DestroyStage();
                    stagePhase = StagePhase.Idle;
                }
            }
        }

        void CloseUI()
        {
            uiLayer?.RemoveFromHierarchy();
            uiLayer = uiRoot = bossCardsBox = actionsBox = null;
            statusLabel = stakeLabel = null;
            pendingMove = null;
            moveButtons.Clear();
        }

        void DestroyStage()
        {
            if (stageRoot != null) Destroy(stageRoot);
            stageRoot = null;
            figurePivot = handPivot = ringPivot = ledgerPivot = null;
            Array.Clear(playerCardTransforms, 0, playerCardTransforms.Length);
            Array.Clear(bossCardTransforms, 0, bossCardTransforms.Length);
        }

        void OnDestroy()
        {
            if (stagePhase != StagePhase.Idle)
            {
                CloseUI();
                RestoreEnvironment();
                DestroyStage();
                stagePhase = StagePhase.Idle;
            }
        }
    }
}
