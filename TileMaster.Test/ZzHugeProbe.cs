using TileMaster.Map; using TileMaster.Manager; using Xunit; using System.Diagnostics;
namespace TileMaster.Test { public class ZzHugeProbe {
 [Theory] [InlineData("Big")] [InlineData("Huge")]
 public void Probe(string n) {
  TestHelper.Initialize();
  string log = System.Environment.GetEnvironmentVariable("PROBE_LOG")!;
  var size = WorldSize.All.Single(s => s.Name == n);
  SaveDataManager.CurrentWorld = SaveDataManager.GetNewWorldName();
  string path = Path.Combine(Global.SaveDataFolderName, SaveDataManager.CurrentWorld + ".tlm");
  void L(string m) { var p = Process.GetCurrentProcess(); File.AppendAllText(log, $"{n} {m} ws={p.WorkingSet64>>20}MB private={p.PrivateMemorySize64>>20}MB heap={GC.GetTotalMemory(false)>>20}MB\n"); }
  try {
   var w = Stopwatch.StartNew(); var map = new Map.Map(); map.SetSize(size.Width, size.Height);
   map.mapManager.GenerateMap(s => L($"{w.Elapsed.TotalSeconds:F0}s {s}"));
   L($"{w.Elapsed.TotalSeconds:F0}s DONE file={new FileInfo(path).Length>>20}MB");
   var m2 = new Map.Map(); m2.mapManager.LoadMap(new Entity.Player());
   Assert.Equal(size.Width*size.Height, m2.Chunks.Length);
   w.Restart(); for (int i=0;i<20;i++) Assert.NotNull(SaveDataManager.LoadChunk(size.Width*size.Height-i, m2.ChunksPerRow));
   L($"chunk load avg {w.ElapsedMilliseconds/20.0}ms");
   w.Restart(); m2.mapManager.SaveMap(new Entity.Player()); L($"save {w.ElapsedMilliseconds}ms");
  } catch (Exception e) { L("FAILED " + e); throw; }
  finally { File.Delete(path); SaveDataManager.CurrentWorld = SaveDataManager.FirstWorld; GC.Collect(); }
 } } }
