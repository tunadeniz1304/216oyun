using System.Reflection;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// PT263-01 / PT263-03: sokak mini masası kapatma hattı (X / Esc / panel dışı
    /// DimImage tıklaması) ve bahis fişi seçilebilirliği. El ortasında (editable=false)
    /// kapatma engellenir; el düzenlenebilirken $25 fişi $15→tavan $29 gibi
    /// kırpılan bir artış yaratıyorsa pasifleşmez.
    /// </summary>
    public class StreetMiniTableCloseTests
    {
        private GameObject _rootObj;
        private GameObject _panelObj;
        private StreetMiniTableView _view;
        private Button _closeButton;
        private Image _dimImage;

        [SetUp]
        public void SetUp()
        {
            FocusNavigator.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            FocusNavigator.ResetForTests();
            if (_rootObj != null) Object.DestroyImmediate(_rootObj);
            _rootObj = null;
            _panelObj = null;
            _view = null;
            _closeButton = null;
            _dimImage = null;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "alan yok: " + name);
            field.SetValue(target, value);
        }

        private static object InvokePrivate(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "metot yok: " + name);
            return method.Invoke(target, null);
        }

        /// <summary>
        /// Prefab hiyerarşisinin asgari hâli: MiniTableRoot/DimImage + TablePanel
        /// (StreetMiniTableView) + CloseButton (Button). CloseButton.onClick'e
        /// StreetPlayPanel.Awake'in yaptığı gibi kapatma dinleyicisi (Hide) bağlanır.
        /// </summary>
        private void Arrange(bool editable)
        {
            _rootObj = new GameObject("MiniTableRoot", typeof(RectTransform));

            var dimObj = new GameObject("DimImage", typeof(RectTransform), typeof(Image));
            dimObj.transform.SetParent(_rootObj.transform, false);
            _dimImage = dimObj.GetComponent<Image>();

            _panelObj = new GameObject("TablePanel", typeof(RectTransform), typeof(Image));
            _panelObj.transform.SetParent(_rootObj.transform, false);
            _panelObj.SetActive(false);

            _view = _panelObj.AddComponent<StreetMiniTableView>();

            var closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(_panelObj.transform, false);
            _closeButton = closeObj.GetComponent<Button>();
            _closeButton.onClick.AddListener(_view.Hide);

            SetField(_view, "_initialized", true);
            SetField(_view, "_root", _rootObj);
            SetField(_view, "_cornerBackdrop", _dimImage);
            SetField(_view, "_closeButton", _closeButton);
            SetField(_view, "_betEditable", editable);
            InvokePrivate(_view, "EnsureBackdropRelay");

            _panelObj.SetActive(true);
            _rootObj.SetActive(true);
        }

        [Test]
        public void RequestClose_WhenIdle_InvokesCloseChainAndClosesTable()
        {
            Arrange(true);
            Assert.IsTrue(_view.IsTableOpen, "masa başlangıçta açık");

            _view.RequestClose();

            Assert.IsFalse(_view.IsTableOpen, "kapatma isteği masayı kapatır (CloseButton onClick hattı)");
        }

        [Test]
        public void RequestClose_DuringHand_KeepsTableOpen()
        {
            Arrange(false);
            Assert.IsTrue(_view.IsTableOpen);

            _view.RequestClose();

            Assert.IsTrue(_view.IsTableOpen, "el ortasında (editable=false) masa kapanmaz");
        }

        [Test]
        public void Escape_ThroughFocusNavigatorScope_ClosesTable()
        {
            Arrange(true);
            InvokePrivate(_view, "OpenCloseScope");
            Assert.IsTrue(FocusNavigator.IsOpen(_view), "masa açıkken kapsam açılır");

            bool handled = FocusNavigator.HandleEscape();

            Assert.IsTrue(handled, "Esc en üstteki masa kapsamınca tüketilir");
            Assert.IsFalse(_view.IsTableOpen, "Esc masayı kapatır");
            Assert.IsFalse(FocusNavigator.IsOpen(_view), "kapatınca kapsam düşer");
        }

        [Test]
        public void BackdropClick_LeftButton_ClosesTable()
        {
            Arrange(true);
            MiniTableBackdropRelay relay = _dimImage.GetComponent<MiniTableBackdropRelay>();
            Assert.IsNotNull(relay, "DimImage tıklama aktarıcısı kurulur");
            var ped = new PointerEventData(EventSystem.current);
            ped.button = PointerEventData.InputButton.Left;

            relay.OnPointerClick(ped);

            Assert.IsFalse(_view.IsTableOpen, "panel dışı DimImage tıklaması masayı kapatır");
        }

        [Test]
        public void BackdropClick_DuringHand_KeepsTableOpen()
        {
            Arrange(false);
            MiniTableBackdropRelay relay = _dimImage.GetComponent<MiniTableBackdropRelay>();

            relay.OnPointerClick(new PointerEventData(EventSystem.current));

            Assert.IsTrue(_view.IsTableOpen, "el ortasında panel dışı tıklama kapatmaz");
        }

        [Test]
        public void BetChip_BetweenCurrentBetAndCap_IsSelectableAndClampsToCap()
        {
            // PT263-03 canlı senaryo: bahis $15, tavan $29, $25 fişi → $29 (kırpılır).
            Assert.IsTrue(StreetMiniTableView.IsBetChipSelectable(15, 25, 10, 29, true),
                "$25 fişi $15→$29 yapacağı için seçilebilir");
            Assert.AreEqual(29, StreetBetChips.AddChip(15, 25, 10, 29),
                "fiş tıklaması bahsi tavana kırpar (StreetBetChips.AddChip)");

            // Limit içindeki $10 fişi de bahsi değiştirir ($15→$25).
            Assert.IsTrue(StreetMiniTableView.IsBetChipSelectable(15, 10, 10, 29, true));
            Assert.AreEqual(25, StreetBetChips.AddChip(15, 10, 10, 29));

            // Bahis zaten tavandaysa ya da el açıkken fiş pasiftir.
            Assert.IsFalse(StreetMiniTableView.IsBetChipSelectable(29, 25, 10, 29, true));
            Assert.IsFalse(StreetMiniTableView.IsBetChipSelectable(15, 25, 10, 29, false));
            Assert.IsFalse(StreetMiniTableView.IsBetChipSelectable(15, 0, 10, 29, true));
        }
    }
}
