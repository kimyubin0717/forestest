using System;
using UnityEngine;

public enum ForestResource { Wood, Stone, Carrot, Corn, Pumpkin, Tomato, Turnip, Eggplant, Soil }

[DisallowMultipleComponent]
public sealed class ForestResourceInventory : MonoBehaviour
{
    [Serializable] public sealed class Stack { public ForestResource item; public int count; }
    public const int Capacity = 36, StackLimit = 64;
    public Stack[] slots = new Stack[Capacity];
    public void Clear() { slots = new Stack[Capacity]; }
    public int Count(ForestResource item) { int n=0; foreach(var s in slots) if(s!=null&&s.item==item)n+=s.count;return n; }
    // Returns the amount actually stored. A full bag never destroys remaining drops.
    public int Add(ForestResource item, int amount)
    {
        int remaining=Mathf.Max(0,amount);
        foreach(var s in slots) if(s!=null&&s.item==item){int n=Mathf.Min(StackLimit-s.count,remaining);s.count+=n;remaining-=n;}
        for(int i=0;i<slots.Length&&remaining>0;i++)if(slots[i]==null||slots[i].count<=0){int n=Mathf.Min(StackLimit,remaining);slots[i]=new Stack{item=item,count=n};remaining-=n;}
        return Mathf.Max(0,amount)-remaining;
    }
    public bool Remove(ForestResource item, int amount)
    {
        if (amount <= 0 || Count(item) < amount) return false;
        for (int i = 0; i < slots.Length && amount > 0; i++)
        {
            var stack = slots[i];
            if (stack == null || stack.item != item) continue;
            int taken = Mathf.Min(stack.count, amount);
            stack.count -= taken; amount -= taken;
            if (stack.count == 0) slots[i] = null;
        }
        return true;
    }

    public void Move(int from,int to)
    {
        if(from<0||to<0||from>=slots.Length||to>=slots.Length||from==to||slots[from]==null)return;
        var a=slots[from];var b=slots[to];
        if(b!=null&&a.item==b.item){int n=Mathf.Min(StackLimit-b.count,a.count);b.count+=n;a.count-=n;if(a.count==0)slots[from]=null;}
        else{slots[from]=b;slots[to]=a;}
    }
    public static string Name(ForestResource item) { return new[]{"목재","돌","당근","옥수수","호박","토마토","순무","가지","흙"}[(int)item]; }
    public static Color ColorOf(ForestResource item)
    {
        return new[]{new Color(.48f,.29f,.12f),new Color(.58f,.62f,.65f),new Color(.95f,.43f,.12f),new Color(.96f,.79f,.21f),new Color(.95f,.48f,.10f),new Color(.82f,.19f,.12f),new Color(.83f,.73f,.87f),new Color(.42f,.23f,.63f),new Color(.38f,.25f,.15f)}[(int)item];
    }
}
