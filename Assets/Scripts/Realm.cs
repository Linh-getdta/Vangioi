using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector2;

// Các thao tác có thể được client gửi lên máy chủ.
public enum Act { Strike,Roll,Guard,Skill,Ultimate,Pill,Meditate,Advance,Absorb,Armor,Blade,Talk,Portal,Sect,Skin,Return,Distill,Explore }
[Serializable] public class Ticket { public string name,key; public int path,hero,skin; }

public sealed class Actor
{
    // Trạng thái runtime của một người chơi hoặc quái; Soul chứa dữ liệu lâu dài.
    public int id,kind,zone,hp,max,action,sequence,hurt,until,hit,face=1,walk,respawn,combat,guard,immune,lastInput,next;
    public V at,home,move,target;
    public Soul s;
    public ulong client;
    public string key,notice="";
    public bool meditating,dirty=true;
    public int[] ready=new int[18];
    public int[] gather=new int[4];
    public HashSet<int> contributors=new HashSet<int>();
    public bool Boss=>kind>=4;
    public bool Safe=>Lore.Sanctuary(at,zone);
    public bool Alive=>hp>0;
    public void Say(string message){notice=message;dirty=true;}
    public void Pose(int type,V dest,int end){
        action=type;sequence++;until=end;target=dest;
        if(Mathf.Abs(dest.x-at.x)>.01f)face=dest.x<at.x?-1:1;
    }
    public void Save(){s.hp=hp;s.Pos=at;s.zone=zone;}
}

public sealed class Realm
{
    // Máy chủ xác định vị trí, sát thương, cooldown và toàn bộ luật của thế giới.
    public const int Limit=50;
    public int now,serial;
    public readonly List<Actor> actors=new List<Actor>();
    public readonly Dictionary<ulong,Actor> clients=new Dictionary<ulong,Actor>();
    public readonly List<string> sects=new List<string>();
    public Action<Actor> checkpoint;
    public Action saveSects;
    public Realm(){
        // Tạo quái ở trấn, các vùng khám phá và hai phó bản.
        for(int i=0;i<10;i++){
            float t=Mathf.PI*i/5;
            V pos=new V(Mathf.Cos(t)*6.1f,Mathf.Sin(t)*5.2f-.7f);
            if(Lore.Near(pos,Lore.Inn,4.2f))pos=Lore.Inn+(pos-Lore.Inn).normalized*4.2f;
            Add(i%2+1,0,pos);
        }
        for(int region=0;region<4;region++){
            V center=Earth.Stops[region];
            for(int i=0;i<8;i++){
                float t=i*Mathf.PI*.25f;
                Add(1+(region+i)%3,0,Earth.Clamp(center+new V(Mathf.Cos(t)*6.5f,Mathf.Sin(t)*4.7f),0));
            }
        }
        Add(4,0,new V(6,18));
        for(int z=1;z<=2;z++){
            Add(z+3,z,Lore.Chief);
            for(int j=0;j<6;j++) Add(j%2+2,z,new V((j%2==0?-1:1)*(2.1f+j*.47f),-3.8f+j/2*3.2f));
        }
    }
    void Add(int type,int zone,V at){
        int max=type==4?440:type==5?1040:45+type*18+zone*33;
        actors.Add(new Actor{id=++serial,kind=type,zone=zone,hp=max,max=max,at=at,home=at});
    }
    public static string Clean(string s){
        if(string.IsNullOrWhiteSpace(s))return "";
        string r="";
        foreach(char c in s.Trim().Normalize())if(char.IsLetterOrDigit(c)||c==' '||c=='-'){r+=c;if(r.Length>=12)break;}
        return r.Trim();
    }
    public static bool Valid(Ticket t)=>t!=null&&Guid.TryParseExact(t.key,"N",out _)&&t.key.Length==32&&
        t.hero>=0&&t.hero<6&&t.skin>=0&&t.skin<4&&t.path>=0&&t.path<5&&Clean(t.name)!="";
    public Actor Join(ulong client,Ticket t,Soul previous=null){
        if(clients.Count>=Limit||!Valid(t)||clients.ContainsKey(client)||actors.Exists(b=>b.key==t.key))return null;
        var s=previous??new Soul{name=Clean(t.name),path=t.path,hero=t.hero,skin=t.skin,Pos=Lore.Spawn};
        Actor a=new Actor{id=++serial,client=client,key=t.key,s=s,at=s.Pos,zone=s.zone,max=s.Life,hp=Mathf.Clamp(s.hp<=0?s.Life:s.hp,1,s.Life)};
        a.Say(previous==null?"Tới gặp Mộc Lan ở quán trọ":"Đã trở về "+Lore.Regions[a.zone]);
        clients.Add(client,a);actors.Add(a);return a;
    }
    public void Leave(ulong who){
        if(!clients.TryGetValue(who,out var a))return;
        a.Save();checkpoint?.Invoke(a);
        foreach(var b in actors)b.contributors.Remove(a.id);
        clients.Remove(who);actors.Remove(a);
    }
    public void Input(Actor a,V v){a.move=V.ClampMagnitude(v,1);a.lastInput=now;}

