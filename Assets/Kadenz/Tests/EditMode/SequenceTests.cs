using System.Collections.Generic;
using System.Linq;
using Kadenz.Content;
using Kadenz.Core;
using Kadenz.Core.Sequences;
using NUnit.Framework;
using UnityEditor;

namespace Kadenz.Tests.EditMode
{
    public class SequenceTests
    {
        private readonly SequenceLibrary _library = TestLibrary.Create();

        [TestCase("", "")]
        [TestCase("LA", "")]
        [TestCase("LAL", "Basic@0")]
        [TestCase("LALAL", "Basic@0 Basic@2")]
        [TestCase("RALAL", "Strong@0 Basic@2")]
        [TestCase("RHALLAHR", "BroadsideA@0 BroadsideB@3")]
        [TestCase("RALALU", "Strong@0 Basic@2 AttackUp@3")]
        [TestCase("LSRU", "Shield@0 ShieldUp@0")]
        [TestCase("RALALSRGL", "Strong@0 Basic@2 Shield@4 Energy@6")]
        [TestCase("LAXL", "")]
        [TestCase("LA.L", "")]
        [TestCase("..LAL.RAL", "Basic@2 Strong@6")]
        public void Matcher_FindsEveryUninterruptedOccurrence_InFiringOrder(string master, string expected) =>
            Assert.That(TestLibrary.Describe(_library, master), Is.EqualTo(expected));

        [Test]
        public void EnergyCost_IsTheSumOverTheTokens()
        {
            Assert.That(_library.EnergyCost(_library.Abilities.First(a => a.Name == "Bomb")), Is.EqualTo(1));
            Assert.That(_library.EnergyCost(_library.Abilities.First(a => a.Name == "Basic")), Is.EqualTo(0));
        }

        // ---------- linter ----------

        private static List<LintFinding> LintWith(params AbilityDefinition[] abilities) =>
            LibraryLinter.Lint(new SequenceLibrary(TestLibrary.Tokens, abilities));

        private static AbilityDefinition Attack(string name, string sequence) =>
            new AbilityDefinition { Name = name, Sequence = sequence, Type = TokenType.Attack };

        [Test]
        public void Linter_AcceptsTheStarterLibrary() => Assert.That(LibraryLinter.Lint(_library), Is.Empty);

        [Test]
        public void Linter_FindsContainedAbility_UnlessIntended()
        {
            // The concept's own cycle pair breaks the rule: RALL contains RAL.
            var findings = LintWith(Attack("Strong", "RAL"), Attack("Cycle", "RALL"));
            Assert.That(findings.Single().Severity, Is.EqualTo(LintSeverity.Error));
            Assert.That(findings.Single().Ability, Is.EqualTo("Cycle"));

            var intended = Attack("Cycle", "RALL");
            intended.MayContainOthers = true;
            Assert.That(LintWith(Attack("Strong", "RAL"), intended), Is.Empty);
        }

        [TestCase("LAL", LintSeverity.Error)] // duplicate
        [TestCase("RAZL", LintSeverity.Error)] // unknown token
        [TestCase("RSL", LintSeverity.Error)] // no attack token
        [TestCase("RULAR", LintSeverity.Error)] // U in the middle
        [TestCase("ARR", LintSeverity.Warning)] // typed token on the edge
        [TestCase("", LintSeverity.Error)]
        public void Linter_FindsBrokenRule(string sequence, LintSeverity expected)
        {
            var findings = LintWith(Attack("Basic", "LAL"), Attack("Other", sequence));
            Assert.That(findings.Select(f => f.Severity), Is.EqualTo(new[] { expected }), string.Join("\n", findings));
        }

        [TestCase("LAL", "LAL", 1)]
        [TestCase("RAL", "RAL", 0)]
        [TestCase("RHALL", "LLAHR", 2)]
        [TestCase("LLAHR", "RHALL", 1)]
        [TestCase("LAL", "ALU", 2)]
        public void OverlapDepth_AndMarginalCost(string first, string second, int depth)
        {
            Assert.That(LibraryLinter.OverlapDepth(first, second), Is.EqualTo(depth));
            Assert.That(LibraryLinter.MarginalCost(first, second), Is.EqualTo(second.Length - depth));
        }

        // ---------- the real asset ----------

        [Test]
        public void LibraryAsset_PassesTheLinter_AndCoversTheStartLoadout()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<MissionTuning>("Assets/Kadenz/Settings/MissionTuning.asset");
            Assert.That(tuning, Is.Not.Null);
            Assert.That(LibraryLinter.Lint(tuning.Library.Library), Is.Empty);
            Assert.That(tuning.Library.TokenColors.Length, Is.EqualTo(tuning.Library.Tokens.Length));
            foreach (var slot in tuning.Pilot.StartLoadout)
            {
                Assert.That(SequenceMatcher.FindAll(tuning.Library.Library, slot.Tokens), Is.Not.Empty, slot.Tokens);
            }
            foreach (TriggerKind kind in System.Enum.GetValues(typeof(TriggerKind))) Assert.That(tuning.Pilot.TriggerFor(kind).Name, Is.Not.Empty);
        }

