using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class ForestPunchPlayVerification
{
    const string Key = "Forest.Punch.Verifying";
    const string Folder = "C:/Users/pkt10/Documents/Codex3D/PlayerPunch/Checks";
    static readonly List<string> checks = new List<string>();
    static ForestGameSession game;
    static ForestPlayerPunch punch;
    static ForestWhitePlayerAnimation rig;
    static Mouse testMouse, originalMouse;
    static int frames, previewStage, previewFrame;
    static GameObject obstacle;
    static ForestPunchPlayVerification() { EditorApplication.update += Tick; }
    public static void Begin()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Start in Edit mode.");
        SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
    }
    static void Check(bool value, string message) { if (!value) throw new Exception(message); checks.Add(message); }
    static void Set(string field, object value) => typeof(ForestPlayerPunch).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(punch, value);
    static void Sample(float leftAge, float rightAge)
    {
        Set("leftStarted", float.IsPositiveInfinity(leftAge) ? float.NegativeInfinity : Time.time - leftAge);
        Set("rightStarted", float.IsPositiveInfinity(rightAge) ? float.NegativeInfinity : Time.time - rightAge);
        rig.SetMotion(0, false); punch.SendMessage("LateUpdate");
    }
    static Vector2 Screen(Vector3 local) => new Vector2(local.x / local.z, local.y / local.z);
    static Vector3 Hand(bool left) => rig.tool.viewCamera.transform.InverseTransformPoint((left ? rig.leftHand : rig.rightHand).position);
    static void Click(MouseButton button)
    {
        InputSystem.QueueStateEvent(testMouse, new MouseState()); InputSystem.Update();
        InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(button)); InputSystem.Update();
        punch.SendMessage("Update");
    }
    static void Capture(string name)
    {
        var camera = rig.tool.viewCamera; var previous = RenderTexture.active; var oldTarget = camera.targetTexture;
        var target = new RenderTexture(960, 540, 24); var pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,960,540),0,0); pixels.Apply(); File.WriteAllBytes(Folder + "/" + name + ".png", pixels.EncodeToPNG());
        }
        finally { camera.targetTexture = oldTarget; RenderTexture.active = previous; target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(pixels); }
    }
    static void Finish(Exception error)
    {
        if (testMouse != null && testMouse.added) InputSystem.RemoveDevice(testMouse);
        originalMouse?.MakeCurrent();
        File.WriteAllText(Folder + "/verification.txt", (error == null ? "PASS" : "FAIL: " + error) + "\n" + string.Join("\n", checks));
        SessionState.SetBool(Key, false); EditorApplication.isPlaying = false;
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying || EditorApplication.isCompiling) return;
        Application.runInBackground = true; EditorApplication.QueuePlayerLoopUpdate(); if (++frames < 18) return;
        try
        {
            if (previewStage >= 3)
            {
                // Skinned hands render one frame late, so hold each close-wall pose for a few frames.
                Sample(previewStage == 4 ? .10f : float.PositiveInfinity, float.PositiveInfinity);
                if (Time.frameCount < previewFrame + 3) return;
                Capture(previewStage == 3 ? "CloseWallRest" : "CloseWallPunch");
                if (previewStage == 3) { previewStage = 4; previewFrame = Time.frameCount; return; }
                UnityEngine.Object.DestroyImmediate(obstacle); Finish(null); return;
            }
            if (previewStage > 0)
            {
                Sample(previewStage == 1 ? .10f : float.PositiveInfinity, previewStage == 2 ? .10f : float.PositiveInfinity);
                if (Time.frameCount < previewFrame + 2) return;
                bool left = previewStage == 1;
                var renderer = rig.firstPersonAnimator.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name.Contains(left ? "Left_SphereHand" : "Right_SphereHand"));
                var baked = new Mesh(); renderer.BakeMesh(baked, true);
                Vector3 center = renderer.transform.TransformPoint(baked.bounds.center); UnityEngine.Object.DestroyImmediate(baked);
                Check(Vector3.Distance(center, left ? rig.leftHand.position : rig.rightHand.position) < .035f, "Rendered sphere hand follows the extended " + (left ? "left" : "right") + " bone");
                Capture(left ? "LeftPunch" : "RightPunch");
                if (previewStage == 1) { previewStage = 2; previewFrame = Time.frameCount; return; }
                obstacle.SetActive(true); Physics.SyncTransforms(); previewStage = 3; previewFrame = Time.frameCount; return;
            }
            checks.Clear(); Directory.CreateDirectory(Folder);
            game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>(); game.StartGame();
            game.player.enabled = false; game.view.enabled = false; game.tool.enabled = false; game.clock.enabled = false;
            game.player.ResetPosition(new Vector3(0,1.3f,-80), Quaternion.identity); game.view.pitch = 0; game.view.ApplyLookDelta(Vector2.zero); game.Resume();
            rig = game.player.GetComponent<ForestWhitePlayerAnimation>(); punch = game.player.GetComponent<ForestPlayerPunch>();
            Check(punch != null && punch.rig == rig, "Scene player uses the connected punch component");
            Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ForestPlayer.prefab").GetComponent<ForestPlayerPunch>() != null, "Player prefab also contains punches");
            var meshes = rig.firstPersonAnimator.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r => r.sharedMesh).ToArray();
            game.tool.SetEquipped(false); Sample(float.PositiveInfinity,float.PositiveInfinity);
            Check(Mathf.Abs(Hand(true).z-.42f)<.01f && Mathf.Abs(Hand(false).z-.42f)<.01f, "Both existing hands rest in a visible guard pose");
            originalMouse = Mouse.current; testMouse = InputSystem.AddDevice<Mouse>();
            punch.SendMessage("Update"); Click(MouseButton.Left);
            Check(punch.IsPunching && !punch.TryPunch(true), "Actual left-click input punches and repeated clicks respect the per-hand cooldown");
            Sample(.10f,float.PositiveInfinity);
            Check(Hand(true).z>.96f && Mathf.Abs(Hand(false).z-.42f)<.01f && Hand(true).x<0, "Left click fully extends only the left arm");
            Check(Vector3.Angle(rig.leftForearm.position-rig.leftUpperArm.position,rig.leftHand.position-rig.leftForearm.position)<1, "Extended elbow and fist form a straight punch");
            Capture("LeftPunch");
            Sample(float.PositiveInfinity,float.PositiveInfinity); Click(MouseButton.Right); Sample(float.PositiveInfinity,.10f);
            Check(Hand(false).z>.96f && Mathf.Abs(Hand(true).z-.42f)<.01f && Hand(false).x>0, "Actual right-click input fully extends only the right arm");
            Capture("RightPunch");
            Check(punch.TryPunch(true), "The other hand can punch while one hand is recovering");
            Sample(.10f,.10f); Check(Hand(true).z>.96f && Hand(false).z>.96f, "Both hands support simultaneous punches");
            Sample(.4f,.4f); Check(!punch.IsPunching && Mathf.Abs(Hand(true).z-.42f)<.01f && Mathf.Abs(Hand(false).z-.42f)<.01f, "Both hands return to guard after each punch");
            game.Pause(); Check(!punch.TryPunch(true), "Pause menu blocks punching");
            game.Resume(); game.ToggleInventory(); Check(!punch.TryPunch(false), "Inventory blocks punching");
            game.Resume(); game.BeginSleep(); Check(!punch.TryPunch(true), "Sleeping blocks punching");
            game.Resume(); Sample(float.PositiveInfinity,float.PositiveInfinity);
            Set("hadControl", false); game.view.CaptureCursor(); Click(MouseButton.Left);
            Check(!punch.IsPunching, "The click that restores cursor capture does not also punch");
            game.GrantTool(0); game.tool.SetEquipped(true); game.tool.UpdatePresentation(); rig.SetMotion(0,false); rig.UpdateGrip(); punch.SendMessage("LateUpdate");
            var grip = game.tool.GetComponent<ForestTwoHandGrip>();
            Check(game.tool.Equipped && Vector3.Distance(rig.leftHand.position,game.tool.rightHand.position+grip.GripRotation*new Vector3(-.103f,0,0))<.01f, "Existing two-handed tool grip still works");
            Check(punch.TryPunch(false) && !game.tool.Equipped && !game.tool.heldTool.activeSelf, "Punching automatically stows the held tool");
            game.tool.SetEquipped(true); Check(game.tool.Equipped, "Tool can be equipped again after punching"); game.tool.SetEquipped(false);
            Sample(float.PositiveInfinity,float.PositiveInfinity);
            obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube); obstacle.name = "Temporary punch wall";
            obstacle.transform.position = game.tool.viewCamera.transform.TransformPoint(new Vector3(0,-.12f,.77f)); obstacle.transform.rotation = game.tool.viewCamera.transform.rotation; obstacle.transform.localScale = new Vector3(1,1,.08f); Physics.SyncTransforms();
            int emitted = game.tool.feedback.EmissionCount; Check(punch.TryPunch(true), "Punch can begin in front of a wall");
            Sample(.10f,float.PositiveInfinity);
            Check(Hand(true).z<.66f && Vector3.Distance(rig.leftHand.position,obstacle.GetComponent<Collider>().ClosestPoint(rig.leftHand.position))>.09f, "The fist stops before a nearby wall without penetrating");
            Check(game.tool.feedback.EmissionCount==emitted+1, "Contact plays one impact response");
            punch.SendMessage("LateUpdate"); Check(game.tool.feedback.EmissionCount==emitted+1, "One punch cannot emit repeated impacts against the same wall");
            // Hugging a wall: front face 0.30m ahead, as close as the 0.28m capsule allows.
            Sample(float.PositiveInfinity,float.PositiveInfinity);
            obstacle.transform.position = game.tool.viewCamera.transform.TransformPoint(new Vector3(0,-.12f,.34f)); Physics.SyncTransforms();
            var wallRenderer = obstacle.GetComponent<MeshRenderer>(); wallRenderer.material.color = new Color(.55f,.15f,.12f); wallRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Sample(float.PositiveInfinity,float.PositiveInfinity); Vector3 restL = Hand(true), restR = Hand(false);
            emitted = game.tool.feedback.EmissionCount; Check(punch.TryPunch(true), "Punch can begin while hugging a wall");
            Sample(.10f,float.PositiveInfinity);
            Check(Hand(true).z > restL.z && Hand(true).z > .2f && Screen(Hand(true)).magnitude < .2f && Screen(restL).magnitude > .9f, "Hugging a wall, the left fist still visibly extends forward to the screen centre (depth " + restL.z.ToString("F3") + " -> " + Hand(true).z.ToString("F3") + ", screen " + Screen(restL).ToString("F2") + " -> " + Screen(Hand(true)).ToString("F2") + ")");
            Check(Vector3.Distance(rig.leftHand.position,obstacle.GetComponent<Collider>().ClosestPoint(rig.leftHand.position))>.07f, "The close-range fist stays at the wall surface");
            Check(game.tool.feedback.EmissionCount==emitted+1, "Close-range punch plays one impact response");
            punch.SendMessage("LateUpdate"); Check(game.tool.feedback.EmissionCount==emitted+1, "Close-range punch does not repeat impacts");
            Sample(.4f,.10f); Check(Hand(false).z > restR.z && Screen(Hand(false)).magnitude < .2f && Screen(restR).magnitude > .9f, "Hugging a wall, the right fist also extends");
            Sample(.4f,.4f); Check(Vector3.Distance(Hand(true),restL)<.01f, "Close-range fist returns to its rest pose");
            obstacle.SetActive(false); Physics.SyncTransforms(); // Re-enabled for the delayed close-range captures.
            Check(rig.firstPersonAnimator.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r=>r.sharedMesh).SequenceEqual(meshes), "Approved arm and sphere-hand mesh references are unchanged");
            string[] hashes=File.ReadAllLines(Folder+"/model-fbx-hashes.txt");
            string[] models={"Assets/Generated/Blender/WhiteBigWalkBody.fbx","Assets/Generated/Blender/WhiteBigWalkFirstPerson.fbx"};
            for(int i=0;i<models.Length;i++) Check(BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(File.ReadAllBytes(models[i])))==hashes[i],"Approved source FBX unchanged: "+Path.GetFileName(models[i]));
            previewStage = 1; previewFrame = Time.frameCount;
            Sample(.10f, float.PositiveInfinity);
        }
        catch (Exception error) { Finish(error); }
    }
}