using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Şehir haritası ekranı (UX-E / H-18, D-13): map_city görseli üzerinde
    /// 3 mahalle bölgesi, satılık/kilitli basamak ve rakip pinleri; seçili pin
    /// detay kartı + Buy/Relocate. Alınamayan pinde neden kartta yazılıdır.
    /// Yeni nesneler yoksa (eski prefab) VenuesRoot liste davranışına düşer.
    /// </summary>
    public class CityMapPanel : MonoBehaviour
    {
        private GameSession _session;
        private CityMapController _controller;

        private TextMeshProUGUI _summaryText;
        private Transform _venuesRoot;
        private Transform _pinsRoot;
        private bool _isMapLayout;
        private TextMeshProUGUI _detailTitleText;
        private TextMeshProUGUI _detailBodyText;
        private TextMeshProUGUI _detailLockText;
        private Button _buyButton;
        private TextMeshProUGUI _buyLabel;

        // Taşınma onay penceresi (W2c): haritadan 2./3. basamak seçiminde açılır.
        private GameObject _confirmRoot;
        private TextMeshProUGUI _confirmTitleText;
        private TextMeshProUGUI _confirmBodyText;
        private Button _confirmButton;
        private Button _itemsModeButton;
        private TextMeshProUGUI _itemsModeLabel;
        private Button _oldVenueButton;
        private TextMeshProUGUI _oldVenueLabel;
        private CityMapPin _pendingPin;
        private RelocationOptions _pendingOptions = new RelocationOptions();
        private bool _confirmOpen;

        public string LastFailureReason { get; private set; }

        public void Bind(GameSession session, CityMapController controller)
        {
            _session = session;
            _controller = controller;
            if (_controller != null)
            {
                _controller.VenueSelected -= OnVenueSelected;
                _controller.VenueSelected += OnVenueSelected;
            }
            Refresh();
        }

        private void Awake()
        {
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _venuesRoot = UiLookup.FindChild(transform, "VenuesRoot");
            _pinsRoot = UiLookup.FindChild(transform, "PinsRoot");
            _isMapLayout = _pinsRoot != null;
            if (_pinsRoot == null) _pinsRoot = _venuesRoot;
            _detailTitleText = UiLookup.FindText(transform, "DetailTitleText");
            _detailBodyText = UiLookup.FindText(transform, "DetailBodyText");
            _detailLockText = UiLookup.FindText(transform, "DetailLockText");
            _buyButton = UiLookup.FindButton(transform, "BuyButton", OnBuyClicked);
            _buyLabel = UiLookup.FindText(transform, "BuyButton/Label");
            UiLookup.FindButton(transform, "NeighborhoodHarborButton", delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Harbor); });
            UiLookup.FindButton(transform, "NeighborhoodMarketButton", delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Market); });
            UiLookup.FindButton(transform, "NeighborhoodSeasideButton", delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Seaside); });
            UiLookup.FindButton(transform, "LeaveButton", delegate
            {
                AudioManager.Click();
                LeaveMap();
            });
            UiLookup.FindButton(transform, "RankingsButton", delegate
            {
                AudioManager.Click();
                ShowRankings();
            });
            _confirmRoot = UiLookup.FindObject(transform, "RelocationConfirmPanel");
            _confirmTitleText = UiLookup.FindText(transform, "RelocationConfirmPanel/TitleText");
            _confirmBodyText = UiLookup.FindText(transform, "RelocationConfirmPanel/BodyText");
            _confirmButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/ConfirmButton", delegate
            {
                AudioManager.Click();
                ConfirmRelocation();
            });
            UiLookup.FindButton(transform, "RelocationConfirmPanel/CancelButton", delegate
            {
                AudioManager.Click();
                CloseConfirmation();
            });
            _itemsModeButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/ItemsModeButton", delegate
            {
                AudioManager.Click();
                ToggleItemsMode();
            });
            _itemsModeLabel = UiLookup.FindText(transform, "RelocationConfirmPanel/ItemsModeButton/Label");
            _oldVenueButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/OldVenueButton", delegate
            {
                AudioManager.Click();
                ToggleOldVenueDisposition();
            });
            _oldVenueLabel = UiLookup.FindText(transform, "RelocationConfirmPanel/OldVenueButton/Label");
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);
            if (_session == null) _session = GameSession.Instance;
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            Refresh();
        }

        private void OnDisable()
        {
            if (_controller != null) _controller.VenueSelected -= OnVenueSelected;
        }

        private CityMapController EnsureController()
        {
            if (_controller == null)
                _controller = FindAnyObjectByType<CityMapController>(FindObjectsInactive.Include);
            if (_controller != null)
            {
                // OnDisable aboneligi kaldirmis olabilir; -/+ ile her zaman tek abonelik.
                _controller.VenueSelected -= OnVenueSelected;
                _controller.VenueSelected += OnVenueSelected;
            }
            return _controller;
        }

        public void Refresh()
        {
            if (EnsureController() == null)
            {
                UiLookup.SetText(_summaryText, AppendFirstVenuePackageLine("City map is unavailable."));
                RefreshDetail();
                return;
            }
            _controller.Refresh();
            UiLookup.SetText(_summaryText, AppendFirstVenuePackageLine(_controller.SummaryText ?? ""));
            RefreshPins();
            RefreshDetail();
        }

        private void RefreshPins()
        {
            if (_pinsRoot == null) return;
            UiLookup.ClearChildren(_pinsRoot);
            var pins = _controller != null ? _controller.Pins : null;
            if (pins == null) return;
            for (int i = 0; i < pins.Count; i++)
            {
                CityMapPin pin = pins[i];
                if (pin == null) continue;
                CityMapPin captured = pin;
                string label = _isMapLayout ? pin.ShortLabelEn : PinListLabel(pin);
                Button button = UiLookup.CreateListButton(_pinsRoot, label, delegate
                {
                    AudioManager.Click();
                    OnPinClicked(captured);
                }, null);
                if (button == null) continue;
                Image image = button.GetComponent<Image>();
                if (image != null) image.color = PinColor(pin);
                if (_isMapLayout)
                {
                    var rect = button.GetComponent<RectTransform>();
                    rect.anchorMin = new Vector2(pin.NormalizedX, pin.NormalizedY);
                    rect.anchorMax = new Vector2(pin.NormalizedX, pin.NormalizedY);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = new Vector2(228f, 52f);
                    LayoutElement element = button.GetComponent<LayoutElement>();
                    if (element != null) element.enabled = false;
                }
            }
            if (pins.Count == 0)
            {
                UiLookup.SetText(_summaryText,
                    AppendFirstVenuePackageLine("No venue available right now."));
            }
        }

        // H-02 (UX-A): $500 haritayı açar ama ilk mekân paketi (mekân + ilk masa)
        // ayrıca yazılıdır. Mekân zaten varsa satır gizlenir (taşınma bağlamı).
        // UX-E görsel harita paneliyle aynı özet alanında ikinci satırdır.
        private string AppendFirstVenuePackageLine(string summary)
        {
            string result = summary ?? "";
            string line = FormatFirstVenuePackageLine(
                _session != null ? _session.State : null,
                _session != null ? _session.Catalog : null);
            if (!string.IsNullOrEmpty(line))
                result = string.IsNullOrEmpty(result) ? line : result + "\n" + line;
            // D-14: son haftalık sıra harita özetinde de görünür (tablo Rankings düğmesinde).
            string rankLine = FormatRankSummaryLine(_session != null ? _session.State : null);
            if (!string.IsNullOrEmpty(rankLine))
                result = string.IsNullOrEmpty(result) ? rankLine : result + "\n" + rankLine;
            return result;
        }

        public static string FormatRankSummaryLine(GameState state)
        {
            if (state == null || state.LatestRankSnapshot == null || state.LatestRankSnapshot.Entries == null
                || state.LatestRankSnapshot.Entries.Count == 0) return "";
            int rank = RivalSimulator.GetSnapshotPlayerRank(state);
            if (rank <= 0) return "";
            return "City rank #" + rank + " · weekly table night " + state.LatestRankSnapshot.NightNumber;
        }

        public static string FormatFirstVenuePackageLine(GameState state, IContentCatalog catalog)
        {
            if (state == null || GoalProgress.HasOwnedVenue(state)) return "";
            int cash = state.Resources != null ? state.Resources.Cash : 0;
            return GoalProgress.FormatFirstVenuePackage(cash,
                GoalProgress.GetFirstVenuePriceCash(catalog),
                GoalProgress.GetFirstTablePriceCash(catalog));
        }

        private static string PinListLabel(CityMapPin pin)
        {
            string label = pin.TitleEn + " · " + CityMapPinCatalog.FormatCash(pin.Price);
            if (!string.IsNullOrEmpty(pin.LockReasonEn)) label += " — " + pin.LockReasonEn;
            return label;
        }

        private Color PinColor(CityMapPin pin)
        {
            bool selected = _controller != null && ReferenceEquals(_controller.SelectedPin, pin);
            switch (pin.Kind)
            {
                case CityMapPinKind.Rival:
                    return selected ? new Color(0.62f, 0.28f, 0.24f, 0.98f) : new Color(0.34f, 0.18f, 0.20f, 0.95f);
                case CityMapPinKind.Owned:
                    return selected ? new Color(0.30f, 0.62f, 0.34f, 0.98f) : new Color(0.16f, 0.36f, 0.22f, 0.95f);
                case CityMapPinKind.LockedTier:
                    return selected ? new Color(0.45f, 0.42f, 0.38f, 0.98f) : new Color(0.26f, 0.25f, 0.26f, 0.95f);
                default:
                    if (pin.CanBuy)
                    {
                        return selected ? new Color(0.88f, 0.66f, 0.22f, 0.98f) : new Color(0.52f, 0.40f, 0.16f, 0.95f);
                    }
                    return selected ? new Color(0.52f, 0.46f, 0.32f, 0.98f) : new Color(0.30f, 0.27f, 0.20f, 0.95f);
            }
        }

        private void OnPinClicked(CityMapPin pin)
        {
            if (EnsureController() == null || pin == null) return;
            CloseConfirmation();
            _controller.SelectPin(pin);
            if (!_isMapLayout && _buyButton == null && pin.CanBuy)
            {
                // Eski prefabda detay karti yok: liste davranisi korunur.
                BuySelectedPin();
                return;
            }
            RefreshPins();
            RefreshDetail();
        }

        private void SelectNeighborhood(Neighborhood neighborhood)
        {
            if (EnsureController() == null) return;
            CityMapPin chosen = null;
            CityMapPinKind[] preference =
            {
                CityMapPinKind.ForSale, CityMapPinKind.Owned,
                CityMapPinKind.LockedTier, CityMapPinKind.Rival
            };
            var pins = _controller.Pins;
            if (pins != null)
            {
                for (int p = 0; p < preference.Length && chosen == null; p++)
                {
                    for (int i = 0; i < pins.Count; i++)
                    {
                        if (pins[i] != null && pins[i].Neighborhood == neighborhood
                            && pins[i].Kind == preference[p])
                        {
                            chosen = pins[i];
                            break;
                        }
                    }
                }
            }
            if (chosen != null) _controller.SelectPin(chosen);
            RefreshPins();
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            CityMapPin pin = _controller != null ? _controller.SelectedPin : null;
            GameState state = _session != null ? _session.State : null;
            UiLookup.SetText(_detailTitleText, pin != null ? pin.TitleEn : "City Map");
            string body = CityMapPinCatalog.DescribePinEn(pin, state);
            string lockReason = pin != null ? (pin.LockReasonEn ?? "") : "";
            if (!string.IsNullOrEmpty(lockReason) && body.EndsWith(lockReason))
            {
                body = body.Substring(0, body.Length - lockReason.Length).TrimEnd();
            }
            UiLookup.SetText(_detailBodyText, body);
            UiLookup.SetText(_detailLockText, lockReason);

            if (_buyButton == null) return;
            bool hasActiveVenue = state != null && RelocationCalculator.FindActiveVenue(state) != null;
            if (pin == null)
            {
                _buyButton.interactable = false;
                UiLookup.SetText(_buyLabel, "Buy venue");
            }
            else if (pin.Kind == CityMapPinKind.Rival)
            {
                _buyButton.interactable = false;
                UiLookup.SetText(_buyLabel, "Rival venue");
            }
            else if (pin.Kind == CityMapPinKind.Owned)
            {
                _buyButton.interactable = false;
                UiLookup.SetText(_buyLabel, "Your venue");
            }
            else if (!pin.CanBuy)
            {
                _buyButton.interactable = false;
                UiLookup.SetText(_buyLabel, "Locked");
            }
            else
            {
                _buyButton.interactable = true;
                UiLookup.SetText(_buyLabel, hasActiveVenue ? "Relocate here" : "Buy venue");
            }
        }

        private void OnBuyClicked()
        {
            AudioManager.Click();
            BuySelectedPin();
        }

        private void BuySelectedPin()
        {
            if (EnsureController() == null)
            {
                // Sessiz donme (BUG-03 belirti) yerine neden hem gorunur hem loglu olsun.
                LastFailureReason = "missing_manager";
                Debug.LogWarning("[CityMapPanel] CityMapController bulunamadi; mekan secimi yapilamadi.");
                Toast("Cannot take this venue (missing_manager).");
                Refresh();
                return;
            }
            // Taşınma (aktif mekân varken) doğrudan uygulanmaz: onay penceresi açılır.
            // İlk alım ve onay paneli olmayan eski prefab davranışı eskisi gibi sürer.
            GameState stateForSelection = _session != null ? _session.State : null;
            CityMapPin selectedPin = _controller.SelectedPin;
            if (_confirmRoot != null && stateForSelection != null && selectedPin != null
                && selectedPin.CanBuy && RelocationCalculator.FindActiveVenue(stateForSelection) != null)
            {
                OpenConfirmation(selectedPin);
                return;
            }

            bool ok = _controller.TryBuySelectedPin();
            LastFailureReason = _controller.LastFailureReason;
            if (!ok)
            {
                string reason = !string.IsNullOrEmpty(_controller.LastLockReasonEn)
                    ? _controller.LastLockReasonEn
                    : LastFailureReason;
                Toast("Cannot take this venue (" + reason + ").");
                Refresh();
            }
        }

        private void OpenConfirmation(CityMapPin pin)
        {
            if (EnsureController() == null || pin == null) return;
            _pendingPin = pin;
            _pendingOptions = new RelocationOptions();
            _pendingOptions.ItemHandling = RelocationItemHandling.TransportItems;
            _pendingOptions.SellUnfittingItems = true;
            RelocationPreview autoPreview = _controller.PreviewSelectedPin(_pendingOptions);
            // D-12 varsayılanı: müdürlü 2→3 mekân pasifte kalır; oyuncu onayda satışa çevirebilir.
            _pendingOptions.OldVenueDisposition = autoPreview.PassiveEligible
                ? OldVenueDisposition.KeepPassive
                : OldVenueDisposition.Sell;
            _confirmOpen = true;
            if (_confirmRoot != null) _confirmRoot.SetActive(true);
            RefreshConfirmation();
        }

        private void CloseConfirmation()
        {
            _confirmOpen = false;
            _pendingPin = null;
            if (_confirmRoot != null && _confirmRoot.activeSelf) _confirmRoot.SetActive(false);
        }

        private void ToggleItemsMode()
        {
            if (!_confirmOpen) return;
            _pendingOptions.ItemHandling = _pendingOptions.ItemHandling == RelocationItemHandling.TransportItems
                ? RelocationItemHandling.SellItems
                : RelocationItemHandling.TransportItems;
            RefreshConfirmation();
        }

        private void ToggleOldVenueDisposition()
        {
            if (!_confirmOpen) return;
            _pendingOptions.OldVenueDisposition = _pendingOptions.OldVenueDisposition == OldVenueDisposition.KeepPassive
                ? OldVenueDisposition.Sell
                : OldVenueDisposition.KeepPassive;
            RefreshConfirmation();
        }

        private void RefreshConfirmation()
        {
            if (!_confirmOpen || _pendingPin == null || EnsureController() == null) return;
            RelocationPreview preview = _controller.PreviewSelectedPin(_pendingOptions);
            UiLookup.SetText(_confirmTitleText, "Relocate to " + preview.TargetNameEn);
            UiLookup.SetText(_confirmBodyText, FormatPreviewBody(preview, _session != null ? _session.State : null));
            UiLookup.SetText(_itemsModeLabel, _pendingOptions.ItemHandling == RelocationItemHandling.TransportItems
                ? "Items: move (unfitting sold)"
                : "Items: sell all");
            if (_oldVenueButton != null) _oldVenueButton.interactable = preview.PassiveEligible;
            UiLookup.SetText(_oldVenueLabel, FormatOldVenueLabel(preview));
            if (_confirmButton != null) _confirmButton.interactable = preview.CanRelocate;
        }

        private string FormatOldVenueLabel(RelocationPreview preview)
        {
            if (preview == null) return "Old venue";
            if (preview.PassiveEligible && preview.WillKeepPassive) return "Old venue: keep passive (manager)";
            if (preview.PassiveEligible) return "Old venue: sell for " + HudTextFormatter.FormatCash(preview.SaleValue);
            if (preview.SaleValue > 0) return "Old venue: sold for " + HudTextFormatter.FormatCash(preview.SaleValue);
            return "Old venue: sold";
        }

        /// <summary>Onay gövdesi (İngilizce, D-18): bedel, eski mekân, eşyalar, net nakit, kira.</summary>
        public static string FormatPreviewBody(RelocationPreview preview, GameState state)
        {
            if (preview == null) return "";
            var lines = new System.Collections.Generic.List<string>();
            lines.Add("New venue: " + HudTextFormatter.FormatCash(preview.PurchasePrice)
                + " · rent " + HudTextFormatter.FormatCash(preview.NewBaseRentPerNight) + "/night");
            if (state != null && RelocationCalculator.FindActiveVenue(state) != null)
            {
                lines.Add(preview.WillKeepPassive
                    ? "Old venue: kept passive — your manager keeps it running."
                    : "Old venue sold: " + HudTextFormatter.FormatSignedCash(preview.SaleValue));
                if (!preview.WillKeepPassive)
                {
                    if (preview.ItemsToSell > 0 && preview.ItemsToMove == 0 && preview.ItemSaleProceeds > 0)
                        lines.Add("All items sold: " + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds));
                    else
                    {
                        lines.Add("Items moved: " + preview.ItemsToMove
                            + (preview.ItemsToSell > 0 ? " · items that do not fit are sold: " + preview.ItemsToSell : ""));
                        if (preview.ItemSaleProceeds > 0)
                            lines.Add("Unfitting items sold: " + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds));
                        if (preview.TransportCost > 0)
                            lines.Add("Transport: -" + HudTextFormatter.FormatCash(preview.TransportCost).Substring(1));
                    }
                }
            }
            lines.Add("Cash after relocation: " + HudTextFormatter.FormatCash(preview.CashAfter));
            if (!preview.CanRelocate)
                lines.Add(FormatPreviewFailure(preview.ReasonCode));
            return string.Join("\n", lines);
        }

        public static string FormatPreviewFailure(string reasonCode)
        {
            switch (reasonCode)
            {
                case "insufficient_cash": return "Not enough cash after the sale and costs.";
                case "items_do_not_fit": return "Some items do not fit in the new venue.";
                case "passive_not_eligible": return "The old venue can only be kept passive with a manager assigned.";
                case "tier_skip": return "Tiers cannot be skipped — take the next tier first.";
                case "already_owned": return "You already own this venue.";
                case "city_map_locked": return "The city map is not open yet.";
                default: return "Cannot relocate (" + (reasonCode ?? "unknown") + ").";
            }
        }

        private void ConfirmRelocation()
        {
            if (!_confirmOpen || EnsureController() == null) return;
            bool ok = _controller.TryRelocateSelectedPin(_pendingOptions);
            LastFailureReason = _controller.LastFailureReason;
            if (ok)
            {
                CloseConfirmation();
                // OnVenueSelected Venue sahnesine taşır.
            }
            else
            {
                Toast("Cannot relocate (" + LastFailureReason + ").");
                RefreshConfirmation();
            }
        }

        private void ShowRankings()
        {
            RankingPanel ranking = FindAnyObjectByType<RankingPanel>(FindObjectsInactive.Include);
            if (ranking == null)
            {
                Toast("Weekly rankings are unavailable here.");
                return;
            }
            ranking.ShowLatest();
        }

        private void SelectVenue(string venueDefinitionId)
        {
            if (EnsureController() == null)
            {
                LastFailureReason = "missing_manager";
                Debug.LogWarning("[CityMapPanel] CityMapController bulunamadi; mekan secimi yapilamadi.");
                Toast("Cannot take this venue (missing_manager).");
                Refresh();
                return;
            }
            if (_controller.Pins != null)
            {
                for (int i = 0; i < _controller.Pins.Count; i++)
                {
                    CityMapPin pin = _controller.Pins[i];
                    if (pin != null && pin.VenueId == venueDefinitionId) _controller.SelectPin(pin);
                }
            }
            BuySelectedPin();
        }

        private void OnVenueSelected(RelocationExecutionResult result)
        {
            if (result != null && result.Success)
            {
                AudioManager audio = AudioManager.Instance;
                if (audio != null) audio.PlayCashRegister();
                SceneFlow.LoadVenue();
            }
        }

        private void LeaveMap()
        {
            GameState state = _session != null ? _session.State : null;
            if (state != null && RelocationCalculator.FindActiveVenue(state) != null)
            {
                SceneFlow.LoadVenue();
            }
            else
            {
                SceneFlow.LoadStreet();
            }
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }
    }
}
