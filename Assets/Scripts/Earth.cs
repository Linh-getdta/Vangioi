using UnityEngine;
using V=UnityEngine.Vector2;

// Tọa độ, tên vùng và giới hạn bản đồ của Trái Đất.
public static class Earth {
    public static readonly V[] Stops={new V(27,1),new V(-27,-1),new V(2,-17),new V(0,18)};
    public static readonly string[] Names={"Thanh Trúc Lâm","Xích Nham Cốc","Kính Nguyệt Trạch","Đoạn Thiên Sơn"};
    public static readonly string[] Resources={"Hái linh dược","Khai thác tinh thạch","Vớt ngọc trai","Giải ấn bia cổ"};
    public static readonly int[] Icons={2,0,5,7};
    public static int Place(V v){
        if(Mathf.Abs(v.x)<13&&Mathf.Abs(v.y)<9)return -1;
        if(Mathf.Abs(v.x)*.63f>Mathf.Abs(v.y))return v.x>0?0:1;
        return v.y>0?3:2;
    }
    public static int Nearby(V v){for(int i=0;i<4;i++)if(Lore.Near(v,Stops[i]))return i;return -1;}
    public static string Name(int z,V v)=>z!=0||Place(v)<0?Lore.Regions[z]:Names[Place(v)];
    public static V Clamp(V p,int z){
        float x=z==0?37:10,y=z==0?23:9;
        return new V(Mathf.Clamp(p.x,-x,x),Mathf.Clamp(p.y,-y,y));
    }
}

// Claude's line and 70-degree sector test. Positions are evaluated by the authority.
// Thuật toán va chạm hướng dùng chung cho các chiêu và kiểm thử máy chủ.
public static class Aim {
    public static bool Hit(V d,V dir,float range,float width,bool cone){
        float along=V.Dot(d,dir);
        if(along<0||range<0||dir.sqrMagnitude<.99f)return false;
        if(cone)return d.sqrMagnitude<=range*range&&along>=d.magnitude*Mathf.Cos(35*Mathf.Deg2Rad);
        return along<=range&&Mathf.Abs(d.x*dir.y-d.y*dir.x)<=width*.5f;
    }
    public static float Reach(Act act,int path)=>act==Act.Roll?2.5f:act==Act.Strike?(path>=2?2.55f:2.35f):act==Act.Ultimate?6.5f:5f;
    public static bool Fan(Act act,int path)=>act==Act.Strike||act==Act.Skill&&path>=2;
    public static float Width(Act act)=>act==Act.Ultimate?3:1.8f;
    public static int Pack(V dir)=>1+Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg,360)*10)%3600;
    public static V Decode(int n){
        if(n<1||n>3600)return V.zero;
        float a=(n-1)*Mathf.Deg2Rad*.1f;
        return new V(Mathf.Cos(a),Mathf.Sin(a));
    }
}
