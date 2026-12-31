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
        Transform handPivot, ringPivot, ledgerPivot;
        Transform[] bossCardTransforms = new Transform[2];
        float animTime;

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
            SpawnModel("boss_figure", "BossFigure", new Vector3(0f, -0.32f, 0.68f), 0f);

            var handGo = SpawnModel("boss_hand", "BossHand", new Vector3(0.20f, 0.01f, 0.22f), 8f);
            handPivot = handGo.transform;

            var ringGo = SpawnModel("boss_ring", "BossRing", new Vector3(0.011f, 0.013f, -0.095f), 0f, handPivot);
            ringPivot = ringGo.transform;

            // Oyuncunun 2 acik karti
            SpawnModel("boss_card", "PlayerCard0", new Vector3(-0.045f, 0.002f, -0.22f), -4f);
            SpawnModel("boss_card", "PlayerCard1", new Vector3(0.045f, 0.002f, -0.22f), 5f);

            // Babanin 2 kapali karti (yuzu asagi: Z ekseninde 180 derece)
            for (int i = 0; i < 2; i++)
            {
                var c = SpawnModel("boss_card", "BossCard" + i, new Vector3(i == 0 ? -0.045f : 0.045f, 0.003f, 0.16f), i == 0 ? 3f : -4f);
                c.transform.localRotation *= Quaternion.Euler(0f, 0f, 180f);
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
        }

        void BuildUI()
        {
            CloseUI();
            uiDoc = FindFirstObjectByType<UIDocument>();
            if (uiDoc == null) return;

            uiLayer = TycoonHud.Box("root", uiDoc.rootVisualElement);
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

            // Babanin kartlarini ac
            if (bossCardsBox != null)
            {
                bossCardsBox.Clear();
                bossCardsBox.Add(MakeCardVisual(game.BossHand[0], false));
                bossCardsBox.Add(MakeCardVisual(game.BossHand[1], true));
            }
            for (int i = 0; i < 2; i++)
            {
                if (bossCardTransforms[i] != null)
                    bossCardTransforms[i].localRotation = Quaternion.Euler(0f, i == 0 ? 3f : -4f, 0f);
            }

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

            // Defterin masaya yerlesmesi ve yuzuk cevirme ipucu animasyonu
            if (ledgerPivot != null)
            {
                float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(animTime / 0.45f));
                ledgerPivot.localPosition = Vector3.Lerp(new Vector3(-0.34f, 0.14f, 0.28f), new Vector3(-0.24f, 0.002f, 0.06f), settle);
            }
            if (ringPivot != null && handPivot != null && game != null)
            {
                if (game.Tell == BossTell.RingTwist && stagePhase == StagePhase.Playing)
                {
                    // Blof ipucu: yuzugu parmaginda cevirir, eli hafifce kipirdar
                    ringPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(animTime * 4.5f) * 42f);
                    handPivot.localPosition = new Vector3(0.20f + Mathf.Sin(animTime * 2.2f) * 0.004f, 0.01f, 0.22f);
                }
                else
                {
                    ringPivot.localRotation = Quaternion.identity;
                    handPivot.localPosition = new Vector3(0.20f, 0.01f, 0.22f);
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
            handPivot = ringPivot = ledgerPivot = null;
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
