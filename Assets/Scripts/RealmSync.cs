using Unity.Netcode;
public sealed partial class RealmSync:NetworkBehaviour
{
    public NetworkVariable<int> Population=new NetworkVariable<int>(0);
}
