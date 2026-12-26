using Kadenz.Core.Pilot;
using UnityEngine;
using Wald.CheatConsole;

namespace Kadenz.Pilot
{
    /// <summary>Playtest switches for Window ▸ Analysis ▸ Cheat Console; only on the machine that flies.</summary>
    [CheatClass(name = "Pilot")]
    public sealed class PilotCheats
    {
        private static readonly PilotCheats s_instance = new PilotCheats();
        private static PilotSim s_sim;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_sim = null;

        internal static void SetSim(PilotSim sim) => s_sim = sim;

        public static PilotCheats Get() => s_sim != null ? s_instance : null;

        [Cheat(name = "Endless energy on/off")]
        public void ToggleEndlessEnergy() => s_sim.EndlessEnergy = !s_sim.EndlessEnergy;

        [Cheat(name = "Invincible on/off")]
        public void ToggleInvincible() => s_sim.Invincible = !s_sim.Invincible;
    }
}
