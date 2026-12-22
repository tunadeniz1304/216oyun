using System.Collections;
using System.Reflection;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// HE-11 (M01-QA2-05c): Domain Reload kapalıyken FocusNavigator'ın statik
    /// alanları Play oturumları arasında taşınmamalı. Alanlar reflection ile
    /// kirletilir, sıfırlama metodu çağrılır ve varsayılana dönüş doğrulanır.
    /// </summary>
    [TestFixture]
    public class DomainReloadStaticsCTests
    {
        private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;

        private GameObject _stale;

        [SetUp]
        public void SetUp()
        {
            FocusNavigator.ResetForTests();
            _stale = new GameObject("he11-stale-focus");
        }

        [TearDown]
        public void TearDown()
        {
            FocusNavigator.ResetForTests();
            if (_stale != null) Object.DestroyImmediate(_stale);
        }

        private static FieldInfo GetStaticField(string name)
        {
            FieldInfo field = typeof(FocusNavigator).GetField(name, StaticNonPublic);
            Assert.IsNotNull(field, "FocusNavigator." + name + " alanı bulunamadı");
            return field;
        }

        private static MethodInfo GetResetMethod()
        {
            MethodInfo method = typeof(FocusNavigator).GetMethod("ResetStatics", StaticNonPublic);
            Assert.IsNotNull(method, "FocusNavigator.ResetStatics metodu bulunamadı");
            return method;
        }

        [Test]
        public void FocusNavigator_StaticState_ResetsToDefault()
        {
            IList scopes = (IList)GetStaticField("Scopes").GetValue(null);
            FieldInfo escapeFrame = GetStaticField("_escapeFrame");
            FieldInfo fallbackSelected = GetStaticField("_fallbackSelected");

            scopes.Add(new ModalFocusScope { Owner = this, Root = _stale });
            escapeFrame.SetValue(null, 12345);
            fallbackSelected.SetValue(null, _stale);
            Assert.AreEqual(1, scopes.Count, "kirletme uygulanmadı");
            Assert.AreEqual(12345, (int)escapeFrame.GetValue(null), "kirletme uygulanmadı");
            Assert.AreSame(_stale, fallbackSelected.GetValue(null), "kirletme uygulanmadı");

            GetResetMethod().Invoke(null, null);

            Assert.AreEqual(0, scopes.Count);
            Assert.AreEqual(-1, (int)escapeFrame.GetValue(null));
            Assert.IsTrue(ReferenceEquals(fallbackSelected.GetValue(null), null), "_fallbackSelected null olmalı");
        }

        [Test]
        public void FocusNavigator_ResetStatics_RunsAtSubsystemRegistration()
        {
            var attribute = GetResetMethod().GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();

            Assert.IsNotNull(attribute, "ResetStatics Play girişinde çağrılmıyor");
            Assert.AreEqual(RuntimeInitializeLoadType.SubsystemRegistration, attribute.loadType);
        }
    }
}
