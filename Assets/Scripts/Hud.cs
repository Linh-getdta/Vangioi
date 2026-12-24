using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using VanGioi;
using V=UnityEngine.Vector2;
using static VanGioi.Ink;

// Bắt sự kiện giữ nút tấn công để lặp thao tác.
public sealed class RepeatAttack:MonoBehaviour,IPointerDownHandler,IPointerUpHandler {
    public bool pressed;
    public void OnPointerDown(PointerEventData d){pressed=true;}
    public void OnPointerUp(PointerEventData d){pressed=false;}
    void OnDisable(){pressed=false;}
}
public sealed partial class WorldGame {
    // Tạo HUD, xử lý input và điều khiển các bảng giao diện trong gameplay.
    bool nav;
    V destination;
    TouchStick pad; RepeatAttack hold;
    Text ident,rank,lifeText,mpText,area,task,guide,action,skills;
    Image lifeBar,mpBar,portrait;
    readonly List<Image> dots=new List<Image>();
    readonly List<Text> ability=new List<Text>();
    readonly float[] ready=new float[6],seconds={.5f,1.8f,2.7f,3.3f,8,7};
    readonly string[] actions={"Đánh","Né","Đỡ","Chiêu I","Chiêu II","Đan","Tương tác","Túi đồ","Tu luyện","Nhiệm vụ"};
    readonly Key[] keys={Key.J,Key.Space,Key.K,Key.U,Key.I,Key.H,Key.F,Key.B,Key.C,Key.Q};
    int rebinding=-1;
    float send;
    string KeyName(int i)=>keys[i]==Key.Space?"Space":keys[i].ToString();
    void ReadKeys(){for(int i=0;i<keys.Length;i++)keys[i]=(Key)PlayerPrefs.GetInt("bind"+i,(int)keys[i]);}
    Image Meter(Transform p,float y,Color c){
        Pic(p,bar,52,y,288,23,Deep);
        Image q=Pic(p,bar,-90,y,284,19,c);q.rectTransform.pivot=new V(0,.5f);return q;
    }
    void SkillButton(int i,float x,float y,float d,int icon,Color color){
        var r=Place(hud,actions[i],W-x,y,d,d);
        Pic(r,disk,0,-4,d+7,d+7,Alpha(Deep,.71f));
        var bg=Pic(r,disk,0,0,d,d,Alpha(Deep,.88f));
        Pic(r,ring,0,0,d,d,color);Pic(r,ring,0,0,d-10,d-10,Alpha(color,.43f));
        Pic(r,soft,0,5,d,d,Alpha(color,.6f));Pic(r,item[icon],0,10,d*.64f,d*.64f,Color.white);
        ability.Add(Shadow(Txt(r,actions[i],0,-d*.25f,d+19,i==0?23:18,Ivory,true)));
        int index=i;
        if(i==1||i==3||i==4){
            bg.raycastTarget=true;var aim=bg.gameObject.AddComponent<AimPad>();aim.owner=this;aim.action=i;
        }else Press(bg,()=>Use(index));
        if(i==0)hold=bg.gameObject.AddComponent<RepeatAttack>();
    }
    void CreateHud(){
        dots.Clear();ability.Clear();Array.Clear(ready,0,ready.Length);
        var info=Box(hud,-W+233,370,425,129,Alpha(Deep,.9f));
        Pic(info,disk,-148,0,113,113,Blue);Pic(info,ring,-148,0,113,113,Gold);
        portrait=Pic(info,heroes[me.hero*6],-148,0,102,102,Cloth(me.skin));
        ident=Txt(info,"",52,41,281,22,Gold,true,TextAnchor.MiddleLeft);
        lifeBar=Meter(info,9,Dye("BE4635"));mpBar=Meter(info,-18,Dye("237B9D"));
        lifeText=Shadow(Txt(info,"",52,9,278,17,Ivory,true));mpText=Shadow(Txt(info,"",52,-18,278,17,Ivory,true));
        rank=Txt(info,"",53,-45,289,16,Jade,true);
        var region=Pic(hud,plate,0,395,486,66,Alpha(Deep,.84f));area=Txt(region.transform,"",0,0,490,22,Gold,true);
        Btn(hud,"Túi đồ",W-508,391,146,62,()=>Show(1),false,21);
        Btn(hud,"Tu luyện",W-350,391,158,62,()=>Show(2),true,21);
        Btn(hud,"Cài đặt",W-106,212,154,51,()=>Show(5),false,19);
        var mini=Pic(hud,disk,W-111,342,183,183,Alpha(Deep,.81f));
        Pic(mini.transform,ring,0,0,184,184,Gold);Press(mini,()=>{if(me.zone==0)Atlas();else Show(3);});
        Pic(mini.transform,bar,0,0,1,166,Alpha(Mist,.3f));Pic(mini.transform,bar,0,0,166,1,Alpha(Mist,.3f));
        for(int i=0;i<32;i++)dots.Add(Pic(mini.transform,disk,0,0,10,10,Jade));
        var log=Pic(hud,bar,-W+205,229,368,116,Alpha(Deep,.87f));Press(log,()=>Show(3));
        Pic(log.transform,bar,-182,0,5,116,Gold);
        task=Txt(log.transform,"",5,28,333,23,Gold,true,TextAnchor.MiddleLeft);
        guide=Txt(log.transform,"",5,-21,335,19,Ivory,false,TextAnchor.MiddleLeft);
        var stick=Pic(hud,disk,-W+188,-259,215,215,Alpha(Deep,.55f));
        stick.raycastTarget=true;Pic(stick.transform,ring,0,0,215,215,Alpha(Gold,.7f));
        for(int i=0;i<4;i++)Pic(stick.transform,bar,94*Mathf.Cos(i*Mathf.PI*.5f),94*Mathf.Sin(i*Mathf.PI*.5f),11,11,Gold,45);
        pad=stick.gameObject.AddComponent<TouchStick>();pad.knob=Pic(stick.transform,disk,0,0,89,89,Blue).rectTransform;
        Pic(pad.knob,ring,0,0,89,89,Gold);Pic(pad.knob,star,0,0,52,52,Jade);
        SkillButton(0,138,-286,167,8,Gold);
        SkillButton(1,319,-357,116,9,Jade);
        SkillButton(2,303,-210,111,5,Dye("99DCFF"));
        SkillButton(3,206,-88,114,10,Violet);
        SkillButton(4,77,-85,109,11,Gold);
        SkillButton(5,472,-358,99,1,Red);
        action=Btn(hud,"",0,-368,342,69,Interact,true,23).GetComponentInChildren<Text>();
        skills=Shadow(Txt(hud,"",0,-431,740,18,Ivory,true));
        Btn(hud,"Chỉ đường",-W+119,123,192,56,Track,false,20);
    }

