using System;
using UnityEngine;
using V=UnityEngine.Vector2;

// Kho dữ liệu cố định và các hàm tiện ích dùng chung cho toàn bộ thế giới.
public static class Lore
{
    public static readonly string[] Paths={"Tu Đạo","Tu Tiên","Cổ Thần","Cổ Yêu","Cổ Ma"};
    public static readonly string[] Energy={"Linh lực","Tiên lực","Tinh nguyên","Tinh nguyên","Tinh nguyên"};
    public static readonly string[] Art={"Vạn Pháp Quy Nhất","Cửu Tiêu Kiếm Vũ","Kình Thiên Thần Quyền","Vạn Yêu Chấn Hống","Phệ Hồn Ma Trảo"};
    public static readonly string[] Ultimate={"Thái Hư Đạo Ấn","Huyền Băng Phong Thiên Thuật"};
    public static readonly string[] Regions={"Vân Lai Trấn","Băng Nguyệt Cốc","Điện U Minh"};
    public static readonly string[] Heroes={"Vân Dạ","Bạch Ly","Phá Sơn","Đào Nhi","Dạ Sát","Mộc Thần"};
    public static readonly string[] Skins={"Nguyên bản","Hàn sương","Huyết nguyệt","Ngọc lưu ly"};
    public static readonly string[] Monsters={"Linh hồ","Ảnh tặc","Kiếm vệ","Xích Giác Vương","U Minh Lão Tổ"};
    public static readonly string[] Realms={"Ngưng Khí","Trúc Cơ","Kết Đan","Nguyên Anh","Hóa Thần","Vấn Đỉnh"};
    public static string Rank(int lv)=>Realms[Mathf.Clamp((lv-1)/3,0,5)]+" "+(1+(lv-1)%3);
    public static readonly V Inn=new V(-1.6f,1.8f), Spawn=new V(0,1.25f), North=new V(6.8f,6.5f), South=new V(-6.5f,-6.7f);
    public static readonly V Exit=new V(0,-7.2f), Star=new V(-6,5f), Chief=new V(.25f,6.7f);
    public static bool Sanctuary(V at,int zone)=>zone==0&&(at-Inn).sqrMagnitude<=11.56f;
    public static bool Near(V a,V b,float r=2.25f)=>(a-b).sqrMagnitude<=r*r;
    public static V Pin(int zone,int n)=>zone==0?n==0?Inn:n==1?North:n==2?South:Star:n==0?Exit:Chief;
    public static string Grade(int tier)=>new[]{"Chưa có","Linh","Huyền","Thiên"}[Mathf.Clamp(tier,0,3)];
}
[Serializable] public sealed class Soul
{
    // Trạng thái nhân vật được lưu/đồng bộ; các thuộc tính tính toán nằm dưới.
    public string name="",sect="";
    public int lv=1,xp,energy=100,hp,coins=10,herbs,pills=2,cores,armor,blade,wear,wield;
    public int path,hero,skin,zone,learned,quest,fallen,hunt,won,kills,sigils,reviveQuest,spirit,discoveries;
    public float x,y;
    public int Life=>Balance.MaxHp(path,lv,wear);
    public int Power=>Balance.Damage(path,lv,wield);
    public int Cost=>Balance.BreakCost(lv);
    public int Need=>lv%3==0?3+lv/3:1;
    public V Pos {get=>new V(x,y);set{x=value.x;y=value.y;}}
}
