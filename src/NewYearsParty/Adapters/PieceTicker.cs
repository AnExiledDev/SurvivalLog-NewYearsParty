using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;
using UnityEngine;

namespace NewYearsParty.Adapters;

/// <summary>
/// Hands each frame to the pieces' animation, which has to follow the game every frame, and to the checks that only
/// run after a hook asked for them (the tables, uninstall prep), each of which returns at its first line otherwise.
/// Each distinct failure is logged once and never rethrown into the game.
/// </summary>
public sealed class PieceTicker : MonoBehaviour
{
    private const int MaxReportedFailures = 10;

    internal static Action<double> Check = _ => { };

    /// <summary>Runs after the game has moved everyone, so a turned bone stays turned.</summary>
    internal static Action Late = () => { };
    internal static Action<string> Log = _ => { };
    private static readonly HashSet<string> ReportedFailures = new();

    public PieceTicker(IntPtr pointer) : base(pointer)
    {
    }

    private void Update()
    {
        try
        {
            Check(Clock.Now);
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    private void LateUpdate()
    {
        try
        {
            Late();
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    private static void Report(Exception ex)
    {
        if (ReportedFailures.Count < MaxReportedFailures && ReportedFailures.Add(ex.GetType().FullName + ": " + ex.Message)) Log("update failed (each distinct failure reported once): " + ex);
    }
}
