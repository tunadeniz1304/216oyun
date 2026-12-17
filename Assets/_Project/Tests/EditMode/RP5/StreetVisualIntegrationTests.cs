using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.RP5
{
    /// <summary>
    /// Sokak sahnesi görsel entegrasyon düzeltmeleri: prop'lar karakter ve
    /// diorama ölçeğine oranlı, iki katmanlı temas gölgesiyle zemine basıyor,
    /// ad plaketleri prop tabanının hemen altında duruyor, tooltip kartı kendi
    /// kümesinin üstünde konumlanıyor ve tutorial balonu hiçbir etiketi örtmüyor.
    /// </summary>
    public class StreetVisualIntegrationTests
    {
        private static readonly GameKind[] Kinds =
        {
            GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard
        };

        [Test]
        public void Props_ScaleConsistentlyWithCharactersAndDiorama()
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(Kinds[i]);
                float propHeight = s.PropVisibleRect.height;
                float npcHeight = s.NpcVisibleRect.height;
                Assert.GreaterOrEqual(propHeight, 90f, Kinds[i] + " prop çok küçük");
                Assert.LessOrEqual(propHeight, 176f, Kinds[i] + " prop dev/pastel görünecek kadar büyük");
                if (Kinds[i] == GameKind.HighCard)
                {
                    Assert.That(propHeight, Is.InRange(145f, 170f), "sokak lambası karakterden uzun, bina kapılarıyla orantılı");
                }
                else
                {
                    Assert.That(propHeight, Is.InRange(90f, 135f), Kinds[i] + " tezgah/duvar chibi boyuna yakın");
                    Assert.GreaterOrEqual(propHeight, npcHeight * 0.8f, Kinds[i] + " prop karakterin yanında ezik kalmamalı");
                }
                Assert.LessOrEqual(propHeight, npcHeight * 1.8f, Kinds[i] + " prop karakterin iki katını geçmemeli");
                // Görünür içerik, tuval kutusunun makul bölümünü doldurur (boşlukla ölçek yanılgısı yok).
                Assert.GreaterOrEqual(s.PropVisibleRect.height / Mathf.Max(1f, s.PropRect.height), 0.70f,
                    Kinds[i] + " prop sınır kutusu görünür içerikle dolu");
            }
        }

        [Test]
        public void GroundContact_HasTwoLayerShadowAndAnchoredBase()
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(Kinds[i]);
                // Prop: geniş yumuşak gölge + dar/koyu temas çekirdeği.
                Assert.Less(s.PropContactRect.width, s.PropShadowRect.width, Kinds[i] + " temas çekirdeği dar olmalı");
                Assert.Less(s.PropContactRect.height, s.PropShadowRect.height, Kinds[i] + " temas çekirdeği ince olmalı");
                Assert.AreEqual(s.PropGround.x, s.PropShadowRect.center.x, 0.05f);
                Assert.AreEqual(s.PropGround.x, s.PropContactRect.center.x, 0.05f);
                Assert.LessOrEqual(s.PropShadowRect.yMin, s.PropGround.y, Kinds[i] + " prop gölgesi tabanın arkasında");
                Assert.GreaterOrEqual(s.PropShadowRect.yMax, s.PropGround.y, Kinds[i] + " prop gölgesi tabanın önünde");
                Assert.LessOrEqual(s.PropContactRect.yMin, s.PropGround.y, Kinds[i] + " temas çekirdeği tabanda");
                Assert.GreaterOrEqual(s.PropContactRect.yMax, s.PropGround.y, Kinds[i] + " temas çekirdeği tabanda");
                Assert.IsTrue(Contains(s.PropShadowRect, s.PropContactRect), Kinds[i] + " temas çekirdeği yumuşak gölgenin içinde");
                // NPC: aynı iki katmanlı temas.
                Assert.Less(s.NpcContactRect.width, s.NpcShadowRect.width, Kinds[i] + " NPC temas çekirdeği dar");
                Assert.Less(s.NpcContactRect.height, s.NpcShadowRect.height, Kinds[i] + " NPC temas çekirdeği ince");
                Assert.AreEqual(s.NpcGround.x, s.NpcContactRect.center.x, 0.05f);
                Assert.LessOrEqual(s.NpcContactRect.yMin, s.NpcGround.y, Kinds[i] + " NPC temas çekirdeği ayakta");
                Assert.GreaterOrEqual(s.NpcContactRect.yMax, s.NpcGround.y, Kinds[i] + " NPC temas çekirdeği ayakta");
                Assert.IsTrue(Contains(s.NpcShadowRect, s.NpcContactRect), Kinds[i] + " NPC temas çekirdeği yumuşak gölgenin içinde");
            }
            Assert.Less(StreetLayout.NecmiContactRect.width, StreetLayout.NecmiShadowRect.width);
            Assert.IsTrue(Contains(StreetLayout.NecmiShadowRect, StreetLayout.NecmiContactRect));
            Assert.AreEqual(690f, StreetLayout.NecmiContactRect.center.y, 0.05f);
        }

        [Test]
        public void Labels_SitGroundedUnderFeet_NotFloatingUiChips()
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(Kinds[i]);
                float ground = Mathf.Max(s.PropGround.y, s.NpcGround.y);
                float gap = s.LabelRect.y - ground;
                Assert.GreaterOrEqual(gap, 4f, Kinds[i] + " etiket prop/NPC tabanına çok yakın/üstünde");
                Assert.LessOrEqual(gap, 26f, Kinds[i] + " etiket zeminden kopuk/havada asılı");
                // Plaket yatayda prop+NPC kümesinin altında kalır.
                float clusterLeft = Mathf.Min(s.PropVisibleRect.xMin, s.NpcVisibleRect.xMin);
                float clusterRight = Mathf.Max(s.PropVisibleRect.xMax, s.NpcVisibleRect.xMax);
                Assert.GreaterOrEqual(s.LabelRect.center.x, clusterLeft - 40f, Kinds[i] + " etiket kümeden kopuk değil");
                Assert.LessOrEqual(s.LabelRect.center.x, clusterRight + 40f, Kinds[i] + " etiket kümeden kopuk değil");
            }
            float necmiGap = StreetLayout.NecmiLabelRect.y - StreetLayout.NecmiNpcVisibleRect.yMax;
            Assert.That(necmiGap, Is.InRange(4f, 26f), "Necmi plaketi de ayak hizasının hemen altında");
            Assert.AreEqual(StreetLayout.NecmiNpcVisibleRect.center.x, StreetLayout.NecmiLabelRect.center.x, 1f);
        }

        [Test]
        public void PlaqueStyle_HasReadableContrastAndGroundedPin()
        {
            float contrast = UiTheme.ContrastRatio(StreetLayout.PlaqueTextColor, StreetLayout.PlaqueFillColor);
            Assert.GreaterOrEqual(contrast, 4.5f, "plaket yazısı lacivert zeminde okunur: " + contrast.ToString("0.00"));
            Assert.That(StreetLayout.LabelPinSize, Is.InRange(8f, 12f), "plaket çivisi küçük ve ölçülü");
            Assert.Greater(StreetLayout.PlaqueFillColor.a, 0.85f, "plaket zemini opak sayılır");
        }

        [Test]
        public void Tooltips_SitOverTheirOwnCluster_NotFarAwayCards()
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(Kinds[i]);
                Assert.GreaterOrEqual(s.PropVisibleRect.yMin - s.TooltipRect.yMax, 0f,
                    Kinds[i] + " tooltip kendi prop'una binmez");
                Assert.LessOrEqual(s.PropVisibleRect.yMin - s.TooltipRect.yMax, 140f,
                    Kinds[i] + " tooltip kendi kümesinin makul yakınında");
                float clusterLeft = Mathf.Min(s.PropVisibleRect.xMin, s.NpcVisibleRect.xMin);
                float clusterRight = Mathf.Max(s.PropVisibleRect.xMax, s.NpcVisibleRect.xMax);
                Assert.IsTrue(s.TooltipRect.xMax >= clusterLeft + 20f && s.TooltipRect.xMin <= clusterRight - 20f,
                    Kinds[i] + " tooltip yatayda kendi kümesinin üstünde");
            }
        }

        [Test]
        public void TutorialBubble_NeverCoversLabelsTooltipsPropsOrNpcs()
        {
            Rect bubble = StreetLayout.BubbleRect;
            Assert.IsFalse(HudLayout.Overlaps(bubble, StreetLayout.NecmiLabelRect), "balon Necmi plaketini örtmez");
            Assert.IsFalse(HudLayout.Overlaps(bubble, StreetLayout.NecmiNpcVisibleRect));
            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(Kinds[i]);
                Assert.IsFalse(HudLayout.Overlaps(bubble, s.LabelRect), Kinds[i] + " etiketi tutorial kutusunun altında değil");
                Assert.IsFalse(HudLayout.Overlaps(bubble, s.TooltipRect), Kinds[i] + " tooltip tutorial kutusunun altında değil");
                Assert.IsFalse(HudLayout.Overlaps(bubble, s.PropVisibleRect), Kinds[i] + " prop tutorial kutusunun altında değil");
                Assert.IsFalse(HudLayout.Overlaps(bubble, s.NpcVisibleRect), Kinds[i] + " NPC tutorial kutusunun altında değil");
            }
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            const float eps = 0.05f;
            return inner.xMin >= outer.xMin - eps && inner.xMax <= outer.xMax + eps
                && inner.yMin >= outer.yMin - eps && inner.yMax <= outer.yMax + eps;
        }
    }
}
