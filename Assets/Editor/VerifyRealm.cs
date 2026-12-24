using System;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector2;
// Kiểm thử quy tắc máy chủ bằng một realm giả lập, không cần mở game.
public static class VerifyRealm {
    static void Check(bool x,string s){if(!x)throw new Exception("Failed • "+s);}
    static Ticket T(int path=0)=>new Ticket{name="Thử",key=Guid.NewGuid().ToString("N"),path=path};
    public static string Test(){
        // Bao phủ giới hạn client, portal, combat, loot, quest và va chạm hướng.
        Realm r=new Realm();
        for(ulong i=1;i<=50;i++)Check(r.Join(i,T())!=null,"admit "+i);
        Check(r.Join(51,T())==null,"51");
        for(ulong i=1;i<=50;i++)r.Leave(i);
        Check(r.clients.Count==0,"leave");
        Actor a=r.Join(1,T()),b=r.Join(2,T(3));
        a.at=new V(-9,0);r.Order(a,Act.Talk);Check(a.s.quest==0,"remote quest");
        r.now+=5;a.at=Lore.Spawn;r.Order(a,Act.Talk);Check(a.s.quest==1,"quest");
        r.Order(b,Act.Meditate);Check(!b.meditating,"planet area");
        b.at=Lore.Star;r.now+=5;r.Order(b,Act.Meditate);r.now=19;r.Step();Check(b.s.xp==5,"planet");
        a.at=Lore.North;r.Order(a,Act.Portal);Check(a.zone==1,"portal");
        Actor boss=r.actors.Find(c=>c.kind==4&&c.zone==1);
        a.at=boss.at;a.s.xp=100;
        for(int i=0;i<3;i++){
            boss.hit=r.now+1;boss.target=a.at;r.Step();
            Check(i==2?a.zone==0:a.hp==200-67*(i+1),"3 hits");
        }
        Check(a.s.fallen==15&&a.s.xp==85,"loss");
        r.Order(a,Act.Talk);Check(a.s.reviveQuest==2,"recovery");
        a.at=new V(-9,0);
        foreach(var m in r.actors.Where(k=>k.kind==1).Take(2)){
            m.at=a.at;m.hp=1;r.now+=15;r.Order(a,Act.Strike);
        }
        a.at=Lore.Inn;r.now+=5;r.Order(a,Act.Talk);r.now+=5;r.Order(a,Act.Talk);
        Check(a.s.xp==120&&a.s.fallen==0&&a.s.armor==1&&a.s.blade==1,"restore once + loot");
        r.now+=110;r.Order(a,Act.Armor);Check(a.max==220,"wear");
        r.Order(a,Act.Advance);Check(a.s.lv==2&&a.s.cores==1&&a.s.energy==50,"break");
        a.zone=1;a.at=boss.at;boss.hp=1;r.Order(a,Act.Strike);Check(a.s.learned==0&&a.s.won==1,"quest gate");
        a.zone=0;a.at=Lore.Inn;r.Order(a,Act.Talk);Check(a.s.learned==1,"skill");
        r.Order(a,Act.Absorb);Check(a.s.spirit==0&&a.s.xp==175,"absorb");
        a.at=b.at=new V(-9,0);b.s.xp=100;b.hp=1;b.s.coins=30;b.s.cores=2;
        r.now+=12;r.Order(b,Act.Roll);b.at=a.at;r.Order(a,Act.Strike);Check(b.hp==1,"roll");
        r.now+=12;r.Order(a,Act.Strike);Check(a.s.spirit==15&&b.s.coins==20&&b.s.cores==1,"pvp");
        r.now+=110;a.at=Lore.Inn;a.s.coins=30;r.Order(a,Act.Sect,0,"Thiên Sơn");r.Order(b,Act.Sect,0,"Thiên Sơn");
        Check(a.s.sect==b.s.sect&&a.s.sect!="","sect");
        Check(Aim.Hit(new V(4,.9f),V.right,5,2,false)&&!Aim.Hit(new V(4,1.1f),V.right,5,2,false),"line");
        Check(Aim.Hit(new V(3,1.7f),V.right,5,2,true)&&!Aim.Hit(new V(3,2.5f),V.right,5,2,true),"fan");
        Check(!Aim.Hit(new V(-1,0),V.right,5,2,true)&&Aim.Decode(Aim.Pack(V.down)).y<-.99f,"direction");
        var game=new Realm();var hero=game.Join(81,T());hero.at=Earth.Stops[0];game.Order(hero,Act.Explore);game.now=10;game.Order(hero,Act.Explore);
        Check(hero.s.herbs==4&&hero.s.discoveries==1&&hero.s.xp==35,"exploration");
        var enemy=game.Join(82,T(1));hero.at=new V(34,-21);enemy.at=hero.at+V.right*2;hero.s.learned=1;
        int life=enemy.hp;game.Order(hero,Act.Skill,Aim.Pack(V.left));Check(enemy.hp==life,"miss");
        game.now+=80;game.Order(hero,Act.Skill,Aim.Pack(V.right));Check(enemy.hp<life,"hit");
        game.Order(hero,Act.Roll,Aim.Pack(V.up));Check(hero.at.y>-19,"roll aim");
        return "OK • line, fan, exploration, roll, 50/51, distance, planet, portal, 3 boss hits, recovery once, loot, gear, ascension, quest gate, skill, absorb, roll, PvP, sect";
    }
}
