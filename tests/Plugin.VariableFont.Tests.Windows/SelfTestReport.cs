using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

namespace Plugin.VariableFont.Tests.Windows;

/// <summary>Launches the test host once in self-test mode and loads its report.</summary>
public static class SelfTestReport
{
   public sealed record Check(string Name, bool Passed, string Detail);

   public sealed record Result(IReadOnlyDictionary<string, Check> Checks, string OutputDirectory, string? Error);

   private static readonly Lazy<Result> _result = new(Run);

   public static Result Current => _result.Value;

   private static Result Run()
   {
      var exe = Environment.GetEnvironmentVariable("VF_WINDOWS_TESTHOST_EXE")
                ?? typeof(SelfTestReport).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                   .FirstOrDefault(a => a.Key == "TestHostExe")?.Value;
      var output = Path.Combine(Path.GetTempPath(), "vf-windows-selftest", Guid.NewGuid().ToString("N"));

      if (exe is null || !File.Exists(exe))
         return new Result(new Dictionary<string, Check>(), output, $"Test host not found at '{exe}'. Build tests/Plugin.VariableFont.TestHost for net10.0-windows10.0.19041.0 or set VF_WINDOWS_TESTHOST_EXE.");

      var start = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe)! };
      start.Environment["VF_WINDOWS_SELFTEST"] = output;
      using var process = Process.Start(start)!;
      if (!process.WaitForExit(TimeSpan.FromMinutes(3)))
      {
         process.Kill(entireProcessTree: true);
         return new Result(new Dictionary<string, Check>(), output, "The test host did not finish within 3 minutes.");
      }

      var reportPath = Path.Combine(output, "report.json");
      if (!File.Exists(reportPath))
         return new Result(new Dictionary<string, Check>(), output, $"The test host exited with {process.ExitCode} without writing {reportPath}.");

      var checks = JsonSerializer.Deserialize<List<Check>>(File.ReadAllText(reportPath))!;
      return new Result(checks.ToDictionary(c => c.Name), output, null);
   }

   public static void AssertPassed(string name)
   {
      var result = Current;
      Assert.True(result.Error is null, result.Error);
      Assert.True(result.Checks.TryGetValue(name, out var check), $"The self-test did not report '{name}'. Output: {result.OutputDirectory}");
      Assert.True(check!.Passed, $"{name}: {check.Detail}. Screenshots and visual tree: {result.OutputDirectory}");
   }
}

/// <summary>A theory that only runs on Windows, where the WinUI test host exists.</summary>
public sealed class WindowsTheoryAttribute : TheoryAttribute
{
   public WindowsTheoryAttribute()
   {
      if (!OperatingSystem.IsWindows()) Skip = "WinUI checks run on Windows only.";
   }
}
