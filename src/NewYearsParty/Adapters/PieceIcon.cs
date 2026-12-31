using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using NewYearsParty.Core;

namespace NewYearsParty.Adapters;

/// <summary>
/// Puts each piece's icon where the game's web UI looks for pictures, next to the game's furniture icons. An icon is
/// written only when the file there is missing or differs, so a mod update brings its new icon.
/// </summary>
internal static class PieceIcon
{
    /// <summary>What the background writer has to say, held for the main thread: a worker never logs to the console.</summary>
    private static readonly ConcurrentQueue<string> Messages = new();

    /// <summary>Call on the main thread, since Unity gives the folder's path only there. The icons are written in the background.</summary>
    public static void Place()
    {
        var folder = Path.Combine(Application.streamingAssetsPath, "WebUI", "Res", "Mods", "NewYearsParty");

        Task.Run(() =>
        {
            var files = Pieces.All.Select(look => look.IconFile).Concat(Papers.All.Select(paper => paper.IconFile)).Append(LightButton.IconFile).ToArray();
            var written = files.Count(file => Place(folder, file));

            Messages.Enqueue($"{written} of {files.Length} icons written, the others were in place");
        });
    }

    /// <summary>Call on the main thread: logs what the background writer has finished so far.</summary>
    public static void Report(Action<string> log)
    {
        while (Messages.TryDequeue(out var message)) log(message);
    }

    private static bool Place(string folder, string file)
    {
        try
        {
            return Write(folder, file, PieceModel.Resource(file));
        }
        catch (Exception ex)
        {
            Messages.Enqueue($"the icon {file} could not be written, so its tile shows without one: {ex.Message}");

            return false;
        }
    }

    /// <summary>Writes the file unless it already holds these bytes. Returns whether it wrote.</summary>
    private static bool Write(string folder, string name, byte[] bytes)
    {
        var file = Path.Combine(folder, name);

        if (File.Exists(file) && File.ReadAllBytes(file).SequenceEqual(bytes)) return false;

        Directory.CreateDirectory(folder);
        File.WriteAllBytes(file, bytes);

        return true;
    }
}