        // ---------- loadout ----------

        private static Loadout NewLoadout() => new Loadout(new[]
        {
            new SlotConfig { Trigger = TriggerKind.Primary, Tokens = "LAL" },
            new SlotConfig { Trigger = TriggerKind.Secondary, Tokens = "RAL" },
            new SlotConfig { Trigger = TriggerKind.DamageDealt, Tokens = "" },
        });

        [Test]
        public void Loadout_PropellersAreRowsAfterTheSlots_WithTheirOwnSocketCount()
        {
            var loadout = new Loadout(new[] { new SlotConfig { Tokens = "" } }, new[]
            {
                new PropellerSlotConfig { Tokens = "L", Sockets = 4 }, new PropellerSlotConfig { Sockets = 0 },
            });
            Assert.That(loadout.TokensOf(1), Is.Empty, "a slot that is out of order");
            Assert.That(loadout.TokensOf(Loadout.MaxSlots), Is.EqualTo("L..."));
            Assert.That(loadout.TokensOf(Loadout.MaxSlots + 1), Is.Empty);
            loadout.Exchange(Loadout.MaxSlots, 3, 'A');
            Assert.That(loadout.TokensOf(Loadout.MaxSlots), Is.EqualTo("L..A"));
            var random = new Rng(1);
            Assert.That(loadout.TryKnockOut(ref random, out var row, out _, out _), Is.True);
            Assert.That(row, Is.EqualTo(Loadout.MaxSlots), "hits shake propellers too");
            Assert.Throws<System.ArgumentException>(() => new Loadout(new[] { new SlotConfig() }, new[] { new PropellerSlotConfig { Sockets = 5 } }));
        }

        [Test]
        public void Loadout_Exchange_ReturnsWhatWasInTheSocket()
        {
            var loadout = NewLoadout();
            Assert.That(loadout.Exchange(0, 3, 'A'), Is.EqualTo(TokenDefinition.Empty));
            Assert.That(loadout.Exchange(0, 1, 'S'), Is.EqualTo('A'));
            Assert.That(loadout.TokensOf(0), Is.EqualTo("LSLA.."));
        }

        [Test]
        public void Loadout_MoreGondolasAndLargerNiches_ComeFromTheStartLoadout()
        {
            var loadout = new Loadout(new[]
            {
                new SlotConfig { Trigger = TriggerKind.Primary, Tokens = "LAL", Sockets = 8 },
                new SlotConfig { Trigger = TriggerKind.Secondary },
                new SlotConfig { Trigger = TriggerKind.Special },
                new SlotConfig { Trigger = TriggerKind.EnemyDestroyed, Sockets = 7 },
            });
            Assert.That(loadout.SlotCount, Is.EqualTo(4));
            Assert.That(loadout.TokensOf(0), Is.EqualTo("LAL....."));
            Assert.That(loadout.TokensOf(3), Is.EqualTo("......."));
            loadout.CycleTrigger(3);
            Assert.That(loadout.TriggerOf(3), Is.EqualTo(TriggerKind.DamageDealt));
            Assert.Throws<System.ArgumentException>(() => new Loadout(new[] { new SlotConfig { Tokens = "LALALAL" } }), "7 tokens, 6 sockets");
        }

        [Test]
        public void Loadout_CycleTrigger_SkipsTriggersInUse()
        {
            var loadout = NewLoadout();
            loadout.CycleTrigger(0);
            Assert.That(loadout.TriggerOf(0), Is.EqualTo(TriggerKind.Special));
            loadout.CycleTrigger(0);
            Assert.That(loadout.TriggerOf(0), Is.EqualTo(TriggerKind.EnemyDestroyed));
            loadout.CycleTrigger(0);
            Assert.That(loadout.TriggerOf(0), Is.EqualTo(TriggerKind.Primary));
        }

        [Test]
        public void Loadout_KnockOut_RemovesEveryTokenOnce_ThenReportsEmpty()
        {
            var loadout = NewLoadout();
            var random = new Rng(5);
            var removed = new List<char>();
            while (loadout.TryKnockOut(ref random, out var slot, out var socket, out var token))
            {
                Assert.That(loadout.TokenAt(slot, socket), Is.EqualTo(TokenDefinition.Empty));
                removed.Add(token);
                Assert.That(removed.Count, Is.LessThanOrEqualTo(6));
            }
            Assert.That(removed, Is.EquivalentTo("LALRAL".ToCharArray()));
        }
    }
}
