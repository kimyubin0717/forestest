using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>실제 씬에서 시간 정지/재개, NPC 배치, 월드 저장 복원을 확인하는 Play 모드 검사.</summary>
[InitializeOnLoad]
public static class ForestLifePlayVerification
{
    private const string Armed = "Forest.Life.PlayVerification";
    private const string Output = "Library/ForestLifePlayReport.json";
    private static int stage, frames;
    private static int previousFrame = -1;
    private static float hour, sunIntensity;
    private static ForestGameSession game;
    private static readonly List<string> checks = new List<string>();
    [Serializable] private sealed class Report { public bool success; public string error; public string[] checks; }
    static ForestLifePlayVerification() { EditorApplication.update += Tick; }
    public static void Begin()
    {
        stage = frames = 0; previousFrame = -1; checks.Clear();
        EditorApplication.isPaused = false;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
    }
    private static void Check(bool ok, string text)
    {
        if (!ok) throw new Exception(text); checks.Add(text);
    }
    private static void Tick()
    {
        if (!SessionState.GetBool(Armed, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || !Application.isPlaying) return;
        Application.runInBackground = true;
        EditorApplication.QueuePlayerLoopUpdate();
        if (previousFrame == Time.frameCount) return;
        previousFrame = Time.frameCount;
        if (++frames < (stage == 6 ? 300 : 20)) return; frames = 0;
        try
        {
            if (stage == 0)
            {
                game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
                Check(game != null && game.State == ForestGameSession.ScreenState.Title, "Actual scene starts at the title screen");
                Check(game.clock != null && game.market != null && game.checkpoint != null, "All life systems are connected in the runtime scene");
                // Keep external mouse/keyboard activity from steering the automated camera.
                game.player.enabled = false; game.view.enabled = false; game.tool.enabled = false;
                hour = game.clock.Hour; stage++; return;
            }
            if (stage == 1)
            {
                Check(game.clock.Hour == hour, "Clock remains frozen on the title screen");
                game.StartGame(); hour = game.clock.Hour;
                ScreenCapture.CaptureScreenshot("Library/ForestLife-day.png"); stage++; return;
            }
            if (stage == 2)
            {
                Check(game.clock.Hour > hour, "Clock advances during actual gameplay (" + hour + " -> " + game.clock.Hour + ")");
                game.Pause(); hour = game.clock.Hour; stage++; return;
            }
            if (stage == 3)
            {
                Check(game.clock.Hour == hour, "Pause screen freezes the clock");
                game.Resume();
                var npcs = UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None);
                Check(npcs.Length == 2 && npcs.All(n => n.checkpoint && n.respawnPoint != null), "Both checkpoint NPCs exist with arrival points");
                foreach (var npc in npcs)
                {
                    var spawn = npc.respawnPoint.position;
                    Check(Physics.Raycast(spawn + Vector3.up, Vector3.down, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), npc.displayName + " arrival is on solid ground");
                    game.player.ResetPosition(spawn, npc.respawnPoint.rotation);
                    game.view.pitch = 0; game.view.ApplyLookDelta(Vector2.zero);
                    Physics.SyncTransforms();
                    Check(ForestNpc.Focused(game) == npc, npc.displayName + " is reachable and visible from the checkpoint arrival");
                    game.OpenDialogue(npc);
                    Check(game.ActiveNpc == npc && game.State == ForestGameSession.ScreenState.Dialogue, npc.displayName + " opens dialogue in the actual scene");
                    game.Resume();
                }
                game.OpenDialogue(npcs[0]);
                // The player is currently near the other NPC; range checks reject this request.
                VerifyHeldTools();
                game.clock.Restore(4, 12); sunIntensity = game.clock.sun.intensity;
                game.clock.Restore(4, 0);
                Check(game.clock.IsNight && game.clock.sun.intensity < sunIntensity && game.clock.moon.intensity > .1f, "Night lowers sunlight and enables moonlight");
                game.clock.Restore(4, 12);
                game.GrantTool(1); game.resources.Add(ForestResource.Stone, 17); game.wallet.CreditSale(345);
                var data = game.checkpoint.Capture("Runtime smoke checkpoint");
                Check(ForestCheckpoint.Validate(data) && data.work.Length > 50, "Full live world snapshot validates");
                game.StartGame();
                Check(game.checkpoint.Apply(data, out string error), "Full world checkpoint restores: " + error);
                Check(game.resources.Count(ForestResource.Stone) == 17 && game.HasTool(1) && game.Money == 345 && game.clock.Day == 4, "Live world load restores player economy and date");
                hour = game.clock.Hour;
                game.Pause();
                stage++; return;
            }
            if (stage == 4)
            {
                Check(game.clock.Hour == hour, "Restored world still respects pause");
                game.Resume();
                var npc = UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None)[0];
                game.player.ResetPosition(npc.respawnPoint.position, npc.respawnPoint.rotation); game.view.pitch = 0; game.view.ApplyLookDelta(Vector2.zero);
                Physics.SyncTransforms(); game.OpenDialogue(npc);
                ScreenCapture.CaptureScreenshot("Library/ForestLife-dialogue.png"); stage++; return;
            }
            if (stage == 5)
            {
                Check(game.State == ForestGameSession.ScreenState.Dialogue, "NPC dialogue remains stable across rendered frames");
                game.Resume(); game.clock.Restore(4, 0);
                stage++; return;
            }
            if (stage == 6)
            {
                // URP compiles additional-light variants asynchronously on their first night.
                ScreenCapture.CaptureScreenshot("Library/ForestLife-night.png"); stage++; return;
            }
            if (stage == 7)
            {
                File.WriteAllText(Output, JsonUtility.ToJson(new Report { success = true, checks = checks.ToArray() }, true));
                SessionState.SetBool(Armed, false); EditorApplication.isPlaying = false;
            }
        }
        catch (Exception e)
        {
            File.WriteAllText(Output, JsonUtility.ToJson(new Report { success = false, error = e.ToString(), checks = checks.ToArray() }, true));
            SessionState.SetBool(Armed, false); EditorApplication.isPlaying = false;
        }
    }

    private static void VerifyHeldTools()
    {
        var tool = game.tool;
        var grip = tool.GetComponent<ForestTwoHandGrip>();
        Check(grip != null && grip.leftHand != null && grip.rightHand != null, "Actual player has both glove transforms");
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Temporary grip verification obstacle"; wall.transform.localScale = Vector3.one * 1.4f;
        try
        {
            for (int slot = 0; slot <= 5; slot++)
            {
                wall.SetActive(false); Physics.SyncTransforms();
                game.player.ResetPosition(new Vector3(6000, 1000, 6000), Quaternion.identity);
                game.view.pitch = 0; game.view.ApplyLookDelta(Vector2.zero);
                game.GrantTool(slot); tool.UpdatePresentation();
                Vector3 left = tool.heldTool.transform.InverseTransformPoint(grip.leftHand.position);
                Vector3 right = tool.heldTool.transform.InverseTransformPoint(grip.rightHand.position);
                Quaternion rotation = Quaternion.Inverse(tool.heldTool.transform.rotation) * grip.rightHand.rotation;
                wall.transform.position = tool.heldTool.transform.position; wall.SetActive(true); Physics.SyncTransforms();
                tool.contactLimiter.ResetContact(); tool.UpdatePresentation();
                bool touched = tool.contactLimiter.Blocked;
                bool attached = true;
                for (int i = 0; i < 8; i++)
                {
                    attached &= Vector3.Distance(tool.heldTool.transform.InverseTransformPoint(grip.leftHand.position), left) < .002f &&
                        Vector3.Distance(tool.heldTool.transform.InverseTransformPoint(grip.rightHand.position), right) < .002f &&
                        Quaternion.Angle(Quaternion.Inverse(tool.heldTool.transform.rotation) * grip.rightHand.rotation, rotation) < .1f;
                    game.view.ApplyLookDelta(new Vector2(4, -2)); tool.UpdatePresentation();
                }
                Check(touched && attached, "Actual held tool slot " + slot + " keeps both gloves attached through repeated obstacle contacts");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(wall); tool.contactLimiter.ResetContact(); }
    }
}
