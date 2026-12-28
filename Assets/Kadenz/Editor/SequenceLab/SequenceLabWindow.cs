using System.Collections.Generic;
using System.Linq;
using Kadenz.Content;
using Kadenz.Core.Sequences;
using UnityEditor;
using UnityEngine;

namespace Kadenz.Editor
{
    /// <summary>
    /// Kadenz ▸ Sequence Lab: type or click a master sequence and see what fires; second tab: linter findings
    /// and how deep abilities overlap. Only displays what Core calculates.
    /// </summary>
    public sealed class SequenceLabWindow : EditorWindow
    {
        private const float Chip = 34f;
        private const float ChipStep = 38f;
        private const float BarHeight = 20f;

        private static readonly string[] s_tabs = { "Try sequences", "Library check" };

        [SerializeField] private string _master = "RALALSRGL";
        [SerializeField] private int _tab;
        [SerializeField] private TriggerKind _trigger;

        private MissionTuning _tuning;
        private Vector2 _scroll;

        [MenuItem("Kadenz/Sequence Lab")]
        public static void Open() => GetWindow<SequenceLabWindow>("Sequence Lab").minSize = new Vector2(560f, 420f);

        private void OnGUI()
        {
            if (_tuning == null) _tuning = AssetDatabase.LoadAssetAtPath<MissionTuning>(MissionAssets.TuningPath);
            if (_tuning == null)
            {
                EditorGUILayout.HelpBox("No MissionTuning asset. Run Kadenz > Build > Everything.", MessageType.Warning);
                return;
            }
            _tab = GUILayout.Toolbar(_tab, s_tabs);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (_tab == 0) DrawTry(_tuning.Library.Library);
            else DrawCheck(_tuning.Library.Library);
            EditorGUILayout.EndScrollView();
        }

        private void DrawTry(SequenceLibrary library)
        {
            EditorGUILayout.Space();
            _master = EditorGUILayout.TextField("Master sequence", _master).ToUpperInvariant();
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (var token in library.Tokens)
                {
                    GUI.backgroundColor = _tuning.Library.ColorOf(token.Symbol);
                    if (GUILayout.Button(token.Symbol.ToString(), GUILayout.Width(Chip), GUILayout.Height(Chip))) Append(token.Symbol);
                }
                GUI.backgroundColor = Color.white;
                if (GUILayout.Button("gap", GUILayout.Height(Chip))) Append(TokenDefinition.Empty);
                if (GUILayout.Button("Remove last", GUILayout.Height(Chip)) && _master.Length > 0) Append(null);
                if (GUILayout.Button("Clear", GUILayout.Height(Chip))) SetMaster("");
            }
            _trigger = (TriggerKind)EditorGUILayout.EnumPopup("Trigger", _trigger);

            var matches = SequenceMatcher.FindAll(library, _master);
            DrawMatches(library, matches);

