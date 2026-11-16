using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestGloveSetup
{
    [MenuItem("Forest/Apply White Work Glove")]
    public static void Apply()
    {
        var tool = UnityEngine.Object.FindFirstObjectByType<ForestFirstPersonTool>();
        if (Application.isPlaying || tool.gameObject.scene.isDirty) throw new InvalidOperationException("Use a saved scene in edit mode.");
        if (tool.toolPivot.Find("White Work Glove") != null) return;
        var source = tool.armModel;
        tool.toolPivot.gameObject.SetActive(true);
        tool.armAnimator.Play("ManualWork", 0, .45f);
        tool.armAnimator.Play("Grip", 1, 0f);
        tool.armAnimator.Update(0f);
        var hand = tool.rightHand;
        var renderer = source.GetComponentInChildren<SkinnedMeshRenderer>();
        var baked = new Mesh(); renderer.BakeMesh(baked);
        var weights = renderer.sharedMesh.boneWeights;
        var bones = renderer.bones;
        Func<int,bool> belongs = i => bones[i] == hand || bones[i].IsChildOf(hand);
        Func<int,bool> keep = i => {
            var w=weights[i];
            return (belongs(w.boneIndex0)?w.weight0:0)+(belongs(w.boneIndex1)?w.weight1:0)+(belongs(w.boneIndex2)?w.weight2:0)+(belongs(w.boneIndex3)?w.weight3:0) > .5f;
        };
        var glove = new GameObject("White Work Glove");
        glove.transform.SetParent(tool.toolPivot, false);
        var vertices=baked.vertices;
        for(int i=0;i<vertices.Length;i++) vertices[i]=tool.toolPivot.InverseTransformVector(renderer.transform.TransformPoint(vertices[i])-hand.position);
        baked.vertices=vertices;
        for(int sub=0;sub<baked.subMeshCount;sub++)
        {
            var indices=baked.GetTriangles(sub); var filtered=new System.Collections.Generic.List<int>();
            for(int i=0;i<indices.Length;i+=3) if(keep(indices[i])&&keep(indices[i+1])&&keep(indices[i+2]))
            {filtered.Add(indices[i]);filtered.Add(indices[i+1]);filtered.Add(indices[i+2]);}
            baked.SetTriangles(filtered,sub);
        }
        baked.RecalculateNormals(); baked.RecalculateBounds();
        AssetDatabase.CreateAsset(baked,"Assets/Game/Models/WhiteWorkGlove.asset");
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.name="White Cotton Work Glove";mat.SetColor("_BaseColor",new Color(.94f,.93f,.89f));mat.SetFloat("_Smoothness",.08f);
        AssetDatabase.CreateAsset(mat,"Assets/Game/Materials/WhiteWorkGlove.mat");
        glove.AddComponent<MeshFilter>().sharedMesh=baked;
        var gloveRenderer=glove.AddComponent<MeshRenderer>();
        gloveRenderer.sharedMaterials=Enumerable.Repeat(mat,baked.subMeshCount).ToArray();
        gloveRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        // A short elastic cuff covers the open wrist without displaying the character's arm.
        var cuff=GameObject.CreatePrimitive(PrimitiveType.Cylinder);cuff.name="Cotton Cuff";
        cuff.transform.SetParent(glove.transform,false);
        cuff.transform.localPosition=new Vector3(0,-.015f,-.035f);
        cuff.transform.localRotation=Quaternion.Euler(90,0,0);
        cuff.transform.localScale=new Vector3(.095f,.045f,.085f);
        UnityEngine.Object.DestroyImmediate(cuff.GetComponent<Collider>());
        cuff.GetComponent<Renderer>().sharedMaterial=mat;
        cuff.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach(var child in glove.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
        source.gameObject.SetActive(false);
        tool.armModel=glove.transform;tool.rightHand=glove.transform;tool.armAnimator=null;
        tool.toolPivot.localPosition=tool.holdPosition;tool.toolPivot.localRotation=Quaternion.identity;
        tool.toolPivot.gameObject.SetActive(false);
        PrefabUtility.SaveAsPrefabAssetAndConnect(tool.gameObject,"Assets/Game/Prefabs/ForestPlayer.prefab",InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(tool.gameObject.scene);EditorSceneManager.SaveScene(tool.gameObject.scene);AssetDatabase.SaveAssets();
    }
}
