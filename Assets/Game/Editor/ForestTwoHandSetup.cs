using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestTwoHandSetup
{
    [MenuItem("Forest/Hands/Apply Two Hand Grip")]
    public static void Apply()
    {
        var tool = UnityEngine.Object.FindFirstObjectByType<ForestFirstPersonTool>();
        if (tool == null || Application.isPlaying || tool.gameObject.scene.isDirty)
            throw new InvalidOperationException("Open the saved gameplay scene in edit mode.");
        if (tool.GetComponent<ForestTwoHandGrip>() != null) return;
        var old = tool.toolPivot.Find("White Work Glove");
        if (old != null) old.gameObject.SetActive(false);
        var anchor = new GameObject("Two Hand Tool Anchor").transform;
        anchor.SetParent(tool.toolPivot, false);
        tool.rightHand = anchor;
        tool.armModel = anchor;
        tool.armAnimator = null;
        var rig = tool.gameObject.AddComponent<ForestTwoHandGrip>();
        rig.tool = tool;
        var root = new GameObject("Two Hand View Model").transform;
        root.SetParent(tool.toolPivot, false);
        var glove = Material("TwoHandCotton", new Color(.88f, .86f, .79f));
        var sleeve = Material("TwoHandSleeve", new Color(.12f, .19f, .19f));
        var mesh = GripMesh();
        AssetDatabase.CreateAsset(mesh, "Assets/Game/Models/SimpleMittenGrip.asset");
        rig.leftHand = Hand("Left Mitten", root, mesh, glove);
        rig.rightHand = Hand("Right Mitten", root, mesh, glove);
        rig.leftForearm = Part("Left Sleeve", root, PrimitiveType.Capsule, sleeve, Vector3.zero, Vector3.one);
        rig.rightForearm = Part("Right Sleeve", root, PrimitiveType.Capsule, sleeve, Vector3.zero, Vector3.one);
        tool.presentation.twoHandGrip = rig;
        // Closer, central grip makes the tool visibly connected to the player's body.
        tool.holdPosition = new Vector3(0f, -.28f, 1.10f);
        tool.groundToolHoldPosition = new Vector3(0f, -.92f, 1.05f);
        tool.handTravel = new Vector2(.22f, .20f);
        tool.toolPivot.localPosition = tool.holdPosition;
        tool.MountHeldTool();
        foreach (var child in root.GetComponentsInChildren<Transform>()) child.gameObject.layer = 2;
        PrefabUtility.RecordPrefabInstancePropertyModifications(tool);
        PrefabUtility.RecordPrefabInstancePropertyModifications(tool.presentation);
        PrefabUtility.SaveAsPrefabAssetAndConnect(tool.gameObject, "Assets/Game/Prefabs/ForestPlayer.prefab", InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(tool.gameObject.scene);
        EditorSceneManager.SaveScene(tool.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    private static Material Material(string name, Color color)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", color); mat.SetFloat("_Smoothness", .1f);
        mat.SetFloat("_Cull", 0); // Mirrored left mitten is intentionally double sided.
        AssetDatabase.CreateAsset(mat, "Assets/Game/Materials/" + name + ".mat");
        return mat;
    }

    private static Transform Hand(string name, Transform root, Mesh grip, Material mat)
    {
        var hand = new GameObject(name).transform;
        hand.SetParent(root, false);
        var fingers = new GameObject("Curled Mitten");
        fingers.transform.SetParent(hand, false);
        fingers.AddComponent<MeshFilter>().sharedMesh = grip;
        fingers.AddComponent<MeshRenderer>().sharedMaterial = mat;
        Part("Palm", hand, PrimitiveType.Sphere, mat, new Vector3(.045f, 0, 0), new Vector3(.065f, .11f, .09f));
        var thumb = Part("Thumb", hand, PrimitiveType.Capsule, mat, new Vector3(.018f, .043f, -.039f), new Vector3(.04f, .037f, .04f));
        thumb.localRotation = Quaternion.Euler(12, 0, -50);
        Part("Wrist Cuff", hand, PrimitiveType.Sphere, mat, new Vector3(.081f, -.015f, -.015f), new Vector3(.065f, .08f, .078f));
        foreach (var r in hand.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return hand;
    }

    private static Transform Part(string name, Transform parent, PrimitiveType type, Material mat, Vector3 position, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(type); go.name = name;
        go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    private static Mesh GripMesh()
    {
        var vertices = new List<Vector3>(); var triangles = new List<int>();
        const int around = 24, tube = 12;
        for (int a = 0; a <= around; a++)
        {
            float angle = (-145f + 290f * a / around) * Mathf.Deg2Rad;
            for (int b = 0; b <= tube; b++)
            {
                float cross = b * 2f * Mathf.PI / tube;
                float radius = .035f + .017f * Mathf.Cos(cross);
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(cross) * .049f, Mathf.Sin(angle) * radius));
                if (a < around && b < tube)
                {
                    int i = a * (tube + 1) + b;
                    triangles.AddRange(new[] { i, i + 1, i + tube + 1, i + 1, i + tube + 2, i + tube + 1 });
                }
            }
        }
        var mesh = new Mesh { name = "Simple Closed Mitten Grip" };
        mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }
}
