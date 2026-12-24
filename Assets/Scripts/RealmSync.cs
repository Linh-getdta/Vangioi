using Unity.Netcode;
// Đồng bộ số người trực tuyến từ máy chủ sang các client.
public sealed partial class RealmSync:NetworkBehaviour
{
    public NetworkVariable<int> Population=new NetworkVariable<int>(0);
}
