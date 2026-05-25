using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Plugin.VariableFont.UITests.Shared;

public sealed class SnapshotVerifier
{
   private readonly TestConfiguration _configuration;

   public SnapshotVerifier(TestConfiguration configuration)
   {
      _configuration = configuration;
   }

   public string Verify(string snapshotName, byte[] actualBytes, float tolerancePercent = 0.5f)
   {
      Directory.CreateDirectory(_configuration.BaselineRoot);
      Directory.CreateDirectory(_configuration.ArtifactRoot);

      var baselinePath = Path.Combine(_configuration.BaselineRoot, $"{snapshotName}.png");
      var actualPath = Path.Combine(_configuration.ArtifactRoot, $"{snapshotName}.actual.png");

      File.WriteAllBytes(actualPath, actualBytes);

      if (!File.Exists(baselinePath) || _configuration.ApproveSnapshots)
      {
         File.Copy(actualPath, baselinePath, overwrite: true);
         return baselinePath;
      }

      using var baseline = Image.Load<Rgba32>(baselinePath);
      using var actual = Image.Load<Rgba32>(actualBytes);

      if (baseline.Width != actual.Width || baseline.Height != actual.Height)
         Assert.Fail($"Snapshot '{snapshotName}' dimension mismatch. Baseline={baseline.Width}x{baseline.Height} Actual={actual.Width}x{actual.Height}");

      var pixelCount = baseline.Width * baseline.Height;
      var changed = 0;

      for (var y = 0; y < baseline.Height; y++)
      {
         for (var x = 0; x < baseline.Width; x++)
         {
            if (!baseline[x, y].Equals(actual[x, y]))
               changed++;
         }
      }

      var changedPercent = (changed / (float)pixelCount) * 100f;
      Assert.That(changedPercent, Is.LessThanOrEqualTo(tolerancePercent),
         $"Snapshot '{snapshotName}' diverged by {changedPercent:0.###}% (tolerance {tolerancePercent:0.###}%). Actual: {actualPath} Baseline: {baselinePath}");

      return actualPath;
   }
}
