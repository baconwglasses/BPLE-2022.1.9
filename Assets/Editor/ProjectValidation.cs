using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class ProjectValidation
{
	private static readonly Regex GuidRegex =
		new Regex(@"guid:\s*([0-9a-fA-F]{32})", RegexOptions.Compiled);

	private static readonly string[] YamlExtensions =
	{
		".unity", ".prefab", ".asset", ".mat", ".controller", ".anim",
		".overrideController", ".playable", ".mask", ".flare", ".physicMaterial",
		".physicsMaterial2D", ".guiskin", ".fontsettings", ".lighting",
		".renderTexture", ".signal", ".mixer", ".spriteatlas", ".brush",
		".terrainlayer"
	};

	[MenuItem("BPLE/Project Health/Validate Project")]
	public static void ValidateFromMenu()
	{
		try
		{
			Validate();
			EditorUtility.DisplayDialog(
				"Project Validation",
				"Project validation passed.",
				"OK");
		}
		catch (Exception exception)
		{
			EditorUtility.DisplayDialog(
				"Project Validation Failed",
				exception.Message,
				"OK");
			throw;
		}
	}

	public static void ValidateFromCommandLine()
	{
		Validate();
	}

	private static void Validate()
	{
		string projectPath = Orchestrate.ProjectPath;
		var failures = new List<string>();

		ValidateUnityVersion(projectPath, failures);
		ValidateRequiredFiles(projectPath, failures);
		ValidateMetaFiles(projectPath, failures);
		ValidateEnabledScenes(projectPath, failures);

		if (failures.Count > 0)
		{
			string message =
				"Project validation failed:\n\n" +
				string.Join("\n", failures.Select(failure => "- " + failure));
			Debug.LogError(message);
			throw new InvalidOperationException(message);
		}

		Debug.Log("[Project Health] Validation passed.");
	}

	private static void ValidateUnityVersion(string projectPath, List<string> failures)
	{
		string versionPath = Path.Combine(projectPath, "ProjectSettings", "ProjectVersion.txt");
		if (!File.Exists(versionPath))
		{
			failures.Add("Missing ProjectSettings/ProjectVersion.txt.");
			return;
		}

		string version = File.ReadAllText(versionPath);
		if (!version.Contains("m_EditorVersion: 2021.3.45f2"))
			failures.Add("Project was not generated with the documented Unity 2021.3.45f2 editor.");
	}

	private static void ValidateRequiredFiles(string projectPath, List<string> failures)
	{
		string[] requiredFiles =
		{
			"Assets/Editor/Orchestrate.cs",
			"Packages/manifest.json",
			"Packages/packages-lock.json",
			"ProjectSettings/EditorBuildSettings.asset"
		};

		foreach (string relativePath in requiredFiles)
		{
			if (!File.Exists(Path.Combine(projectPath, relativePath)))
				failures.Add("Missing required file: " + relativePath);
		}
	}

	private static void ValidateMetaFiles(string projectPath, List<string> failures)
	{
		var guidToMeta = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
		string assetsPath = Path.Combine(projectPath, "Assets");
		string[] metaFiles = Directory.GetFiles(assetsPath, "*.meta", SearchOption.AllDirectories);

		foreach (string absoluteMetaPath in metaFiles)
		{
			string metaPath = absoluteMetaPath.Replace('\\', '/');
			string assetPath = metaPath.Substring(0, metaPath.Length - 5);

			if (!File.Exists(assetPath) && !Directory.Exists(assetPath))
				failures.Add("Orphan .meta file: " + Path.GetRelativePath(projectPath, absoluteMetaPath));

			string metaContents = File.ReadAllText(absoluteMetaPath);
			if (metaContents.Contains("<<<<<<<") ||
				metaContents.Contains("=======") ||
				metaContents.Contains(">>>>>>>"))
			{
				failures.Add("Merge conflict markers in .meta file: " +
					Path.GetRelativePath(projectPath, absoluteMetaPath));
			}

			Match match = GuidRegex.Match(metaContents);
			if (!match.Success)
				continue;

			string guid = match.Groups[1].Value.ToLowerInvariant();
			if (!guidToMeta.TryGetValue(guid, out List<string> paths))
			{
				paths = new List<string>();
				guidToMeta.Add(guid, paths);
			}
			paths.Add(metaPath);
		}

		foreach (KeyValuePair<string, List<string>> entry in guidToMeta)
		{
			if (entry.Value.Count > 1)
			{
				failures.Add(
					"Duplicate GUID " + entry.Key + ":\n  " +
					string.Join("\n  ", entry.Value.Select(path =>
						Path.GetRelativePath(projectPath, path))));
			}
		}

		var missingCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
		foreach (string absoluteFile in Directory.GetFiles(assetsPath, "*.*", SearchOption.AllDirectories))
		{
			if (!YamlExtensions.Contains(Path.GetExtension(absoluteFile), StringComparer.OrdinalIgnoreCase))
				continue;

			string text = File.ReadAllText(absoluteFile);
			if (!text.StartsWith("%YAML"))
				continue;

			var seenGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (Match match in GuidRegex.Matches(text))
			{
				string guid = match.Groups[1].Value.ToLowerInvariant();
				if (guid == "0000000000000000e000000000000000" ||
					guid == "0000000000000000f000000000000000")
				{
					continue;
				}
				if (!seenGuids.Add(guid))
					continue;

				if (!missingCache.TryGetValue(guid, out bool missing))
				{
					missing = string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid));
					missingCache.Add(guid, missing);
				}

				if (missing)
				{
					string relativePath = Path.GetRelativePath(projectPath, absoluteFile);
					failures.Add("Broken asset reference " + guid + " in " + relativePath);
				}
			}
		}
	}

	private static void ValidateEnabledScenes(string projectPath, List<string> failures)
	{
		int enabledCount = 0;
		foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
		{
			if (!scene.enabled)
				continue;

			enabledCount++;
			string absolutePath = Path.IsPathRooted(scene.path)
				? scene.path
				: Path.Combine(projectPath, scene.path);
			if (!File.Exists(absolutePath))
				failures.Add("Enabled build scene is missing: " + scene.path);
		}

		if (enabledCount == 0)
			failures.Add("No enabled scenes are configured in EditorBuildSettings.");
	}
}
