using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Managers
{
    /// <summary>
    /// Borçlanma iskeleti: saf DebtCalculator'a ince Unity sarmalayıcı.
    /// GameSession (WP1) gelince State buraya taşınır; şimdilik metodlar GameState alır.
    /// Toast metinleri İngilizceye hazırdır (D-18); UI GameSession olaylarıyla beslenir.
    /// </summary>
    public class DebtManager : MonoBehaviour
    {
        private DebtCalculator calculator = new DebtCalculator();

        public DebtCalculator Calculator
        {
            get { return calculator; }
            set { calculator = value ?? new DebtCalculator(); }
        }

        public event Action<DebtNightResult> NightApplied;
        public event Action<string> ToastRequested;

        public bool TryTakeBankLoan(GameState state, IContentCatalog catalog, int principal, out string reasonCode)
        {
            DebtState debt;
            bool ok = calculator.TryTakeDebt(state, catalog, DebtSource.Bank, principal, null, out debt, out reasonCode);
            if (ok) RaiseToast("Bank loan approved: $" + principal);
            return ok;
        }

        public bool TryTakeLoanShark(GameState state, IContentCatalog catalog, int principal, out string reasonCode)
        {
            DebtState debt;
            bool ok = calculator.TryTakeDebt(state, catalog, DebtSource.LoanShark, principal, null, out debt, out reasonCode);
            if (ok) RaiseToast("Loan shark cash received: $" + principal);
            return ok;
        }

        /// <summary>Kara Necmi IOU borcu (D-26): faizsiz, 5 gecelik vade; açık IOU varken yenisi verilmez.</summary>
        public bool TryTakeKaraNecmiLoan(GameState state, IContentCatalog catalog, int principal, out string reasonCode)
        {
            if (DebtCalculator.HasOpenIou(state))
            {
                reasonCode = "iou_already_open";
                return false;
            }
            DebtState debt;
            bool ok = calculator.TryTakeDebt(state, catalog, DebtSource.IOU, principal, null, out debt, out reasonCode);
            if (ok) RaiseToast("Kara Necmi lends you $" + principal + ".");
            return ok;
        }

        public int GetMaxBankLoan(GameState state, IContentCatalog catalog)
        {
            return calculator.CalculateMaxBankLoan(state, catalog);
        }

        public int GetCreditLimit(GameState state, IContentCatalog catalog)
        {
            return calculator.CalculateCreditLimit(state, catalog);
        }

        public bool NeedsEmergencyBorrowing(GameState state)
        {
            return DebtCalculator.NeedsEmergencyBorrowing(state);
        }

        public DebtNightResult ApplyNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            DebtNightResult result = calculator.ApplyNight(state, catalog, rng);
            if (NightApplied != null) NightApplied(result);
            if (result.ForeclosureTriggered) RaiseToast("Foreclosure: the venue has been seized.");
            else if (result.SeizedPlacementIds.Count > 0) RaiseToast("Foreclosure: items seized for missed payments.");
            else if (result.MissedDebtIds.Count > 0) RaiseToast("A loan installment was missed.");
            return result;
        }

        private void RaiseToast(string text)
        {
            if (ToastRequested != null) ToastRequested(text);
        }
    }
}
