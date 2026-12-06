var type=System.Type.GetType("ForestQaEditModeTests, ForestQA.EditMode",true);
var names=new[]{"Trading_SaleRepeatedRequestsAndOverflowAreAtomic","Trading_BuyToolAndRepayRejectRepeatedOrRemoteTransactions","Market_SeedAndLegacyArrayRestoreAreDeterministic"};
foreach(var name in names)
{
    var instance=System.Activator.CreateInstance(type);
    try{type.GetMethod("Setup").Invoke(instance,null);type.GetMethod(name).Invoke(instance,null);}
    finally{var clean=type.GetMethods().First(m=>m.GetCustomAttributes(false).Any(a=>a.GetType().Name=="TearDownAttribute"));clean.Invoke(instance,null);}
}
return "PASS "+string.Join(", ",names);
