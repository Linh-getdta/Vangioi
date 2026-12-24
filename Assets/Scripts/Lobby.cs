using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using VanGioi;
using V=UnityEngine.Vector2;
using static VanGioi.Ink;

// Xây dựng menu, chọn nhân vật, xem intro và điều khiển kết nối.
public sealed partial class WorldGame {
    RectTransform canvas,screen,modal,fx,hud,world;
    Text toast;
    Melody music;
    int slot,hero,path,skin,panel,lastZone=-1;
    string nickname,ip,sectName="";
    float toastUntil;
    bool playing,sound,watching;
    float introStart;
    Image preview;
    Image[] sample;
    Image[] Adorn(RectTransform parent,float x,float y,float zoom){
        Image[] set=new Image[8];var node=Place(parent,"Pháp y",x,y,10,10);
        for(int i=0;i<8;i++)set[i]=Pic(node,star,0,0,zoom*66,zoom*66,Ivory);
        return set;
    }
    void Raiment(Image[] set,int style,float zoom){
        Color hue=style==1?Dye("83E9FF"):style==2?Dye("FF4F4A"):Jade;
        for(int i=0;i<set.Length;i++){
            var im=set[i];im.enabled=style!=0;if(!im.enabled)continue;
            int n=i%4,side=i<4?-1:1;float sway=Mathf.Sin(T*3+n*.48f);
            var r=im.rectTransform;
            im.sprite=style==1?plate:style==2?star:n<3?plate:item[11];
            float x=side*(63+n*5+sway*4),y=60-27*n+7*sway;
            r.anchoredPosition=new V(x,y)*zoom;
            r.sizeDelta=(style==1?new V(103-12*n,17):style==2?V.one*(48-n*3):n<3?new V(89-9*n,14):V.one*42)*zoom;
            r.localEulerAngles=Vector3.forward*side*(style==2?T*33:54-14*n+sway*7);
            im.color=Alpha(n==1&&style==1?Ivory:hue,.74f+.2f*sway);
        }
    }
    InputField editName,editIp;
    bool lan,adultTest;
    string Slot=>"hero."+slot+".";
    float T=>Time.unscaledTime;
    float W=>Mathf.Max(800,canvas.rect.width/2-Mathf.Max(Screen.safeArea.xMin,Screen.width-Screen.safeArea.xMax)*canvas.rect.width/Screen.width);
    static readonly Color Deep=Dye("091523"),Mist=Dye("AACACF"),Wine=Dye("8C332B");
    static readonly Color[] Trails={Dye("61FFE0"),Dye("7FCAFF"),Dye("FFD979"),Dye("C990FF"),Dye("FF6650")};
    static Color Cloth(int i)=>i==0?Color.white:i==1?Dye("AADCFF"):i==2?Dye("FF9298"):Dye("8FFFD0");
    RectTransform Place(Transform p,string label,float x,float y,float w,float h){
        var r=new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(p,false);r.sizeDelta=new V(w,h);r.anchoredPosition=new V(x,y);return r;
    }
    RectTransform Layer(Transform p,string name)=>Place(p,name,0,0,1600,900);
    Image Pic(Transform p,Sprite sp,float x,float y,float w,float h,Color c,float angle=0){
        var r=Place(p,sp?sp.name:"",x,y,w,h);var im=r.gameObject.AddComponent<Image>();im.sprite=sp;im.color=c;im.raycastTarget=false;
        if(angle!=0)r.localEulerAngles=Vector3.forward*angle;
        return im;
    }
    Text Txt(Transform p,string label,float x,float y,float w,int size,Color c,bool bold=false,TextAnchor align=TextAnchor.MiddleCenter,bool serif=false){
        var r=Place(p,"Chữ",x,y,w,size*1.68f);
        var t=r.gameObject.AddComponent<Text>();t.font=serif?title:body;t.fontSize=size;t.color=c;t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        t.alignment=align;t.raycastTarget=false;t.supportRichText=false;t.verticalOverflow=VerticalWrapMode.Overflow;
        t.horizontalOverflow=HorizontalWrapMode.Overflow;t.text=label;return t;
    }
    Text Shadow(Text t){var s=t.gameObject.AddComponent<Shadow>();s.effectColor=Color.black;s.effectDistance=new V(1.5f,-2);return t;}
    void Line(Transform p,float x,float y,float w,Color c){Pic(p,bar,x,y,w,1.5f,c);Pic(p,bar,x-w*.5f,y,7,7,c,45);Pic(p,bar,x+w*.5f,y,7,7,c,45);}
    RectTransform Box(Transform p,float x,float y,float w,float h,Color fill){
        var r=Place(p,"Khung",x,y,w,h);
        Pic(r,bar,3,-6,w+5,h+6,Alpha(Color.black,.3f));
        Pic(r,bar,0,0,w,h,Alpha(Gold,.85f));Pic(r,bar,0,0,w-3,h-3,fill);
        Pic(r,bar,0,h/2-5,w-14,1,Alpha(Gold,.38f));return r;
    }
    Button Press(Image im,Action on){
        im.raycastTarget=true;var btn=im.gameObject.AddComponent<Button>();btn.targetGraphic=im;
        btn.navigation=new Navigation{mode=Navigation.Mode.None};
        var colors=btn.colors;colors.pressedColor=Dye("A3B2CD");colors.highlightedColor=Color.white;btn.colors=colors;
        btn.onClick.AddListener(()=>{if(sound)music.Play("click");on();});return btn;
    }
    RectTransform Btn(Transform p,string label,float x,float y,float w,float h,Action on,bool hot=false,int size=23){
        var r=Place(p,label,x,y,w,h);
        Pic(r,plate,0,-3,w+2,h+4,Alpha(Color.black,.5f));
        Pic(r,plate,0,0,w,h,hot?Ivory:Alpha(Gold,.82f));
        var fill=Pic(r,plate,0,0,w-5,h-4,hot?Gold:Blue);
        Press(fill,on);
        Txt(r,label,0,1,w,size,hot?Deep:Ivory,true);return r;
    }
    InputField Field(Transform p,string initial,float x,float y,float w,int max,Action<string> change){
        var back=Pic(p,bar,x,y,w,58,Alpha(Deep,.94f));back.raycastTarget=true;
        Pic(back.transform,bar,0,-29,w,2,Gold);
        var input=back.gameObject.AddComponent<InputField>();input.targetGraphic=back;
        input.textComponent=Txt(back.transform,"",0,0,w-18,25,Ivory);
        input.textComponent.horizontalOverflow=HorizontalWrapMode.Wrap;
        input.characterLimit=max;input.text=initial;input.onValueChanged.AddListener(v=>change(v));return input;
    }
    void Clear(Transform p){if(p){p.gameObject.SetActive(false);Destroy(p.gameObject);}}
    void ResetScreen(){
        Clear(screen);screen=Layer(canvas,"Vạn Giới");toast=null;modal=null;panel=0;preview=null;playing=watching=false;
    }
    void Say(string s,float duration=3){
        if(string.IsNullOrEmpty(s))return;
        if(!toast){
            toast=Shadow(Txt(screen,s,0,-177,1440,28,Gold,true));
            toast.gameObject.AddComponent<Outline>().effectColor=Deep;
        }
        toast.text=s;toast.gameObject.SetActive(true);toast.transform.SetAsLastSibling();toastUntil=T+duration;
    }
    void Setup(){
        // Khởi tạo canvas, âm thanh, dữ liệu người chơi và menu đầu tiên.
        Load();music=new Melody(gameObject);sound=PlayerPrefs.GetInt("music",1)==1;music.Mix(sound);
        if(!EventSystem.current)new GameObject("Chạm",typeof(EventSystem),typeof(InputSystemUIInputModule));
        var c=new GameObject("Sơn hà",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;
        var scale=c.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new V(1600,900);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        canvas=(RectTransform)c.transform;Canvas.ForceUpdateCanvases();
        slot=PlayerPrefs.GetInt("slot",0);ip=PlayerPrefs.GetString("host",Application.isMobilePlatform?"192.168.1.27":"127.0.0.1");
        ReadSlot();ReadKeys();Menu("");
    }
    void ReadSlot(){
        nickname=PlayerPrefs.GetString(Slot+"name","");hero=PlayerPrefs.GetInt(Slot+"hero",slot);
        path=PlayerPrefs.GetInt(Slot+"path",0);skin=PlayerPrefs.GetInt(Slot+"skin",0);
    }
    Image Back(Sprite sp){
        float h=Mathf.Max(900,canvas.rect.height),w=Mathf.Max(1600,canvas.rect.width),r=sp.rect.width/sp.rect.height;
        return Pic(screen,sp,0,0,Mathf.Max(w,h*r),Mathf.Max(h,w/r),Color.white);
    }
    void Menu(string msg){
        ResetScreen();Back(Cover("menu"));
        Pic(screen,bar,0,0,4000,2200,Alpha(Deep,.14f));
        var l=Layer(screen,"Cổng trời");l.anchoredPosition=new V(-391,0);
        Pic(l,soft,0,0,1550,1800,Alpha(Deep,.93f));
        Line(l,0,313,420,Gold);Txt(l,"T U   C H Â N     /     T R A N H   B Á",0,269,800,21,Jade,true);
        Shadow(Txt(l,"VẠN GIỚI",0,151,840,136,Gold,true,TextAnchor.MiddleCenter,true));
        Txt(l,"Một kiếp phàm trần.  Ba đường nghịch mệnh.",0,37,740,27,Ivory,false,TextAnchor.MiddleCenter,true);
        Btn(l,PlayerPrefs.HasKey(Slot+"key")?"TÁI NHẬP GIANG HỒ":"KHỞI HÀNH",0,-105,462,88,Choose,true,31);
        Btn(l,"Xem dẫn truyện",0,-208,332,64,Intro,false,23);
        Txt(l,"TRÁI ĐẤT    /    TINH CẦU 01     •     50 CHỖ",0,-322,700,20,Mist,true);
        Btn(screen,sound?"Âm thanh  •  Bật":"Âm thanh  •  Tắt",W-150,-386,245,54,()=>{ToggleSound();Menu("");},false,20);
        Say(msg,5);
    }
    void ToggleSound(){sound=!sound;music.Mix(sound);PlayerPrefs.SetInt("music",sound?1:0);}
    void Choose(){
        ResetScreen();Back(Cover("menu"));Pic(screen,bar,0,0,4000,2200,Alpha(Deep,.77f));
        bool locked=PlayerPrefs.HasKey(Slot+"key");
        Btn(screen,"‹  Quay lại",-657,381,212,56,()=>Menu(""),false,21);
        Txt(screen,"Chọn mệnh cách",0,375,700,50,Gold,true,TextAnchor.MiddleCenter,true);
        for(int i=0;i<3;i++){int n=i;Btn(screen,"Nhân vật "+(i+1),345+155*i,381,148,49,()=>{slot=n;ReadSlot();Choose();},slot==i,18);}
        var left=Box(screen,-414,-36,640,695,Alpha(Panel,.95f));
        var right=Box(screen,330,-36,782,695,Alpha(Panel,.97f));
        Pic(left,soft,0,115,635,509,Alpha(Trails[path],.48f));
        Pic(left,ring,0,111,314,314,Alpha(Gold,.43f));Pic(left,ring,0,111,328,328,Alpha(Gold,.28f));
        sample=Adorn(left,0,112,1.8f);
        preview=Pic(left,heroes[6*hero],0,110,295,295,Cloth(skin));
        Txt(left,Lore.Heroes[hero],0,-63,600,36,Gold,true,TextAnchor.MiddleCenter,true);
        for(int i=0;i<6;i++){
            int n=i;var q=Pic(left,disk,-242+97*n,-164,89,89,hero==n?Gold:Blue);
            Pic(q.transform,disk,0,0,81,81,Deep);Pic(q.transform,heroes[n*6],0,2,79,79,Color.white);
            Press(q,()=>{if(!locked){hero=n;Choose();}else Say("Chọn ô trống để tạo nhân vật mới");});
        }
        Btn(left,"‹",-201,-271,86,57,()=>{skin=(skin+3)%4;Choose();});
        Btn(left,"›",201,-271,86,57,()=>{skin=(skin+1)%4;Choose();});
        Txt(left,Lore.Skins[skin],0,-271,320,26,Ivory,true);
        Txt(right,locked?"Đã kết duyên • đổi đường tu ở ô mới":"Chọn đường tu",0,289,720,30,Gold,true);
        for(int i=0;i<3;i++){int n=i;Btn(right,new[]{"Tu Đạo","Tu Tiên","Tu Cổ"}[n],(n-1)*224,207,212,63,()=>{if(!locked){path=n;Choose();}},Math.Min(path,2)==n);}
        if(path>=2)for(int i=2;i<5;i++){
            int n=i;Btn(right,Lore.Paths[n],(n-3)*196,134,190,49,()=>{if(!locked){path=n;Choose();}},path==n,21);
        }
        else Txt(right,path==0?"Linh lực  •  Hai thần thông khống chế trận địa":"Tiên lực  •  Hai tiên thuật tấn công tầm xa",0,127,690,25,Jade);
        Txt(right,path>=2?"Hút năng lượng hành tinh  •  Luyện thể, một thần thông":"Nhập định để hấp thu linh khí và tích lũy tu vi",0,66,725,23,Mist);
        Line(right,0,15,605,Alpha(Gold,.5f));
        Txt(right,"Tên đạo hữu",-221,-54,270,24,Gold,true);
        editName=Field(right,nickname==""?Lore.Heroes[hero]:nickname,116,-54,379,12,v=>nickname=v);editName.readOnly=locked;
        Btn(right,lan?"‹  Mạng LAN":"Trái Đất  ›",-218,-135,231,53,()=>{lan=!lan;Choose();},!lan,22);
        if(lan){
            editIp=Field(right,ip,116,-135,379,15,v=>ip=v);
            editIp.keyboardType=TouchScreenKeyboardType.NumbersAndPunctuation;
        }else Txt(right,"Máy chủ chung   •   4G / Wi-Fi",120,-135,435,24,Jade,true);
        Btn(right,"VÀO THẾ GIỚI",0,-237,483,78,Enter,true,28);
        Txt(right,lan?"Điền IPv4 của máy chủ LAN  •  Chạm Mạng LAN để đổi":"Tự tìm tinh cầu   •   Chạm Trái Đất để chuyển sang LAN",0,-306,720,19,Mist);
    }
    Ticket ticket;
    void Enter(){
        // Kiểm tra tên, địa chỉ LAN và tạo ticket đăng nhập.
        if(!lan&&!adultTest){AdultPreview();return;}
        if(lan)ip=editIp.text.Trim();
        if(lan&&(!System.Net.IPAddress.TryParse(ip,out var addr)||addr.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork)){Say("Nhập địa chỉ IPv4");return;}
        nickname=Realm.Clean(editName.text);if(nickname==""){Say("Đặt tên cho nhân vật");return;}
        ticket=new Ticket{name=nickname,path=path,hero=hero,skin=skin,key=PlayerPrefs.GetString(Slot+"key",Guid.NewGuid().ToString("N"))};
        PlayerPrefs.SetString("host",ip);PlayerPrefs.SetInt("slot",slot);
        if(!PlayerPrefs.HasKey(Slot+"key")&&!PlayerPrefs.HasKey("film"))Intro();else Connect();
    }
    void AdultPreview(){
        var shade=Pic(screen,bar,0,0,4000,2300,Alpha(Deep,.8f));shade.raycastTarget=true;
        var r=Box(shade.transform,0,0,1010,466,Panel);
        Txt(r,"Trái Đất  /  Thử nghiệm trực tuyến",0,156,970,39,Gold,true,TextAnchor.MiddleCenter,true);
        Txt(r,"Chỉ dành cho người lớn thử nghiệm. Không nhập tên thật.",0,65,951,24,Ivory);
        Txt(r,"Khi tiếp tục, Unity tạo mã người chơi ẩn danh để kết nối máy chủ.",0,4,975,23,Mist);
        Txt(r,"Trẻ em chưa được tham gia bản thử Internet này.",0,-52,966,22,Mist);
        Btn(r,"Quay lại",-224,-151,315,64,()=>Clear(shade.transform));
        Btn(r,"Tôi đã đủ 18 tuổi",192,-151,418,64,()=>{adultTest=true;Clear(shade.transform);Enter();},true);
    }
    void Connect(){
        ResetScreen();Back(Cover("menu"));Pic(screen,bar,0,0,4000,2000,Alpha(Deep,.7f));
        Txt(screen,lan?"Đang kết nối LAN…":"Đang tìm tinh cầu Trái Đất…",0,0,1050,49,Gold,true,TextAnchor.MiddleCenter,true);
        Btn(screen,"Hủy",0,-128,205,60,()=>Drop(""));ticketKey=ticket.key;Join(lan?ip:"earth",ticket);ticket=null;
    }
    void OnProfile(bool first,string msg){
        // Lần nhận profile đầu tiên sẽ chuyển sang bản đồ gameplay.
        if(first){
            if(Arg("--join")==null&&!string.IsNullOrEmpty(ticketKey)){
                PlayerPrefs.SetString(Slot+"key",ticketKey);PlayerPrefs.SetString(Slot+"name",me.name);
                PlayerPrefs.SetInt(Slot+"hero",me.hero);PlayerPrefs.SetInt(Slot+"path",me.path);
                PlayerPrefs.SetInt(Slot+"skin",skin);PlayerPrefs.Save();
                if(me.skin!=skin)Cmd(Act.Skin,skin);
            }
            BeginMap();
        }
        if(msg!=""){Say(msg);music.Play(msg.Contains("Đột phá")?"level":msg.Contains("+")?"get":"click");}
        if(panel>0&&panel<4)Show(panel);
    }
    string ticketKey;
    Image filmBg,filmActor,filmGlow;
    Text subhead,sub;
    int cut=-1;
    void Intro(){
        ResetScreen();watching=true;introStart=T;cut=-1;
        filmBg=Back(panorama[1]);filmGlow=Pic(screen,soft,0,0,720,720,Gold);
        filmActor=Pic(screen,heroes[hero*6],0,0,416,416,Color.white);
        Pic(screen,bar,0,421,4000,104,Deep);Pic(screen,bar,0,-365,4000,204,Alpha(Deep,.94f));
        subhead=Txt(screen,"",0,-309,1500,29,Gold,true,TextAnchor.MiddleCenter,true);
        sub=Txt(screen,"",0,-376,1580,29,Ivory);
        Btn(screen,"Bỏ qua  ›",664,399,194,53,EndIntro,false,21);
    }
    void EndIntro(){PlayerPrefs.SetInt("film",1);if(ticket!=null)Connect();else Menu("");}
    void Film(){
        float t=T-introStart;if(t>=15){EndIntro();return;}
        int n=(int)(t/5);float u=t%5/5;
        if(n!=cut){cut=n;filmBg.sprite=panorama[new[]{1,2,0}[n]];
            subhead.text=new[]{"I    •    NGỌN ĐÈN BÊN SÔNG","II    •    VẾT NỨT TRÊN TRỜI","III    •    LỜI HẸN Ở VÂN LAI"}[n];
            sub.text=new[]{"Cha dặn ta mang chiếc chuông đồng đến quán Vân Lai trước ngày tuyết đầu mùa.",
                "Đêm ấy, trời rạn vỡ. Cả làng biến mất, chỉ còn tiếng chuông vọng từ phương bắc.",
                "Chủ quán Mộc Lan từng đi qua khe nứt ấy. Ta phải tìm bà, dù có phải bước lên đường tu."}[n];
            music.Play(n==1?"storm":"summon");
        }
        filmBg.rectTransform.localScale=Vector3.one*(1.16f+u*.12f);
        filmBg.rectTransform.anchoredPosition=new V((u-.5f)*200,Mathf.Sin(t)*18);
        filmBg.color=Color.Lerp(Deep,Color.white,Mathf.Clamp01(Mathf.Min(u,1-u)*9));
        var p=new V(-540+u*(n==1?320:780),-99+Mathf.Abs(Mathf.Sin(t*10))*20+(n==1?Mathf.Sin(u*Mathf.PI)*265:0));
        filmActor.rectTransform.anchoredPosition=filmGlow.rectTransform.anchoredPosition=p;
        filmActor.sprite=heroes[hero*6+(n==1?4:1+(int)(t*6)%2)];
        filmActor.color=Cloth(skin);filmGlow.color=Alpha(n==1?Red:Jade,.55f+Mathf.Sin(t*7)*.25f);
    }
    void Render(){
        if(toast&&T>toastUntil)toast.gameObject.SetActive(false);
        if(watching){Film();return;}
        if(preview){Raiment(sample,skin,1.8f);preview.rectTransform.anchoredPosition=new V(0,110+5*Mathf.Sin(T*3));preview.sprite=heroes[hero*6+(T%5>4.7f?3:0)];}
        if(playing&&me!=null&&frames!=null&&sync&&sync.IsSpawned)Gameplay();
    }
}
