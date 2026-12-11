using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ForestLifeSystemsVerification
{
    [Serializable] private sealed class Report { public bool success; public List<string> checks = new List<string>(); public string error; }
    [MenuItem("Forest/Life Systems/Verify Systems")]
    public static void Menu() { Debug.Log(Run()); }
    public static string Run()
    {
        var report = new Report();
        var original = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        scene.name = "ForestLifeVerification";
        SceneManager.SetActiveScene(scene);
        var cursor = Cursor.lockState; bool visible = Cursor.visible;
        string path = "Library/ForestLifeVerification-" + Guid.NewGuid().ToString("N") + ".json";
        Action<bool, string> check = (ok, name) => { if (!ok) throw new Exception(name); report.checks.Add(name); };
        try
        {
            var anchor = new GameObject("Life Verification");
            var fixture = typeof(ForestComponentVerification).GetMethod("CreateRig", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { anchor });
            var game = (ForestGameSession)fixture.GetType().GetField("game").GetValue(fixture);
            game.resources = game.player.gameObject.AddComponent<ForestResourceInventory>();
            game.market = game.gameObject.AddComponent<ForestMarket>();
            game.clock = game.gameObject.AddComponent<ForestWorldClock>(); game.clock.game = game;
            game.checkpoint = game.gameObject.AddComponent<ForestCheckpoint>(); game.checkpoint.game = game;
            game.StartGame();
            var npcObj = new GameObject("Guide"); npcObj.transform.position = game.tool.viewCamera.transform.position + game.tool.viewCamera.transform.forward * 2f;
            var npc = npcObj.AddComponent<ForestNpc>(); npcObj.AddComponent<SphereCollider>().radius = .4f;
            Physics.SyncTransforms();
            check(ForestNpc.Focused(game) == npc, "E target selects the nearby NPC in the camera ray");
            game.OpenDialogue(npc);
            check(game.State == ForestGameSession.ScreenState.Dialogue && game.ActiveNpc == npc && !game.CanControl, "Dialogue opens and suspends player and tool input");
            game.NextDialogue(); check(game.DialogueLine == 1, "Dialogue advances line by line");
            game.Resume(); check(game.ActiveNpc == null && game.IsPlaying, "Closing dialogue returns control");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = game.tool.viewCamera.transform.position + game.tool.viewCamera.transform.forward;
            wall.transform.localScale = new Vector3(.7f, .7f, .2f); Physics.SyncTransforms();
            check(ForestNpc.Focused(game) == null, "NPC cannot be used through a wall");
            UnityEngine.Object.DestroyImmediate(wall);
            npcObj.transform.position += Vector3.right * 20; Physics.SyncTransforms();
            game.OpenDialogue(npc); check(game.IsPlaying, "Remote dialogue is rejected");

            game.market.ResetMarket(12345);
            int[] first = Enumerable.Range(0, ForestMarket.ItemCount).Select(i => game.market.Percentage((ForestResource)i)).ToArray();
            game.market.ResetMarket(12345);
            check(first.SequenceEqual(Enumerable.Range(0, ForestMarket.ItemCount).Select(i => game.market.Percentage((ForestResource)i))), "Fixed market seed is reproducible");
            game.clock.Restore(1, 23.99f); game.clock.Advance(1f);
            check(game.clock.Day == 2 && game.clock.Hour < 1f && game.clock.IsNight, "Clock crosses midnight into the next day");
            check(first.Where((n, i) => n == game.market.Percentage((ForestResource)i)).Count() == 0, "Every item receives a new market quote at midnight");
            bool up = false, down = false, bounded = true;
            for (int day = 0; day < 400; day++)
            {
                var before = game.market.Capture(); game.market.AdvanceDay();
                for (int i = 0; i < ForestMarket.ItemCount; i++)
                {
                    int n = game.market.Percentage((ForestResource)i);
                    // 2026-12-01: 작물 40~200%, 나머지 60~160%
                    bounded &= n >= ForestMarket.MinimumFor((ForestResource)i) && n <= ForestMarket.MaximumFor((ForestResource)i); up |= n > before.percentages[i]; down |= n < before.percentages[i];
                }
            }
            check(bounded && up && down, "400 market days stay within bounds and include rises and falls");
            var quote = game.market.Capture(); game.market.AdvanceDay(); var future = game.market.Capture();
            game.market.Restore(quote); game.market.AdvanceDay();
            check(future.percentages.SequenceEqual(game.market.Capture().percentages), "Restored market keeps future random sequence");
            game.clock.Restore(3, 12f); check(!game.clock.IsNight, "Noon is daytime");
            check(game.shop.SalePrice(ForestResource.Wood) == game.market.Price(ForestResource.Wood, Mathf.RoundToInt(game.shop.sellPrices[0] * game.shop.woodPriceMultiplier)), "Shop uses the current quote for actual sale prices");
            check(game.shop.SalePrice((ForestResource)(-1)) == 0 && game.shop.SalePrice((ForestResource)999) == 0, "Invalid resources cannot be priced");

            game.pickup.Collect(game.tool); game.GrantTool(1); game.GrantTool(0);
            game.wallet.Restore(777, 8000, 2); game.resources.Add(ForestResource.Wood, 70); game.resources.Add(ForestResource.Stone, 5);
            var targetObject = new GameObject("Saved tree"); targetObject.transform.position = game.player.transform.position + Vector3.right * 5f;
            var work = targetObject.AddComponent<ForestWorkTree>(); work.game = game; work.requiredHits = 4;
            work.behaviour = targetObject.AddComponent<ForestTreeWork>(); work.kind = ForestWorkTree.WorkKind.Tree;
            work.visual = new GameObject("Visual"); work.visual.transform.SetParent(targetObject.transform);
            work.workCollider = targetObject.AddComponent<BoxCollider>();
            game.trees = new[] { work }; work.TryHit(100); work.TryHit(101);
            ForestResourcePickup.Spawn(game, ForestResource.Wood, 3, game.player.transform.position + Vector3.left * 3f);
            var position = game.player.transform.position + Vector3.forward * 2f; game.player.ResetPosition(position, Quaternion.Euler(0, 40, 0));
            game.view.pitch = 13f;
            var data = game.checkpoint.Capture("Test checkpoint");
            check(ForestCheckpoint.Validate(data) && data.work[0].progress == 2, "Snapshot includes valid partial work, inventory, tool state, clock and market");
            check(ForestCheckpoint.TryWrite(path, data, out string error), "Checkpoint writes a JSON file: " + error);
            check(ForestCheckpoint.TryRead(path, out var read, out error), "Checkpoint reads and validates the saved file: " + error);
            game.StartGame(); game.clock.Advance(300); game.wallet.CreditSale(9999);
            check(game.checkpoint.Apply(read, out error), "Checkpoint restores the run: " + error);
            check(game.Money == 777 && game.Debt == 8000 && game.CompletedJobs == 2 && game.HasTool(0) && game.HasTool(1), "Load restores money, debt, completed jobs and owned tools");
            check(game.resources.Count(ForestResource.Wood) == 70 && game.resources.Count(ForestResource.Stone) == 5 && work.Progress == 2, "Load restores bag and partial work exactly");
            check(Vector3.Distance(game.player.transform.position, position) < .001f && Mathf.Abs(game.view.pitch - 13f) < .01f && game.pickup.Collected && !game.pickup.gameObject.activeSelf, "Load restores position, view and collected ground tool");
            check(FindDrops(game).Length == 1 && FindDrops(game)[0].amount == 3 && game.market.Capture().percentages.SequenceEqual(data.market.percentages), "Load restores loose drops and market without duplication");
            game.checkpoint.Apply(read, out error);
            check(FindDrops(game).Length == 1 && game.resources.Count(ForestResource.Wood) == 70, "Repeated load does not duplicate resources");
            check(ForestCheckpoint.TryWrite(path, data, out error) && File.Exists(path + ".bak"), "Updating a save retains a backup");
            File.WriteAllText(path, "corrupt");
            check(ForestCheckpoint.TryRead(path, out read, out error), "Corrupt primary save recovers from the backup");
            File.WriteAllText(path + ".bak", "{}");
            check(!ForestCheckpoint.TryRead(path, out _, out _), "Corrupt primary and backup are rejected");
            int money = game.Money; data.version = 999;
            check(!game.checkpoint.Apply(data, out _) && game.Money == money, "Unsupported save version leaves the current run untouched");
            data.version = 1; data.bag[0].count = -1;
            check(!ForestCheckpoint.Validate(data), "Negative inventory in save data is rejected");

            VerifyViewContact(game, check);
            report.success = true;
        }
        catch (Exception e) { report.error = e.ToString(); }
        finally
        {
            SceneManager.SetActiveScene(original); EditorSceneManager.CloseScene(scene, true);
            Cursor.lockState = cursor; Cursor.visible = visible;
            foreach (string file in new[] { path, path + ".bak", path + ".tmp" }) if (File.Exists(file)) File.Delete(file);
        }
        if (report.success)
        {
            try
            {
                string trading = ForestTradingVerification.Run();
                if (!JsonUtility.FromJson<LegacyReport>(trading).success) throw new Exception("Trading regression: " + trading);
                report.checks.Add("Existing trading verification passes");
                string resources = ForestResourceVerification.Run();
                if (!JsonUtility.FromJson<LegacyReport>(resources).success) throw new Exception("Resource regression: " + resources);
                report.checks.Add("Existing resource verification passes");
                string components = ForestComponentVerification.Run();
                if (!JsonUtility.FromJson<LegacyReport>(components).success) throw new Exception("Component regression: " + components);
                report.checks.Add("Existing component verification passes");
                string connection = ForestComponentSetup.ValidateScene(original);
                check(connection == "OK", "Gameplay scene component connections: " + connection);
            }
            catch (Exception e) { report.success = false; report.error = e.ToString(); }
        }
        return JsonUtility.ToJson(report, true);
    }
    [Serializable] private sealed class LegacyReport { public bool success; }
    private static ForestResourcePickup[] FindDrops(ForestGameSession game) => UnityEngine.Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Where(d => d.game == game && d.amount > 0).ToArray();
    private static void VerifyViewContact(ForestGameSession game, Action<bool, string> check)
    {
        game.StartGame(); game.GrantTool(0);
        game.player.ResetPosition(new Vector3(6000, 1000, 6000), Quaternion.identity);
        game.view.pitch = 0f; game.view.ApplyLookDelta(Vector2.zero);
        var tool = game.tool;
        var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube); mesh.name = "Contact Test Tool";
        UnityEngine.Object.DestroyImmediate(mesh.GetComponent<BoxCollider>());
        mesh.transform.SetParent(tool.heldTool.transform, false); mesh.transform.localScale = new Vector3(.15f, .15f, .6f);
        tool.contactLimiter = tool.gameObject.AddComponent<ForestToolContactLimiter>(); tool.contactLimiter.tool = tool;
        var grip = tool.gameObject.AddComponent<ForestTwoHandGrip>(); grip.tool = tool;
        tool.presentation.twoHandGrip = grip;
        grip.leftHand = new GameObject("Test left glove").transform; grip.leftHand.SetParent(tool.toolPivot, false);
        grip.rightHand = new GameObject("Test right glove").transform; grip.rightHand.SetParent(tool.toolPivot, false);
        grip.leftForearm = new GameObject("Test left sleeve").transform; grip.leftForearm.SetParent(tool.toolPivot, false);
        grip.rightForearm = new GameObject("Test right sleeve").transform; grip.rightForearm.SetParent(tool.toolPivot, false);
        tool.UpdatePresentation();
        Vector3 leftGrip = tool.heldTool.transform.InverseTransformPoint(grip.leftHand.position);
        Vector3 rightGrip = tool.heldTool.transform.InverseTransformPoint(grip.rightHand.position);
        Quaternion gripRotation = Quaternion.Inverse(tool.heldTool.transform.rotation) * grip.rightHand.rotation;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Contact Test Wall";
        Vector3 head = tool.heldTool.transform.position;
        wall.transform.position = head + new Vector3(.6f, 0, 0); wall.transform.localScale = new Vector3(.15f, 4, 4);
        Physics.SyncTransforms();
        tool.contactLimiter.ResetContact(); tool.UpdatePresentation();
        game.view.ApplyLookDelta(new Vector2(70, 0));
        float yaw = game.player.transform.eulerAngles.y;
        check(tool.contactLimiter.Blocked && yaw < 65f, "Physical tool contact clamps camera rotation in the same mouse gesture (yaw " + yaw + ")");
        bool attached = GripMatches(tool, grip, leftGrip, rightGrip, gripRotation);
        tool.UpdatePresentation();
        Vector3 contactPosition = tool.toolPivot.position;
        Quaternion contactRotation = tool.toolPivot.rotation;
        float contactYaw = game.player.transform.eulerAngles.y;
        for (int i = 0; i < 10; i++)
        {
            game.view.ApplyLookDelta(new Vector2(30, 0)); tool.UpdatePresentation();
            attached &= GripMatches(tool, grip, leftGrip, rightGrip, gripRotation);
            tool.ApplyGesture(new Vector2(50f, 30f));
            check(Vector3.Distance(tool.toolPivot.position, contactPosition) < .001f &&
                Quaternion.Angle(tool.toolPivot.rotation, contactRotation) < .05f &&
                Mathf.Abs(Mathf.DeltaAngle(contactYaw, game.player.transform.eulerAngles.y)) < .05f,
                "Repeated pressure holds the same contact pose without recoil or camera drift " + i);
        }
        check(attached, "Both gloves keep their original grip position and rotation throughout repeated collisions");
        yaw = game.player.transform.eulerAngles.y;
        check(yaw < 30f, "Continuing to push into contact does not accumulate camera rotation");
        game.view.ApplyLookDelta(new Vector2(-10, 0));
        check(Mathf.DeltaAngle(yaw, game.player.transform.eulerAngles.y) < -1f, "Reversing the mouse releases the camera from contact");
        // Equipping inside a wall resolves penetration without leaving the gloves behind.
        wall.transform.position = tool.heldTool.transform.position; Physics.SyncTransforms();
        tool.contactLimiter.ResetContact(); tool.UpdatePresentation();
        check(tool.contactLimiter.Blocked && GripMatches(tool, grip, leftGrip, rightGrip, gripRotation),
            "Equipping in an obstacle moves both gloves with the depenetrated tool");
        check(Vector3.Distance(grip.rightForearm.position, (tool.viewCamera.transform.TransformPoint(grip.rightArmOrigin) +
            grip.rightHand.TransformPoint(new Vector3(.139f, -.017f, -.025f))) * .5f) < .002f,
            "Sleeve connects the camera shoulder to the actual collision-resolved wrist");
        tool.SetEquipped(false); float before = game.player.transform.eulerAngles.y;
        game.view.ApplyLookDelta(new Vector2(30, 0));
        check(Mathf.Abs(Mathf.DeltaAngle(before, game.player.transform.eulerAngles.y) - 30f) < .1f, "Unequipped tool does not restrict the camera");
        UnityEngine.Object.DestroyImmediate(wall);
    }
    private static bool GripMatches(ForestFirstPersonTool tool, ForestTwoHandGrip grip, Vector3 left, Vector3 right, Quaternion rotation)
    {
        return Vector3.Distance(tool.heldTool.transform.InverseTransformPoint(grip.leftHand.position), left) < .002f &&
            Vector3.Distance(tool.heldTool.transform.InverseTransformPoint(grip.rightHand.position), right) < .002f &&
            Quaternion.Angle(Quaternion.Inverse(tool.heldTool.transform.rotation) * grip.rightHand.rotation, rotation) < .1f;
    }
}
