using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;

namespace VanGioi
{
    // Tải sprite, font và tạo các hình nền/vector dùng cho giao diện.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Ink
    {
        public static Color Dye(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var col);return col;}
        public static readonly Color Gold=Dye("FFD699"),Ivory=Dye("FFF1D3"),Jade=Dye("66F7DD"),Red=Dye("FF5440"),
            Panel=Dye("101729F8"),Blue=Dye("192740"),Violet=Dye("BF80FF");
        public static Color Alpha(Color color,float a){color.a=a;return color;}
        public static Sprite[] stance=new Sprite[12],unit=new Sprite[6],item=new Sprite[12],map=new Sprite[3];
        public static Sprite[] heroes=new Sprite[36];
        public static Sprite disk,ring,soft,bar,plate,star;
        public static Sprite[] combat=new Sprite[25],cast=new Sprite[12],panorama=new Sprite[3];
        public static Sprite Motion(int type,int pose)=>combat[(type-1)*5+pose];
        static void MotionFrames(){
            var tex=Resources.Load<Texture2D>("Art/combat");
            int[,] cuts={{0,253,508,740,1000,1254},{0,252,496,741,1018,1254},
                {0,243,487,725,1008,1254},{0,243,494,725,1007,1254},{0,256,495,722,1016,1254}};
            int[] top={0,251,494,740,987,1254};
            for(int y=0;y<5;y++)for(int x=0;x<5;x++){
                float a=cuts[y,x]/1254f,b=cuts[y,x+1]/1254f;
                float low=1-top[y+1]/1254f,high=1-top[y]/1254f;
                Rect rect=new Rect(a*tex.width+2,low*tex.height+2,(b-a)*tex.width-4,(high-low)*tex.height-4);
                combat[y*5+x]=Sprite.Create(tex,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            }
        }
        public static Font body,title;
        static readonly Dictionary<string,Sprite> covers=new Dictionary<string,Sprite>();
        public static Sprite Cover(string id){
            if(!covers.TryGetValue(id,out var s)||!s){
                var t=Resources.Load<Texture2D>("Art/"+id);
                covers[id]=s=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            }
            return s;
        }
        static void Cut(Sprite[] sheet,string key,int columns,int rows){
            Texture2D tex=Resources.Load<Texture2D>("Art/"+key);
            float w=tex.width/(float)columns,h=tex.height/(float)rows;
            for(int i=0;i<sheet.Length;i++){
                int row=i/columns,col=i%columns;
                float start=col*w,end=start+w;
                if(key=="stances"){
                    int[] split=row==1?new[]{0,357,709,1107,1448}:row==2?new[]{0,356,716,1077,1448}:new[]{0,354,728,1086,1448};
                    start=split[col]*tex.width/1448f;end=split[col+1]*tex.width/1448f;
                }
                Rect rect=new Rect(start+1,tex.height-(row+1)*h+1,end-start-2,h-2);
                sheet[i]=Sprite.Create(tex,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            }
        }
        static Sprite Shape(int n,System.Func<float,float,float> value)
        {
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01(value((x+.5f)*2/n-1,(y+.5f)*2/n-1)));
            t.SetPixels32(pixels);t.Apply(false,true);
            return Sprite.Create(t,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
        public static void Load(){
            // Nạp toàn bộ tài nguyên đồ họa trước khi dựng UI.
            body=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial","Roboto","Noto Sans","sans-serif"},26);
            if(!body)body=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title=Font.CreateDynamicFontFromOSFont(new[]{"Times New Roman","Arial","Roboto","Noto Serif","serif"},36);
            if(!title)title=body;
            Cut(stance,"stances",4,3);Cut(unit,"sprites",3,2);Cut(item,"loot",4,3);
            Cut(heroes,"heroes",6,6);MotionFrames();Cut(cast,"cast",4,3);Cut(panorama,"panorama",1,3);
            map[0]=Cover("valley");map[1]=Cover("snow");map[2]=Cover("abyss");
            bar=Shape(8,(x,y)=>1);
            disk=Shape(128,(x,y)=>(1-x*x-y*y)*40);
            soft=Shape(96,(x,y)=>Mathf.Pow(Mathf.Clamp01(1-Mathf.Sqrt(x*x+y*y)),2));
            ring=Shape(192,(x,y)=>1.6f-60*Mathf.Abs(.969f-Mathf.Sqrt(x*x+y*y)));
            star=Shape(64,(x,y)=>4*(1-Mathf.Sqrt(Mathf.Abs(x))-Mathf.Sqrt(Mathf.Abs(y))));
            plate=Shape(256,(x,y)=>(1-Mathf.Abs(x)-Mathf.Abs(y)*.145f)*90);
        }
    }


}