            var tokens = SequenceMatcher.TokenCount(_master);
            var energy = matches.Sum(m => library.EnergyCost(library.Abilities[m.Ability]));
            var cooldown = _tuning.Pilot.TriggerFor(_trigger).CooldownFor(_master);
            EditorGUILayout.LabelField("Activations", $"{matches.Count} from {tokens} tokens" + (tokens > 0 ? $" ({(float)matches.Count / tokens:0.00} per token)" : ""));
            EditorGUILayout.LabelField("Energy cost", energy.ToString());
            EditorGUILayout.LabelField("Cooldown", $"{cooldown:0.00} s");
            if (_master.Length > Loadout.MaxSockets)
                EditorGUILayout.HelpBox($"Longer than the largest niche on the ship ({Loadout.MaxSockets} sockets).", MessageType.Info);
            foreach (var symbol in _master.Where(c => c != TokenDefinition.Empty && !library.IsToken(c)).Distinct())
                EditorGUILayout.HelpBox($"'{symbol}' is not a token.", MessageType.Warning);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Abilities", EditorStyles.boldLabel);
            foreach (var ability in library.Abilities)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(ability.Name, ability.Sequence);
                    if (GUILayout.Button("Append (overlapping)", GUILayout.Width(150f)))
                        SetMaster(_master + ability.Sequence.Substring(DockingDepth(_master, ability.Sequence)));
                }
            }
        }

        /// <summary>Most tokens of <paramref name="sequence"/> that are already there at the end of the master.</summary>
        private static int DockingDepth(string master, string sequence)
        {
            for (var depth = Mathf.Min(master.Length, sequence.Length); depth > 0; depth--)
            {
                if (depth < sequence.Length && string.CompareOrdinal(master, master.Length - depth, sequence, 0, depth) == 0) return depth;
            }
            return 0;
        }

        private void Append(char? symbol) =>
            SetMaster(symbol.HasValue ? _master + symbol.Value : _master.Substring(0, _master.Length - 1));

        private void SetMaster(string master)
        {
            _master = master;
            // The text field would otherwise keep showing its own copy while it has the focus.
            GUI.FocusControl(null);
        }

        private void DrawMatches(SequenceLibrary library, List<Activation> matches)
        {
            var area = GUILayoutUtility.GetRect(Mathf.Max(200f, _master.Length * ChipStep + 160f), Chip + 14f + matches.Count * (BarHeight + 3f));
            for (var i = 0; i < _master.Length; i++)
            {
                var rect = new Rect(area.x + 6f + i * ChipStep, area.y + 6f, Chip, Chip);
                if (_master[i] != TokenDefinition.Empty) EditorGUI.DrawRect(rect, _tuning.Library.ColorOf(_master[i]));
                GUI.Label(rect, _master[i].ToString(), ChipStyle);
            }
            for (var i = 0; i < matches.Count; i++)
            {
                var ability = library.Abilities[matches[i].Ability];
                var rect = new Rect(area.x + 6f + matches[i].Start * ChipStep, area.y + Chip + 10f + i * (BarHeight + 3f),
                    matches[i].Length * ChipStep - (ChipStep - Chip), BarHeight);
                EditorGUI.DrawRect(rect, new Color(0.35f, 0.55f, 0.75f));
                rect.width += 160f;
                rect.x += 4f;
                GUI.Label(rect, ability.Name, EditorStyles.whiteBoldLabel);
            }
        }

        private static GUIStyle ChipStyle
        {
            get
            {
                var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
                style.normal.textColor = Color.black;
                return style;
            }
        }

        private static void DrawCheck(SequenceLibrary library)
        {
            var findings = LibraryLinter.Lint(library);
            if (findings.Count == 0) EditorGUILayout.HelpBox("The library follows all design rules.", MessageType.Info);
            foreach (var finding in findings)
                EditorGUILayout.HelpBox($"{finding.Ability}: {finding.Message}", finding.Severity == LintSeverity.Error ? MessageType.Error : MessageType.Warning);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Extra tokens needed to chain the column's ability after the row's (shared tokens in brackets)", EditorStyles.wordWrappedLabel);
            const float nameWidth = 105f;
            const float cellWidth = 62f;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("", GUILayout.Width(nameWidth));
                foreach (var ability in library.Abilities) GUILayout.Label(ability.Sequence, EditorStyles.miniBoldLabel, GUILayout.Width(cellWidth));
            }
            foreach (var first in library.Abilities)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(first.Name, GUILayout.Width(nameWidth));
                    foreach (var second in library.Abilities)
                    {
                        var depth = LibraryLinter.OverlapDepth(first.Sequence, second.Sequence);
                        GUI.color = depth >= 2 ? new Color(0.6f, 1f, 0.6f) : depth == 1 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                        GUILayout.Label($"{LibraryLinter.MarginalCost(first.Sequence, second.Sequence)} ({depth})", GUILayout.Width(cellWidth));
                    }
                    GUI.color = Color.white;
                }
            }
        }
    }
}
