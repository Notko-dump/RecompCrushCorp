using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RecompCrushCorp.Core;

namespace RecompCrushCorp.Cli;

public static class Program
{
    public static int Main(string[] args) => CliRunner.Run(args, Console.Out, Console.Error);
}

/// <summary>
/// Headless CLI entrypoint for testing and auditing CrushCorp decompilation artifacts.
/// </summary>
public static class CliRunner
{
    private const int ExitSuccess = 0;
    private const int ExitUsageError = 2;
    private const int ExitAuditFailed = 3;
    private const int ExitIoError = 4;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            PrintHelp(stdout);
            return ExitSuccess;
        }

        bool asJson = args.Contains("--json", StringComparer.Ordinal);
        bool strict = args.Contains("--strict", StringComparer.Ordinal);
        string[] positional = args
            .Where(a => a is not "--json" and not "--strict")
            .ToArray();

        if (positional.Length == 0)
        {
            PrintHelp(stderr);
            return ExitUsageError;
        }

        string command = positional[0];
        string[] rest = positional[1..];

        try
        {
            return command switch
            {
                "natural-sort" => HandleNaturalSort(rest, asJson, stdout, stderr),
                "save-slot" => HandleSaveSlot(rest, asJson, stdout, stderr),
                "audit-build" => HandleAuditBuild(rest, asJson, strict, stdout, stderr),
                "audit-source" => HandleAuditSource(rest, asJson, strict, stdout, stderr),
                _ => UnknownCommand(command, stderr)
            };
        }
        catch (DirectoryNotFoundException ex)
        {
            stderr.WriteLine($"Error: {ex.Message}");
            return ExitIoError;
        }
        catch (ArgumentException ex)
        {
            stderr.WriteLine($"Error: {ex.Message}");
            return ExitUsageError;
        }
    }

    private static int HandleNaturalSort(string[] items, bool asJson, TextWriter stdout, TextWriter stderr)
    {
        if (items.Length == 0)
        {
            stderr.WriteLine("Usage: natural-sort [--json] <item1> <item2> ...");
            return ExitUsageError;
        }

        string[] sorted = items.OrderBy(x => x, NaturalSortComparer.Instance).ToArray();
        if (asJson)
        {
            stdout.WriteLine(JsonSerializer.Serialize(sorted, JsonOptions));
        }
        else
        {
            foreach (string item in sorted)
            {
                stdout.WriteLine(item);
            }
        }

        return ExitSuccess;
    }

    private static int HandleSaveSlot(string[] items, bool asJson, TextWriter stdout, TextWriter stderr)
    {
        if (items.Length == 0)
        {
            stderr.WriteLine("Usage: save-slot [--json] <file1> <file2> ...");
            return ExitUsageError;
        }

        IReadOnlyList<SaveSlotEntry> parsed = SaveSlotParser.ParseAndSort(items);
        if (asJson)
        {
            stdout.WriteLine(JsonSerializer.Serialize(parsed, JsonOptions));
        }
        else
        {
            foreach (SaveSlotEntry entry in parsed)
            {
                stdout.WriteLine($"Slot {entry.SlotIndex}: {entry.FileName}");
            }
        }

        return ExitSuccess;
    }

    private static int HandleAuditBuild(string[] args, bool asJson, bool strict, TextWriter stdout, TextWriter stderr)
    {
        if (args.Length != 1)
        {
            stderr.WriteLine("Usage: audit-build [--json] [--strict] <build-dir>");
            return ExitUsageError;
        }

        BuildAuditReport report = BuildAuditor.Audit(args[0]);
        if (asJson)
        {
            stdout.WriteLine(JsonSerializer.Serialize(report, JsonOptions));
        }
        else
        {
            stdout.WriteLine($"Build Directory: {report.BuildDirectory}");
            stdout.WriteLine($"Unity Version:   {report.UnityVersion ?? "unknown"}");
            stdout.WriteLine($"Backend:         {report.ScriptingBackend}");
            stdout.WriteLine($"Total Size:      {report.TotalBytes:N0} bytes");
            stdout.WriteLine($"Managed Size:    {report.ManagedBytes:N0} bytes");
            stdout.WriteLine($"StreamingAssets: {report.StreamingAssetsBytes:N0} bytes");
            stdout.WriteLine($"Windows Blockers:{report.WindowsOnlyBlockers.Count}");
            foreach (string blocker in report.WindowsOnlyBlockers)
            {
                stdout.WriteLine($"  - {blocker}");
            }
        }

        return strict && !report.IsPortableWithoutNativeReplacements ? ExitAuditFailed : ExitSuccess;
    }

    private static int HandleAuditSource(string[] args, bool asJson, bool strict, TextWriter stdout, TextWriter stderr)
    {
        if (args.Length != 1)
        {
            stderr.WriteLine("Usage: audit-source [--json] [--strict] <source-dir>");
            return ExitUsageError;
        }

        SourceAuditReport report = SourceAuditor.Audit(args[0]);
        if (asJson)
        {
            stdout.WriteLine(JsonSerializer.Serialize(report, JsonOptions));
        }
        else
        {
            stdout.WriteLine($"Source Directory:   {report.SourceDirectory}");
            stdout.WriteLine($"C# Files:           {report.CSharpFileCount}");
            stdout.WriteLine($"P/Invoke Findings:  {report.PInvokeFindings.Count}");
            stdout.WriteLine($"Windows P/Invokes:  {report.WindowsPInvokeLibraries.Count}");
            stdout.WriteLine($"Generated Files:    {report.CompilerGeneratedFiles.Count}");
            stdout.WriteLine($"Cross-Platform Ready: {report.IsCrossPlatformReady}");
        }

        return strict && !report.IsCrossPlatformReady ? ExitAuditFailed : ExitSuccess;
    }

    private static int UnknownCommand(string command, TextWriter stderr)
    {
        stderr.WriteLine($"Unknown command: '{command}'. Run with --help for usage.");
        return ExitUsageError;
    }

    private static void PrintHelp(TextWriter writer)
    {
        writer.WriteLine("RecompCrushCorp Headless CLI");
        writer.WriteLine("Commands:");
        writer.WriteLine("  natural-sort [--json] <items...>         Sort strings with cross-platform natural ordering");
        writer.WriteLine("  save-slot [--json] <files...>            Parse and sort SaveData<N> slot filenames");
        writer.WriteLine("  audit-build [--json] [--strict] <dir>    Audit a shipped Unity build directory");
        writer.WriteLine("  audit-source [--json] [--strict] <dir>   Audit decompiled C# source for portability");
    }
}
