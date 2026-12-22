using System;
using System.Reflection;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// HE-10 (M01-QA2-05b): Domain Reload kapalıyken statik `_blockers`
    /// önbellekleri SubsystemRegistration'da null'a döner.
    /// </summary>
    public class DomainReloadStaticsBTests
    {
        private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void PlacementGhostHintBlockersResetOnSubsystemRegistration()
        {
            AssertBlockersReset(typeof(PlacementGhostHintLayout));
        }

        [Test]
        public void InstantEventPinBlockersResetOnSubsystemRegistration()
        {
            AssertBlockersReset(typeof(InstantEventPinLayout));
        }

        private static void AssertBlockersReset(Type type)
        {
            FieldInfo field = type.GetField("_blockers", StaticPrivate);
            Assert.IsNotNull(field, type.Name + "._blockers bulunamadı");
            MethodInfo reset = type.GetMethod("ResetStatics", StaticPrivate);
            Assert.IsNotNull(reset, type.Name + ".ResetStatics bulunamadı");

            var attribute = reset.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
            Assert.IsNotNull(attribute, type.Name + ".ResetStatics RuntimeInitializeOnLoadMethod taşımıyor");
            Assert.AreEqual(RuntimeInitializeLoadType.SubsystemRegistration, attribute.loadType);

            object previous = field.GetValue(null);
            try
            {
                field.SetValue(null, new[] { new Rect(1f, 2f, 3f, 4f) });
                reset.Invoke(null, null);
                Assert.IsNull(field.GetValue(null), type.Name + "._blockers sıfırlanmadı");
            }
            finally
            {
                field.SetValue(null, previous);
            }
        }
    }
}
