using System;
using System.Collections;
using System.Reflection;
using HouseEdge.Managers;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// HE-09 (M01-QA2-05a): Enter Play Mode Options'ta Domain Reload kapalıyken
    /// statik alanlar Play oturumları arasında taşınır. Paket A dört alanı
    /// SubsystemRegistration sıfırlamasıyla varsayılana döndürür. Her test alanı
    /// reflection ile kirletir, sıfırlama metodunu reflection ile çağırır ve
    /// varsayılana döndüğünü doğrular. Saf C#: sahne gerekmez.
    /// </summary>
    [TestFixture]
    public class DomainReloadStaticsATests
    {
        private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;

        private static FieldInfo GetStaticField(Type type, string name)
        {
            FieldInfo field = type.GetField(name, StaticNonPublic);
            Assert.IsNotNull(field, type.Name + "." + name + " alanı bulunamadı");
            return field;
        }

        private static void InvokeResetStatics(Type type)
        {
            MethodInfo method = type.GetMethod("ResetStatics", StaticNonPublic);
            Assert.IsNotNull(method, type.Name + ".ResetStatics metodu bulunamadı");
            method.Invoke(null, null);
        }

        [Test]
        public void UiButtonSound_LastPlayedTime_ResetsToDefault()
        {
            FieldInfo field = GetStaticField(typeof(UiButtonSound), "_lastPlayedTime");
            field.SetValue(null, 500f);
            Assert.AreEqual(500f, (float)field.GetValue(null), "kirletme uygulanmadı");

            InvokeResetStatics(typeof(UiButtonSound));

            Assert.AreEqual(-10f, (float)field.GetValue(null));
        }

        [Test]
        public void ModalEscapeGuard_ConsumedFrame_ResetsToDefault()
        {
            FieldInfo field = GetStaticField(typeof(ModalEscapeGuard), "_consumedFrame");
            field.SetValue(null, 12345);
            Assert.AreEqual(12345, (int)field.GetValue(null), "kirletme uygulanmadı");

            InvokeResetStatics(typeof(ModalEscapeGuard));

            Assert.AreEqual(-1, (int)field.GetValue(null));
        }

        [Test]
        public void NightReportPanel_NightHistories_IsCleared()
        {
            FieldInfo field = GetStaticField(typeof(NightReportPanel), "NightHistories");
            IDictionary histories = (IDictionary)field.GetValue(null);
            Assert.IsNotNull(histories);
            histories["he09-test-save"] = null;
            Assert.IsTrue(histories.Contains("he09-test-save"), "kirletme uygulanmadı");

            InvokeResetStatics(typeof(NightReportPanel));

            Assert.AreEqual(0, ((IDictionary)field.GetValue(null)).Count);
        }

        [Test]
        public void A11yRuntimeHost_NeedsRestore_ResetsToDefault()
        {
            FieldInfo field = GetStaticField(typeof(A11yRuntimeHost), "_needsRestore");
            field.SetValue(null, true);
            Assert.IsTrue((bool)field.GetValue(null), "kirletme uygulanmadı");

            InvokeResetStatics(typeof(A11yRuntimeHost));

            Assert.IsFalse((bool)field.GetValue(null));
        }
    }
}
