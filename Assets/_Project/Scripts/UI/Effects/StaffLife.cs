using System;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>FP-2 personel canlılığı rol aileleri.</summary>
    public enum StaffLifeRole
    {
        Other = 0,
        Dealer = 1,
        Waiter = 2,
        Bartender = 3,
        Security = 4
    }

    /// <summary>
    /// FP-2 personel canlılığı saf eğri/zamanlama fonksiyonları:
    /// krupiye idle salınımı (±1.5°, 2.4 sn) + 4–7 sn'de bir dağıt jesti
    /// (0.35 sn öne eğilme +3°, y -2 px; 0.4 sn yay çizip sönen kart),
    /// garson 6–12 sn'de bir devriye (adım zıplaması/yalpalama CrowdWalkMath'ten),
    /// barmen idle salınımı, güvenlik çok yavaş salınım + 10–15 sn'de bir kısa
    /// baş çevirme. Reduce Motion açıkken tüm genlikler ≥%80 azalır (%10'a iner).
    /// </summary>
    public static class StaffLifeMath
    {
        public const float ReducedMotionScale = 0.1f;

        public const float DealerSwayDegrees = 1.5f;
        public const float DealerSwayPeriodSeconds = 2.4f;
        public const float DealIntervalMin = 4f;
        public const float DealIntervalMax = 7f;
        public const float DealFirstDelayMin = 1.2f;
        public const float DealFirstDelayMax = 2.6f;
        public const float DealDurationSeconds = 0.35f;
        public const float DealLeanMaxDegrees = 3f;
        public const float DealDipMaxPixels = 2f;
        public const float CardFlightSeconds = 0.4f;
        public const float CardArcHeight = 0.28f;
        public const float CardFadeStart = 0.65f;

        public const float WaiterSwayDegrees = 1.2f;
        public const float WaiterSwayPeriodSeconds = 2.6f;
        public const float PatrolIntervalMin = 6f;
        public const float PatrolIntervalMax = 12f;
        public const float PatrolFirstDelayMin = 2.2f;
        public const float PatrolFirstDelayMax = 4.2f;
        public const float PatrolSpeed = 1.55f;
        public const float PatrolLegPauseSeconds = 0.3f;

        public const float BartenderSwayDegrees = 1.2f;
        public const float BartenderSwayPeriodSeconds = 2.8f;

        public const float SecuritySwayDegrees = 0.7f;
        public const float SecuritySwayPeriodSeconds = 4.6f;
        public const float HeadTurnIntervalMin = 10f;
        public const float HeadTurnIntervalMax = 15f;
        public const float HeadTurnFirstDelayMin = 3.5f;
        public const float HeadTurnFirstDelayMax = 6f;
        public const float HeadTurnDurationSeconds = 0.9f;

        public const float OtherSwayDegrees = 1.0f;
        public const float OtherSwayPeriodSeconds = 3.0f;

        /// <summary>Reduce Motion açıkken görsel genlik çarpanı (≥%80 azalma).</summary>
        public static float MotionScale(bool reduceMotion)
        {
            return reduceMotion ? ReducedMotionScale : 1f;
        }

        public static float Clamp01(float value)
        {
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }

        public static float Lerp01(float min, float max, float unit01)
        {
            return min + (max - min) * Clamp01(unit01);
        }

        /// <summary>Sinüs salınımı: time sn, phase [0,1), amplitude derece, period sn.</summary>
        public static float SwayDegrees(float time, float phase, float amplitudeDegrees, float periodSeconds)
        {
            float period = periodSeconds < 0.1f ? 0.1f : periodSeconds;
            double angle = 2.0 * Math.PI * (time / period + phase);
            return amplitudeDegrees * (float)Math.Sin(angle);
        }

        public static float DealInterval(float unit01)
        {
            return Lerp01(DealIntervalMin, DealIntervalMax, unit01);
        }

        public static float PatrolInterval(float unit01)
        {
            return Lerp01(PatrolIntervalMin, PatrolIntervalMax, unit01);
        }

        public static float HeadTurnInterval(float unit01)
        {
            return Lerp01(HeadTurnIntervalMin, HeadTurnIntervalMax, unit01);
        }

        /// <summary>Dağıt jesti zarfı: 0→1→0, tek tepe (progress 0..1).</summary>
        public static float DealEnvelope(float progress01)
        {
            if (progress01 <= 0f || progress01 >= 1f) return 0f;
            return (float)Math.Sin(Math.PI * progress01);
        }

        /// <summary>Öne eğilme açısı (+3° tepe, pencere dışında 0), hareket çarpanıyla.</summary>
        public static float DealLeanDegrees(float progress01, float motionScale)
        {
            return DealLeanMaxDegrees * DealEnvelope(progress01) * motionScale;
        }

        /// <summary>Dağıt sırasında y kayması (piksel, negatif = aşağı; tepe -2 px).</summary>
        public static float DealDipPixels(float progress01, float motionScale)
        {
            return -DealDipMaxPixels * DealEnvelope(progress01) * motionScale;
        }

        /// <summary>Kart sönümü: %65'e kadar opak, sonra 1'e kadar 0.</summary>
        public static float CardFade(float progress01)
        {
            float p = Clamp01(progress01);
            if (p <= CardFadeStart) return 1f;
            if (p >= 1f) return 0f;
            return (1f - p) / (1f - CardFadeStart);
        }

        /// <summary>Kart yay yüksekliği: iki uçta 0, ortada CardArcHeight.</summary>
        public static float CardArc(float progress01)
        {
            float p = Clamp01(progress01);
            return 4f * p * (1f - p) * CardArcHeight;
        }

        /// <summary>Kart konumu: başlangıç→hedef doğrusu + parabolik yay.</summary>
        public static Vector3 CardPosition(Vector3 from, Vector3 to, float progress01)
        {
            float p = Clamp01(progress01);
            Vector3 linear = from + (to - from) * p;
            linear.y += CardArc(p);
            return linear;
        }

        /// <summary>Baş çevirme penceresi: süre boyunca açık.</summary>
        public static bool HeadTurnActive(float elapsedSinceTurnStart, float durationSeconds)
        {
            return elapsedSinceTurnStart >= 0f && elapsedSinceTurnStart < durationSeconds;
        }

        /// <summary>Devriye bacağı süresi: mesafe / hız (en az 0.05 sn).</summary>
        public static float PatrolLegDuration(float distance, float speed)
        {
            float s = speed < 0.05f ? 0.05f : speed;
            float d = distance < 0f ? 0f : distance;
            float duration = d / s;
            return duration < 0.05f ? 0.05f : duration;
        }

        /// <summary>Yerleşmiş eşya adı "Item_..._table_..." masa mı? (saf, test edilebilir)</summary>
        public static bool IsTableObjectName(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return false;
            if (objectName.IndexOf("Item_", StringComparison.OrdinalIgnoreCase) != 0) return false;
            return objectName.IndexOf("table", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Personel rolü: önce GameObject adındaki "Staff_&lt;RoleKind&gt;_" öneki,
        /// sonra sprite anahtarı/deseni, en son staffId ipuçları.
        /// </summary>
        public static StaffLifeRole ResolveRole(string staffId, string spriteKey, string objectName)
        {
            string nameToken = RoleTokenFromObjectName(objectName);
            StaffLifeRole byName = RoleFromText(nameToken);
            if (byName != StaffLifeRole.Other) return byName;
            StaffLifeRole bySprite = RoleFromText(spriteKey);
            if (bySprite != StaffLifeRole.Other) return bySprite;
            return RoleFromText(staffId);
        }

        private static string RoleTokenFromObjectName(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return "";
            const string prefix = "Staff_";
            if (objectName.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) != 0) return "";
            int start = prefix.Length;
            int end = objectName.IndexOf('_', start);
            if (end < 0) end = objectName.Length;
            return end > start ? objectName.Substring(start, end - start) : "";
        }

        private static StaffLifeRole RoleFromText(string text)
        {
            if (string.IsNullOrEmpty(text)) return StaffLifeRole.Other;
            if (text.IndexOf("dealer", StringComparison.OrdinalIgnoreCase) >= 0) return StaffLifeRole.Dealer;
            if (text.IndexOf("waiter", StringComparison.OrdinalIgnoreCase) >= 0) return StaffLifeRole.Waiter;
            if (text.IndexOf("bartender", StringComparison.OrdinalIgnoreCase) >= 0) return StaffLifeRole.Bartender;
            if (text.IndexOf("security", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("doorman", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("doorkeeper", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("bouncer", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("guard", StringComparison.OrdinalIgnoreCase) >= 0)
                return StaffLifeRole.Security;
            return StaffLifeRole.Other;
        }

        /// <summary>FNV-1a 32-bit + tuz: deterministik tohum (süreçler arası sabit).</summary>
        public static uint StableHash(string text, int salt)
        {
            unchecked
            {
                uint hash = 2166136261u;
                string s = text ?? "";
                for (int i = 0; i < s.Length; i++)
                {
                    hash ^= s[i];
                    hash *= 16777619u;
                }
                hash ^= (uint)salt + 0x9E3779B9u + (hash << 6) + (hash >> 2);
                hash *= 16777619u;
                hash ^= hash >> 13;
                hash *= 2246822519u;
                hash ^= hash >> 16;
                return hash;
            }
        }

        public static float StableHash01(string text, int salt)
        {
            return (StableHash(text, salt) & 0xFFFFFFu) / 16777215f;
        }
    }

    /// <summary>
    /// FP-2 personel canlılığı: StaffView.Configure sonrası eklenir ve personeli
    /// heykel gibi durmaktan çıkarır. Krupiye salınım + dağıt jesti + kart fırlatma;
    /// garson bar↔en yakın masa devriyesi (CrowdWalkMath adım eğrileri); barmen
    /// salınım; güvenlik çok yavaş salınım + kısa baş çevirme (flipX). Konum/dönüş/
    /// ölçek her karede ev konumundan mutlak yazılır; CrowdIdleBob varsa kapatılır.
    /// Reduce Motion açıkken genlikler %10'a iner, kart ve baş çevirme yapılmaz.
    /// </summary>
    public class StaffLife : MonoBehaviour
    {
        private StaffLifeRole _role;
        private string _staffId = "";
        private string _spriteKey = "";
        private Vector3 _homePosition;
        private Vector3 _baseScale = Vector3.one;
        private Quaternion _baseRotation = Quaternion.identity;
        private bool _baseFlipX;
        private int _sortingOrder;
        private int _seed;
        private float _phase;
        private float _stepPhase;
        private float _time;
        private float _worldPerPixel;
        private bool _configured;

        private float _dealTimer;
        private float _dealElapsed;
        private bool _dealing;
        private int _dealSalt;

        private GameObject _card;
        private SpriteRenderer _cardRenderer;
        private float _cardElapsed;
        private Vector3 _cardFrom;
        private Vector3 _cardTo;

        private float _patrolTimer;
        private int _patrolSalt;
        private bool _patrolling;
        private int _patrolLeg;
        private float _patrolPause;
        private float _patrolWalkTime;
        private Vector3 _patrolTarget;
        private float _patrolOutDuration;
        private float _patrolBackDuration;

        private float _headTurnTimer;
        private float _headTurnElapsed;
        private bool _headTurning;
        private int _headTurnSalt;

        private static Sprite _cardSprite;

        public StaffLifeRole Role { get { return _role; } }
        public bool IsConfigured { get { return _configured; } }
        public bool IsPatrolling { get { return _patrolling; } }
        public Vector3 HomePosition { get { return _homePosition; } }

        private void Awake()
        {
            DisableLegacyBob();
        }

        public void Configure(string staffId, string spriteKey, bool faceLeft, int sortingOrder)
        {
            DisableLegacyBob();
            DestroyCard();
            _staffId = staffId ?? "";
            _spriteKey = spriteKey ?? "";
            _role = StaffLifeMath.ResolveRole(_staffId, _spriteKey, gameObject.name);
            _baseFlipX = faceLeft;
            _sortingOrder = sortingOrder;
            transform.localRotation = Quaternion.identity;
            _baseRotation = transform.localRotation;
            _homePosition = transform.position;
            _baseScale = transform.localScale;
            _worldPerPixel = 0f;

            string seedText = _staffId + "|" + _spriteKey + "|" + gameObject.name + "|" + _sortingOrder;
            _seed = (int)(StaffLifeMath.StableHash(seedText, 17) & 0x7FFFFFFF);
            _phase = StaffLifeMath.StableHash01(seedText, 29);
            _stepPhase = StaffLifeMath.StableHash01(seedText, 31);

            _time = 0f;
            _dealSalt = 3;
            _dealElapsed = 0f;
            _dealing = false;
            _dealTimer = StaffLifeMath.Lerp01(StaffLifeMath.DealFirstDelayMin, StaffLifeMath.DealFirstDelayMax,
                CrowdWalkMath.Hash01(_seed, 11));

            _patrolSalt = 5;
            _patrolling = false;
            _patrolLeg = 0;
            _patrolPause = 0f;
            _patrolWalkTime = 0f;
            _patrolTimer = StaffLifeMath.Lerp01(StaffLifeMath.PatrolFirstDelayMin, StaffLifeMath.PatrolFirstDelayMax,
                CrowdWalkMath.Hash01(_seed, 13));

            _headTurnSalt = 7;
            _headTurning = false;
            _headTurnElapsed = 0f;
            _headTurnTimer = StaffLifeMath.Lerp01(StaffLifeMath.HeadTurnFirstDelayMin, StaffLifeMath.HeadTurnFirstDelayMax,
                CrowdWalkMath.Hash01(_seed, 17));

            _configured = true;
            ApplyFlip(_baseFlipX);
        }

        private void OnDisable()
        {
            DestroyCard();
            if (!_configured) return;
            transform.position = _homePosition;
            transform.localRotation = _baseRotation;
            transform.localScale = _baseScale;
            ApplyFlip(_baseFlipX);
        }

        private void LateUpdate()
        {
            if (!_configured) return;
            float dt = Time.deltaTime;
            _time += dt;
            bool reduceMotion = A11ySettings.ReduceMotion;
            float motion = StaffLifeMath.MotionScale(reduceMotion);
            if (_worldPerPixel <= 0f) _worldPerPixel = ResolveWorldPerPixel();

            Vector3 pos = _homePosition;
            Quaternion rot = _baseRotation;
            float scaleX = 1f;
            float scaleY = 1f;
            bool flip = _baseFlipX;

            switch (_role)
            {
                case StaffLifeRole.Dealer:
                    AnimateDealer(dt, motion, reduceMotion, ref pos, ref rot);
                    break;
                case StaffLifeRole.Waiter:
                    AnimateWaiter(dt, motion, reduceMotion, ref pos, ref rot, ref scaleX, ref scaleY, ref flip);
                    break;
                case StaffLifeRole.Bartender:
                    AnimateIdleSway(motion, StaffLifeMath.BartenderSwayDegrees,
                        StaffLifeMath.BartenderSwayPeriodSeconds, ref rot);
                    break;
                case StaffLifeRole.Security:
                    AnimateSecurity(dt, motion, reduceMotion, ref rot, ref flip);
                    break;
                default:
                    AnimateIdleSway(motion, StaffLifeMath.OtherSwayDegrees,
                        StaffLifeMath.OtherSwayPeriodSeconds, ref rot);
                    break;
            }

            UpdateCard(dt, reduceMotion);

            transform.position = new Vector3(pos.x, pos.y, _homePosition.z);
            transform.localRotation = rot;
            transform.localScale = new Vector3(_baseScale.x * scaleX, _baseScale.y * scaleY, _baseScale.z);
            ApplyFlip(flip);
        }

        // ------------------------------------------------------------ animasyonlar

        private void AnimateIdleSway(float motion, float degrees, float period, ref Quaternion rot)
        {
            float sway = StaffLifeMath.SwayDegrees(_time, _phase, degrees, period) * motion;
            rot = _baseRotation * Quaternion.Euler(0f, 0f, sway);
        }

        private void AnimateDealer(float dt, float motion, bool reduceMotion, ref Vector3 pos, ref Quaternion rot)
        {
            float sway = StaffLifeMath.SwayDegrees(_time, _phase, StaffLifeMath.DealerSwayDegrees,
                StaffLifeMath.DealerSwayPeriodSeconds) * motion;
            float lean = 0f;
            float dipPixels = 0f;
            if (_dealing)
            {
                _dealElapsed += dt;
                float progress = _dealElapsed / StaffLifeMath.DealDurationSeconds;
                if (progress >= 1f)
                {
                    _dealing = false;
                    _dealElapsed = 0f;
                    _dealTimer = StaffLifeMath.DealInterval(
                        CrowdWalkMath.Hash01(_seed, ++_dealSalt));
                }
                else
                {
                    lean = StaffLifeMath.DealLeanDegrees(progress, motion);
                    dipPixels = StaffLifeMath.DealDipPixels(progress, motion);
                }
            }
            else
            {
                _dealTimer -= dt;
                if (_dealTimer <= 0f)
                {
                    _dealing = true;
                    _dealElapsed = 0f;
                    if (!reduceMotion) SpawnCard();
                }
            }
            float dipWorld = dipPixels * _worldPerPixel;
            pos = _homePosition + new Vector3(0f, dipWorld, 0f);
            rot = _baseRotation * Quaternion.Euler(0f, 0f, sway + lean);
        }

        private void AnimateWaiter(float dt, float motion, bool reduceMotion, ref Vector3 pos, ref Quaternion rot,
            ref float scaleX, ref float scaleY, ref bool flip)
        {
            float sway = StaffLifeMath.SwayDegrees(_time, _phase, StaffLifeMath.WaiterSwayDegrees,
                StaffLifeMath.WaiterSwayPeriodSeconds) * motion;
            // Reduce Motion devriye mesafesini de genlik çarpanıyla kısar (≥%80 azalma).
            Vector3 home = _homePosition;
            Vector3 patrolTarget = _homePosition + (_patrolTarget - _homePosition) * motion;
            if (!_patrolling)
            {
                _patrolTimer -= dt;
                if (_patrolTimer <= 0f)
                {
                    BeginPatrol();
                    patrolTarget = _homePosition + (_patrolTarget - _homePosition) * motion;
                }
                else
                {
                    rot = _baseRotation * Quaternion.Euler(0f, 0f, sway);
                    return;
                }
            }

            if (_patrolPause > 0f)
            {
                _patrolPause -= dt;
                Vector3 restPos = _patrolLeg == 0 ? patrolTarget : home;
                pos = new Vector3(restPos.x, restPos.y, _homePosition.z);
                rot = _baseRotation * Quaternion.Euler(0f, 0f, sway);
                if (_patrolPause <= 0f && _patrolLeg == 0)
                {
                    _patrolLeg = 1;
                    _patrolWalkTime = 0f;
                }
                return;
            }

            _patrolWalkTime += dt;
            float duration = _patrolLeg == 0 ? _patrolOutDuration : _patrolBackDuration;
            float progress = duration > 0.0001f ? Mathf.Clamp01(_patrolWalkTime / duration) : 1f;
            Vector3 from = _patrolLeg == 0 ? home : patrolTarget;
            Vector3 to = _patrolLeg == 0 ? patrolTarget : home;
            Vector3 ground = Vector3.Lerp(from, to, progress);

            float phase = CrowdWalkMath.StepPhaseAt(_patrolWalkTime, _stepPhase);
            // HE-50: bob genliği 2–4 px, dünya ölçeğiyle ölçeklenir; Reduce Motion'da 0.
            float bounceWorld = CrowdWalkMath.WalkBobPixels(phase, 1f, reduceMotion, VenueWorldScale.Factor)
                * _worldPerPixel;
            scaleX = CrowdWalkMath.WalkScaleX(phase, motion);
            scaleY = CrowdWalkMath.WalkScaleY(phase, motion);
            float waddle = CrowdWalkMath.WaddleAngle(phase, motion);
            pos = new Vector3(ground.x, ground.y + bounceWorld, _homePosition.z);
            rot = _baseRotation * Quaternion.Euler(0f, 0f, waddle);
            if (Mathf.Abs(to.x - from.x) > 0.05f)
            {
                // Yürüyüş yönüne dön (sprite varsayılanı sağa bakar).
                flip = to.x < from.x;
            }

            if (progress >= 1f)
            {
                if (_patrolLeg == 0)
                {
                    _patrolPause = StaffLifeMath.PatrolLegPauseSeconds;
                }
                else
                {
                    _patrolling = false;
                    _patrolLeg = 0;
                    _patrolTimer = StaffLifeMath.PatrolInterval(
                        CrowdWalkMath.Hash01(_seed, ++_patrolSalt));
                }
            }
        }

        private void AnimateSecurity(float dt, float motion, bool reduceMotion, ref Quaternion rot, ref bool flip)
        {
            float sway = StaffLifeMath.SwayDegrees(_time, _phase, StaffLifeMath.SecuritySwayDegrees,
                StaffLifeMath.SecuritySwayPeriodSeconds) * motion;
            rot = _baseRotation * Quaternion.Euler(0f, 0f, sway);
            if (reduceMotion)
            {
                _headTurning = false;
                return;
            }
            _headTurnTimer -= dt;
            if (_headTurnTimer <= 0f)
            {
                _headTurning = true;
                _headTurnElapsed = 0f;
                _headTurnTimer = StaffLifeMath.HeadTurnInterval(
                    CrowdWalkMath.Hash01(_seed, ++_headTurnSalt));
            }
            if (_headTurning)
            {
                _headTurnElapsed += dt;
                if (StaffLifeMath.HeadTurnActive(_headTurnElapsed, StaffLifeMath.HeadTurnDurationSeconds))
                {
                    flip = !_baseFlipX;
                }
                else
                {
                    _headTurning = false;
                }
            }
        }

        // ------------------------------------------------------------ devriye / kart

        private void BeginPatrol()
        {
            float dir = _baseFlipX ? -1f : 1f;
            Vector3 table;
            if (TryFindNearestTable(_homePosition, out table))
            {
                _patrolTarget = table + new Vector3(0f, -0.35f, 0f);
            }
            else
            {
                _patrolTarget = _homePosition + new Vector3(dir * 0.95f, -0.15f, 0f);
            }
            Vector3 delta = _patrolTarget - _homePosition;
            if (delta.sqrMagnitude < 0.16f)
            {
                _patrolTarget = _homePosition + new Vector3(dir * 0.95f, -0.15f, 0f);
                delta = _patrolTarget - _homePosition;
            }
            float distance = delta.magnitude;
            _patrolOutDuration = StaffLifeMath.PatrolLegDuration(distance, StaffLifeMath.PatrolSpeed);
            _patrolBackDuration = _patrolOutDuration;
            _patrolLeg = 0;
            _patrolPause = 0f;
            _patrolWalkTime = 0f;
            _patrolling = true;
        }

        private void SpawnCard()
        {
            DestroyCard();
            Vector3 from = _homePosition + new Vector3(0f, 0.10f, 0f);
            Vector3 to = ResolveDealTarget();
            _card = new GameObject("StaffDealCard");
            Transform parent = transform.parent;
            if (parent != null) _card.transform.SetParent(parent, false);
            _card.transform.position = new Vector3(from.x, from.y, 0f);
            _cardRenderer = _card.AddComponent<SpriteRenderer>();
            _cardRenderer.sprite = GetCardSprite();
            _cardRenderer.sortingLayerName = "Default";
            _cardRenderer.sortingOrder = VenueSorting.ClampBelowUi(_sortingOrder + 4);
            _cardRenderer.color = Color.white;
            _cardFrom = from;
            _cardTo = to;
            _cardElapsed = 0f;
        }

        private Vector3 ResolveDealTarget()
        {
            Vector3 table;
            Vector3 fallback = _homePosition + new Vector3(0f, -0.55f, 0f);
            if (!TryFindNearestTable(_homePosition, out table)) return fallback;
            Vector3 target = table + new Vector3(0f, 0.10f, 0f);
            Vector3 delta = target - _homePosition;
            Vector3 flat = new Vector3(delta.x, delta.y, 0f);
            if (flat.sqrMagnitude < 0.04f) return fallback;
            const float maxReach = 1.3f;
            if (flat.magnitude > maxReach)
            {
                target = _homePosition + flat.normalized * maxReach;
            }
            return target;
        }

        private void UpdateCard(float dt, bool reduceMotion)
        {
            if (_card == null) return;
            if (reduceMotion)
            {
                DestroyCard();
                return;
            }
            _cardElapsed += dt;
            float progress = _cardElapsed / StaffLifeMath.CardFlightSeconds;
            if (progress >= 1f)
            {
                DestroyCard();
                return;
            }
            Vector3 p = StaffLifeMath.CardPosition(_cardFrom, _cardTo, progress);
            _card.transform.position = new Vector3(p.x, p.y, 0f);
            if (_cardRenderer != null)
            {
                float alpha = StaffLifeMath.CardFade(progress);
                _cardRenderer.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        private void DestroyCard()
        {
            if (_card != null)
            {
                if (Application.isPlaying) Destroy(_card);
                else DestroyImmediate(_card);
            }
            _card = null;
            _cardRenderer = null;
        }

        private static bool TryFindNearestTable(Vector3 from, out Vector3 best)
        {
            best = Vector3.zero;
            float bestSq = float.MaxValue;
            bool found = false;
            ItemPlacementView[] views = FindObjectsByType<ItemPlacementView>(FindObjectsInactive.Exclude);
            for (int i = 0; i < views.Length; i++)
            {
                ItemPlacementView view = views[i];
                if (view == null) continue;
                if (!StaffLifeMath.IsTableObjectName(view.gameObject.name)) continue;
                Vector3 p = view.transform.position;
                float dx = p.x - from.x;
                float dy = p.y - from.y;
                float d = dx * dx + dy * dy;
                if (d < bestSq)
                {
                    bestSq = d;
                    best = p;
                    found = true;
                }
            }
            return found;
        }

        // ------------------------------------------------------------ yardımcılar

        private void DisableLegacyBob()
        {
            CrowdIdleBob bob = GetComponent<CrowdIdleBob>();
            if (bob != null) bob.enabled = false;
        }

        private void ApplyFlip(bool faceLeft)
        {
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.flipX = faceLeft;
        }

        private static float ResolveWorldPerPixel()
        {
            Camera cam = Camera.main;
            if (cam == null) return CrowdLifeMath.PixelsToWorld(1f, 1080f, 5f);
            return CrowdLifeMath.PixelsToWorld(1f, Screen.height, cam.orthographicSize);
        }

        private static Sprite GetCardSprite()
        {
            if (_cardSprite != null) return _cardSprite;
            var tex = new Texture2D(4, 2, TextureFormat.RGBA32, false);
            tex.name = "StaffLifeCardTex";
            tex.filterMode = FilterMode.Point;
            var pixels = new Color32[8];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            _cardSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 2f), new Vector2(0.5f, 0.5f), 40f);
            _cardSprite.name = "StaffLifeCard";
            return _cardSprite;
        }
    }
}
