# Vạn Giới • dedicated realm

One Windows headless authority, at most 50 clients per process. Desktop and mobile need a small GameObject stack, so use Netcode for GameObjects with Unity Transport and a direct IPv4 address. No hosted lobby, Cloud project, port mapping, or account dependency. Use only on a trusted network. A device ticket is a save slot, with no transport encryption or identity service.

## Evidence and preflight
- ProjectSettings/ProjectVersion.txt `m_EditorVersion: 6000.7.1f1`
- Packages/manifest.json `"com.unity.netcode.gameobjects": "2.14.0"`. Packages/packages-lock.json com.unity.transport `"version": "6.7.0"`.
- Local NGO Runtime/Core/NetworkManager.cs `public bool StartServer()`, `public bool StartClient()`, `public void AddNetworkPrefab(GameObject prefab) => PrefabHandler.AddNetworkPrefab(prefab);`
- Runtime/Transports/UTP/UnityTransport.cs `public void SetConnectionData(string ipv4Address, ushort port, string listenAddress = null)`. Runtime/Core/NetworkObject.cs `public void Spawn(bool destroyWithScene = false)`. Runtime/NetworkVariable/NetworkVariable.cs `public class NetworkVariable<T> : NetworkVariableBase`. Runtime/Configuration/NetworkConfig.cs `public uint TickRate = 30;`.
- Local package guidance reviewed in components/core/networkobject.md, basics/networkvariable.md, terms-concepts/network-topologies.md, advanced-topics/message-system/rpc.md, advanced-topics/client-anticipation.md, learn/dealing-with-latency.md and ngo-transports.md.
- CLI netcode.gameobjects audit unavailable in this installation. Checked the single Resources/RealmSync prefab and single population variable in Editor. Loopback Play probe port 29119 started listening, spawned the prefab and read back 7 at 20 Hz with zero console errors/warnings. Plan to verify actual standalone processes on loopback rather than rely on editor clones.

## Contract
Unity Transport UDP 7777, server tick 20 Hz. Only the server changes player stats, positions, quest flags, damage, drops and saves. RPC sender determines the actor. Unreliable movement expires. Reliable actions are throttled with server cooldowns. Send spatially filtered snapshots at 10 Hz with a target under 1 KiB including self, plus reliable private profile updates. Interpolate client sprites. Server persists characters and sect membership. Risks include latency, loss, untrusted networks, save storage growth and contention in crowded zones. No WAN or 50-device capacity claim.
