using Kadenz.Core.Pilot;
using Kadenz.Core.Sequences;
using Kadenz.Net;

namespace Kadenz.Pilot
{
    /// <summary>
    /// Runs the combat on the pilot's machine: takes the replicated loadout in, sends status, fired slots and
    /// hits out. Nothing here waits for the network, so flying and firing are immediate on a client too.
    /// </summary>
    public sealed class PilotRunner
    {
        // A frame hitch is simulated in several steps, so nothing jumps far at once.
        private const float MaxStep = 1f / 30f;

        private readonly MissionLink _link;
        private float _untilStatus;

        public PilotRunner(MissionLink link)
        {
            _link = link;
            Sim = new PilotSim(link.Tuning.Pilot, link.Tuning.Library.Library, link.Info.Seed);
        }

        public PilotSim Sim { get; }

        /// <summary>Raised after every simulation step; the event lists of <see cref="Sim"/> are valid then.</summary>
        public event System.Action Stepped;

        public void Tick(float deltaTime, PilotInput input)
        {
            // Until the first loadout has arrived the simulation uses the start loadout.
            for (var slot = 0; _link.HasLoadout && slot < Loadout.MaxSlots; slot++)
                Sim.SetSlot(slot, _link.TriggerOf(slot), _link.TokensOf(slot));
            for (var i = 0; _link.HasLoadout && i < Loadout.Propellers; i++) Sim.SetPropeller(i, _link.PropellerTokensOf(i));

            var wasFlying = Sim.Outcome == MissionOutcome.Flying;
            for (var left = deltaTime; left > 0f; left -= MaxStep)
            {
                Sim.Tick(left < MaxStep ? left : MaxStep, input);
                foreach (var fired in Sim.Fired) _link.ReportFired(fired.Slot, fired.Tokens, fired.FizzledMask);
                foreach (var hit in Sim.Hits) _link.ReportHit(hit.Absorbed);
                for (var i = 0; i < Sim.CargoCaught; i++) _link.ReportCargoCaught();
                Stepped?.Invoke();
            }

            _untilStatus -= deltaTime;
            var justEnded = wasFlying && Sim.Outcome != MissionOutcome.Flying;
            if (!justEnded && (!wasFlying || _untilStatus > 0f)) return;
            _untilStatus = 1f / _link.Tuning.StatusRate;
            _link.ReportStatus(new PilotStatus
            {
                Outcome = Sim.Outcome,
                Shielded = Sim.ShieldTime > 0f,
                Hull = (short)Sim.Hull,
                Energy = (short)Sim.Energy,
                Kills = Sim.Kills,
                Scroll = Sim.ScrollDistance,
            });
        }
    }
}
