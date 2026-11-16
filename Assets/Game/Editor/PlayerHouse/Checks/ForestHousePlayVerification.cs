using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class ForestHousePlayVerification
{
    const string Key = "Forest.House.Verifying";
    const string Folder = "C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse/Checks";
    static readonly List<string> checks = new List<string>();
    static ForestGameSession game;
    static ForestSavePoint bed, fountain;
    static ForestDoor door;
    static CharacterController controller;
    static int stage, frames, previous = -1;
    static double started;
    static Vector3 eyePosition;
    static Quaternion eyeRotation;
    static byte[] originalSave;
    static string realPath, marketBefore;
    static readonly FieldInfo pathField = typeof(ForestCheckpoint).GetField("verificationPath", BindingFlags.Instance | BindingFlags.NonPublic);
    static ForestHousePlayVerification() { EditorApplication.update += Tick; }
    public static void Begin()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Begin in Edit mode.");
        SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
    }
    static void Check(bool passed, string message) { if (!passed) throw new Exception(message); checks.Add(message); }
    static void Aim(Vector3 target)
    {
        Vector3 direction = target - game.tool.viewCamera.transform.position;
        var rotation = Quaternion.LookRotation(direction);
        game.player.transform.rotation = Quaternion.Euler(0, rotation.eulerAngles.y, 0);
        game.view.pitch = Mathf.DeltaAngle(0, rotation.eulerAngles.x);
        game.view.ApplyLookDelta(Vector2.zero); Physics.SyncTransforms();
    }
    static void Finish(Exception error)
    {
        if (game != null) pathField.SetValue(game.checkpoint, null);
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/verification.txt", (error == null ? "PASS" : "FAIL: " + error) + "\n" + string.Join("\n", checks));
        SessionState.SetBool(Key, false); EditorApplication.isPlaying = false;
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying || EditorApplication.isCompiling) return;
        Application.runInBackground = true; EditorApplication.QueuePlayerLoopUpdate();
        if (previous == Time.frameCount) return; previous = Time.frameCount;
        try
        {
            if (stage == 0)
            {
                if (++frames < 15) return;
                checks.Clear(); game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>(); game.StartGame();
                game.player.enabled = false; game.view.enabled = false; game.tool.enabled = false; game.clock.enabled = false;
                foreach (var resident in UnityEngine.Object.FindObjectsByType<ForestResidentWander>(FindObjectsSortMode.None)) resident.enabled = false;
                controller = game.player.GetComponent<CharacterController>();
                realPath = game.checkpoint.SavePath; originalSave = File.Exists(realPath) ? File.ReadAllBytes(realPath) : null;
                Directory.CreateDirectory(Folder); pathField.SetValue(game.checkpoint, Folder + "/sleep-checkpoint.json");
                var points = UnityEngine.Object.FindObjectsByType<ForestSavePoint>(FindObjectsSortMode.None);
                Check(points.Length == 2, "Exactly two save points: fountain and home bed");
                bed = points.Single(p => p.kind == ForestSavePoint.SaveKind.Bed); fountain = points.Single(p => p.kind == ForestSavePoint.SaveKind.Fountain);
                door = UnityEngine.Object.FindFirstObjectByType<ForestDoor>();
                Check(door != null && bed.bedView != null && bed.respawnPoint != null, "House door, bed and wake references connected");
                var before = JsonUtility.FromJson<ForestCheckpoint.Data>(File.ReadAllText(Folder + "/../Backups/work_ids_before.json"));
                Check(game.trees.Select(t => ForestCheckpoint.StableId(t.transform)).SequenceEqual(before.work.Select(w => w.id)), "All 272 existing work IDs preserved");
                Check(UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).All(n => !n.checkpoint && !game.checkpoint.Save(n)), "All residents refuse saving");
                game.player.ResetPosition(new Vector3(door.doorway.bounds.center.x, bed.respawnPoint.position.y, door.doorway.bounds.center.z + 2f), Quaternion.Euler(0, 180, 0)); game.Resume(); Physics.SyncTransforms();
                Aim(door.leaf.bounds.center);
                Check(ForestDoor.Focused(game) == door, "Door can be focused from the path");
                for (int i = 0; i < 25; i++) controller.Move(Vector3.back * .12f);
                Check(game.player.transform.position.z > door.doorway.bounds.center.z + .17f, "Closed door blocks a real CharacterController");
                Check(door.Interact(game) && door.IsOpen, "E interaction starts opening the door");
                started = EditorApplication.timeSinceStartup; stage++; return;
            }
            if (stage == 1)
            {
                if (EditorApplication.timeSinceStartup - started < .8) return;
                for (int i = 0; i < 20; i++) controller.Move(Vector3.back * .12f);
                Check(game.player.transform.position.z < door.doorway.bounds.center.z - .63f, "Open door allows passage into the furnished house");
                game.player.ResetPosition(new Vector3(door.doorway.bounds.center.x, bed.respawnPoint.position.y, door.doorway.bounds.center.z), Quaternion.identity); Physics.SyncTransforms();
                Check(!door.Interact(game) && door.IsOpen, "Door will not close through the player in the doorway");
                game.player.ResetPosition(fountain.respawnPoint.position + Vector3.forward, Quaternion.identity); game.Resume(); Aim(fountain.interactionCollider.bounds.center);
                Check(ForestSavePoint.Focused(game) == fountain, "Fountain is reachable through the interaction ray");
                game.clock.Restore(7, 22); float hour = game.clock.Hour;
                Check(game.checkpoint.SaveAt(fountain), "Fountain saves successfully");
                Check(game.clock.Day == 7 && game.clock.Hour == hour, "Fountain does not skip time");
                game.player.ResetPosition(new Vector3(50, 1.3f, 50), Quaternion.identity);
                Check(!game.checkpoint.SaveAt(fountain) && !game.checkpoint.SaveAt(bed), "Distant/unauthorized save requests are rejected");
                game.player.ResetPosition(bed.respawnPoint.position, bed.respawnPoint.rotation); game.Resume(); Aim(bed.interactionCollider.bounds.center);
                Check(ForestSavePoint.Focused(game) == bed, "Bed can be focused from inside the house");
                eyePosition = game.view.cameraPivot.localPosition; eyeRotation = game.view.cameraPivot.localRotation;
                var expected = game.market.Capture(); game.market.AdvanceDay(); var tomorrow = game.market.Capture(); game.market.Restore(expected);
                bed.Interact(game);
                Check(game.State == ForestGameSession.ScreenState.Sleeping && !game.CanControl, "Sleeping blocks movement and input");
                Check(Vector3.Distance(game.view.cameraPivot.position, bed.bedView.position) < .01f, "Camera lies down at the bed");
                Check(game.clock.Day == 8 && Mathf.Abs(game.clock.Hour - 8) < .001f, "Sleep skips night to the next calendar day at 08:00");
                Check(JsonUtility.ToJson(game.market.Capture()) == JsonUtility.ToJson(tomorrow), "Daily market updates exactly once");
                Check(game.clock.seasons.CurrentSeason == 1, "Sleep across day seven applies the next season");
                Check(ForestCheckpoint.TryRead(game.checkpoint.SavePath, out var data, out string error) && data.day == 8 && data.hour == 8, "Morning checkpoint is written immediately on lying down: " + error);
                Check(Vector3.Distance(data.position, bed.respawnPoint.position) < .01f && data.work.Length == 272, "Sleep records a safe bedside arrival and all work progress");
                started = EditorApplication.timeSinceStartup; stage++; return;
            }
            if (stage == 2)
            {
                if (EditorApplication.timeSinceStartup - started < 1.4) return;
                Check(game.IsPlaying && game.CanControl, "Waking restores play and cursor control");
                Check(Vector3.Distance(game.view.cameraPivot.localPosition, eyePosition) < .001f && Quaternion.Angle(game.view.cameraPivot.localRotation, Quaternion.Euler(6,0,0)) < .01f, "Standing view is restored after sleeping");
                Check(Vector3.Distance(game.player.transform.position, bed.respawnPoint.position) < .01f, "Player wakes safely beside the bed");
                game.Pause(); Check(game.checkpoint.Load(), "Saved morning checkpoint can be loaded");
                Check(game.clock.Day == 8 && Mathf.Abs(game.clock.Hour - 8) < .001f, "Loading restores next-morning time");
                // A directory cannot be replaced with a checkpoint file; force an IO failure without touching the real save.
                Directory.CreateDirectory(Folder + "/blocked-destination"); pathField.SetValue(game.checkpoint, Folder + "/blocked-destination");
                game.clock.Restore(14, 23); marketBefore = JsonUtility.ToJson(game.market.Capture());
                game.player.ResetPosition(bed.respawnPoint.position, bed.respawnPoint.rotation); game.Resume(); bed.Interact(game);
                Check(game.IsPlaying && game.clock.Day == 14 && game.clock.Hour == 23, "Failed autosave immediately restores play and the original date/time");
                Check(JsonUtility.ToJson(game.market.Capture()) == marketBefore, "Failed autosave rolls back daily prices and random state");
                Check(game.clock.seasons.CurrentSeason == 1, "Failed autosave rolls back the season");
                Check(originalSave == null ? !File.Exists(realPath) : File.ReadAllBytes(realPath).SequenceEqual(originalSave), "Real user checkpoint remains byte-for-byte unchanged");
                Finish(null);
            }
        }
        catch (Exception error) { Finish(error); }
    }
}