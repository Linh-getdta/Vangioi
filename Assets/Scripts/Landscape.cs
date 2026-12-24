using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VanGioi;
using V=UnityEngine.Vector2;
using static VanGioi.Ink;

// Vẽ nhân vật, hiệu ứng và camera theo snapshot nhận từ máy chủ.
public sealed partial class WorldGame {
    // Puppet là UI của một actor; Spark là một hạt hiệu ứng tái sử dụng.
    sealed class Puppet {
        public RectTransform root;
        public Image art,fill,shield,aura,cast,mark,shade,warning,outer,emblem,weapon;
        public Text name;
        public Image[] mantle;
        public V pos;
        public int seq=-1,hp,seen;
        public float start;
    }
    class Spark {
        public RectTransform node;
        public Image shape;
        public Text label;
        public V at,drift;
        public float begin,duration,angle,spin,scale;
        public Color hue;
    }
    readonly List<Spark> dust=new List<Spark>();
    readonly Dictionary<int,Puppet> figures=new Dictionary<int,Puppet>();
    readonly List<int> discard=new List<int>();
    RectTransform terrain,objects,markers,actors;
    V view;
    int drawn=-1;
    float shake;
    Image npc;
    readonly List<Image> runes=new List<Image>();
    static V Plane(V v)=>new V(v.x*116,v.y*91);
    void BeginMap(){
        CancelSight();ResetScreen();playing=true;lastZone=-1;drawn=-1;figures.Clear();dust.Clear();runes.Clear();nav=false;
        world=Layer(screen,"Sơn hà");terrain=Layer(world,"Địa đồ");markers=Layer(world,"Địa danh");
        actors=Layer(world,"Nhân vật");fx=Layer(world,"Hiệu ứng");hud=Layer(screen,"Giao diện");
        CreateHud();view=Plane(me.Pos);
    }
    void Marker(V v,string label,int icon,Color c,bool inn=false){
        var pt=Plane(v);var loc=Place(markers,label,pt.x,pt.y,10,10);
        Pic(loc,soft,0,25,256,220,c);
        Pic(loc,ring,0,0,148,76,c);Pic(loc,ring,0,0,130,67,Alpha(Ivory,.6f));
        if(inn){
            Pic(loc,ring,0,0,789,619,Alpha(Jade,.49f));
            npc=Pic(loc,cast[4],0,66,162,162,Color.white);
            Pic(loc,bar,0,160,31,31,Gold,45);Txt(loc,"!",0,161,54,28,Deep,true);
        }else{
            runes.Add(Pic(loc,ring,0,68,115,115,c));Pic(loc,item[icon],0,64,91,91,Color.white);
        }
        int y=inn?204:-65;
        Pic(loc,plate,0,y,257,40,Alpha(Deep,.93f));
        Txt(loc,label,0,y,295,21,c,true);
    }
    void Zone(int id){
        lastZone=id;view=Plane(frames[0].Pos);nav=false;
        foreach(var p in figures.Values)Clear(p.root);
        figures.Clear();Clear(terrain);Clear(markers);
        terrain=Layer(world,"Bản đồ");terrain.SetAsFirstSibling();
        markers=Layer(world,"Địa danh");markers.SetSiblingIndex(1);runes.Clear();npc=null;
        float w=id==0?9976:3430,h=id==0?5096:2540;
        world.localScale=Vector3.one*(id==0?.78f:1);
        Pic(terrain,id==0?Cover("earth"):map[id],0,0,w,h,Color.white);
        Pic(terrain,bar,0,0,w,h,Alpha(Deep,.12f));
        if(id==0){
            Marker(Lore.Inn,"Quán trọ  •  Mộc Lan",0,Gold,true);
            Marker(Lore.North,"Băng Nguyệt Cốc",10,Jade);
            Marker(Lore.South,"Điện U Minh",10,Red);
            Marker(Lore.Star,"Tinh Nhãn",11,Violet);
            for(int i=0;i<4;i++){
                Marker(Earth.Stops[i],Earth.Names[i],Earth.Icons[i],Trails[i]);
                for(int j=0;j<15;j++){
                    var v=Plane(Earth.Stops[i])+new V(Mathf.Cos(j*1.7f)*615,Mathf.Sin(j*2.33f)*368);
                    runes.Add(Pic(markers,star,v.x,v.y,32,32,Alpha(Trails[i],.66f)));
                }
            }
        }else Marker(Lore.Exit,"Trở về Vân Lai",5,Gold);
    }
    Puppet Make(Frame f){
        bool boss=f.kind>=4;
        var r=Layer(actors,"Đạo hữu "+f.id);
        var p=new Puppet{root=r,pos=Plane(f.Pos),hp=f.hp};int size=boss?259:f.kind>0?131:164;
        p.warning=Pic(r,disk,0,0,1,1,Alpha(Red,.36f));
        p.outer=Pic(r,ring,0,0,1,1,Red);
        p.shade=Pic(r,disk,0,-5,size*.64f,size*.166f,Alpha(Color.black,.49f));
        p.mark=Pic(r,ring,0,-3,122,54,Jade);
        p.aura=Pic(r,soft,0,55,size*1.75f,size*1.9f,Gold);
        if(f.kind==0)p.mantle=Adorn(r,0,65,1);
        p.art=Pic(r,null,0,size*.39f,size,size,Color.white);
        p.shield=Pic(r,ring,0,size*.36f,size*1.16f,size*1.16f,Jade);
        p.cast=Pic(r,star,0,40,92,92,Gold);
        p.emblem=Pic(r,item[6],-58,27,39,39,Color.white);
        p.weapon=Pic(r,item[4],58,27,39,39,Color.white);
        int y=(int)(size*.89f),w=boss?229:105;
        Pic(r,bar,0,y,w+5,13,Deep);
        p.fill=Pic(r,bar,0,y,w,7,Red);p.fill.rectTransform.pivot=new V(0,.5f);p.fill.rectTransform.anchoredPosition=new V(-w/2f,y);
        p.name=Shadow(Txt(r,"",0,y+25,540,boss?26:21,Ivory,true));figures[f.id]=p;return p;
    }
    void Animate(Puppet p,Frame f,bool self){
        bool boss=f.kind>=4,monster=f.kind!=0,walking=(f.flags&2)!=0,injured=(f.flags&4)!=0,med=(f.flags&8)!=0;
        var c=monster?boss?Red:Dye("FFBA79"):Trails[f.path];
        if(p.seq!=f.seq){
            p.seq=f.seq;p.start=T;
            if(f.pose>0&&f.pose!=7)Burst(f,c,self);
        }
        if(p.hp>f.hp){
            Emit(null,Plane(f.Pos)+V.up*130,new V(22,105),Red,1,.7f,0,0,"−"+(p.hp-f.hp));
            if(self){shake=.16f;music.Play("hurt");}
        }
        p.hp=f.hp;p.seen=tick;
        V goal=Plane(f.Pos);if((goal-p.pos).sqrMagnitude>260000)p.pos=goal;
        p.pos=V.Lerp(p.pos,goal,1-Mathf.Exp(-Time.deltaTime*(f.pose==2?29:18)));
        p.root.anchoredPosition=p.pos;
        bool attack=f.pose==1||f.pose==4||f.pose==5;
        float t=T-p.start,face=(f.flags&1)>0?-1:1;
        int cycle=(int)(T*7)%2;
        int pose=injured?5:f.pose==7||f.pose==3?3:f.pose==2?4:attack?t<.11f?3:4:walking?1+cycle:0;
        p.art.sprite=monster?(pose==0?unit[f.kind]:Motion(f.kind,pose-1)):heroes[f.hero*6+pose];
        p.art.color=injured?Dye("FF9384"):monster?Color.white:Cloth(f.skin);
        float breath=Mathf.Sin(T*3.5f+f.id),hop=walking?Mathf.Abs(Mathf.Sin(T*14))*11:med?17:breath*3;
        float leap=attack?Mathf.Sin(Mathf.Clamp01(t*3)*Mathf.PI):0;
        var r=p.art.rectTransform;
        r.anchoredPosition=new V(face*leap*26,r.sizeDelta.y*.39f+hop+leap*18);
        r.localScale=new Vector3(face*(f.kind==5?-1:1),1+breath*.018f,1);
        r.localEulerAngles=Vector3.forward*(injured?face*13:walking?-face*4:0);
        p.mark.enabled=self;p.shield.enabled=f.pose==3||med;
        p.shield.color=f.pose==3?Jade:Alpha(c,.73f);
        p.cast.enabled=med||f.pose==3;
        p.cast.rectTransform.anchoredPosition=med?new V(Mathf.Cos(T*4)*84,68+Mathf.Sin(T*4)*68):new V(face*57,56);
        p.cast.color=med?c:Jade;
        if(med&&(int)(T*24)!=(int)((T-Time.deltaTime)*24)){
            V off=UnityEngine.Random.insideUnitCircle*126;
            Emit(star,p.pos+off+V.up*75,-off,c,27,.75f);
        }
        p.emblem.enabled=(f.gear%4)>0;p.weapon.enabled=(f.gear/4)>0;
        if(!monster)Raiment(p.mantle,f.skin,1);
        p.aura.color=Alpha(c,(med||f.pose==3||f.pose==7?.92f:boss?.76f:self?.35f:0)+.07f*breath);
        p.fill.color=self?Jade:Red;p.fill.rectTransform.sizeDelta=new V((boss?229:105)*f.hp/(float)f.max,7);
        p.name.color=self?Ivory:monster?boss?Gold:Ivory:Dye("FFE3AC");
        p.name.text=monster?Lore.Monsters[f.kind-1]:self?(me.sect!=""?"["+me.sect+"] ":"")+me.name:names.TryGetValue(f.id,out var alias)?alias:"Đạo hữu";
        p.warning.enabled=p.outer.enabled=f.wind>0;
        if(f.wind>0){
            p.warning.rectTransform.anchoredPosition=p.outer.rectTransform.anchoredPosition=Plane(f.End)-p.pos;
            p.warning.rectTransform.sizeDelta=p.outer.rectTransform.sizeDelta=Plane(V.one)*(boss?4.2f:2.24f);
            p.warning.color=Alpha(Red,.29f+(.5f+.5f*Mathf.Cos(T*22))*.26f);
        }
    }
    void Emit(Sprite sp,V pos,V drift,Color c,float size,float seconds,float angle=0,float spin=0,string label=null){
        Spark q=null;
        foreach(var e in dust)if(!e.node.gameObject.activeSelf&&(e.label!=null)==(label!=null)){q=e;break;}
        if(q==null){
            if(dust.Count>=200)return;
            q=new Spark();dust.Add(q);
            if(label==null){q.shape=Pic(fx,sp,0,0,size,size,c);q.node=q.shape.rectTransform;}
            else {q.label=Shadow(Txt(fx,label,0,0,230,36,c,true));q.node=q.label.rectTransform;}
        }
        if(q.shape){q.shape.sprite=sp;q.node.sizeDelta=sp==bar?new V(size,size*.068f):V.one*size;}
        else q.label.text=label;
        q.node.gameObject.SetActive(true);q.at=pos;q.drift=drift;q.begin=T;q.duration=seconds;q.angle=angle;q.spin=spin;q.hue=c;
    }
    void Burst(Frame f,Color c,bool self){
        V a=Plane(f.Pos)+V.up*60,b=Plane(f.End)+V.up*60,d=b-a;
        float angle=Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;
        bool spell=f.pose==4||f.pose==5,boom=f.pose==8;
        if(self)music.Play(f.pose==1?"cut":f.pose==2?"dash":f.pose==3?"block":f.pose==6?"heal":f.pose==8?"level":"storm");
        if(f.kind>=4){shake=.16f;music.Play("storm");}
        if(f.pose==2){for(int i=1;i<=4;i++)Emit(soft,a-d*i*.23f,V.up*25,c,195,.36f);return;}
        if(f.pose==3||f.pose==6||boom)b=a;
        if(spell)Emit(soft,a,d,c,225,.24f);
        if(f.pose==1||spell){
            Emit(bar,(a+b)*.5f,V.zero,Ivory,Mathf.Max(d.magnitude,183),.18f,angle-12,26);
            Emit(bar,(a+b)*.5f,V.up*16,c,Mathf.Max(d.magnitude,178),.28f,angle+19,-47);
        }
        Emit(soft,b,V.zero,c,spell||boom?513:288,.42f);
        Emit(ring,b,V.zero,c,spell||boom||f.kind>=4?430:162,.44f);
        if(spell||boom){
            for(int i=0;i<7;i++){
                var v=(V)(Quaternion.Euler(0,0,i*360/7f)*Vector3.right);
                Emit(f.path==1?item[4]:f.path==3?item[11]:star,b+v*181,-v*181,c,94,.45f,i*360/7f+130,60);
            }
        }
        for(int i=0;i<(spell?18:7);i++){
            var v=UnityEngine.Random.insideUnitCircle*(spell?276:150);
            Emit(star,b,v,i%3==0?Ivory:c,UnityEngine.Random.Range(23,65),UnityEngine.Random.Range(.24f,.69f),0,130);
        }
    }
    void Draw(){
        // Cập nhật actor, hiệu ứng, giới hạn camera và độ rung màn hình.
        if(lastZone!=frames[0].zone)Zone(frames[0].zone);
        foreach(var f in frames){
            if(!figures.TryGetValue(f.id,out Puppet p))p=Make(f);
            Animate(p,f,f.id==frames[0].id);
        }
        if(drawn!=tick){
            drawn=tick;discard.Clear();
            // Keep the local fighter readable even inside a large boss hitbox.
            figures[frames[0].id].root.SetAsLastSibling();
            foreach(var kv in figures)if(kv.Value.seen!=tick){Clear(kv.Value.root);discard.Add(kv.Key);}
            foreach(int key in discard)figures.Remove(key);
        }
        foreach(var q in dust)if(q.node.gameObject.activeSelf){
            float u=(T-q.begin)/q.duration;
            if(u>=1){q.node.gameObject.SetActive(false);continue;}
            float v=u*(2-u);q.node.anchoredPosition=q.at+q.drift*v;q.node.localEulerAngles=Vector3.forward*(q.angle+u*q.spin);
            q.node.localScale=Vector3.one*(q.label?1+.18f*Mathf.Sin(u*Mathf.PI):q.shape.sprite==ring?.33f+v:.97f-u*.48f);
            if(q.shape)q.shape.color=Alpha(q.hue,1-u*u);else q.label.color=Alpha(q.hue,1-u*u);
        }
        if(npc){npc.rectTransform.anchoredPosition=new V(0,67+Mathf.Sin(T*3)*4);npc.rectTransform.localEulerAngles=Vector3.forward*Mathf.Sin(T*2)*3;}
        foreach(var rune in runes){rune.rectTransform.localScale=Vector3.one*(1+.055f*Mathf.Sin(T*4));}
        view=V.Lerp(view,figures[frames[0].id].pos,1-Mathf.Exp(-Time.deltaTime*12));
        float scale=world.localScale.x;
        var limit=new V(Mathf.Max(0,(lastZone==0?4985:1712)-canvas.rect.width/(2*scale)),Mathf.Max(0,(lastZone==0?2545:1267)-canvas.rect.height/(2*scale)));
        var cam=new V(Mathf.Clamp(view.x,-limit.x,limit.x),Mathf.Clamp(view.y+52,-limit.y,limit.y));
        shake=Mathf.Max(0,shake-Time.deltaTime);world.anchoredPosition=-cam*scale+UnityEngine.Random.insideUnitCircle*(shake*44);
    }
}