    void Warp(Actor a,int zone,V at){
        a.zone=zone;a.at=at;a.move=V.zero;a.meditating=false;a.until=a.guard=a.walk=0;
        a.Save();a.dirty=true;
    }
    public void Step(){
        // Mỗi tick cập nhật người chơi rồi quái, không xử lý logic ở client.
        now++;
        foreach(var a in actors)if(a.kind==0)PlayerStep(a);else MonsterStep(a);
    }
    void PlayerStep(Actor a){
        Soul s=a.s;
        if(now-a.lastInput>7)a.move=V.zero;
        if(a.move.sqrMagnitude>.01f){
            a.meditating=false;
            a.at=Earth.Clamp(a.at+a.move*(a.guard>now?.075f:.195f),a.zone);a.walk=now+2;
            if(Mathf.Abs(a.move.x)>.05f&&a.until<now)a.face=a.move.x<0?-1:1;
        }
        if(now%20==0){
            bool ancient=s.path>=2,source=a.zone==0&&Lore.Near(a.at,Lore.Star,2);
            if(a.meditating){
                if(ancient&&!source){a.meditating=false;a.Say("Cổ tộc cần tới Tinh Nhãn ở tây bắc");}
                else{s.xp+=ancient?5:2;s.energy=Math.Min(100,s.energy+(ancient?18:10));a.dirty=true;}
            }
            if(!ancient&&s.energy<100){s.energy=Math.Min(100,s.energy+3);a.dirty=true;}
            if((a.Safe||a.meditating)&&a.combat<=now&&a.hp<a.max){a.hp=Math.Min(a.max,a.hp+Math.Max(4,a.max/12));a.dirty=true;}
        }
        a.Save();
    }
    void MonsterStep(Actor b){
        if(!b.Alive){
            if(now>=b.respawn){b.hp=b.max;b.at=b.home;b.until=b.hit=b.hurt=0;b.contributors.Clear();}
            return;
        }
        if(b.hit>0){
            if(now>=b.hit){
                b.hit=0;b.Pose(1,b.target,now+7);
                foreach(var a in actors)if(a.kind==0&&a.zone==b.zone&&!a.Safe&&Lore.Near(a.at,b.target,b.Boss?2.1f:1.12f))
                    Hurt(b,a,b.Boss?Balance.BossHit(a.max):8+b.zone*5+b.kind*2);
            }
            return;
        }
        Actor target=null;float near=b.Boss?38:12;
        foreach(var a in actors)if(a.kind==0&&a.zone==b.zone&&!a.Safe){
            float d=(a.at-b.at).sqrMagnitude;
            if(d<near&&(a.at-b.home).sqrMagnitude<(b.Boss?72:25)){near=d;target=a;}
        }
        if(target==null){
            if((b.home-b.at).sqrMagnitude>.01f){b.at=V.MoveTowards(b.at,b.home,.08f);b.walk=now+2;}
            if(b.combat<now&&now%20==0){b.hp=Math.Min(b.max,b.hp+b.max/10);if(b.hp==b.max)b.contributors.Clear();}
        }else if(near>(b.Boss?10:1.45f)){
            b.face=target.at.x<b.at.x?-1:1;V goal=V.MoveTowards(b.at,target.at,b.Boss?.113f:.075f);if(!Lore.Sanctuary(goal,b.zone))b.at=goal;b.walk=now+2;
        }else if(now>=b.next){
            int wind=b.Boss?(b.hp<b.max/2?13:21):9;
            b.hit=now+wind;b.next=b.hit+(b.Boss?20:23);b.Pose(7,target.at,b.hit);
        }
    }
    public void Order(Actor a,Act op,int arg=0,string text=""){
        if((uint)op>=a.ready.Length||a.kind!=0||now<a.ready[(int)op])return;
        var s=a.s;a.ready[(int)op]=now+3;a.dirty=true;
        if(op!=Act.Meditate&&op!=Act.Skin)a.meditating=false;
        switch(op){
        case Act.Strike:case Act.Skill:case Act.Ultimate:
            Attack(a,op,Aim.Decode(arg));break;
        case Act.Roll:
            if(a.guard>now)return;
            V dir=arg>0&&arg<=3600?Aim.Decode(arg):a.move.sqrMagnitude>.01f?a.move.normalized:new V(a.face,0);
            a.Pose(2,a.at+dir*2.5f,now+7);a.at=Earth.Clamp(a.target,a.zone);a.immune=now+9;a.ready[1]=now+36;break;
        case Act.Guard:
            a.Pose(3,a.at,now+17);a.guard=now+17;a.ready[2]=now+54;break;
        case Act.Pill:
            if(s.pills==0||a.hp==a.max){a.Say(s.pills==0?"Hết đan • luyện từ 3 linh thảo":"Sinh lực đã đầy");break;}
            s.pills--;a.hp=Math.Min(a.max,a.hp+a.max/3);a.Pose(6,a.at,now+9);a.ready[5]=now+140;break;
        case Act.Meditate:
            if(s.path>=2&&(a.zone!=0||!Lore.Near(a.at,Lore.Star,2))){a.Say("Hãy đến Tinh Nhãn để hút năng lượng hành tinh");break;}
            if(a.combat>now){a.Say("Rời giao tranh 5 giây trước khi tu");break;}
            a.meditating=!a.meditating;a.Say(a.meditating?"Đang hấp thu • di chuyển để dừng":"Đã dừng tu luyện");break;
        case Act.Advance:
            if(s.lv>=18||s.cores<s.Need||s.xp<s.Cost||s.energy<50||a.combat>now){a.Say("Cần đủ tu vi, yêu đan và 50 "+Lore.Energy[s.path].ToLower()+" ngoài giao tranh");break;}
            s.cores-=s.Need;s.xp-=s.Cost;s.energy-=50;s.lv++;a.max=a.hp=s.Life;a.Pose(8,a.at,now+22);a.Say("Đột phá • "+Lore.Rank(s.lv));break;
        case Act.Absorb:
            if(s.spirit<1){a.Say("Đánh bại boss hoặc người chơi để thu hồn lực");break;}
            s.xp+=s.spirit;a.Say("Hấp thu +"+s.spirit+" tu vi");s.spirit=0;a.Pose(8,a.at,now+18);break;
        case Act.Armor:case Act.Blade:
            if(a.combat>now){a.Say("Hãy rời giao tranh trước khi đổi trang bị");break;}
            if(op==Act.Armor)s.wear=s.wear==s.armor?0:s.armor;else s.wield=s.wield==s.blade?0:s.blade;
            a.hp=Math.Max(1,a.hp+s.Life-a.max);a.max=s.Life;break;
        case Act.Distill:
            if(s.herbs<3){a.Say("Cần 3 linh thảo");break;}
            s.herbs-=3;s.pills++;a.Say("Luyện thành một Hồi Xuân Đan");break;
        case Act.Talk:
            if(AtInn(a))Talk(a);break;
        case Act.Sect:
            if(AtInn(a)&&s.sect==""){
                string name=Clean(text);
                if(name.Length<2){a.Say("Tên tông môn cần ít nhất 2 ký tự");break;}
                string exists=sects.Find(u=>string.Equals(name,u,StringComparison.OrdinalIgnoreCase));
                if(exists!=null){s.sect=exists;a.Say("Đã bái nhập "+exists);}
                else if(s.coins>=30){s.coins-=30;s.sect=name;sects.Add(name);saveSects?.Invoke();a.Say("Khai tông • "+name);}
                else a.Say("Cần 30 linh thạch để khai tông");
            }break;
        case Act.Skin:if(arg>=0&&arg<4)s.skin=arg;break;
        case Act.Return:
            if(a.combat>now){a.Say("Đang giao tranh • chờ 5 giây");break;}
            Warp(a,0,Lore.Spawn);a.ready[(int)op]=now+300;break;
        case Act.Explore:
            int place=Earth.Nearby(a.at);
            if(a.zone!=0||place<0){a.Say("Cần tới gần di tích");break;}
            if(a.gather[place]>now){a.Say("Hồi phục sau "+((a.gather[place]-now+19)/20)+" giây");break;}
            a.gather[place]=now+1800;
            if(place==0)s.herbs+=4;else if(place==1)s.coins+=9;else if(place==2)s.pills++;else s.cores++;
            bool fresh=(s.discoveries&(1<<place))==0;
            if(fresh){s.discoveries|=1<<place;s.xp+=35;}
            a.Pose(8,a.at,now+18);
            a.Say(new[]{"+4 linh thảo","+9 linh thạch","+1 Hồi Xuân Đan","+1 yêu đan"}[place]+(fresh?"   •   Khám phá +35 tu vi":""));
            checkpoint?.Invoke(a);break;
        case Act.Portal:
            if(a.zone!=0){if(Lore.Near(a.at,Lore.Exit))Warp(a,0,Lore.Spawn);break;}
            int z=Lore.Near(a.at,Lore.North)?1:Lore.Near(a.at,Lore.South)?2:0;
            if(z==0||s.learned+1<z){a.Say("Cần hoàn thành Băng Nguyệt Cốc trước");break;}
            Warp(a,z,Lore.Exit);a.Say("Tiến về phía bắc • né vùng đỏ");break;
        }
        a.Save();
    }
    bool AtInn(Actor a){
        if(a.zone==0&&Lore.Near(a.at,Lore.Inn))return true;
        a.Say("Đến gần chủ quán Mộc Lan");return false;
    }
    void Talk(Actor a){
        var s=a.s;
        if(s.reviveQuest==1){s.reviveQuest=2;s.hunt=0;a.Say("Hồi hồn • hạ 2 yêu thú rồi về quán");}
        else if(s.reviveQuest==2){
            if(s.hunt<2){a.Say("Còn "+(2-s.hunt)+" yêu thú");return;}
            s.xp+=s.fallen;a.Say("Khôi phục +"+s.fallen+" tu vi");s.fallen=s.reviveQuest=s.hunt=0;
        }else if(s.quest==0&&s.learned<2){
            s.quest=s.learned+1;s.won=0;a.Say("Đã nhận • hạ "+Lore.Monsters[s.quest+2]);
        }else if(s.quest!=0&&s.won==s.quest){
            s.learned=s.quest;s.quest=s.won=0;
            if(s.learned==2&&s.path>=2){s.sigils=1;a.Say("Cổ ấn thức tỉnh • tăng 30% sát thương võ kỹ");}
            else a.Say("Lĩnh ngộ "+(s.learned==1?Lore.Art[s.path]:Lore.Ultimate[s.path]));
        }else a.Say(s.quest>0?"Đến "+Lore.Regions[s.quest]+" để hạ thủ lĩnh":"Đã hoàn tất hai bí cảnh");
    }

