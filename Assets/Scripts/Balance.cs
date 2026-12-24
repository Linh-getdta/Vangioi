using System;
// Server-side combat curves developed with Claude. Paths are verified at admission.
// Công thức cân bằng máu, sát thương và chi phí đột phá phía máy chủ.
public static class Balance
{
    static readonly int[] HpPct = {100,90,130,125,115};
    static readonly int[] DmgPct = {100,110,95,100,110};
    static int C(int v,int min,int max)=>Math.Max(min,Math.Min(max,v));
    static double Grow(double start,double rate,int lv)=>start*Math.Pow(rate,C(lv,1,18)-1);
    static int R(double v)=>(int)Math.Round(v,MidpointRounding.AwayFromZero);
    public static int MaxHp(int path,int lv,int armor)=>R(Grow(200,1.18,lv)*HpPct[path]/100*(1+.1*C(armor,0,3)));
    public static int Damage(int path,int lv,int weapon)=>R(Grow(25,1.18,lv)*DmgPct[path]/100*(1+.1*C(weapon,0,3)));
    public static int BreakCost(int lv)=>lv>=18?int.MaxValue:R(Grow(80,1.35,lv));
    public static int BossHit(int maxHp)=>Math.Max(1,maxHp/3+(maxHp%3==0?0:1));
    public static int Lost(int xp)=>(int)(Math.Max(0,xp)*15L/100);
}
