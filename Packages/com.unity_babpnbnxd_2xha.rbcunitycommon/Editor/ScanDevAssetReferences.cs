using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ScanDevAssetReferences
{
    private const string ForbiddenRoot = "Assets/DevAssetsExternal/";

    [MenuItem("Tools/Dev Assets/Scan Build References")]
    public static void ScanBuildReferences()
    {
        var enabledScenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToList();

        if (enabledScenes.Count == 0)
        {
            Debug.LogWarning("No enabled scenes found in Build Settings.");
            return;
        }

        // Maps: scenePath -> (devAsset -> list of referrers)
        var offendersByScene = new Dictionary<string, Dictionary<string, List<string>>>();

        foreach (var scenePath in enabledScenes)
        {
            var allDeps = AssetDatabase.GetDependencies(scenePath, true);
            var nonForbidden = allDeps.Where(p => !p.StartsWith(ForbiddenRoot)).ToList();

            var devAssetReferrers = new Dictionary<string, List<string>>();
            foreach (var asset in nonForbidden)
            {
                var directDeps = AssetDatabase.GetDependencies(asset, false);
                foreach (var dep in directDeps)
                {
                    if (!dep.StartsWith(ForbiddenRoot)) continue;
                    if (!devAssetReferrers.TryGetValue(dep, out var referrers))
                    {
                        referrers = new List<string>();
                        devAssetReferrers[dep] = referrers;
                    }
                    referrers.Add(asset);
                }
            }

            if (devAssetReferrers.Count > 0)
                offendersByScene[scenePath] = devAssetReferrers;
        }

        if (offendersByScene.Count == 0)
        {
            Debug.Log($"No references found to {ForbiddenRoot} in enabled build scenes.");
            EditorUtility.DisplayDialog(
                "Dev Asset Scan",
                $"No references found to:\n{ForbiddenRoot}",
                "OK");
            return;
        }

        var report = new System.Text.StringBuilder();
        report.AppendLine($"Found references to dev-only assets under: {ForbiddenRoot}");
        report.AppendLine();

        foreach (var kvp in offendersByScene)
        {
            report.AppendLine($"Scene: {kvp.Key}");
            foreach (var devAsset in kvp.Value.Keys.OrderBy(k => k))
            {
                report.AppendLine($"  - {devAsset}");
                foreach (var referrer in kvp.Value[devAsset].OrderBy(r => r))
                    report.AppendLine($"      referenced by: {referrer}");
            }
            report.AppendLine();
        }

        Debug.LogError(report.ToString());
        EditorUtility.DisplayDialog(
            "Dev Asset Scan",
            "References found. Check the Console for the full report.",
            "OK");
    }
}