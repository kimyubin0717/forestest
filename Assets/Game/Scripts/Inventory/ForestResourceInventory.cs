using System;
using UnityEngine;

public enum ForestResource { Wood, Stone, Carrot, Corn, Pumpkin, Tomato, Turnip, Eggplant, Soil, Wheat, Potato, Cabbage, Strawberry, Coal, IronOre, CopperOre, SilverOre, GoldOre, Crystal, Diamond }

[DisallowMultipleComponent]
public sealed class ForestResourceInventory : MonoBehaviour
{
    [Serializable] public sealed class Stack { public ForestResource item; public int count; }
    public const int Capacity = 36, StackLimit = 64;
    private static readonly string[] Names = {"목재","돌","당근","옥수수","호박","토마토","순무","가지","흙","밀","감자","양배추","딸기","석탄","철광석","구리광석","은광석","금광석","수정","다이아몬드"};
    private static readonly Color[] Colors = {new Color(.48f,.29f,.12f),new Color(.58f,.62f,.65f),new Color(.95f,.43f,.12f),new Color(.96f,.79f,.21f),new Color(.95f,.48f,.10f),new Color(.82f,.19f,.12f),new Color(.83f,.73f,.87f),new Color(.42f,.23f,.63f),new Color(.38f,.25f,.15f),new Color(.90f,.69f,.24f),new Color(.57f,.37f,.18f),new Color(.49f,.73f,.27f),new Color(.88f,.15f,.26f),new Color(.15f,.17f,.2f),new Color(.55f,.5f,.45f),new Color(.8f,.44f,.2f),new Color(.73f,.8f,.88f),new Color(1,.76f,.14f),new Color(.63f,.45f,.92f),new Color(.55f,.9f,1)};
    public static bool IsValid(ForestResource item) => (int)item >= 0 && (int)item < ForestMarket.ItemCount;
    public Stack[] slots = new Stack[Capacity];
    public ForestResource RecentItem { get; private set; }
    public int RecentAmount { get; private set; }
    public float RecentUntil { get; private set; }
    public void Clear() { slots = new Stack[Capacity]; RecentAmount=0;RecentUntil=0; }
    public int Count(ForestResource item) { if(!IsValid(item))return 0; int n=0; foreach(var s in slots) if(s!=null&&s.item==item)n+=s.count;return n; }
    // Returns the amount actually stored. A full bag never destroys remaining drops.
    public int Add(ForestResource item, int amount)
    {
        if (!IsValid(item)) return 0;
        int remaining=Mathf.Max(0,amount);
        foreach(var s in slots) if(s!=null&&s.item==item){int n=Mathf.Min(StackLimit-s.count,remaining);s.count+=n;remaining-=n;}
        for(int i=0;i<slots.Length&&remaining>0;i++)if(slots[i]==null||slots[i].count<=0){int n=Mathf.Min(StackLimit,remaining);slots[i]=new Stack{item=item,count=n};remaining-=n;}
        int received=Mathf.Max(0,amount)-remaining;
        if(received>0)
        {
            RecentAmount=RecentItem==item&&Time.unscaledTime<RecentUntil?RecentAmount+received:received;
            RecentItem=item;RecentUntil=Time.unscaledTime+1.6f;
            ForestSounds.Play(ForestSoundId.ItemPickup);
        }   // something went into the bag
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
    public static string Name(ForestResource item) => IsValid(item) ? Names[(int)item] : "알 수 없는 자원";
    public static Color ColorOf(ForestResource item) => IsValid(item) ? Colors[(int)item] : Color.gray;


    public bool CanAdd(ForestResource item, int amount)
    {
        if (!IsValid(item)) return false;
        if (amount <= 0) return true;
        int free = 0;
        foreach (var stack in slots)
        {
            if (stack == null || stack.count <= 0) free += StackLimit;
            else if (stack.item == item) free += Mathf.Max(0, StackLimit - stack.count);
            if (free >= amount) return true;
        }
        return false;
    }
}
