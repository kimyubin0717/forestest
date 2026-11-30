var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var text=new System.Text.StringBuilder();var crops=new System.Collections.Generic.List<ForestWorkTree>();
foreach(var w in game.trees)if(w.GetComponent<ForestCropWork>()!=null)crops.Add(w);
text.AppendLine("Crop targets="+crops.Count);
for(int i=0;i<crops.Count;i++){
 var w=crops[i];var y=w.GetComponent<ForestResourceYield>();var c=w.workCollider;
 if(i<4||i%12==0)text.AppendLine(i+" "+ForestCheckpoint.StableId(w.transform)+" at "+w.transform.position+" visual="+(w.visual!=null?w.visual.name:"null")+" yield="+y.item+" amount="+y.amount+" collider="+c.GetType().Name+" trigger="+c.isTrigger+" size="+c.bounds.size);
}
foreach(var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))if(r.name=="VIS_EastFarmBeds"||r.name=="COL_FarmFence")text.AppendLine(r.name+" bounds="+r.bounds+" path="+ForestCheckpoint.StableId(r.transform));
foreach(var zone in game.zones)text.AppendLine("Zone "+zone.name+" pos="+zone.transform.position);
foreach(var c in game.story.chapters)text.AppendLine("Story "+c.title+" item="+c.item);
var shop=game.shop;text.AppendLine("shop prices="+string.Join(",",shop.sellPrices));
var ids=new string[game.trees.Length];for(int i=0;i<ids.Length;i++)ids[i]=ForestCheckpoint.StableId(game.trees[i].transform);
System.IO.File.WriteAllText("C:/Users/pkt10/Documents/Codex3D/Models/Crops/original-work-ids.json",Newtonsoft.Json.JsonConvert.SerializeObject(ids));
return text.ToString();
