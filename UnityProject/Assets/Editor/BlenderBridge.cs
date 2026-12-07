using UnityEngine;
using UnityEditor;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Debug = UnityEngine.Debug;
using Process = System.Diagnostics.Process;

// Live Blender <-> Unity connection.
//
// tools/blender_bridge.py samples the supplied animation presets, retargets
// them onto the two rigs and exports FBX files. It writes blender-bridge.json
// when an export finishes. This watcher notices that file and re-imports the
// models, rebuilds prefabs and materials, and refreshes the scene view. The
// window under "Grand Line/Blender Bridge" starts Blender, opens the editable
// .blend files, runs the export or keeps a live save-watcher running.
public static class GrandLinePaths {
 public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
 public static string BridgeScript => Path.Combine(ProjectRoot, "tools", "blender_bridge.py");
 public static string StatusFile => Path.Combine(ProjectRoot, "blender-bridge.json");
 public static string McapFile => Path.Combine(ProjectRoot, "mocap-library.json");
 public static string Blend(string name) => Path.Combine(ProjectRoot, "Blender", name + "_Combat.blend");
 public static string WarehouseBlend => Path.Combine(ProjectRoot, "Blender", "Warehouse_Optimized.blend");

 public static string FindBlender() {
  string saved = EditorPrefs.GetString("GrandLine.BlenderPath", "");
  if(!string.IsNullOrEmpty(saved) && File.Exists(saved)) return saved;
  string root = @"C:\Program Files\Blender Foundation";
  if(Directory.Exists(root)) {
   foreach(var exe in Directory.GetFiles(root, "blender.exe", SearchOption.AllDirectories)
            .OrderByDescending(p => p)) {
    if(File.Exists(exe)) return exe;
   }
  }
  foreach(var p in new[]{ @"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe",
                          @"C:\Program Files\Blender Foundation\Blender 4.5\blender.exe" })
   if(File.Exists(p)) return p;
  return "";
 }
}

[InitializeOnLoad]
public static class GrandLineBridgeWatcher {
 const string SeenKey = "GrandLine.Bridge.Seen";
 static double nextPoll;
 static Process exportProcess;

 static GrandLineBridgeWatcher() {
  EditorApplication.update += Tick;
 }

 static void Tick() {
  if(EditorApplication.timeSinceStartup < nextPoll) return;
  nextPoll = EditorApplication.timeSinceStartup + 2.0;
  if(EditorApplication.isCompiling || EditorApplication.isUpdating) return;

  if(exportProcess != null && exportProcess.HasExited) {
   int code = exportProcess.ExitCode;
   exportProcess = null;
   Debug.Log(code == 0 ? "Grand Line: Blender export finished, syncing prefabs."
                       : "Grand Line: Blender export exited with code " + code);
   TrySync(true);
  }
  if(!File.Exists(GrandLinePaths.StatusFile)) return;
  try {
   string text = File.ReadAllText(GrandLinePaths.StatusFile);
   string stamp = Extract(text, "updatedAt");
   if(string.IsNullOrEmpty(stamp) || EditorPrefs.GetString(SeenKey, "") == stamp) return;
   EditorPrefs.SetString(SeenKey, stamp);
   TrySync(false);
  } catch(Exception e) {
   Debug.LogWarning("Grand Line bridge status read failed: " + e.Message);
  }
 }

 static string Extract(string json,string key) {
  int i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
  if(i < 0) return "";
  i = json.IndexOf(':', i) + 1;
  int a = json.IndexOf('"', i) + 1;
  int b = json.IndexOf('"', a);
  return a > 0 && b > a ? json.Substring(a, b - a) : "";
 }

 public static void TrySync(bool force) {
  if(EditorApplication.isCompiling) { EditorApplication.delayCall += () => TrySync(force); return; }
  try {
   ArenaBuilder.SyncAssets();
   AssetDatabase.Refresh();
   SceneView.RepaintAll();
   Debug.Log("Grand Line: Blender assets synced into Unity.");
  } catch(Exception e) {
   Debug.LogError("Grand Line sync failed: " + e);
  }
 }

