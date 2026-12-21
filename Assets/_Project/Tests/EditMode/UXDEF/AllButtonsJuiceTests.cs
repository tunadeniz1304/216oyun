using System.Collections.Generic;
using System.Reflection;
using HouseEdge.Managers;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// HE-52 (M11a): Rebuild sonrası Assets/_Project/Prefabs/UI altındaki her prefab'daki
    /// her Button'da basma efekti + tık sesi bileşeni (UiButtonSound; UiJuice.ButtonPress'i
    /// de tetikler) bulunmalı. Prefab'lara elle eklenmez; SceneBuilder Rebuild ekler.
    /// </summary>
    [TestFixture]
    public class AllButtonsJuiceTests
    {
        private const string PrefabsUiFolder = "Assets/_Project/Prefabs/UI";

        [Test]
        public void EveryPrefabButton_HasPressAndClickSoundFeedback()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabsUiFolder });
            Assert.GreaterOrEqual(guids.Length, 20, "UI prefab'lari bulunmali");
            int buttonCount = 0;
            var missing = new List<string>();
            for (int g = 0; g < guids.Length; g++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[g]);
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root == null) continue;
                Button[] buttons = root.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < buttons.Length; i++)
                {
                    Button button = buttons[i];
                    if (button == null) continue;
                    buttonCount++;
                    if (button.GetComponent<UiButtonSound>() == null)
                    {
                        missing.Add(path + ":" + button.name + " (UiButtonSound yok)");
                    }
                }
            }
            Assert.Greater(buttonCount, 0, "En az bir buton bulunmali");
            Assert.AreEqual(0, missing.Count,
                "Basma + tik sesi bileseni eksik butonlar (" + missing.Count + "):\n" + string.Join("\n", missing));
        }

        [Test]
        public void UiButtonSound_HandlesPointerAndKeyboardPress()
        {
            Assert.IsTrue(typeof(IPointerDownHandler).IsAssignableFrom(typeof(UiButtonSound)),
                "UiButtonSound isaretci basmasini dinlemeli");
            Assert.IsTrue(typeof(ISubmitHandler).IsAssignableFrom(typeof(UiButtonSound)),
                "UiButtonSound klavye Enter/Space basmasini dinlemeli");
        }

        [Test]
        public void SameFramePanelOpen_DoesNotRefreshBaseline_AndPlaysSingleClick()
        {
            // R2-01 / R1-01: gercek akis. onceki kareden taban var (ilk butonun OnEnable'i);
            // ayni karede panel tik sesi AudioManager'in tek-atimlik kaynagini calar (pitch
            // degisir); ardindan panelin yeni UiButtonSound.OnEnable'i calisir. OnEnable
            // kosulsuz CaptureAudioBaselineNow() cagirirsan taban yenilenir, "taban sonrasi
            // ses caldi" false olur ve test kalir.
            const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;
            const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

            PropertyInfo instanceProp = typeof(AudioManager).GetProperty("Instance",
                BindingFlags.Static | BindingFlags.Public);
            Assert.IsTrue(instanceProp != null, "AudioManager.Instance bulunmali");
            MethodInfo instanceSetter = instanceProp != null ? instanceProp.GetSetMethod(true) : null;
            Assert.IsTrue(instanceSetter != null, "AudioManager.Instance setter'i bulunmali");
            MethodInfo resetStatics = typeof(UiButtonSound).GetMethod("ResetStatics", StaticNonPublic);
            MethodInfo onEnable = typeof(UiButtonSound).GetMethod("OnEnable", InstanceNonPublic);
            MethodInfo anyPlayedSinceBaseline = typeof(UiButtonSound).GetMethod(
                "AnyAudioPlayedSinceBaseline", StaticNonPublic);
            FieldInfo hasBaselineField = typeof(UiButtonSound).GetField("_hasBaseline", StaticNonPublic);
            Assert.IsTrue(resetStatics != null, "UiButtonSound.ResetStatics bulunmali");
            Assert.IsTrue(onEnable != null, "UiButtonSound.OnEnable bulunmali");
            Assert.IsTrue(anyPlayedSinceBaseline != null, "UiButtonSound.AnyAudioPlayedSinceBaseline bulunmali");
            Assert.IsTrue(hasBaselineField != null, "UiButtonSound._hasBaseline bulunmali");

            AudioManager previousInstance = AudioManager.Instance;
            GameObject audioRoot = null;
            GameObject firstButton = null;
            GameObject panelButton = null;
            try
            {
                resetStatics.Invoke(null, null);

                audioRoot = new GameObject("UiButtonSoundBaselineProbe_Audio");
                AudioManager manager = audioRoot.AddComponent<AudioManager>();
                AudioSource baselineSource = audioRoot.AddComponent<AudioSource>();
                baselineSource.playOnAwake = false;
                baselineSource.loop = false;
                baselineSource.pitch = 1f;
                AudioSource panelSource = audioRoot.AddComponent<AudioSource>();
                panelSource.playOnAwake = false;
                panelSource.loop = false;
                panelSource.pitch = 1f;
                instanceSetter.Invoke(null, new object[] { manager });

                // Ilk buton: gercek OnEnable tabani alir.
                firstButton = new GameObject("UiButtonSoundBaselineProbe_First");
                firstButton.AddComponent<Button>();
                UiButtonSound firstSound = firstButton.AddComponent<UiButtonSound>();
                onEnable.Invoke(firstSound, null);
                Assert.IsTrue((bool)hasBaselineField.GetValue(null), "ilk OnEnable tabani almali");
                Assert.IsFalse((bool)anyPlayedSinceBaseline.Invoke(null, null),
                    "taban alindigi anda ses calinmis olmamali");

                // Ayni karede panel tiki: AudioManager'in tek-atimlik kaynagi pitch degistirir.
                panelSource.pitch = 1.04f;
                Assert.IsTrue((bool)anyPlayedSinceBaseline.Invoke(null, null),
                    "pitch degisince taban sonrasi ses gorulmeli");

                // Ayni karede acilan panelin yeni butonu: OnEnable tabani YENILEMEMELI.
                panelButton = new GameObject("UiButtonSoundBaselineProbe_Panel");
                panelButton.AddComponent<Button>();
                UiButtonSound panelSound = panelButton.AddComponent<UiButtonSound>();
                onEnable.Invoke(panelSound, null);

                Assert.IsTrue((bool)hasBaselineField.GetValue(null), "taban korunmali");
                Assert.IsTrue((bool)anyPlayedSinceBaseline.Invoke(null, null),
                    "panel OnEnable'i ayni karede calan sesi tabana yazip gizlememeli (R1-01)");
                Assert.IsFalse(UiButtonSound.ShouldPlayOwnClick(true, true),
                    "panel sesi ayni karede gorulunce kendi tiki atlanmali");
                Assert.IsTrue(UiButtonSound.ShouldPlayOwnClick(true, false),
                    "panel sesi yoksa kendi tik sesi calinmali");
                Assert.IsTrue(UiButtonSound.ShouldCaptureBaselineOnEnable(false),
                    "taban yoksa bir kez alinmali");
                Assert.IsFalse(UiButtonSound.ShouldCaptureBaselineOnEnable(true),
                    "taban varken OnEnable/Start tabani yenilememeli");
                Assert.IsFalse(UiButtonSound.ShouldAbsorbHoverSelect(true, true),
                    "panel sesi varsa hover tabani emmemeli");
                Assert.IsTrue(UiButtonSound.ShouldAbsorbHoverSelect(true, false),
                    "yalniz hover sesi varsa taban emilmeli");
                Assert.IsTrue(UiButtonSound.ShouldAbsorbHoverSelect(false, false),
                    "taban yoksa hover sonrasi taban alinmali");
            }
            finally
            {
                if (panelButton != null) Object.DestroyImmediate(panelButton);
                if (firstButton != null) Object.DestroyImmediate(firstButton);
                if (audioRoot != null) Object.DestroyImmediate(audioRoot);
                resetStatics.Invoke(null, null);
                instanceSetter.Invoke(null, new object[] { previousInstance });
            }
        }

        [Test]
        public void CardLift_PressScaleOne_RunsUiJuice_ButPressScaleBelowOne_DoesNotDoubleScale()
        {
            var go = new GameObject("TabCardProbe", typeof(RectTransform));
            try
            {
                go.AddComponent<Button>();
                UiCardLift lift = go.AddComponent<UiCardLift>();
                lift.ConfigureHover(null, Color.white, 1f);

                Assert.IsFalse(UiButtonSound.CardLiftAnimatesPress(lift),
                    "pressScale=1 UiCardLift basmada olcek oynatmaz");
                Assert.IsTrue(UiButtonSound.ShouldRunJuicePress(false, UiButtonSound.CardLiftAnimatesPress(lift), false),
                    "pressScale=1 kartta UiJuice basma efekti calismali (R1-02)");

                lift.ConfigureHover(null, Color.white, 0.97f);

                Assert.IsTrue(UiButtonSound.CardLiftAnimatesPress(lift),
                    "pressScale<1 UiCardLift basmada olcek oynatir");
                Assert.IsFalse(UiButtonSound.ShouldRunJuicePress(false, UiButtonSound.CardLiftAnimatesPress(lift), false),
                    "pressScale<1 kartta cift olcek olmamali (UiJuice atlanir)");

                Assert.IsTrue(UiButtonSound.ShouldRunJuicePress(false, false, false),
                    "basmada olcek oynatan bilesen yoksa UiJuice calisir");
                Assert.IsFalse(UiButtonSound.ShouldRunJuicePress(true, false, false),
                    "UiButtonHover basmada olcek oynatiyorsa UiJuice atlanir");
                Assert.IsFalse(UiButtonSound.ShouldRunJuicePress(false, false, true),
                    "UiPressPop basmada olcek oynatiyorsa UiJuice atlanir");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
