using System;
using System.Collections.Generic;
using HouseEdge.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>Altın kazanç patlaması saf fiziği (AD-20 / §10): 12–18 px, 0.5–0.7 sn, yukarı yay.</summary>
    public static class CoinBurstMath
    {
        public const int DefaultCount = 16;
        public const int MaxPooledParticles = 24;
        public const float MinLife = 0.5f;
        public const float MaxLife = 0.7f;
        public const float MinSize = 12f;
        public const float MaxSize = 18f;
        public const float MinUpSpeed = 240f;
        public const float MaxUpSpeed = 420f;
        public const float MaxSideSpeed = 150f;
        public const float Gravity = 900f;
        public const float LossUpSpeed = 190f;
        public const float LossSideSpeed = 110f;
        public const float LossGravity = 1250f;

        public static Color Gold()
        {
            return new Color(0.992f, 0.839f, 0.482f, 1f); // #FDD67B
        }

        public static Color GoldDeep()
        {
            return new Color(0.965f, 0.765f, 0.306f, 1f); // #F6C34E
        }

        public static Color Loss()
        {
            return new Color(1f, 0.549f, 0.451f, 1f); // #FF8C73
        }

        /// <summary>Yerçekimli konum: origin + v*t + 0.5*g*t² (ekran yukarısı +Y).</summary>
        public static Vector2 Position(Vector2 origin, Vector2 velocity, float time, float gravity = Gravity)
        {
            double t = time;
            return new Vector2(
                (float)(origin.x + velocity.x * t),
                (float)(origin.y + velocity.y * t - 0.5 * gravity * t * t));
        }

        public static float Alpha(float progress01)
        {
            if (progress01 <= 0f) return 1f;
            if (progress01 >= 1f) return 0f;
            double t = progress01;
            return (float)((1.0 - t) * (1.0 - 0.35 * t));
        }

        public static float ScaleAt(float progress01)
        {
            double t = progress01 < 0f ? 0.0 : progress01 > 1f ? 1.0 : progress01;
            return (float)(1.15 - 0.55 * t);
        }

        public static float SizeFor(float unit01)
        {
            double u = unit01 < 0f ? 0.0 : unit01 > 1f ? 1.0 : unit01;
            return (float)(MinSize + (MaxSize - MinSize) * u);
        }

        public static float LifeFor(float unit01)
        {
            double u = unit01 < 0f ? 0.0 : unit01 > 1f ? 1.0 : unit01;
            return (float)(MinLife + (MaxLife - MinLife) * u);
        }
    }

    /// <summary>
    /// Havuzlanmış (en fazla 24 Image) UI altın parçacık patlaması. Kazançta 16 altın
    /// yıldız yukarı yay çizer, kayıpta 10 kırmızı parçacık düşer; ilk patlamada
    /// tek seferlik coin sesi çalar. Hedefin kendi RectTransform merkezinden yayılır.
    /// </summary>
    public class CoinBurst : MonoBehaviour
    {
        [SerializeField] private Sprite particleSprite;
        [SerializeField] private bool playSoundOnGain = true;

        private sealed class Piece
        {
            public RectTransform rect;
            public Image image;
            public Vector2 velocity;
            public float gravity;
            public float age;
            public float life;
            public float spin;
            public float size;
            public Color color;
            public bool active;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private Sprite _runtimeSprite;

        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _pieces.Count; i++) if (_pieces[i].active) count++;
                return count;
            }
        }

        public int PooledCount { get { return _pieces.Count; } }

        /// <summary>Altın (veya kayıp) patlaması başlatır; toplam havuz 24'ü geçmez.</summary>
        public void Burst(bool gain, int count = CoinBurstMath.DefaultCount)
        {
            // A11Y18-07: Reduce Motion acikken altin/kayip parcacik patlamasi kapali.
            if (A11ySettings.ReduceMotion) return;
            int wanted = Mathf.Clamp(count, 1, CoinBurstMath.MaxPooledParticles);
            Sprite sprite = particleSprite != null ? particleSprite : ResolveRuntimeSprite();
            for (int i = 0; i < wanted; i++)
            {
                Piece piece = AcquirePiece(sprite);
                float u1 = UnityEngine.Random.value;
                float u2 = UnityEngine.Random.value;
                float u3 = UnityEngine.Random.value;
                float u4 = UnityEngine.Random.value;
                bool loss = !gain;
                float side = Mathf.Lerp(-1f, 1f, u1) * (loss ? CoinBurstMath.LossSideSpeed : CoinBurstMath.MaxSideSpeed);
                float up = loss
                    ? Mathf.Lerp(-CoinBurstMath.LossUpSpeed, 40f, u2)
                    : Mathf.Lerp(CoinBurstMath.MinUpSpeed, CoinBurstMath.MaxUpSpeed, u2);
                piece.velocity = new Vector2(side, up);
                piece.gravity = loss ? CoinBurstMath.LossGravity : CoinBurstMath.Gravity;
                piece.life = CoinBurstMath.LifeFor(u3);
                piece.age = 0f;
                piece.size = CoinBurstMath.SizeFor(u4);
                piece.spin = Mathf.Lerp(-420f, 420f, UnityEngine.Random.value);
                piece.color = loss ? CoinBurstMath.Loss() : (i % 2 == 0 ? CoinBurstMath.Gold() : CoinBurstMath.GoldDeep());
                piece.active = true;
                piece.rect.gameObject.SetActive(true);
                piece.rect.anchoredPosition = Vector2.zero;
                piece.rect.localRotation = Quaternion.identity;
                piece.rect.localScale = Vector3.one;
                piece.image.sprite = sprite;
                piece.image.color = piece.color;
                piece.rect.sizeDelta = new Vector2(piece.size, piece.size);
            }
            if (gain && playSoundOnGain && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCoin();
            }
        }

        private Piece AcquirePiece(Sprite sprite)
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                if (!_pieces[i].active) return _pieces[i];
            }
            if (_pieces.Count >= CoinBurstMath.MaxPooledParticles)
            {
                // Havuz doluysa en yaşlı parçacığı geri dönüştür.
                Piece oldest = _pieces[0];
                for (int i = 1; i < _pieces.Count; i++)
                    if (_pieces[i].age / Mathf.Max(0.01f, _pieces[i].life) > oldest.age / Mathf.Max(0.01f, oldest.life)) oldest = _pieces[i];
                return oldest;
            }
            var obj = new GameObject("Coin_" + _pieces.Count.ToString("00"), typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(transform, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            var image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            image.sprite = sprite;
            obj.SetActive(false);
            var piece = new Piece { rect = rect, image = image, active = false };
            _pieces.Add(piece);
            return piece;
        }

        private void Update()
        {
            if (_pieces.Count == 0) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                if (!piece.active) continue;
                piece.age += dt;
                float progress = piece.age / Mathf.Max(0.01f, piece.life);
                if (progress >= 1f)
                {
                    piece.active = false;
                    piece.rect.gameObject.SetActive(false);
                    continue;
                }
                Vector2 position = CoinBurstMath.Position(Vector2.zero, piece.velocity, piece.age, piece.gravity);
                piece.rect.anchoredPosition = position;
                piece.rect.localRotation = Quaternion.Euler(0f, 0f, piece.spin * piece.age);
                float s = CoinBurstMath.ScaleAt(progress);
                piece.rect.localScale = new Vector3(s, s, 1f);
                Color c = piece.color;
                c.a = CoinBurstMath.Alpha(progress);
                piece.image.color = c;
            }
        }

        private Sprite ResolveRuntimeSprite()
        {
            if (_runtimeSprite != null) return _runtimeSprite;
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            // Dört köşeli yumuşak yıldız/disk.
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f - half) / half);
                    float dy = Mathf.Abs((y + 0.5f - half) / half);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float star = Mathf.Clamp01(1f - (dx * dx + dy * dy) * 1.4f);
                    float disc = Mathf.Clamp01(1f - d);
                    float a = Mathf.Clamp01(star * 0.85f + disc * 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            texture.Apply();
            _runtimeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _runtimeSprite;
        }

        /// <summary>Verilen bileşenin GameObject'inde CoinBurst'ü bulur/oluşturur ve patlatır.</summary>
        public static void SpawnAt(Component anchor, bool gain, int count = CoinBurstMath.DefaultCount)
        {
            if (anchor == null) return;
            CoinBurst burst = anchor.GetComponent<CoinBurst>();
            if (burst == null) burst = anchor.gameObject.AddComponent<CoinBurst>();
            burst.Burst(gain, count);
        }
    }
}
