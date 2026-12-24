using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

public sealed partial class WorldGame {
    // Kết nối Unity Multiplayer/Relay cho máy chủ và client Trái Đất.
    const string EarthName="VanGioi-Earth-v21";
    // Public host identifier, not a sign-in token. Reject unrelated sessions with the same display name.
    const string Owner="0nlLttlARjAl7RwSMSAvv1G72zMH";
    ISession planet;
    int generation;
    bool earthMode,joiningEarth;

    // Sessions own Relay. This handler owns NGO start-up, preserving StartServer
    // and avoiding an extra local player in the dedicated world.
    sealed class Adapter:INetworkHandler {
        // Chuyển cấu hình Relay của session sang Unity Transport.
        readonly WorldGame game;
        readonly int version;
        public Adapter(WorldGame g,int n){game=g;version=n;}
        public Task StartAsync(NetworkConfiguration config){
            if(!game||version!=game.generation||!game.net)throw new OperationCanceledException();
            game.net.GetComponent<UnityTransport>().SetRelayServerData(config.RelayServerData);
            if(game.dedicated)game.Listen();
            else if(!game.net.StartClient())throw new InvalidOperationException("Relay client failed");
            return Task.CompletedTask;
        }
        public Task StopAsync(){
            if(game&&version==game.generation&&game.net&&game.net.IsListening&&!game.net.ShutdownInProgress)
                game.net.Shutdown();
            return Task.CompletedTask;
        }
    }
    static async Task ExitSession(ISession s,bool hosting){
        if(s==null)return;
        try{if(hosting&&s.IsHost)await s.AsHost().DeleteAsync();else await s.LeaveAsync();}
        catch(Exception e){Debug.LogWarning("Earth leave "+e.GetType().Name);}
    }
    void ClearEarth(){
        generation++;
        var session=planet;planet=null;
        if(session!=null)_=ExitSession(session,dedicated);
    }
    async void GoEarth(){
        // Khởi tạo dịch vụ, xác thực ẩn danh rồi tạo hoặc tham gia session.
        int current=++generation;
        joiningEarth=true;
        string fail="Chưa kết nối được Unity Cloud";
        try{
            if(UnityServices.State!=ServicesInitializationState.Initialized){
                var init=new InitializationOptions();
                init.SetProfile(dedicated?"earthhost":Arg("--guest")!=null?"earthtest":"earthguest");
                await UnityServices.InitializeAsync(init);
            }
            var auth=AuthenticationService.Instance;
            if(!auth.IsSignedIn)await auth.SignInAnonymouslyAsync();
            if(!this||generation!=current)return;
            if(dedicated)PlayerPrefs.Save();
            var handler=new Adapter(this,current);
            ISession s;
            if(dedicated){
                if(Owner!=auth.PlayerId)throw new InvalidOperationException("Earth is bound to a different installation");
                var opts=new SessionOptions{Name=EarthName,MaxPlayers=Realm.Limit+1,IsPrivate=false,IsLocked=false}
                    .WithRelayNetwork().WithNetworkHandler(handler);
                s=await MultiplayerService.Instance.CreateSessionAsync(opts);
            }else{
                fail="Chưa tìm thấy Trái Đất • kiểm tra máy chủ";
                var found=await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions{Count=100});
                if(!this||current!=generation)return;
                var target=found.Sessions.Where(p=>p.Name==EarthName&&p.HostId==Owner).OrderByDescending(p=>p.Created).FirstOrDefault();
                if(target==null)throw new InvalidOperationException("Earth not listed");
                if(target.AvailableSlots<=0||target.IsLocked){fail="Trái Đất đã đầy";throw new InvalidOperationException("Full");}
                var opts=new JoinSessionOptions().WithNetworkHandler(handler);
                fail="Không vào được Trái Đất • hãy thử lại";
                s=await MultiplayerService.Instance.JoinSessionByIdAsync(target.Id,opts);
            }
            if(!this||current!=generation){await ExitSession(s,dedicated);return;}
            planet=s;
            s.Deleted+=()=>SessionEnded(current);s.RemovedFromSession+=()=>SessionEnded(current);
            if(dedicated)Debug.Log("EARTH ONLINE • 50 places • "+s.Name);
            else Debug.Log("EARTH SESSION JOINED");
        }catch(Exception ex){
            if(!this||current!=generation)return;
            Debug.LogWarning("Earth connect "+ex.GetType().Name+" • "+ex.Message);
            if(dedicated){Debug.LogError("EARTH OFFLINE");Application.Quit(3);}
            else Drop(fail);
        }finally{if(this)joiningEarth=false;}
    }
    void SessionEnded(int token){
        if(!this||token!=generation)return;
        if(dedicated)Application.Quit(3);else Drop("Trái Đất đã ngắt kết nối");
    }
}
