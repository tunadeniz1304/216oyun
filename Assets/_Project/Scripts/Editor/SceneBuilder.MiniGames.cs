#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace HouseEdge.Editor
{
    /// <summary>
    /// Sahne/prefab kurulumunu kodla yapan idempotent builder (menü:
    /// House Edge/Build/Rebuild All Scenes). Bilinen kökler (Canvas,
    /// EventSystem, Systems, Main Camera, Global Light 2D) her koşuda
    /// silinip yeniden kurulur; UI prefab'ları Assets/_Project/Prefabs/UI/
    /// altında aynı isimlerle yenilenir. Katalog, fontlar, sprite ve ses
    /// klipleri AssetDatabase yolundan bulunur; bulunamazsa uyarı verilir
    /// ama kurulum çökmeden tamamlanır.
    ///
    /// Canvas: 1920×1080 referans, ScaleWithScreenSize, match 0.5 (D-17).
    /// EventSystem: InputSystemUIInputModule (yeni Input System).
    /// Venue ızgarası: Grid cellSize (1, 0.5) izometrik taban.
    /// </summary>
    public static partial class SceneBuilder
    {

        private static void BuildMiniGameHostPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<MiniGamePlayerHost>();
            Child(root, "HiLoView", typeof(RectTransform)).AddComponent<HiLoView>();
            Child(root, "RouletteView", typeof(RectTransform)).AddComponent<RouletteView>();
            Child(root, "SlotView", typeof(RectTransform)).AddComponent<SlotView>();
            Child(root, "BlackjackView", typeof(RectTransform)).AddComponent<BlackjackView>();

            // BUG-16: modal karartma + opak panel (plan yazilari sizmaz).
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "MiniGamePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-580f, -400f), new Vector2(580f, 400f));
            MakeText(ctx, panel, "TitleText", "Hi-Lo", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 14f, 52f);
            MakeText(ctx, panel, "CashText", "", 24f, TextAlignmentOptions.Right, false);
            PlaceSectionText(panel.transform.Find("CashText"), 820f, 20f, 320f, 40f);

            string[] kinds = { "KindHiLoButton", "KindRouletteButton", "KindSlotButton", "KindBlackjackButton" };
            string[] kindLabels = { "Hi-Lo", "Roulette", "Slot", "Blackjack" };
            for (int i = 0; i < kinds.Length; i++)
            {
                MakeButton(ctx, panel, kinds[i], kindLabels[i], 24f);
                PlaceFixed(panel.transform.Find(kinds[i]).gameObject, 40f + i * 200f, 130f, 180f, 52f);
            }

            MakeText(ctx, panel, "BetLabel", "Bet", 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find("BetLabel").gameObject, 40f, 220f, 80f, 40f);
            var betObj = Child(panel, "BetInput", typeof(RectTransform), typeof(Image));
            PlaceFixed(betObj, 130f, 260f, 200f, 52f);
            betObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var betInput = betObj.AddComponent<TMP_InputField>();
            betInput.text = "50";
            betInput.textComponent = MakeInputText(ctx, betObj.transform);

            var rouletteSection = Section(panel, "RouletteBetSection", 285f, 115f);
            MakeText(ctx, rouletteSection, "RouletteBetLabel", "Roulette bet (red, black, even, odd, 17...)", 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(rouletteSection.transform.Find("RouletteBetLabel").gameObject, 360f, 40f, 560f, 36f);
            var rbObj = Child(rouletteSection, "RouletteBetInput", typeof(RectTransform), typeof(Image));
            PlaceFixed(rbObj, 360f, 84f, 320f, 48f);
            rbObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var rbInput = rbObj.AddComponent<TMP_InputField>();
            rbInput.text = "red";
            rbInput.textComponent = MakeInputText(ctx, rbObj.transform);

            MakeButton(ctx, panel, "StartButton", "Sit down", 24f);
            PlaceFixed(panel.transform.Find("StartButton").gameObject, 940f, 260f, 180f, 52f);
            MakeButton(ctx, panel, "CloseButton", "Leave table", 24f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 940f, 700f, 180f, 52f);

            var cardObj = Child(panel, "CardImage", typeof(RectTransform), typeof(Image));
            PlaceFixed(cardObj, 40f, 495f, 120f, 160f);
            var cardImage = cardObj.GetComponent<Image>();
            cardImage.color = new Color(0.92f, 0.90f, 0.84f, 1f);
            Sprite cardBack = FindSprite(ctx, "card_back_ai_a", "card_back", "playing_card_back");
            if (cardBack != null) cardImage.sprite = cardBack;

            MakeText(ctx, panel, "TableText", "", 26f, TextAlignmentOptions.TopLeft, false);
            PlaceSectionText(panel.transform.Find("TableText"), 200f, 415f, 720f, 72f);

            // UX-C görsel masa şeridi: host açılışında VisualMiniGameViews
            // bu köklerin altına kart/çark/makara öğelerini kurar.
            var visualRoot = Child(panel, "VisualTableRoot", typeof(RectTransform));
            PlaceFixed(visualRoot, 200f, 495f, 720f, 160f);
            visualRoot.AddComponent<VisualMiniGameViews>();
            var chipsRoot = Child(panel, "BetChipsRoot", typeof(RectTransform));
            PlaceFixed(chipsRoot, 340f, 260f, 600f, 52f);

            AddVerticalList(panel, "ActionsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(200f, -730f), new Vector2(-240f, -665f));
            MakeText(ctx, panel, "ResultText", "", 26f, TextAlignmentOptions.TopLeft, false, new Color(0.65f, 1f, 0.75f));
            PlaceSectionText(panel.transform.Find("ResultText"), 40f, 738f, 880f, 44f);

            FillMiniGameCardSprites(root.GetComponent<MiniGamePlayerHost>());
        }

        // H-10: kart sprite'ları Art/Cards klasöründen host'un seri alanına yazılır
        // (çalışma anı sözlüğü prefab'da kaybolduğu için dizi kalıcı taşınır).
        private static void FillMiniGameCardSprites(MiniGamePlayerHost host)
        {
            if (host == null) return;
            const string cardsFolder = "Assets/_Project/Art/Cards";
            if (!AssetDatabase.IsValidFolder(cardsFolder))
            {
                Debug.LogWarning("[SceneBuilder] Kart klasörü yok: " + cardsFolder);
                return;
            }
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { cardsFolder });
            var sprites = new List<UnityEngine.Object>();
            Sprite back = null;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                sprites.Add(sprite);
                if (sprite.name == "card_back") back = sprite;
            }
            sprites.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            // AI kart arkasi (840x1200) varsa Kenney 64px yerine onu kullan.
            var aiBack = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Generated/card_back_ai_a.png");
            if (aiBack != null) back = aiBack;
            var serialized = new SerializedObject(host);
            SerializedProperty property = serialized.FindProperty("cardSprites");
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] MiniGamePlayerHost.cardSprites alanı bulunamadı.");
                return;
            }
            property.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
            SerializedProperty backProperty = serialized.FindProperty("cardBackSprite");
            if (backProperty != null) backProperty.objectReferenceValue = back;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI MakeInputText(BuilderContext ctx, Transform parent)
        {
            var obj = Child(parent, "Text", typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 4f);
            rect.offsetMax = new Vector2(-12f, -4f);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 26f;
            tmp.color = TextColor;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            return tmp;
        }
    }
}
#endif
