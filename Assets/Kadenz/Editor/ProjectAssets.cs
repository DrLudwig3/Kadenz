using Kadenz.Hub;
using UnityEditor;
using UnityEngine;

namespace Kadenz.Editor
{
    /// <summary>Creates or locates the project's shared assets. Safe to run repeatedly.</summary>
    public static class ProjectAssets
    {
        public const string Root = "Assets/Kadenz";
        public const string TuningPath = Root + "/Settings/HubTuning.asset";
        public const string InputActionsPath = Root + "/Hub/KadenzControls.inputactions";

        [MenuItem("Kadenz/Setup/Create Or Update Shared Assets")]
        public static void EnsureAll()
        {
            EnsureTuning();
            AssetDatabase.SaveAssets();
        }

        public static HubTuning EnsureTuning()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<HubTuning>(TuningPath);
            if (tuning != null) return tuning;
            tuning = ScriptableObject.CreateInstance<HubTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            return tuning;
        }
    }
}