    bool InnRange=>me.zone==0&&Lore.Near(frames[0].Pos,Lore.Inn);
    bool GateRange=>me.zone==0?(Lore.Near(frames[0].Pos,Lore.North)||Lore.Near(frames[0].Pos,Lore.South)):Lore.Near(frames[0].Pos,Lore.Exit);
    string Objective=>me.reviveQuest>0?"Hồi hồn • "+me.hunt+"/2":me.quest>0?"Hạ "+Lore.Monsters[me.quest+2]:me.learned==2?"Thám hiểm tự do":"Thư của người cha";
    string Hint=>me.reviveQuest==2&&me.hunt<2?"Săn yêu thú ngoài trấn":me.reviveQuest>0||me.quest==0||me.won!=0?"Tìm Mộc Lan tại quán trọ":me.zone==me.quest?"Tiến về phía bắc • né vòng đỏ":"Đến "+Lore.Regions[me.quest];
    void WalkTo(V dest){Close();destination=dest;nav=true;}
    void Track(){
        if(me.reviveQuest==2&&me.hunt<2){
            float score=float.MaxValue;V pos=default;
            foreach(var f in frames)if(f.kind>0&&f.kind<4&&(f.Pos-frames[0].Pos).sqrMagnitude<score){
                pos=f.Pos;score=(pos-frames[0].Pos).sqrMagnitude;
            }
            if(score<float.MaxValue){WalkTo(pos);return;}
        }
        bool home=me.reviveQuest>0||me.quest==0||me.won!=0;
        if(me.zone!=0&&(home||me.zone!=me.quest)){Close();Cmd(Act.Return);return;}
        WalkTo(home?Lore.Inn:me.zone!=0?Lore.Chief:me.quest==1?Lore.North:Lore.South);
    }
    int Landmark=>me.zone==0?Earth.Nearby(frames[0].Pos):-1;
    void Interact(){
        if(panel!=0){Close();return;}
        if(Landmark>=0)Cmd(Act.Explore);else if(InnRange)Show(4);else if(GateRange)Cmd(Act.Portal);else Show(3);
    }
    void Use(int i,int aim=0){
        if(panel!=0||frames==null||T<ready[i])return;
        if(i==4&&me.sigils>0){Say("Cổ ấn đang tăng 30% sức đánh");return;}
        if(i==3&&me.learned<1||i==4&&(me.learned<2||me.path>=2)){Show(3);return;}
        if(i==5&&(me.pills==0||frames[0].hp==frames[0].max)){Say(me.pills==0?"Luyện đan trong túi đồ":"Sinh lực đã đầy");return;}
        if((i==0||i==3||i==4)&&Lore.Sanctuary(frames[0].Pos,me.zone)){Say("Ra ngoài vòng ngọc để chiến đấu");return;}
        if(i>=3&&i<=4&&me.energy<(i==3?20:40)){Say("Chưa đủ "+Lore.Energy[me.path]);return;}
        nav=false;Cmd((Act)i,aim);ready[i]=T+seconds[i]+.055f;
    }
    void Gameplay(){
        // Cập nhật input, gửi di chuyển và đồng bộ các chỉ số hiển thị.
        Draw();Sight();var f=frames[0];var k=Keyboard.current;
        if(panel>0){
            if(rebinding>=0&&k!=null){
                foreach(var control in k.allKeys)if(control.wasPressedThisFrame){
                    Key key=control.keyCode;
                    if(key!=Key.Escape&&key!=Key.W&&key!=Key.A&&key!=Key.S&&key!=Key.D){
                        int other=Array.IndexOf(keys,key);
                        if(other>=0){keys[other]=keys[rebinding];PlayerPrefs.SetInt("bind"+other,(int)keys[other]);}
                        keys[rebinding]=key;PlayerPrefs.SetInt("bind"+rebinding,(int)key);PlayerPrefs.Save();
                    }
                    rebinding=-1;Show(5);break;
                }
            }else if(k!=null&&k.escapeKey.wasPressedThisFrame)Close();
        }else if(k!=null){
            if(aimingKey&&aiming>=0&&k[keys[aiming]].wasReleasedThisFrame)ReleaseAim(aiming);
            for(int i=0;i<keys.Length;i++)if(k[keys[i]].wasPressedThisFrame){
                if(i==1||i==3||i==4)StartAim(i,true);else if(i<6)Use(i);else if(i==6)Interact();else Show(i-6);
            }
            if(k.escapeKey.wasPressedThisFrame)Show(5);
        }
        V move=V.zero;
        if(panel==0){
            move=pad.axis;
            if(k!=null){
                move+=new V((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            }
            if(move.sqrMagnitude>.04f)nav=false;
            if(nav){
                V delta=destination-f.Pos;
                float stop=me.zone>0&&destination==Lore.Chief?2.26f:1.12f;
                if(delta.magnitude<stop)nav=false;else move=delta.normalized;
            }
            if(hold.pressed||k!=null&&k[keys[0]].isPressed)Use(0);
        }
        if(T>=send){send=T+.049f;sync.WalkRpc((short)(move.x*1000),(short)(move.y*1000));}
        ident.text=me.name+"  •  "+Lore.Paths[me.path];rank.text=Lore.Rank(me.lv)+"   |   "+(me.lv>=18?"Viên mãn":me.xp+" / "+me.Cost+" tu vi");
        lifeText.text=f.hp+" / "+f.max;mpText.text=Lore.Energy[me.path]+"  "+me.energy+"/100";
        lifeBar.rectTransform.sizeDelta=new V(284f*f.hp/f.max,19);mpBar.rectTransform.sizeDelta=new V(2.84f*me.energy,19);
        portrait.color=Cloth(me.skin);
        bool safe=Lore.Sanctuary(f.Pos,f.zone);
        area.text=Earth.Name(f.zone,f.Pos)+"   •   "+(safe?"An toàn":"PvP")+"   •   "+sync.Population.Value+"/50";
        task.text=Objective;guide.text=Hint;
        action.text=(Landmark>=0?Earth.Resources[Landmark]:InnRange?"Gặp Mộc Lan":GateRange?me.zone>0?"Ra khỏi phó bản":"Vào phó bản":"Bản đồ")+(Application.isMobilePlatform?"":"  ["+KeyName(6)+"]");
        skills.text=(f.flags&8)>0?"Đang hấp thu   •   Di chuyển để dừng":nav?"Đang dẫn đường   •   Di chuyển để hủy":safe?"Quán trọ  •  Khu vực được bảo hộ":"Hạ đối thủ để đoạt yêu đan và hồn lực";
        for(int i=0;i<6;i++){
            string label=i==3&&me.learned==0?"Khóa":i==4&&me.path>=2?me.sigils>0?"Cổ ấn":"Khóa":i==4&&me.learned<2?"Khóa":actions[i];
            if(i==5)label+=" "+me.pills;
            ability[i].text=T<ready[i]?(ready[i]-T).ToString("0.0"):label;
        }
        for(int i=0;i<dots.Count;i++){
            bool pin=i>=24;int j=i-24;
            var d=dots[i];d.enabled=pin?j<(f.zone==0?8:2):i<frames.Length;
            if(!d.enabled)continue;
            V at=pin?(j>=4?Earth.Stops[j-4]:Lore.Pin(f.zone,j)):frames[i].Pos;var size=pin?15:i==0?16:frames[i].kind>=4?15:8;
            d.rectTransform.anchoredPosition=at*(f.zone==0?1.87f:6.1f);d.rectTransform.sizeDelta=V.one*size;
            d.color=pin?(j>=4?Violet:Gold):i==0?Jade:frames[i].kind==0?Ivory:Red;d.sprite=pin?star:disk;
        }
        dots[0].transform.SetAsLastSibling();
    }
    void Close(){Clear(modal);modal=null;panel=0;rebinding=-1;}
    void Show(int n){
        // Mở bảng chức năng; n quyết định loại nội dung được vẽ.
        if(me==null||frames==null)return;
        CancelSight();Clear(modal);panel=n;nav=false;pad.ResetStick();hold.pressed=false;
        var shade=Pic(screen,bar,0,0,4000,2200,Alpha(Deep,.63f));shade.raycastTarget=true;modal=shade.rectTransform;
        var r=Box(modal,0,0,1072,745,Panel);
        string head=new[]{"","Túi càn khôn","Động phủ","Hành trình","Quán trọ Vân Lai","Cài đặt"}[n];
        Txt(r,head,0,300,900,47,Gold,true,TextAnchor.MiddleCenter,true);
        Line(r,0,244,924,Alpha(Gold,.6f));Btn(r,"×",466,306,90,62,Close,false,32);
        if(n==1)Bag(r);else if(n==2)Training(r);else if(n==3)Quest(r);else if(n==4)Inn(r);else Settings(r);
        if(toast)toast.transform.SetAsLastSibling();
    }
    void Bag(RectTransform r){
        var labels=new[]{"Linh thạch","Yêu đan","Linh thảo","Hồi Xuân Đan","Hồn lực"};
        int[] ids={3,0,2,1,10},counts={me.coins,me.cores,me.herbs,me.pills,me.spirit};
        for(int i=0;i<5;i++){
            var b=Box(r,(i-2)*189,133,172,161,Blue);
            Pic(b,item[ids[i]],0,29,79,79,Color.white);
            Txt(b,labels[i],0,-23,170,20,Ivory);Txt(b,counts[i].ToString(),0,-52,182,24,Gold,true);
        }
        for(int i=0;i<2;i++){
            bool robe=i==0;int tier=robe?me.armor:me.blade;bool worn=(robe?me.wear:me.wield)>0;
            var b=Box(r,(i*2-1)*239,-61,459,171,Blue);
            Pic(b,item[robe?6:4],-144,0,137,137,Color.white);
            Txt(b,(robe?"Giáp":"Kiếm")+"  •  "+Lore.Grade(tier),60,44,306,25,Gold,true);
            if(tier>0)Btn(b,worn&&(robe?me.wear:me.wield)==tier?"Tháo ra":"Trang bị",60,-27,207,54,()=>Cmd(robe?Act.Armor:Act.Blade),true,21);
            else Txt(b,"Săn yêu thú để nhận",57,-25,292,21,Ivory);
        }
        Txt(r,"Sinh lực "+me.Life+"    •    Lực đánh "+me.Power+"    •    Hạ đạo hữu "+me.kills,0,-201,980,23,Jade,true);
        Btn(r,"Luyện đan  /  3 thảo",-292,-293,301,61,()=>Cmd(Act.Distill),false,21);
        Btn(r,"Hấp thu hồn lực",32,-293,306,61,()=>Cmd(Act.Absorb),true,21);
        Btn(r,"Đổi màu áo",339,-293,245,61,()=>{skin=(me.skin+1)%4;Cmd(Act.Skin,skin);PlayerPrefs.SetInt(Slot+"skin",skin);PlayerPrefs.Save();},false,21);
    }
    void Training(RectTransform r){
        bool old=me.path>=2;
        Pic(r,soft,-274,0,578,536,Trails[me.path]);Pic(r,ring,-274,16,362,362,Alpha(Gold,.7f));
        Pic(r,heroes[me.hero*6],-274,17,315,315,Cloth(me.skin));
        Txt(r,Lore.Paths[me.path]+"   /   "+Lore.Rank(me.lv),174,174,658,32,Gold,true);
        Txt(r,me.lv==18?"Cảnh giới viên mãn":"Tu vi  "+me.xp+" / "+me.Cost+"     •     Yêu đan  "+me.cores+" / "+me.Need,174,107,689,25,Ivory);
        Txt(r,Lore.Energy[me.path]+"  "+me.energy+" / 50 cần để đột phá",174,57,650,24,Jade);
        Line(r,178,5,513,Alpha(Gold,.49f));
        Txt(r,me.path==0?"THẦN THÔNG":me.path==1?"TIÊN THUẬT":"LUYỆN THỂ   •   THẦN THÔNG",178,-45,600,20,Gold,true);
        Txt(r,(me.learned==0?"Khóa   •   ":"")+Lore.Art[me.path],178,-102,620,26,me.learned>0?Jade:Mist,true);
        Txt(r,(me.learned<2?"Khóa   •   ":"")+(old?"Cổ ấn  •  tăng 30% sức đánh":Lore.Ultimate[me.path]),178,-155,674,23,me.learned>=2?Jade:Mist,true);
        Txt(r,old?"Hấp thu năng lượng hành tinh tại Tinh Nhãn phía tây bắc.":"Đứng yên khi nhập định để liên tục hấp thu linh khí khi online.",0,-218,980,23,Ivory);
        bool travel=old&&(me.zone!=0||!Lore.Near(frames[0].Pos,Lore.Star,2));
        Btn(r,travel?"Tới Tinh Nhãn":(frames[0].flags&8)>0?"Dừng tu":"Nhập định",-212,-301,375,70,()=>{
            Close();if(travel){if(me.zone>0)Cmd(Act.Return);else WalkTo(Lore.Star);}else Cmd(Act.Meditate);
        });
        Btn(r,"Đột phá",212,-301,375,70,()=>Cmd(Act.Advance),true);
    }

    void Quest(RectTransform r){
        Txt(r,Objective,0,181,960,32,Gold,true);
        Txt(r,Hint,0,122,955,28,Jade,true);
        bool outside=me.zone!=0;
        Txt(r,"Vùng đỏ báo đòn sắp tới. Ba đòn trực diện của thủ lĩnh đủ hạ bạn.",0,60,938,22,Ivory);
        Txt(r,"Hãy nhận việc ở quán trọ trước, rồi trở về báo công để học chiêu.",0,18,955,22,Ivory);
        Btn(r,"Theo nhiệm vụ",0,-65,385,68,Track,true);
        if(!outside){
            string[] pins={"Quán trọ","Băng Nguyệt Cốc","Điện U Minh","Tinh Nhãn"};
            for(int j=0;j<4;j++){int i=j;Btn(r,pins[i],(i-1.5f)*235,-179,227,57,()=>WalkTo(Lore.Pin(0,i)),false,19);}
        }else{
            Btn(r,"Tới thủ lĩnh",-182,-179,323,61,()=>WalkTo(Lore.Chief));Btn(r,"Tới cửa ra",182,-179,323,61,()=>WalkTo(Lore.Exit));
        }
        Btn(r,"Hồi thành",-170,-282,282,62,()=>{Close();Cmd(Act.Return);});
        Btn(r,"Bản đồ tinh cầu",165,-282,320,62,Atlas,true);
    }
    void Atlas(){
        if(me.zone!=0){Say("Hồi thành trước khi khám phá tinh cầu");return;}
        Close();panel=6;nav=false;CancelSight();pad.ResetStick();hold.pressed=false;
        var bg=Pic(screen,bar,0,0,4000,2100,Alpha(Deep,.89f));bg.raycastTarget=true;modal=bg.rectTransform;
        var frame=Box(modal,0,0,1280,816,Panel);
        Txt(frame,"TRÁI ĐẤT    /    BẢN ĐỒ TU CHÂN",0,360,1120,31,Gold,true,TextAnchor.MiddleCenter,true);
        Btn(frame,"×",575,359,84,54,Close,false,32);
        var grid=Pic(frame,Cover("earth"),0,7,1190,631,Color.white);
        grid.raycastTarget=true;
        var pointer=grid.gameObject.AddComponent<MapTap>();pointer.owner=this;
        for(int i=0;i<4;i++){
            int n=i;V p=Earth.Stops[i];bool found=(me.discoveries&(1<<i))!=0;
            Btn(grid.transform,Earth.Names[n],p.x*1190/86,p.y*631/56,234,49,()=>WalkTo(Earth.Stops[n]),found,19);
        }
        Btn(grid.transform,"Vân Lai Trấn",0,0,203,48,()=>WalkTo(Lore.Inn),true,20);
        V meAt=frames[0].Pos;
        Pic(grid.transform,disk,meAt.x*1190/86,meAt.y*631/56,22,22,Deep);
        Pic(grid.transform,disk,meAt.x*1190/86,meAt.y*631/56,16,16,Jade);
        Txt(frame,"Chạm để đi   •   Mốc vàng đã khám phá   •   Mỗi nơi mới nhận thêm 35 tu vi",0,-356,1210,22,Ivory);
    }
    public void MapPoint(V p){WalkTo(Earth.Clamp(p,0));}
    void Inn(RectTransform r){
        Pic(r,soft,-313,29,459,477,Gold);Pic(r,cast[4],-312,34,333,333,Color.white);
        Txt(r,"Mộc Lan",-308,-161,376,35,Gold,true,TextAnchor.MiddleCenter,true);
        bool recover=me.reviveQuest>0,done=me.learned==2;
        string next=recover?"Hồi hồn • "+me.fallen+" tu vi":done?"Hai ấn đã hợp nhất":me.learned==0?"I    •    Chuông dưới tuyết":"II    •    Tro tàn U Minh";
        Txt(r,next,163,173,685,32,Gold,true);
        string d=recover?"Hạ hai yêu thú rồi trở về đây.":done?"Hãy dựng tông môn và tìm đồng đạo.":me.learned==0?"Chuông cha ngươi từng vang dưới Băng Cốc.":"Nửa chuông kia nằm dưới Điện U Minh.";
        Txt(r,d,163,107,673,24,Ivory);
        Txt(r,recover?"Ta sẽ giúp ngươi khôi phục phần tu vi đã mất.":done?"Đồng môn sẽ không gây sát thương cho nhau.":"Hạ "+Lore.Monsters[me.learned+3]+" rồi về đây học bí pháp.",163,59,663,23,Ivory);
        string label=recover?me.reviveQuest==1?"Nhận việc hồi hồn":me.hunt<2?"Đang săn "+me.hunt+"/2":"Phục hồi tu vi":
            me.quest==0?"Nhận nhiệm vụ":me.won==0?"Đang làm nhiệm vụ":"Trả nhiệm vụ";
        if(!done||recover)Btn(r,label,163,-31,389,67,()=>{Cmd(Act.Talk);Close();},true);
        Line(r,161,-104,547,Alpha(Gold,.55f));
        if(me.sect==""){
            Txt(r,"Nhập tên tông để gia nhập hoặc lập mới với 30 linh thạch.",154,-157,680,21,Mist);
            Field(r,sectName,0,-267,399,12,v=>sectName=v);
            Btn(r,"Bái nhập / Lập tông",362,-267,286,59,()=>{Cmd(Act.Sect,0,sectName);Close();},false,21);
        }else Txt(r,"Tông môn  •  "+me.sect,160,-206,695,28,Jade,true);
    }
    void Settings(RectTransform r){
        Txt(r,rebinding>=0?"Nhấn phím mới • Esc để hủy":"W A S D di chuyển   •   Chạm một thao tác để đổi phím",0,185,972,25,Jade,true);
        for(int i=0;i<10;i++){int n=i;
            Btn(r,actions[i]+"    "+KeyName(i),(i%2==0?-224:224),107-i/2*73,411,59,()=>{rebinding=n;Show(5);},rebinding==i,22);
        }
        Btn(r,sound?"Tắt nhạc":"Bật nhạc",-226,-289,344,67,()=>{ToggleSound();Show(5);});
        Btn(r,"Rời máy chủ",226,-289,344,67,()=>Drop("Đã rời Thái Hư"),true);
    }
}