 public static void RunExport(string which) {
  string blender = GrandLinePaths.FindBlender();
  if(string.IsNullOrEmpty(blender)) {
   EditorUtility.DisplayDialog("Blender not found",
    "Install Blender or set its path in the Blender Bridge window.", "OK");
   return;
  }
  var psi = new ProcessStartInfo {
   FileName = blender,
   Arguments = "-b --factory-startup -P \"" + GrandLinePaths.BridgeScript + "\" -- --export " + which,
   WorkingDirectory = GrandLinePaths.ProjectRoot,
   UseShellExecute = false,
   CreateNoWindow = true,
   RedirectStandardOutput = true,
   RedirectStandardError = true
  };
  try {
   exportProcess = Process.Start(psi);
   exportProcess.OutputDataReceived += (s, e) => { if(!string.IsNullOrEmpty(e.Data)) UnityEngine.Debug.Log("[Blender] " + e.Data); };
   exportProcess.BeginOutputReadLine();
   exportProcess.BeginErrorReadLine();
   Debug.Log("Grand Line: Blender export started (" + which + ").");
  } catch(Exception e) {
   EditorUtility.DisplayDialog("Blender launch failed", e.Message, "OK");
  }
 }

 public static void RunSample() {
  string blender = GrandLinePaths.FindBlender();
  if(string.IsNullOrEmpty(blender)) return;
  var psi = new ProcessStartInfo {
   FileName = blender,
   Arguments = "-b --factory-startup -P \"" + GrandLinePaths.BridgeScript + "\" -- --sample",
   WorkingDirectory = GrandLinePaths.ProjectRoot,
   UseShellExecute = false, CreateNoWindow = true,
   RedirectStandardOutput = true, RedirectStandardError = true
  };
  var p = Process.Start(psi);
  p.OutputDataReceived += (s, e) => { if(!string.IsNullOrEmpty(e.Data)) UnityEngine.Debug.Log("[Blender] " + e.Data); };
  p.BeginOutputReadLine(); p.BeginErrorReadLine();
  EditorUtility.DisplayDialog("Sampling presets",
   "Blender is sampling the supplied mocap preset library. This can take a minute or two.", "OK");
 }

 public static void StartLiveBridge(bool openGui) {
  string blender = GrandLinePaths.FindBlender();
  if(string.IsNullOrEmpty(blender)) {
   EditorUtility.DisplayDialog("Blender not found", "Install Blender or set its path in the window.", "OK");
   return;
  }
  string pidFile = Path.Combine(GrandLinePaths.ProjectRoot, "blender-bridge.pid");
  if(File.Exists(pidFile)) {
   try { int pid = int.Parse(File.ReadAllText(pidFile).Trim()); Process.GetProcessById(pid); 
     EditorUtility.DisplayDialog("Bridge already running", "Stop it first from the Blender Bridge window.", "OK"); return;
   } catch { File.Delete(pidFile); }
  }
  var psi = new ProcessStartInfo {
   FileName = blender,
   Arguments = "-b --factory-startup -P \"" + GrandLinePaths.BridgeScript + "\" -- --watch" + (openGui ? " --open-gui" : ""),
   WorkingDirectory = GrandLinePaths.ProjectRoot,
   UseShellExecute = false, CreateNoWindow = true,
   RedirectStandardOutput = true, RedirectStandardError = true
  };
  var p = Process.Start(psi);
  File.WriteAllText(pidFile, p.Id.ToString());
  p.OutputDataReceived += (s, e) => { if(!string.IsNullOrEmpty(e.Data)) UnityEngine.Debug.Log("[Blender bridge] " + e.Data); };
  p.BeginOutputReadLine(); p.BeginErrorReadLine();
  Debug.Log("Grand Line: live bridge started (pid " + p.Id + "). Saving a .blend now re-exports automatically.");
 }

 public static void StopLiveBridge() {
  string pidFile = Path.Combine(GrandLinePaths.ProjectRoot, "blender-bridge.pid");
  if(!File.Exists(pidFile)) return;
  try {
   int pid = int.Parse(File.ReadAllText(pidFile).Trim());
   var p = Process.GetProcessById(pid);
   p.Kill();
   Debug.Log("Grand Line: live bridge stopped.");
  } catch { }
  File.Delete(pidFile);
 }

 public static bool BridgeRunning {
  get {
   string pidFile = Path.Combine(GrandLinePaths.ProjectRoot, "blender-bridge.pid");
   if(!File.Exists(pidFile)) return false;
   try { int pid = int.Parse(File.ReadAllText(pidFile).Trim()); Process.GetProcessById(pid); return true; }
   catch { return false; }
  }
 }

 public static void OpenBlend(string name) {
  string blender = GrandLinePaths.FindBlender();
  string blend = name == "Warehouse" ? GrandLinePaths.WarehouseBlend : GrandLinePaths.Blend(name);
  if(!File.Exists(blend)) { EditorUtility.DisplayDialog("Missing blend", blend, "OK"); return; }
  if(string.IsNullOrEmpty(blender)) { EditorUtility.DisplayDialog("Blender not found", "Install Blender first.", "OK"); return; }
  Process.Start(new ProcessStartInfo {
   FileName = blender, Arguments = "\"" + blend + "\"",
   UseShellExecute = false, WorkingDirectory = GrandLinePaths.ProjectRoot
  });
 }
}

