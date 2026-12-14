using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Katmanli karakter gorunumu. Sprite'lar Resources/ContentCatalog
    /// uzerinden degil, SO referanslarindan gelir: baz/yuz
    /// CharacterAppearanceSet'ten, sac/kiyafet Outfit SO'larindan
    /// (LayerSprite). Tum katmanlar ayni 3:4 canvas'ta ust uste biner
    /// (ART_REQUESTS chr_player_*). Sorting order sabittir:
    /// base(tint=ten) &lt; bottom &lt; fullbody &lt; top &lt; shoes &lt; face &lt;
    /// hair &lt; hat &lt; eyewear &lt; accessory. Kiyafet yakasi/etegi yuz
    /// ozelliklerinin altinda kalir (yaka cene/agzi kapatmaz); sac
    /// alna ve omuzlara dokulen on tutamlariyla kiyafetin ustundedir;
    /// sapka sacin, gozluk yuz/sacin ustunde kalir.
    /// Ten tint'i base renderer.color ile uygulanir; deri piksellerine
    /// ozel tint import asamasinin isidir (baz sprite su an orta tondadir).
    /// </summary>
    public class LayeredCharacterView : MonoBehaviour
    {
        public const int BaseSortingOrder = 0;
        public const int BottomSortingOrder = 1;
        public const int FullBodySortingOrder = 2;
        public const int TopSortingOrder = 3;
        public const int ShoesSortingOrder = 4;
        public const int FaceSortingOrder = 5;
        public const int HairSortingOrder = 6;
        public const int HatSortingOrder = 7;
        public const int EyewearSortingOrder = 8;
        public const int AccessorySortingOrder = 9;

        [SerializeField] private CharacterAppearanceSet appearanceSet;

        [SerializeField] private SpriteRenderer baseRenderer;
        [SerializeField] private SpriteRenderer faceRenderer;
        [SerializeField] private SpriteRenderer hairRenderer;
        [SerializeField] private SpriteRenderer bottomRenderer;
        [SerializeField] private SpriteRenderer outfitRenderer;
        [SerializeField] private SpriteRenderer topRenderer;
        [SerializeField] private SpriteRenderer shoesRenderer;
        [SerializeField] private SpriteRenderer hatRenderer;
        [SerializeField] private SpriteRenderer eyewearRenderer;
        [SerializeField] private SpriteRenderer accessoryRenderer;

        // Arayuz (uGUI) onizlemesi: Canvas altindaki katman Image'lari.
        // Atanirsa ayni sprite secimi Image'lara da yazilir; atanmazsa
        // yalnizca SpriteRenderer katmanlari kullanilir (dunya gorunumu).
        [SerializeField] private Image baseImage;
        [SerializeField] private Image faceImage;
        [SerializeField] private Image hairImage;
        [SerializeField] private Image bottomImage;
        [SerializeField] private Image outfitImage;
        [SerializeField] private Image topImage;
        [SerializeField] private Image shoesImage;
        [SerializeField] private Image hatImage;
        [SerializeField] private Image eyewearImage;
        [SerializeField] private Image accessoryImage;

        public CharacterAppearanceSet AppearanceSet
        {
            get { return appearanceSet; }
            set { appearanceSet = value; }
        }

        private void Awake()
        {
            EnsureRenderers();
        }

        /// <summary>
        /// Inspector'da atanmamis katmanlari cocuk GameObject olarak kurar.
        /// Prefab kurulumunda WP8 sahne entegrasyonu renderer'lari atayabilir;
        /// atanirsa sira yine bu sabitlere cekilir.
        /// </summary>
        public void EnsureRenderers()
        {
            baseRenderer = EnsureChild("Base", BaseSortingOrder, baseRenderer);
            bottomRenderer = EnsureChild("Bottom", BottomSortingOrder, bottomRenderer);
            outfitRenderer = EnsureChild("Outfit", FullBodySortingOrder, outfitRenderer);
            topRenderer = EnsureChild("Top", TopSortingOrder, topRenderer);
            shoesRenderer = EnsureChild("Shoes", ShoesSortingOrder, shoesRenderer);
            faceRenderer = EnsureChild("Face", FaceSortingOrder, faceRenderer);
            hairRenderer = EnsureChild("Hair", HairSortingOrder, hairRenderer);
            hatRenderer = EnsureChild("Hat", HatSortingOrder, hatRenderer);
            eyewearRenderer = EnsureChild("Eyewear", EyewearSortingOrder, eyewearRenderer);
            accessoryRenderer = EnsureChild("Accessory", AccessorySortingOrder, accessoryRenderer);
        }

        public void Apply(PlayerState player, IReadOnlyList<Outfit> outfitAssets)
        {
            if (player == null)
            {
                Clear();
                return;
            }

            CharacterGender gender = player.Gender == CharacterGender.Female
                ? CharacterGender.Female
                : CharacterGender.Male;
            int faceIndex = CharacterOptionCatalog.IndexOfFaceId(player.FaceId);
            if (faceIndex < 0) faceIndex = 0;

            ApplyResolved(gender, player.SkinToneId, faceIndex, player.HairId,
                player.EquippedOutfitIds, outfitAssets);
        }

        /// <summary>
        /// Yaratma onizlemesi: taslagin cozulu Id'leriyle ayni katman kurulumu.
        /// Taslak sac + baslangic kiyafeti secimini gosterir.
        /// </summary>
        public void ApplyDraft(CharacterCreationDraft draft, IReadOnlyList<Outfit> outfitAssets)
        {
            if (draft == null)
            {
                Clear();
                return;
            }

            CharacterGender gender = draft.Gender == CharacterGender.Female
                ? CharacterGender.Female
                : CharacterGender.Male;
            var equipped = new List<string>();
            string starterId = draft.ResolvedStarterOutfitId;
            if (!string.IsNullOrEmpty(starterId)) equipped.Add(starterId);

            ApplyResolved(gender, draft.ResolvedSkinToneId, draft.FaceIndex,
                draft.ResolvedHairId, equipped, outfitAssets);
        }

        public void Clear()
        {
            EnsureRenderers();
            SetSprite(baseRenderer, null);
            SetSprite(faceRenderer, null);
            SetSprite(hairRenderer, null);
            SetSprite(bottomRenderer, null);
            SetSprite(outfitRenderer, null);
            SetSprite(topRenderer, null);
            SetSprite(shoesRenderer, null);
            SetSprite(hatRenderer, null);
            SetSprite(eyewearRenderer, null);
            SetSprite(accessoryRenderer, null);
            SyncImages();
        }

        public static Color ComputeSkinTintColor(string skinToneId)
        {
            SkinToneOption option;
            if (!CharacterOptionCatalog.TryGetSkinTone(skinToneId, out option))
            {
                return Color.white;
            }
            return new Color(option.TintR, option.TintG, option.TintB, 1f);
        }

        /// <summary>
        /// Yaratma ekranindaki ten renk ornegi (swatch) icin gercek ten rengi;
        /// tint carpani degil ART_REQUESTS hex'i doner.
        /// </summary>
        public static Color GetSkinToneSwatchColor(int skinToneIndex)
        {
            SkinToneOption option = CharacterOptionCatalog.GetSkinTone(skinToneIndex);
            Color color;
            if (!string.IsNullOrEmpty(option.Hex)
                && ColorUtility.TryParseHtmlString("#" + option.Hex, out color))
            {
                color.a = 1f;
                return color;
            }
            return Color.white;
        }

        public static Sprite FindOutfitSprite(IReadOnlyList<Outfit> outfitAssets, string outfitId)
        {
            Outfit outfit = FindOutfit(outfitAssets, outfitId);
            return outfit != null ? outfit.LayerSprite : null;
        }

        public static Outfit FindOutfit(IReadOnlyList<Outfit> outfitAssets, string outfitId)
        {
            if (outfitAssets == null || string.IsNullOrEmpty(outfitId)) return null;
            for (int i = 0; i < outfitAssets.Count; i++)
            {
                Outfit candidate = outfitAssets[i];
                if (candidate != null && candidate.Id == outfitId) return candidate;
            }
            return null;
        }

        private void ApplyResolved(CharacterGender gender, string skinToneId, int faceIndex,
            string hairId, IReadOnlyList<string> equippedOutfitIds, IReadOnlyList<Outfit> outfitAssets)
        {
            EnsureRenderers();

            baseRenderer.sprite = appearanceSet != null ? appearanceSet.GetBaseSprite(gender) : null;
            baseRenderer.color = ComputeSkinTintColor(skinToneId);

            faceRenderer.sprite = appearanceSet != null ? appearanceSet.GetFaceSprite(faceIndex) : null;
            faceRenderer.color = Color.white;

            hairRenderer.sprite = FindOutfitSprite(outfitAssets, hairId);
            hairRenderer.color = Color.white;

            SetSprite(bottomRenderer, null);
            SetSprite(outfitRenderer, null);
            SetSprite(topRenderer, null);
            SetSprite(shoesRenderer, null);
            SetSprite(hatRenderer, null);
            SetSprite(eyewearRenderer, null);
            SetSprite(accessoryRenderer, null);

            SyncImages();
            if (equippedOutfitIds == null) return;
            foreach (string outfitId in equippedOutfitIds)
            {
                Outfit outfit = FindOutfit(outfitAssets, outfitId);
                if (outfit == null || outfit.LayerSprite == null) continue;

                switch (outfit.Slot)
                {
                    case OutfitSlot.Bottom:
                        bottomRenderer.sprite = outfit.LayerSprite;
                        break;
                    case OutfitSlot.FullBody:
                        outfitRenderer.sprite = outfit.LayerSprite;
                        break;
                    case OutfitSlot.Top:
                        topRenderer.sprite = outfit.LayerSprite;
                        break;
                    case OutfitSlot.Shoes:
                        shoesRenderer.sprite = outfit.LayerSprite;
                        break;
                    case OutfitSlot.Hat:
                        hatRenderer.sprite = outfit.LayerSprite;
                        break;
                    case OutfitSlot.Eyewear:
                        eyewearRenderer.sprite = outfit.LayerSprite;
                        break;
                    case OutfitSlot.Accessory:
                        accessoryRenderer.sprite = outfit.LayerSprite;
                        break;
                    case OutfitSlot.Hair:
                        break;
                }
            }
            SyncImages();
        }

        // SpriteRenderer katmanlarindaki secimi atanmis UI Image'larina yazar.
        private void SyncImages()
        {
            SetImage(baseImage, baseRenderer);
            SetImage(faceImage, faceRenderer);
            SetImage(hairImage, hairRenderer);
            SetImage(bottomImage, bottomRenderer);
            SetImage(outfitImage, outfitRenderer);
            SetImage(topImage, topRenderer);
            SetImage(shoesImage, shoesRenderer);
            SetImage(hatImage, hatRenderer);
            SetImage(eyewearImage, eyewearRenderer);
            SetImage(accessoryImage, accessoryRenderer);
        }

        private static void SetImage(Image image, SpriteRenderer renderer)
        {
            if (image == null) return;
            image.sprite = renderer != null ? renderer.sprite : null;
            image.color = renderer != null ? renderer.color : Color.white;
            image.enabled = image.sprite != null;
            // UI onizlemesinde SpriteRenderer dunya katmani olarak cizilmesin;
            // sprite/color yalnizca yukarida Image'a tasinir. Gorunumu yalnizca
            // Image atanmis ornekte (onizleme) kapatilir; dunya avatarinda
            // Image'lar bos oldugundan renderer davranisi degismez.
            if (renderer != null) renderer.enabled = false;
        }

        private SpriteRenderer EnsureChild(string layerName, int sortingOrder, SpriteRenderer existing)
        {
            if (existing != null)
            {
                existing.sortingOrder = sortingOrder;
                return existing;
            }

            var child = new GameObject(layerName);
            child.transform.SetParent(transform, false);
            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static void SetSprite(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer != null) renderer.sprite = sprite;
        }
    }
}
