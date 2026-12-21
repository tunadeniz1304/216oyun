using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// HE-18 (M12) R2-03 koruma testi: Venue color grading ve Global Light 2D
    /// zincirinin üretilen asset/sahne çıktısında eksiksiz kaldığını doğrular.
    /// Sahneleri Unity'de açmaz; yalnız YAML/metin okur, dosyaları değiştirmez.
    /// CRLF/LF farkına dayanıklıdır. Asset'ler Rebuild All Scenes ile üretilir;
    /// Rebuild öncesi bu testlerin kırmızı olması beklenir.
    /// </summary>
    [TestFixture]
    public class VenueLightingGuardTests
    {
        private const string RendererAssetPath = "Assets/_Project/Settings/HouseEdge2DRenderer.asset";
        private const string VenueProfilePath = "Assets/_Project/Settings/HouseEdgeVenueVolume.asset";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string VenueSceneFile = "Venue.unity";

        // URP 17.7.0 Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset
        private const string PostProcessDataGuid = "41439944d30ece34e96484bdb6645b55";
        // Paket script GUID'leri: Volume, VolumeProfile, ColorAdjustments, SplitToning, Light2D,
        // UniversalAdditionalCameraData (Unity 6000.7 / URP 17.7.0).
        private const string VolumeScriptGuid = "172515602e62fb746b5d573b38a5fe58";
        private const string VolumeProfileScriptGuid = "d7fd9488000d3734a9e00ee676215985";
        private const string ColorAdjustmentsScriptGuid = "66f335fb1ffd8684294ad653bf1c7564";
        private const string SplitToningScriptGuid = "70afe9e12c7a7ed47911bb608a23a8ff";
        private const string Light2DScriptGuid = "073797afb82c5a1438f328866b10b3f0";
        private const string AdditionalCameraDataScriptGuid = "a79441f348de89743a2939f4d699eac1";

        private const string VolumeObjectName = "Venue Volume";
        private const string GlobalLightObjectName = "Global Light 2D";
        private const string MainCameraObjectName = "Main Camera";
        private const float ColorTolerance = 0.002f;
        private const float IntensityTolerance = 0.001f;
        private const string RebuildHint =
            "Unity'de House Edge > Build > Rebuild All Scenes çalıştırıp değişen sahne/asset'i commit'leyin.";

        private sealed class YamlDocument
        {
            public int ClassId;
            public long FileId;
            public string Text;
        }

        private static string RepoRoot()
        {
            string envRoot = Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            if (!string.IsNullOrEmpty(envRoot)) return envRoot;

            string dir = Directory.GetCurrentDirectory();
            for (int depth = 0; depth < 12 && !string.IsNullOrEmpty(dir); depth++)
            {
                if (File.Exists(Path.Combine(dir, "Assets", "_Project", "Scenes", VenueSceneFile)))
                    return dir;
                dir = Path.GetDirectoryName(dir);
            }
            return ".";
        }

        private static string NormalizeNewlines(string text)
        {
            return text.Replace("\r\n", "\n").Replace('\r', '\n');
        }

        private static string ReadProjectFile(string relativePath)
        {
            string path = Path.Combine(RepoRoot(), relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path))
            {
                Assert.Fail("Dosya bulunamadı: " + relativePath + ". " + RebuildHint);
            }
            return File.ReadAllText(path);
        }

        private static List<YamlDocument> ParseDocuments(string yaml)
        {
            string text = NormalizeNewlines(yaml);
            MatchCollection headers = Regex.Matches(text, @"(?m)^--- !u!(\d+) &(-?\d+)(?: stripped)?[ \t]*$");
            var docs = new List<YamlDocument>(headers.Count);
            for (int i = 0; i < headers.Count; i++)
            {
                Match header = headers[i];
                int end = i + 1 < headers.Count ? headers[i + 1].Index : text.Length;
                docs.Add(new YamlDocument
                {
                    ClassId = int.Parse(header.Groups[1].Value, CultureInfo.InvariantCulture),
                    FileId = long.Parse(header.Groups[2].Value, CultureInfo.InvariantCulture),
                    Text = text.Substring(header.Index, end - header.Index)
                });
            }
            return docs;
        }

        private static Dictionary<long, YamlDocument> IndexById(List<YamlDocument> docs)
        {
            var map = new Dictionary<long, YamlDocument>();
            for (int i = 0; i < docs.Count; i++) map[docs[i].FileId] = docs[i];
            return map;
        }

        /// <summary>Belge içindeki üst düzey alanı (ad + değer satırı) okur; yoksa null.</summary>
        private static string GetField(string documentText, string fieldName)
        {
            Match match = Regex.Match(documentText,
                @"(?m)^[ \t]*" + Regex.Escape(fieldName) + @":[ \t]*(.*?)[ \t]*$");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static string GetScriptGuid(string documentText)
        {
            Match match = Regex.Match(documentText,
                @"m_Script:[ \t]*\{[^}]*guid:[ \t]*([0-9a-f]{32})");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static bool TryParseReference(string value, out long fileId, out string guid)
        {
            fileId = 0;
            guid = null;
            if (string.IsNullOrEmpty(value)) return false;
            Match idMatch = Regex.Match(value, @"fileID:[ \t]*(-?\d+)");
            if (!idMatch.Success) return false;
            fileId = long.Parse(idMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            Match guidMatch = Regex.Match(value, @"guid:[ \t]*([0-9a-f]{32})");
            if (guidMatch.Success) guid = guidMatch.Groups[1].Value;
            return true;
        }

        private static bool TryParseColor(string value, out Color color)
        {
            color = new Color(0f, 0f, 0f, 1f);
            if (string.IsNullOrEmpty(value)) return false;
            Match match = Regex.Match(value,
                @"r:[ \t]*([-+0-9.eE]+)[ \t]*,[ \t]*g:[ \t]*([-+0-9.eE]+)[ \t]*,[ \t]*b:[ \t]*([-+0-9.eE]+)");
            if (!match.Success) return false;
            float r, g, b;
            if (!float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out r)) return false;
            if (!float.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out g)) return false;
            if (!float.TryParse(match.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out b)) return false;
            color = new Color(r, g, b, 1f);
            return true;
        }

        private static List<long> GameComponentIds(string gameObjectText)
        {
            var ids = new List<long>();
            foreach (Match match in Regex.Matches(gameObjectText,
                @"(?m)^[ \t]*-[ \t]*component:[ \t]*\{fileID:[ \t]*(-?\d+)\}"))
            {
                ids.Add(long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
            }
            return ids;
        }

        private static List<YamlDocument> GameObjectsNamed(List<YamlDocument> docs, string name)
        {
            var result = new List<YamlDocument>();
            for (int i = 0; i < docs.Count; i++)
            {
                if (docs[i].ClassId != 1) continue;
                if (GetField(docs[i].Text, "m_Name") == name) result.Add(docs[i]);
            }
            return result;
        }

        private static List<YamlDocument> ComponentsWithScript(
            Dictionary<long, YamlDocument> byId, YamlDocument gameObject, string scriptGuid)
        {
            var result = new List<YamlDocument>();
            List<long> ids = GameComponentIds(gameObject.Text);
            for (int i = 0; i < ids.Count; i++)
            {
                YamlDocument component;
                if (!byId.TryGetValue(ids[i], out component)) continue;
                if (GetScriptGuid(component.Text) == scriptGuid) result.Add(component);
            }
            return result;
        }

        private static List<YamlDocument> LoadSceneDocuments(string sceneFileName)
        {
            string yaml = ReadProjectFile(ScenesFolder + "/" + sceneFileName);
            return ParseDocuments(yaml);
        }

        private static YamlDocument RequireSingleGameObject(
            List<YamlDocument> docs, string name, string sceneFileName)
        {
            List<YamlDocument> objects = GameObjectsNamed(docs, name);
            Assert.AreEqual(1, objects.Count,
                sceneFileName + " içinde tam bir '" + name + "' nesnesi olmalı; bulunan: " + objects.Count + ". " +
                RebuildHint);
            return objects[0];
        }

        private static YamlDocument RequireSingleComponent(
            Dictionary<long, YamlDocument> byId, YamlDocument gameObject,
            string scriptGuid, string displayName, string sceneFileName)
        {
            List<YamlDocument> components = ComponentsWithScript(byId, gameObject, scriptGuid);
            string objectName = GetField(gameObject.Text, "m_Name") ?? "(adsız)";
            Assert.AreEqual(1, components.Count,
                sceneFileName + " içindeki '" + objectName + "' üzerinde tek bir " +
                displayName + " bileşeni olmalı; bulunan: " + components.Count + ". " + RebuildHint);
            return components[0];
        }

        [Test]
        public void RendererAsset_HasPostProcessDataAssigned()
        {
            string yaml = NormalizeNewlines(ReadProjectFile(RendererAssetPath));
            string reference = GetField(yaml, "m_PostProcessData");
            Assert.IsNotNull(reference,
                RendererAssetPath + " içinde m_PostProcessData alanı yok. 2D renderer'da post-process verisi " +
                "atanmamış; " + RebuildHint);

            long fileId;
            string guid;
            Assert.IsTrue(TryParseReference(reference, out fileId, out guid),
                RendererAssetPath + " m_PostProcessData referansı okunamadı: '" + reference + "'. " + RebuildHint);
            Assert.AreNotEqual(0, fileId,
                RendererAssetPath + " m_PostProcessData boş (fileID: 0); color grading ekranda çalışmaz. " +
                RebuildHint);
            Assert.AreEqual(PostProcessDataGuid, guid,
                RendererAssetPath + " m_PostProcessData, URP PostProcessData asset'ini göstermeli (beklenen GUID: " +
                PostProcessDataGuid + ", bulunan: " + (guid ?? "(yok)") + "). " + RebuildHint);
        }

        [Test]
        public void VenueScene_HasSingleGlobalVenueVolume_BoundToVenueProfile()
        {
            List<YamlDocument> docs = LoadSceneDocuments(VenueSceneFile);
            Dictionary<long, YamlDocument> byId = IndexById(docs);
            YamlDocument volumeObject = RequireSingleGameObject(docs, VolumeObjectName, VenueSceneFile);

            bool atRoot = false;
            foreach (long componentId in GameComponentIds(volumeObject.Text))
            {
                YamlDocument component;
                if (!byId.TryGetValue(componentId, out component)) continue;
                if (component.ClassId != 4) continue;
                long fatherId;
                string fatherGuid;
                if (TryParseReference(GetField(component.Text, "m_Father"), out fatherId, out fatherGuid)
                    && fatherId == 0)
                {
                    atRoot = true;
                }
            }
            Assert.IsTrue(atRoot,
                "Venue Volume sahne kökünde olmalı (Transform m_Father fileID: 0). " + RebuildHint);

            YamlDocument volume = RequireSingleComponent(
                byId, volumeObject, VolumeScriptGuid, "Volume", VenueSceneFile);
            string isGlobal = GetField(volume.Text, "m_IsGlobal") ?? GetField(volume.Text, "isGlobal");
            Assert.AreEqual("1", isGlobal,
                "Venue Volume global olmalı (m_IsGlobal: 1; bulunan: " + (isGlobal ?? "(yok)") + "). " + RebuildHint);

            string metaYaml = ReadProjectFile(VenueProfilePath + ".meta");
            Match metaGuid = Regex.Match(metaYaml, @"(?m)^guid:[ \t]*([0-9a-f]{32})");
            Assert.IsTrue(metaGuid.Success,
                VenueProfilePath + ".meta içinde GUID bulunamadı; Volume profili üretilmemiş. " + RebuildHint);
            string expectedProfileGuid = metaGuid.Groups[1].Value;

            string sharedProfile = GetField(volume.Text, "sharedProfile");
            Assert.IsNotNull(sharedProfile,
                "Venue Volume üzerinde sharedProfile alanı yok; profil bağlı değil. " + RebuildHint);
            long profileFileId;
            string profileGuid;
            Assert.IsTrue(TryParseReference(sharedProfile, out profileFileId, out profileGuid),
                "Venue Volume sharedProfile referansı okunamadı: '" + sharedProfile + "'. " + RebuildHint);
            Assert.AreNotEqual(0, profileFileId,
                "Venue Volume profili boş (sharedProfile fileID: 0); color grading uygulanmaz. " + RebuildHint);
            Assert.AreEqual(expectedProfileGuid, profileGuid,
                "Venue Volume, HouseEdgeVenueVolume.asset profiline bağlı değil (beklenen GUID: " +
                expectedProfileGuid + ", bulunan: " + (profileGuid ?? "(yok)") + "). " + RebuildHint);
        }

        [Test]
        public void VenueScene_CameraPostProcessingIsOn()
        {
            List<YamlDocument> docs = LoadSceneDocuments(VenueSceneFile);
            Dictionary<long, YamlDocument> byId = IndexById(docs);
            YamlDocument camera = RequireSingleGameObject(docs, MainCameraObjectName, VenueSceneFile);
            YamlDocument cameraData = RequireSingleComponent(byId, camera,
                AdditionalCameraDataScriptGuid, "UniversalAdditionalCameraData", VenueSceneFile);
            string renderPostProcessing = GetField(cameraData.Text, "m_RenderPostProcessing");
            Assert.AreEqual("1", renderPostProcessing,
                "Venue kamerasında post-processing kapalı (m_RenderPostProcessing: 1 bekleniyor, bulunan: " +
                (renderPostProcessing ?? "(yok)") + "); Venue Volume color grading'i görünmez. " + RebuildHint);
        }

        [Test]
        public void VenueScene_GlobalLightMatchesTierLightPaletteTier1()
        {
            List<YamlDocument> docs = LoadSceneDocuments(VenueSceneFile);
            Dictionary<long, YamlDocument> byId = IndexById(docs);
            YamlDocument lightObject = RequireSingleGameObject(docs, GlobalLightObjectName, VenueSceneFile);
            YamlDocument light = RequireSingleComponent(byId, lightObject,
                Light2DScriptGuid, "Light2D", VenueSceneFile);

            string lightType = GetField(light.Text, "m_LightType");
            Assert.AreEqual("4", lightType,
                "Venue Global Light 2D türü Global olmalı (m_LightType: 4; bulunan: " +
                (lightType ?? "(yok)") + "). " + RebuildHint);

            TierLightProfile tier1 = TierLightPalette.For(AtmosphereSceneKind.Tier1);
            Color expectedColor = tier1.GlobalColor;
            string colorText = GetField(light.Text, "m_Color");
            Color actualColor;
            Assert.IsTrue(TryParseColor(colorText, out actualColor),
                "Venue Global Light 2D m_Color değeri okunamadı: '" + (colorText ?? "(yok)") + "'. " + RebuildHint);
            Assert.AreEqual(expectedColor.r, actualColor.r, ColorTolerance,
                "Venue Global Light 2D kırmızı kanalı TierLightPalette T1 değeriyle (" +
                expectedColor.r.ToString("F4", CultureInfo.InvariantCulture) + ") aynı değil; bulunan: " +
                actualColor.r.ToString("F4", CultureInfo.InvariantCulture) + ". " + RebuildHint);
            Assert.AreEqual(expectedColor.g, actualColor.g, ColorTolerance,
                "Venue Global Light 2D yeşil kanalı TierLightPalette T1 değeriyle (" +
                expectedColor.g.ToString("F4", CultureInfo.InvariantCulture) + ") aynı değil; bulunan: " +
                actualColor.g.ToString("F4", CultureInfo.InvariantCulture) + ". " + RebuildHint);
            Assert.AreEqual(expectedColor.b, actualColor.b, ColorTolerance,
                "Venue Global Light 2D mavi kanalı TierLightPalette T1 değeriyle (" +
                expectedColor.b.ToString("F4", CultureInfo.InvariantCulture) + ") aynı değil; bulunan: " +
                actualColor.b.ToString("F4", CultureInfo.InvariantCulture) + ". " + RebuildHint);

            string intensityText = GetField(light.Text, "m_Intensity");
            float actualIntensity;
            Assert.IsTrue(float.TryParse(intensityText, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out actualIntensity),
                "Venue Global Light 2D m_Intensity değeri okunamadı: '" + (intensityText ?? "(yok)") + "'. " +
                RebuildHint);
            Assert.AreEqual(tier1.GlobalIntensity, actualIntensity, IntensityTolerance,
                "Venue Global Light 2D şiddeti TierLightPalette T1 değeriyle (" +
                tier1.GlobalIntensity.ToString("F3", CultureInfo.InvariantCulture) + ") aynı değil; bulunan: " +
                actualIntensity.ToString("F3", CultureInfo.InvariantCulture) + ". " + RebuildHint);
        }

        [Test]
        public void VenueProfile_HasExactlyOneColorAdjustmentsAndSplitToning()
        {
            string yaml = ReadProjectFile(VenueProfilePath);
            List<YamlDocument> docs = ParseDocuments(yaml);
            Dictionary<long, YamlDocument> byId = IndexById(docs);

            YamlDocument profile = null;
            for (int i = 0; i < docs.Count; i++)
            {
                if (docs[i].ClassId == 114 && GetScriptGuid(docs[i].Text) == VolumeProfileScriptGuid)
                {
                    profile = docs[i];
                    break;
                }
            }
            Assert.IsNotNull(profile,
                VenueProfilePath + " geçerli bir VolumeProfile içermiyor. " + RebuildHint);

            int colorAdjustmentsCount = 0;
            int splitToningCount = 0;
            for (int i = 0; i < docs.Count; i++)
            {
                string scriptGuid = GetScriptGuid(docs[i].Text);
                if (scriptGuid == ColorAdjustmentsScriptGuid) colorAdjustmentsCount++;
                else if (scriptGuid == SplitToningScriptGuid) splitToningCount++;
            }
            Assert.AreEqual(1, colorAdjustmentsCount,
                VenueProfilePath + " içinde tam bir ColorAdjustments bileşeni olmalı; bulunan: " +
                colorAdjustmentsCount + ". " + RebuildHint);
            Assert.AreEqual(1, splitToningCount,
                VenueProfilePath + " içinde tam bir SplitToning bileşeni olmalı; bulunan: " +
                splitToningCount + ". " + RebuildHint);

            Match listMatch = Regex.Match(profile.Text,
                @"(?m)^[ \t]*components:[ \t]*\n((?:[ \t]*-[ \t]*\{fileID:[ \t]*-?\d+\}[ \t]*\n)*)");
            int registeredColor = 0;
            int registeredSplit = 0;
            if (listMatch.Success)
            {
                foreach (Match item in Regex.Matches(listMatch.Groups[1].Value, @"fileID:[ \t]*(-?\d+)"))
                {
                    long id = long.Parse(item.Groups[1].Value, CultureInfo.InvariantCulture);
                    YamlDocument component;
                    if (!byId.TryGetValue(id, out component)) continue;
                    string scriptGuid = GetScriptGuid(component.Text);
                    if (scriptGuid == ColorAdjustmentsScriptGuid) registeredColor++;
                    else if (scriptGuid == SplitToningScriptGuid) registeredSplit++;
                }
            }
            Assert.AreEqual(1, registeredColor,
                "VolumeProfile bileşen listesinde tam bir ColorAdjustments kayıtlı olmalı; bulunan: " +
                registeredColor + ". " + RebuildHint);
            Assert.AreEqual(1, registeredSplit,
                "VolumeProfile bileşen listesinde tam bir SplitToning kayıtlı olmalı; bulunan: " +
                registeredSplit + ". " + RebuildHint);
        }

        [TestCase("MainMenu.unity")]
        [TestCase("CityMap.unity")]
        [TestCase("CareerSummary.unity")]
        public void NonVenueScenes_HaveNoVolume(string sceneFileName)
        {
            List<YamlDocument> docs = LoadSceneDocuments(sceneFileName);
            var volumes = new List<YamlDocument>();
            for (int i = 0; i < docs.Count; i++)
            {
                if (docs[i].ClassId == 114 && GetScriptGuid(docs[i].Text) == VolumeScriptGuid)
                    volumes.Add(docs[i]);
            }
            Assert.AreEqual(0, volumes.Count,
                sceneFileName + " içinde Volume bileşeni bulunmamalı (color grading yalnız Venue'da); bulunan: " +
                volumes.Count + ". " + RebuildHint);
        }

        [TestCase("MainMenu.unity")]
        [TestCase("CityMap.unity")]
        [TestCase("CareerSummary.unity")]
        public void NonVenueScenes_CameraPostProcessingIsOff(string sceneFileName)
        {
            List<YamlDocument> docs = LoadSceneDocuments(sceneFileName);
            Dictionary<long, YamlDocument> byId = IndexById(docs);
            YamlDocument camera = RequireSingleGameObject(docs, MainCameraObjectName, sceneFileName);
            YamlDocument cameraData = RequireSingleComponent(byId, camera,
                AdditionalCameraDataScriptGuid, "UniversalAdditionalCameraData", sceneFileName);
            string renderPostProcessing = GetField(cameraData.Text, "m_RenderPostProcessing");
            Assert.AreEqual("0", renderPostProcessing,
                sceneFileName + " kamerasında post-processing kapalı olmalı (m_RenderPostProcessing: 0; bulunan: " +
                (renderPostProcessing ?? "(yok)") + "); Venue dışı sahneler color grading almamalı. " + RebuildHint);
        }
    }
}