public class BlenderBridgeWindow : EditorWindow {
 Vector2 scroll;
 [MenuItem("Grand Line/Blender Bridge")]
 public static void Open() {
  var w = GetWindow<BlenderBridgeWindow>("Blender Bridge");
  w.minSize = new Vector2(480, 520);
  w.Show();
 }

 void OnGUI() {
  GUILayout.Space(6);
  GUILayout.Label("GRAND LINE  /  BLENDER BRIDGE", EditorStyles.boldLabel);
  GUILayout.Label("Preset mocap -> rig retarget -> FBX -> Unity prefabs", EditorStyles.miniLabel);
  GUILayout.Space(8);

  string blender = GrandLinePaths.FindBlender();
  EditorGUILayout.HelpBox(string.IsNullOrEmpty(blender)
   ? "Blender was not found. Install Blender 5.x or set the path below."
   : "Blender: " + blender, string.IsNullOrEmpty(blender) ? MessageType.Error : MessageType.Info);

  using(new EditorGUILayout.HorizontalScope()) {
   if(GUILayout.Button("Locate Blender...", GUILayout.Height(24))) {
    string p = EditorUtility.OpenFilePanel("Select blender.exe", @"C:\Program Files\Blender Foundation", "exe");
    if(!string.IsNullOrEmpty(p)) EditorPrefs.SetString("GrandLine.BlenderPath", p);
   }
   if(GUILayout.Button("Reveal project", GUILayout.Height(24)))
    EditorUtility.RevealInFinder(GrandLinePaths.ProjectRoot);
  }

  GUILayout.Space(8);
  GUILayout.Label("1  /  EDIT THE SOURCE", EditorStyles.boldLabel);
  using(new EditorGUILayout.HorizontalScope()) {
   if(GUILayout.Button("Open Luffy.blend")) GrandLineBridgeWatcher.OpenBlend("Luffy");
   if(GUILayout.Button("Open Kaido.blend")) GrandLineBridgeWatcher.OpenBlend("Kaido");
   if(GUILayout.Button("Open Warehouse.blend")) GrandLineBridgeWatcher.OpenBlend("Warehouse");
  }
  GUILayout.Label("The editable rigs live in Blender/. Save them and they export straight into Unity.", EditorStyles.miniLabel);

  GUILayout.Space(8);
  GUILayout.Label("2  /  PRESET PIPELINE", EditorStyles.boldLabel);
  using(new EditorGUILayout.HorizontalScope()) {
   if(GUILayout.Button("Sample preset motion", GUILayout.Height(24))) GrandLineBridgeWatcher.RunSample();
   if(GUILayout.Button("Export all to Unity", GUILayout.Height(24))) GrandLineBridgeWatcher.RunExport("all");
  }
  GUILayout.Label(File.Exists(GrandLinePaths.McapFile) ? "mocap-library.json ready" : "mocap-library.json missing (sample first)",
   EditorStyles.miniLabel);

  GUILayout.Space(8);
  GUILayout.Label("3  /  LIVE CONNECTION", EditorStyles.boldLabel);
  GUILayout.Label(GrandLineBridgeWatcher.BridgeRunning ? "● Live bridge running" : "○ Live bridge stopped",
   EditorStyles.boldLabel);
  using(new EditorGUILayout.HorizontalScope()) {
   if(GUILayout.Button("Start live bridge")) GrandLineBridgeWatcher.StartLiveBridge(false);
   if(GUILayout.Button("Stop")) GrandLineBridgeWatcher.StopLiveBridge();
  }
  if(GUILayout.Button("Sync now (reimport + rebuild prefabs)", GUILayout.Height(28)))
   GrandLineBridgeWatcher.TrySync(true);

  GUILayout.Space(8);
  GUILayout.Label("STATUS", EditorStyles.boldLabel);
  if(File.Exists(GrandLinePaths.StatusFile)) {
   string json = File.ReadAllText(GrandLinePaths.StatusFile);
   scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(130));
   GUILayout.TextArea(json, EditorStyles.wordWrappedMiniLabel);
   EditorGUILayout.EndScrollView();
  } else {
   GUILayout.Label("No export yet. Run the preset pipeline once.", EditorStyles.miniLabel);
  }
  GUILayout.Space(6);
  GUILayout.Label("Saving a .blend while the live bridge runs re-exports that character. The watcher above then rebuilds prefabs automatically.",
   EditorStyles.wordWrappedMiniLabel);
 }
}
