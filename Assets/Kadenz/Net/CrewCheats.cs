using Unity.Netcode;
using Wald.CheatConsole;

namespace Kadenz.Net
{
    /// <summary>
    /// Playtest shortcuts for Window ▸ Analysis ▸ Cheat Console. Only available on the host (the host
    /// owns the game state), so a client Editor shows them greyed out.
    /// </summary>
    [CheatClass(name = "Crew Room")]
    public sealed class CrewCheats
    {
        private static readonly CrewCheats s_instance = new CrewCheats();

        /// <summary>Accessor used by the cheat window; null unless this instance hosts a session.</summary>
        public static CrewCheats Get()
        {
            var session = CrewSession.Current;
            return session != null && session.IsServer && session.IsSpawned ? s_instance : null;
        }

        // Puts the two lowest-slot players into the engineer and pilot zones; the normal countdown follows.
        [Cheat(name = "Launch (P1 + P2)")]
        public void LaunchWithFirstTwo() => CrewSession.Current.CheatOccupyBothZones();

        [Cheat(name = "Return to room")]
        public void ReturnToCrewRoom() => CrewSession.Current.CheatReturn();

        [Cheat(name = "Reset players")]
        public void ResetPlayers() => CrewSession.Current.CheatResetPlayers();

        // Stools back to their start, all cans removed.
        [Cheat(name = "Reset props")]
        public void ResetProps() => CrewSession.Current.CheatResetProps();
    }
}
