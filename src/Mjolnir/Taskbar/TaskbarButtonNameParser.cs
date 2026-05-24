using System.Text.RegularExpressions;

namespace Mjolnir.Taskbar;

internal static partial class TaskbarButtonNameParser
{
    [GeneratedRegex(@"\s*-\s*\d+\s+running\s+windows?\s*(pinned)?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex RunningWindowsSuffixRegex();

    internal static string Normalize(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var result = name.Trim();

        var runningMatch = RunningWindowsSuffixRegex().Match(result);
        if (runningMatch.Success)
        {
            result = result[..runningMatch.Index].TrimEnd();
        }

        const string runningWindowSuffix = " - Running window";
        if (result.EndsWith(runningWindowSuffix, StringComparison.OrdinalIgnoreCase))
        {
            result = result[..^runningWindowSuffix.Length].TrimEnd();
        }

        if (result.EndsWith(" pinned", StringComparison.OrdinalIgnoreCase))
        {
            result = result[..^" pinned".Length].TrimEnd();
        }

        return result;
    }

    internal static string GetProcessNameGuess(string normalizedAppName)
    {
        if (string.IsNullOrWhiteSpace(normalizedAppName))
        {
            return string.Empty;
        }

        // "Google Chrome" -> chrome, "Visual Studio Code" -> Code (last word is weak; keep full for GetProcessesByName loop)
        var lastSpace = normalizedAppName.LastIndexOf(' ');
        if (lastSpace > 0)
        {
            var lastWord = normalizedAppName[(lastSpace + 1)..];
            if (lastWord.Length >= 3)
            {
                return lastWord;
            }
        }

        return normalizedAppName;
    }
}
