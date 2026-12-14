using System;
using System.Linq;

namespace MiniHealerImprovementMod
{
    internal enum Totem { None, HealingStream, ManaTide, SpiritLink, Stormlash }

    internal sealed class TotemRules
    {
        internal const int EmergencyCooldown = 150;
        internal Totem Active { get; private set; }
        internal double Remaining => remaining;
        private double remaining;
        private double untilPulse;
        private double interval;

        internal static int Duration(Totem kind)
        {
            switch (kind)
            {
                case Totem.ManaTide: return 10;
                case Totem.SpiritLink: return 6;
                case Totem.HealingStream:
                case Totem.Stormlash: return 20;
                default: return 0;
            }
        }

        internal void Place(Totem kind, int frequencyPercent = 0)
        {
            Active = kind;
            remaining = Duration(kind);
            untilPulse = interval = kind == Totem.SpiritLink ? 1.0 : 2.0 / (1 + frequencyPercent / 100.0);
        }

        internal void Advance(float seconds, Action<Totem> tick)
        {
            if (Active == Totem.None || seconds <= 0) return;
            var elapsed = Math.Min(remaining, seconds);
            remaining -= elapsed;
            if (Active == Totem.ManaTide || Active == Totem.HealingStream || Active == Totem.SpiritLink)
            {
                untilPulse -= elapsed;
                while (untilPulse <= 1e-9)
                {
                    untilPulse += interval;
                    tick(Active);
                }
            }
            if (remaining <= 0) Active = Totem.None;
        }

        // Preserve the exact pool even when rounding or keeping a low-HP member alive.
        internal static long[] Share(long[] health, long[] maximum)
        {
            var pool = health.Sum(h => (decimal)h);
            var capacity = maximum.Sum(h => (decimal)h);
            var result = maximum.Select(h => Math.Max(1L, (long)(pool / capacity * h))).ToArray();
            var delta = pool - result.Sum(h => (decimal)h);
            for (var i = 0; i < result.Length && delta != 0; i++)
            {
                var adjustment = (long)Math.Max(1 - result[i], Math.Min(delta, maximum[i] - result[i]));
                result[i] += adjustment;
                delta -= adjustment;
            }
            return result;
        }
    }
}
