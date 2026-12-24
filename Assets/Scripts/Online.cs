using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using V=UnityEngine.Vector2;

// Frame nén dùng để gửi trạng thái actor qua RPC với băng thông thấp.
public struct Frame:INetworkSerializeByMemcpy {
    public int id;
    public short x,y,tx,ty,hp,max;
    public byte kind,hero,path,skin,pose,seq,flags,zone,wind,gear;
    public V Pos=>new V(x*.01f,y*.01f);
    public V End=>new V(tx*.01f,ty*.01f);
    public static Frame Pack(Actor a,int now){
        return new Frame{id=a.id,x=(short)(a.at.x*100),y=(short)(a.at.y*100),tx=(short)(a.target.x*100),ty=(short)(a.target.y*100),
            hp=(short)a.hp,max=(short)a.max,zone=(byte)a.zone,hero=(byte)(a.s?.hero??0),path=(byte)(a.s?.path??0),skin=(byte)(a.s?.skin??0),
            gear=(byte)(a.s==null?0:a.s.wear+4*a.s.wield),kind=(byte)a.kind,seq=(byte)a.sequence,pose=(byte)(a.until>now?a.action:0),wind=(byte)Math.Max(0,a.hit-now),
            flags=(byte)((a.face<0?1:0)|(a.walk>now?2:0)|(a.hurt>now?4:0)|(a.meditating?8:0))};
    }
}
[Serializable] public class SectBook{public List<string> names=new List<string>();}

public sealed partial class RealmSync {
    // RPC của client: gửi thao tác; RPC của server: trả snapshot và profile.
    WorldGame game;
    public override void OnNetworkSpawn(){game=FindAnyObjectByType<WorldGame>();game.sync=this;}
    [Rpc(SendTo.Server,Delivery=RpcDelivery.Unreliable,InvokePermission=RpcInvokePermission.Everyone)]
    public void WalkRpc(short x,short y,RpcParams args=default){
        if(game.realm.clients.TryGetValue(args.Receive.SenderClientId,out var a))game.realm.Input(a,new V(x*.001f,y*.001f));
    }
    [Rpc(SendTo.Server,InvokePermission=RpcInvokePermission.Everyone)]
    public void OrderRpc(byte act,int param,string label,RpcParams args=default){
        if(label!=null&&label.Length<=32&&game.realm.clients.TryGetValue(args.Receive.SenderClientId,out var a))
            game.realm.Order(a,(Act)act,param,label);
    }
    [Rpc(SendTo.SpecifiedInParams,Delivery=RpcDelivery.Unreliable,InvokePermission=RpcInvokePermission.Server)]
    void ViewRpc(int tick,Frame[] data,RpcParams args=default){game.Receive(tick,data);}
    [Rpc(SendTo.SpecifiedInParams,InvokePermission=RpcInvokePermission.Server)]
    void StatsRpc(string profile,string info,RpcParams args=default){game.Stats(JsonUtility.FromJson<Soul>(profile),info);}
    [Rpc(SendTo.SpecifiedInParams,InvokePermission=RpcInvokePermission.Server)]
    public void WhoRpc(int id,string name,RpcParams args=default){game.names[id]=name;}
    public void Who(Actor a,Actor other)=>WhoRpc(other.id,Lore.Heroes[other.s.hero]+" #"+other.id,RpcTarget.Single(a.client,RpcTargetUse.Temp));
    readonly List<Actor> visible=new List<Actor>(80);
    readonly Frame[][] pool=new Frame[25][];
    Actor focus;
    int Compare(Actor u,Actor v)=>((u.at-focus.at).sqrMagnitude).CompareTo((v.at-focus.at).sqrMagnitude);
    public void Publish(Actor a,Realm r){
        if(a.dirty){
            StatsRpc(JsonUtility.ToJson(a.s),a.notice,RpcTarget.Single(a.client,RpcTargetUse.Temp));a.notice="";a.dirty=false;
        }
        focus=a;visible.Clear();
        foreach(var b in r.actors)if(b!=a&&a.zone==b.zone&&b.Alive)visible.Add(b);
        if(visible.Count>23)visible.Sort(Compare);
        int n=Math.Min(24,visible.Count+1);
        var frames=pool[n]??(pool[n]=new Frame[n]);
        frames[0]=Frame.Pack(a,r.now);
        for(int i=1;i<n;i++)frames[i]=Frame.Pack(visible[i-1],r.now);
        ViewRpc(r.now,frames,RpcTarget.Single(a.client,RpcTargetUse.Temp));
    }
}

