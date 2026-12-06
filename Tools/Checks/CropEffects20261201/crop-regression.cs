var type=System.Type.GetType("ForestLifeProgressTests, ForestQA.EditMode",true);
var names=new[]{"AWateringAdvancesOnlyOneGrowthDayEvenAfterSeveralDays","ThreeWateredDaysProduceMatureCropAndPreserveJsonState","NestedInactiveCropUsesParentWorkAndSurvivesSave","LegacyEmptyFarmSavePreservesSeedsAndInitializesCurrentPlots","GrowingChildCropKeepsParentColliderAvailableForInteraction"};
foreach(var name in names)
{
    var fixture=System.Activator.CreateInstance(type);
    var setup=type.GetMethods().First(m=>m.GetCustomAttributes(false).Any(a=>a.GetType().Name=="SetUpAttribute"));
    var cleanup=type.GetMethods().First(m=>m.GetCustomAttributes(false).Any(a=>a.GetType().Name=="TearDownAttribute"));
    try{setup.Invoke(fixture,null);type.GetMethod(name).Invoke(fixture,null);}finally{cleanup.Invoke(fixture,null);}
}
return "PASS "+string.Join(",",names);