    bool Enemy(Actor a,Actor b)=>a!=b&&b.Alive&&a.zone==b.zone&&!a.Safe&&!b.Safe&&
        (b.kind!=0||string.IsNullOrEmpty(a.s.sect)||a.s.sect!=b.s.sect);
    void Attack(Actor a,Act op,V dir){
        bool basic=op==Act.Strike,ult=op==Act.Ultimate;
        var s=a.s;
        if(a.guard>now||a.immune>now)return;
        if(a.Safe){a.Say("Khu an toàn • ra ngoài vòng ngọc để đấu");return;}
        if(!basic&&(s.learned<1||(ult&&(s.learned<2||s.path>=2)))){a.Say("Nhận nhiệm vụ phó bản từ chủ quán");return;}
        int cost=basic?0:ult?40:20;
        if(s.energy<cost){a.Say("Thiếu "+Lore.Energy[s.path]);return;}
        bool directed=dir.sqrMagnitude>.5f;
        float range=Aim.Reach(op,s.path);
        Actor aim=null;
        if(!directed)foreach(var b in actors)if(Enemy(a,b)){
            float d=V.Distance(a.at,b.at);
            if(d<=range){range=d;aim=b;}
        }
        a.ready[(int)op]=now+(basic?10:ult?160:66);
        s.energy-=cost;a.Pose(basic?1:ult?5:4,directed?a.at+dir*range:aim!=null?aim.at:a.at+V.right*a.face*1.4f,now+(basic?7:15));
        if(!directed&&aim==null)return;
        int dmg=Mathf.RoundToInt(s.Power*(basic?(s.path>=2?1.22f:1):ult?4.2f:s.path==2?3.5f:s.path==3?2.2f:s.path==4?2.7f:s.path==1?3.1f:2.6f)*(s.sigils>0?1.3f:1));
        foreach(var b in actors)if(Enemy(a,b)&&(directed?Aim.Hit(b.at-a.at,dir,range,Aim.Width(op),Aim.Fan(op,s.path)):(b==aim||(!basic&&Lore.Near(b.at,a.target,ult||s.path==3?3:1.5f))))){
            Hurt(a,b,dmg);
            if(s.path==4&&!basic)a.hp=Math.Min(a.max,a.hp+dmg/5);
        }
    }
    void Hurt(Actor source,Actor b,int amount){
        if(b.immune>now)return;
        source.combat=b.combat=now+100;b.meditating=false;
        if(b.guard>now)amount=Math.Max(1,amount/5);
        b.hp-=amount;b.hurt=now+5;b.dirty=true;
        if(b.kind!=0)b.contributors.Add(source.id);
        if(b.hp>0)return;
        if(b.kind!=0){
            b.respawn=now+(b.Boss?400:135);b.hit=0;
            Loot(source,b);
            if(b.Boss)foreach(var p in actors)
                if(p!=source&&p.zone==b.zone&&p.kind==0&&b.contributors.Contains(p.id)&&Lore.Near(b.at,p.at,8))Loot(p,b);
            return;
        }
        Soul s=b.s;
        int loss=Balance.Lost(s.xp);s.fallen+=loss;s.xp-=loss;s.reviveQuest=1;s.hunt=0;
        if(source.kind==0){
            var t=source.s;t.kills++;int gold=Math.Min(25,s.coins/3),cores=Math.Min(1,s.cores);
            s.coins-=gold;t.coins+=gold;s.cores-=cores;t.cores+=cores;t.spirit+=loss;
            source.Say("Đoạt "+gold+" linh thạch • "+cores+" yêu đan • "+loss+" hồn lực");
            source.Save();checkpoint?.Invoke(source);
        }
        b.hp=b.max;b.combat=0;Warp(b,0,Lore.Spawn);b.Say("Trọng thương • gặp Mộc Lan để phục hồi "+s.fallen+" tu vi");
        checkpoint?.Invoke(b);
    }
    void Loot(Actor a,Actor b){
        var s=a.s;
        if(s.reviveQuest==2)s.hunt=Math.Min(2,s.hunt+1);
        s.coins+=b.Boss?24:4;s.herbs++;s.cores+=b.Boss?3:1;
        s.xp+=b.Boss?35:10+b.zone*5;
        int tier=b.Boss?1+b.zone:1;
        string gear="";
        if(s.armor<tier){s.armor=tier;gear=" • Giáp "+Lore.Grade(tier);}
        else if(s.blade<tier){s.blade=tier;gear=" • Kiếm "+Lore.Grade(tier);}
        if(b.Boss){
            int bonus=Math.Max(1,b.zone)*100;s.spirit+=bonus;
            if(b.zone>0&&s.quest==b.zone)s.won=b.zone;
            a.Say("Hạ thủ lĩnh • +"+bonus+" hồn lực"+gear);
        }else a.Say("+1 yêu đan • +4 linh thạch"+gear);
        a.Save();checkpoint?.Invoke(a);
    }
}