public sealed partial class WorldGame {
    // Quản lý socket NGO, lưu dữ liệu server và nhận snapshot trên client.
    [NonSerialized] public Realm realm;
    public RealmSync sync;
    public readonly Dictionary<int,string> names=new Dictionary<int,string>();
    NetworkManager net;
    readonly Dictionary<ulong,Ticket> pending=new Dictionary<ulong,Ticket>();
    string storeRoot;
    public bool dedicated,silent;
    float elapsed,connecting;
    string Arg(string key){
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,key);return i<0?null:i+1<args.Length?args[i+1]:"";
    }
    // NGO registers message handlers after scene load, before Start.
    void Start(){
        Application.runInBackground=true;earthMode=Arg("--earth")!=null;dedicated=earthMode||Arg("--realm-server")!=null;
        silent=Application.isBatchMode;Application.targetFrameRate=dedicated?40:60;
        if(dedicated){Server();return;}
        if(!silent)Setup();
        if(Arg("--join")!=null)Join(Arg("--join"),new Ticket{name=Arg("--guest")??"Lữ khách",key=Guid.NewGuid().ToString("N"),hero=2,path=0});
    }
    NetworkManager Manager(string ip,byte[] payload){
        var node=new GameObject("Van Gioi Online");
        var utp=node.AddComponent<UnityTransport>();
        utp.MaxPacketQueueSize=dedicated?1024:512;
        utp.SetConnectionData(ip,7777,dedicated?"0.0.0.0":null);
        var n=node.AddComponent<NetworkManager>();
        n.NetworkConfig=new NetworkConfig{NetworkTransport=utp,ProtocolVersion=21,EnableSceneManagement=false,TickRate=20,
            ConnectionApproval=true,ConnectionData=payload,EnableNetworkLogs=false};
        n.AddNetworkPrefab(Resources.Load<GameObject>("RealmSync"));
        return n;
    }
    void Server(){
        // Khởi tạo realm, persistence và callback approval của máy chủ.
        storeRoot=Path.Combine(Application.persistentDataPath,"Realm2");Directory.CreateDirectory(storeRoot);
        realm=new Realm{checkpoint=Persist};
        string book=Path.Combine(storeRoot,"sects.json");
        if(File.Exists(book))realm.sects.AddRange(JsonUtility.FromJson<SectBook>(File.ReadAllText(book)).names);
        realm.saveSects=()=>Write(book,JsonUtility.ToJson(new SectBook{names=realm.sects}));
        net=Manager("127.0.0.1",Array.Empty<byte>());
        net.ConnectionApprovalCallback=Approve;net.OnClientConnectedCallback+=Connected;net.OnClientDisconnectCallback+=Disconnected;
        if(earthMode)GoEarth();else Listen();
    }
    void Listen(){
        if(!net.StartServer())throw new InvalidOperationException("Server failed");
        sync=Instantiate(Resources.Load<GameObject>("RealmSync")).GetComponent<RealmSync>();
        sync.NetworkObject.Spawn();
        Debug.Log(earthMode?"EARTH RELAY LISTENING":"VAN GIOI READY • UDP 7777 • 0/50");
    }
    void Approve(NetworkManager.ConnectionApprovalRequest req,NetworkManager.ConnectionApprovalResponse res){
        Ticket t=null;
        try{if(req.Payload.Length<=512)t=JsonUtility.FromJson<Ticket>(Encoding.UTF8.GetString(req.Payload));}catch(Exception){}
        string why="";
        if(!Realm.Valid(t))why="Thông tin nhân vật không hợp lệ";
        else if(realm.clients.Count+pending.Count>=Realm.Limit)why="Máy chủ đủ 50 người";
        else{
            t.key=t.key.ToLowerInvariant();
            if(realm.actors.Exists(a=>a.key==t.key))why="Nhân vật đang trực tuyến";
            foreach(var p in pending.Values)if(p.key==t.key)why="Đang đăng nhập";
        }
        res.Approved=why=="";res.Pending=false;res.CreatePlayerObject=false;res.Reason=why;
        if(res.Approved)pending[req.ClientNetworkId]=t;
    }
    void Connected(ulong id){
        if(!pending.TryGetValue(id,out Ticket t))return;
        pending.Remove(id);
        string file=Path.Combine(storeRoot,t.key+".json");
        Soul saved=null;
        try{if(File.Exists(file))saved=JsonUtility.FromJson<Soul>(File.ReadAllText(file));}
        catch(Exception){net.DisconnectClient(id,"Dữ liệu lưu cần kiểm tra");return;}
        var a=realm.Join(id,t,saved);
        if(a==null){net.DisconnectClient(id,"Vui lòng thử lại");return;}
        sync.Population.Value=realm.clients.Count;
        foreach(var b in realm.clients.Values){sync.Who(a,b);if(a!=b)sync.Who(b,a);}
        Persist(a);
        Debug.Log("ENTER "+id+" • "+realm.clients.Count+"/50");
    }
    void Disconnected(ulong id){
        pending.Remove(id);realm.Leave(id);
        if(sync&&sync.IsSpawned)sync.Population.Value=realm.clients.Count;
        Debug.Log("LEAVE "+id+" • "+realm.clients.Count+"/50");
    }
    void Write(string file,string data){
        try{
            File.WriteAllText(file+".tmp",data);
            if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);
        }catch(Exception e){Debug.LogError("Save failure "+e.GetType().Name);}
    }
    void Persist(Actor a){a.Save();Write(Path.Combine(storeRoot,a.key+".json"),JsonUtility.ToJson(a.s));}
    void OnApplicationQuit(){if(realm!=null)foreach(var a in realm.clients.Values)Persist(a);}
    void Update(){
        // Server chạy simulation 20 tick/giây; client chỉ render dữ liệu nhận được.
        if(dedicated){
            if(!sync||!sync.IsSpawned)return;
            elapsed+=Mathf.Min(Time.unscaledDeltaTime,.25f);
            while(elapsed>=.05f){
                elapsed-=.05f;realm.Step();
                if(realm.now%2==0)foreach(var a in realm.clients.Values){
                    sync.Publish(a,realm);
                    if((realm.now+a.id)%300==0)Persist(a);
                }
            }
            return;
        }
        if(connecting>0&&Time.realtimeSinceStartup>connecting)Drop("Máy chủ chưa trả lời • kiểm tra IP và Wi-Fi");
        if(!silent)Render();
    }
    public void Join(string ip,Ticket t){
        if(net||joiningEarth){if(!silent)Menu("Đang đóng phiên trước • thử lại sau giây lát");return;}
        earthMode=string.Equals(ip,"earth",StringComparison.OrdinalIgnoreCase);
        tick=-1;frames=null;me=null;names.Clear();
        net=Manager(earthMode?"127.0.0.1":ip,Encoding.UTF8.GetBytes(JsonUtility.ToJson(t)));
        connecting=Time.realtimeSinceStartup+(earthMode?40:10);
        net.OnClientDisconnectCallback+=ClientGone;
        if(earthMode){GoEarth();return;}
        if(!net.StartClient())Drop("Không mở được kết nối");
    }
    void ClientGone(ulong id){if(net)Drop(string.IsNullOrEmpty(net.DisconnectReason)?"Đã ngắt kết nối":net.DisconnectReason);}
    System.Collections.IEnumerator Retire(NetworkManager previous){
        // Shutdown schedules transport disposal for a later network update.
        yield return null;
        while(previous&&(previous.ShutdownInProgress||previous.IsListening))yield return null;
        if(previous)Destroy(previous.gameObject);
    }
    public void Drop(string reason){
        connecting=0;ClearEarth();
        if(net){net.OnClientDisconnectCallback-=ClientGone;if(!net.ShutdownInProgress)net.Shutdown();StartCoroutine(Retire(net));}
        net=null;sync=null;frames=null;me=null;
        if(!silent)Menu(reason);
    }
    public int tick=-1;
    [NonSerialized] public Frame[] frames;
    [NonSerialized] public Soul me;
    public void Receive(int number,Frame[] f){
        if(number<=tick||!net||f.Length<1)return;
        if(tick<0)Debug.Log("SNAPSHOT "+number+" actors="+f.Length);
        frames=f;tick=number;
        if(silent&&number%100==0)Debug.Log("LIVE "+number+" population="+sync.Population.Value);
    }
    public void Stats(Soul s,string info){
        if(!net)return;
        bool first=me==null;me=s;connecting=0;
        if(first)Debug.Log("PROFILE received hp="+s.hp);
        if(!silent)OnProfile(first,info);
    }
    public void Cmd(Act act,int param=0,string value=""){if(sync&&sync.IsSpawned)sync.OrderRpc((byte)act,param,value);}
}
