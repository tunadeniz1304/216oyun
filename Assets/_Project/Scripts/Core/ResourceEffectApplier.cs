using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Core
{
    // IResourceEffectApplier uygulanışı (ARCHITECTURE §1.1: bu paketin
    // Unity tarafı; sınıfın kendisi UnityEngine kullanmaz).
    // 0-100 kaynaklarda tek clamp noktasıdır (§2.9.1).
    // Satisfaction koşan gece ortalamasındadır (TonightSatisfaction);
    // gece ortalamasının hesabı NightSimulator'ındır (§4.2), bu sınıf
    // yalnızca olay efektinin deltasını uygular.
    public class ResourceEffectApplier : IResourceEffectApplier
    {
        public void Apply(GameState state, IReadOnlyList<ResourceEffectData> effects)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }

            if (effects == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                ResourceEffectData effect = effects[i];
                if (effect != null)
                {
                    ApplyDelta(state, effect.Resource, effect.Amount);
                }
            }
        }

        public void ApplyDelta(GameState state, ResourceKind resource, float amount)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }

            if (float.IsNaN(amount) || float.IsInfinity(amount))
            {
                return;
            }

            EnsureContainers(state);

            switch (resource)
            {
                case ResourceKind.Cash:
                    state.Resources.Cash = unchecked(state.Resources.Cash + RoundToInt(amount));
                    break;
                case ResourceKind.Reputation:
                    state.Resources.Reputation = Clamp100(state.Resources.Reputation + amount);
                    break;
                case ResourceKind.Heat:
                    state.Resources.Heat = Clamp100(state.Resources.Heat + amount);
                    break;
                case ResourceKind.Satisfaction:
                    state.Resources.TonightSatisfaction = Clamp100(state.Resources.TonightSatisfaction + amount);
                    break;
                case ResourceKind.CustomerTrust:
                    state.Resources.CustomerTrust = Clamp100(state.Resources.CustomerTrust + amount);
                    break;
                case ResourceKind.CommissionerRelation:
                    state.Secondary.CommissionerRelation = Clamp100(state.Secondary.CommissionerRelation + amount);
                    break;
                case ResourceKind.CreditScore:
                    state.Secondary.CreditScore = GameStateFactory.ClampInt(
                        state.Secondary.CreditScore + RoundToInt(amount), 0, 100);
                    break;
                case ResourceKind.Prestige:
                    state.Secondary.Prestige = Math.Max(0, state.Secondary.Prestige + RoundToInt(amount));
                    break;
                default:
                    break;
            }
        }

        private static void EnsureContainers(GameState state)
        {
            if (state.Resources == null)
            {
                state.Resources = new ResourceState();
            }

            if (state.Secondary == null)
            {
                state.Secondary = new SecondaryState();
            }
        }

        private static float Clamp100(float value)
        {
            return GameStateFactory.ClampRange(value, 0f, 100f);
        }

        private static int RoundToInt(float amount)
        {
            return (int)Math.Round((double)amount, MidpointRounding.AwayFromZero);
        }
    }
}
