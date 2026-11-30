var edits = Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse/Scripts/runtime_changes.json"));
string backup = "C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse/Backups/BeforeUnityIntegration";
System.IO.Directory.CreateDirectory(backup);
foreach (var edit in edits) {
    string path = (string)edit["path"], expected = (string)edit["sha"];
    if (expected == null) { if (System.IO.File.Exists(path)) throw new System.Exception("New script already exists: " + path); }
    else {
        string actual = System.BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(System.IO.File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        if (actual != expected) throw new System.Exception("Source changed since read: " + path);
        string target = backup + "/" + path;
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target));
        System.IO.File.Copy(path, target, false);
    }
}
UnityEditor.AssetDatabase.StartAssetEditing();
try { foreach (var edit in edits) {
    string path = (string)edit["path"];
    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
    System.IO.File.WriteAllText(path, (string)edit["contents"], new System.Text.UTF8Encoding(false));
} }
finally { UnityEditor.AssetDatabase.StopAssetEditing(); }
UnityEditor.AssetDatabase.Refresh();
return "Applied " + edits.Count + " scoped runtime/UI/check changes; backups saved outside Assets.";
