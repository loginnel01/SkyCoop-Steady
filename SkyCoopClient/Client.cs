using Il2Cpp;
using LiteNetLib;
using LiteNetLib.Utils;
using SkyCoopClient;
using SkyCoopServer;
using System.Text.Unicode;

namespace SkyCoop
{
    public class Client : IDisposable
    {
        public static int m_ConnectPort = 37855;
        public static int m_LocalPort = 37856;
        public static int m_Protocol = 1;

        public class DelayedPackage
        {
            public int m_PackID = 0;
            public NetDataReader m_Reader = null;

            public DelayedPackage(int PackID, NetDataReader Reader)
            {
                m_PackID = PackID;
                m_Reader = Reader;
            }
        }

        public delegate void PacketHandler(NetDataReader Reader);
        public static Dictionary<int, PacketHandler> s_packetHandlers = new Dictionary<int, PacketHandler>()
        {
            { (int)Packet.Type.Welcome, ClientHandle.Welcome },
            { (int)Packet.Type.CFG, ClientHandle.ServerConfig },
            { (int)Packet.Type.ClientPosition, ClientHandle.ClientPosition },
            { (int)Packet.Type.ClientRotation, ClientHandle.ClientRotation },
            { (int)Packet.Type.ClientScene, ClientHandle.ClientSceneNotification },
            { (int)Packet.Type.ClientHoldigGear, ClientHandle.ClientHoldingGear },
            { (int)Packet.Type.ClientCrouch, ClientHandle.ClientCrouch },
            { (int)Packet.Type.ClientAction, ClientHandle.ClientAction },
            { (int)Packet.Type.ClientFire, ClientHandle.ClientFire },
            { (int)Packet.Type.ClientDamageOtherClient, ClientHandle.ClientDamagesMe },
            { (int)Packet.Type.ClientProjectile, ClientHandle.ClientProjectile },
            { (int)Packet.Type.KillFeedMessage, ClientHandle.KillFeedMessage },
            { (int)Packet.Type.ClientProjectileThrow, ClientHandle.ClientProjectileThrow },
            { (int)Packet.Type.ClientName, ClientHandle.ClientName },
            { (int)Packet.Type.ClientRequestRespawn, ClientHandle.ClientRequestRespawn },
            { (int)Packet.Type.ClientInjectedItem, ClientHandle.ClientInjectedItem },
            { (int)Packet.Type.ClientRemoveInjectedItem, ClientHandle.ClientRemoveInjectedItem },
            { (int)Packet.Type.ClientGettingDamage, ClientHandle.ClientGettingDamage },
            { (int)Packet.Type.ClientSendGear, ClientHandle.ClientSendGear },
            { (int)Packet.Type.ClientPickUpGear, ClientHandle.ClientPickUpGear },
            { (int)Packet.Type.ClientRemoveGear, ClientHandle.ClientRemoveGear },
            { (int)Packet.Type.ClientOpenableInteraction, ClientHandle.ClientOpenableInteraction },
            { (int)Packet.Type.ClientLockUnlocked, ClientHandle.ClientLockUnlocked },
            { (int)Packet.Type.ClientClothing, ClientHandle.ClientClothing },
            { (int)Packet.Type.ClientZoneUpdated, ClientHandle.ClientZoneUpdated },
            { (int)Packet.Type.ClientGameModeTimer, ClientHandle.ClientGameModeTimer },
            { (int)Packet.Type.ClientHUDSideBar, ClientHandle.ClientHUDSideBar },
            { (int)Packet.Type.ClientHUDSideBarUpdate, ClientHandle.ClientHUDSideBarUpdate },
            { (int)Packet.Type.ClientFreeze, ClientHandle.ClientFreeze },
            { (int)Packet.Type.ServerConfigUpdated, ClientHandle.ServerConfigUpdated },
            { (int)Packet.Type.ServerChangesMap, ClientHandle.ServerChangesMap },
            { (int)Packet.Type.ServerLeaders, ClientHandle.ServerLeaders },
            { (int)Packet.Type.ClientTryInteract, ClientHandle.ClientTryInteract },
            { (int)Packet.Type.ClientInVehicle, ClientHandle.ClientInVehicle },
            { (int)Packet.Type.ClientStatusMessage, ClientHandle.ClientStatusMessage },
            { (int)Packet.Type.ClientDeathPackAdded, ClientHandle.ClientDeathPackAdded },
            { (int)Packet.Type.ClientDeathPackRemoved, ClientHandle.ClientDeathPackRemoved },
            { (int)Packet.Type.ClientContainerOpen, ClientHandle.ClientContainerOpen },
            { (int)Packet.Type.ServerContainerDataArrived, ClientHandle.ServerContainerDataArrived },
            { (int)Packet.Type.ClientContainerStateUpdated, ClientHandle.ClientContainerStateUpdated },
            { (int)Packet.Type.ClientHUDTimerPrefix, ClientHandle.ClientHUDTimerPrefix },
            { (int)Packet.Type.ClientRespawnAsSpectator, ClientHandle.ClientRespawnAsSpectator },
            { (int)Packet.Type.ClientSpawnProp, ClientHandle.ClientSpawnProp },
            { (int)Packet.Type.ClientRemoveProp, ClientHandle.ClientRemoveProp },
            { (int)Packet.Type.ClientCardJoinGame, ClientHandle.ClientJoinGame },
            { (int)Packet.Type.ClientCardGameTurn, ClientHandle.ClientCardGameTurn },
            { (int)Packet.Type.ClientCardGamePokerUpdate, ClientHandle.ClientCardGamePokerUpdate },
            { (int)Packet.Type.ClientFishTalk, ClientHandle.ClientFishTalk },
            { (int)Packet.Type.ClientGetTier, ClientHandle.ClientGetTier },
            { (int)Packet.Type.ClientAssignSquad, ClientHandle.ClientAssignSquad },
            { (int)Packet.Type.ClientSquadHealth, ClientHandle.ClientSquadHealth },
            { (int)Packet.Type.ServerRequestSquadHealth, ClientHandle.ServerRequestSquadHealth },
            { (int)Packet.Type.ClientTilt, ClientHandle.ClientTilt },
            { (int)Packet.Type.ClientTransform, ClientHandle.ClientTransform },
            { (int)Packet.Type.ClientVehicleSeatResult, ClientHandle.ClientVehicleSeatResult },
            { (int)Packet.Type.ServerSquadEliminated, ClientHandle.ServerSquadEliminated },
            { (int)Packet.Type.ServerGearSpawnerMarker, ClientHandle.ServerGearSpawnerMarker },
            { (int)Packet.Type.ServerSquadMemberLeft, ClientHandle.ServerSquadMemberLeft },
            { (int)Packet.Type.ServerSquadResponce, ClientHandle.ServerSquadResponce },
            { (int)Packet.Type.ServerSquadCreated, ClientHandle.ServerSquadCreated },
            { (int)Packet.Type.ClientInviteToSquad, ClientHandle.ClientInviteToSquad },
            { (int)Packet.Type.ClientMoveProp, ClientHandle.ClientMoveProp },
            { (int)Packet.Type.ClientBloodLosses, ClientHandle.ClientBloodLosses },
            { (int)Packet.Type.ClientReviveRequest, ClientHandle.ClientReviveRequest },
            { (int)Packet.Type.ClientChatMessage, ClientHandle.ClientChatMessage },
            { (int)Packet.Type.ServerUpdateInGameTime, ClientHandle.ServerUpdateInGameTime },
            { (int)Packet.Type.ClientStartFire, ClientHandle.ClientStartFire },
            { (int)Packet.Type.ClientAddFuel, ClientHandle.ClientAddFuel },
            { (int)Packet.Type.ClientTakeTorch, ClientHandle.ClientTakeTorch },
            { (int)Packet.Type.ClientDismantleCampfire, ClientHandle.ClientDismantleCampfire },
            { (int)Packet.Type.ClientCharcoalCollect, ClientHandle.ClientCharcoalCollect },
            { (int)Packet.Type.ClientRequestFreeCookingSlot, ClientHandle.ClientRequestFreeCookingSlot },
            { (int)Packet.Type.ClientGearCookingInteration, ClientHandle.ClientGearCookingInteration },
            { (int)Packet.Type.ServerGearBeingCookedProgress, ClientHandle.ServerGearBeingCookedProgress },
            { (int)Packet.Type.ServerWaterRefund, ClientHandle.ServerWaterRefund },
            { (int)Packet.Type.ServerWeather, ClientHandle.ServerWeather },
            { (int)Packet.Type.ClientHarvest, ClientHandle.ClientHarvest },
            { (int)Packet.Type.ClientBreakDown, ClientHandle.ClientBreakDown },
            { (int)Packet.Type.ClientWaterSourceInteraction, ClientHandle.ClientWaterSourceInteraction },
            { (int)Packet.Type.ServerAnimalControlRequest, ClientHandle.ServerAnimalControlRequest },
            { (int)Packet.Type.ClientAnimalControlReply, ClientHandle.ClientAnimalControlReply },
            { (int)Packet.Type.ServerMeshPeers, ClientHandle.ServerMeshPeers },
            { (int)Packet.Type.ServerAnimalRemoved, ClientHandle.ServerAnimalRemoved },
            { (int)Packet.Type.ClientAnimalDamage, ClientHandle.ClientAnimalDamage },
            { (int)Packet.Type.ClientAnimalAddArrow, ClientHandle.ClientAnimalAddArrow },
            { (int)Packet.Type.ClientAnimalCorpse, ClientHandle.ClientAnimalCorpse },
        };

        public static void ExecutePacketEvent(int PacketID, NetDataReader Reader)
        {
            PacketHandler Handle;

            if (s_packetHandlers.TryGetValue(PacketID, out Handle))
            {
                Handle(Reader);
            }
        }

        public NetPacketProcessor m_PacketProcessor = new NetPacketProcessor();
        public EventBasedNetListener m_Listener;
        public NetManager m_Instance;
        public NetPeer m_HostEndPoint;
        public NetPeer m_MyEndPoint;
        public List<DelayedPackage> m_DelayedPackage = new List<DelayedPackage> { };
        public DataStr.ServerConfig m_Config = new DataStr.ServerConfig();
        public DataStr.GameRules m_Rules = new DataStr.GameRules();
        public float m_LastServerTime = 0;
        public int m_LastPing = -1;

        public bool m_IsReady = false;
        public int GetMyId()
        {
            if (m_MyEndPoint == null)
            {
                return -1;
            }
            return m_MyEndPoint.RemoteId;
        }


        public Client()
        {
            m_Listener = new EventBasedNetListener();
            m_Instance = new NetManager(m_Listener);
            m_Instance.DisconnectTimeout = 15000;
            m_Config = new DataStr.ServerConfig();

            m_Listener.NetworkErrorEvent += (fromPeer, error) =>
            {
                Logger.Log(ConsoleColor.Red, "Connection failed: " + error);
                MenuHook.RemovePleaseWait();
                MenuHook.DoOKMessage("Connection failed", error.ToString());
                m_IsReady = false;
                m_Instance.Stop();
                PlayersManager.DestoryPlayers();
            };
            m_Listener.NetworkLatencyUpdateEvent += (peer, ping) =>
            {
                m_LastPing = ping;
            };

            m_Listener.PeerDisconnectedEvent += (peer, message) =>
            {
                Logger.Log(ConsoleColor.Red, "Disconnected: " + message.Reason);

                string Message = "Unknown reason";

                if (message.Reason == DisconnectReason.RemoteConnectionClose)
                {
                    if(message.AdditionalData.RawData.Length > 0)
                    {
                        Message = System.Text.Encoding.UTF8.GetString(message.AdditionalData.RawData);
                    }
                    else
                    {
                        Message = "Server closed";
                    }
                }
                else
                {
                    switch (message.Reason)
                    {
                        case DisconnectReason.ConnectionFailed:
                            Message = "Wasn't able to connect to the server.";
                            break;
                        case DisconnectReason.Timeout:
                            Message = "Disconnected doe timeout.";
                            break;
                        case DisconnectReason.HostUnreachable:
                            Message = "Server is unreachable.";
                            break;
                        case DisconnectReason.NetworkUnreachable:
                            Message = "Network is unreachable.";
                            break;
                        case DisconnectReason.RemoteConnectionClose:
                            break;
                        case DisconnectReason.DisconnectPeerCalled:
                            Message = "Disconnected by my request.";
                            break;
                        case DisconnectReason.ConnectionRejected:
                            break;
                        case DisconnectReason.InvalidProtocol:
                            Message = "Invalid connection protocol.";
                            break;
                        case DisconnectReason.UnknownHost:
                            Message = "Unknown host.";
                            break;
                        case DisconnectReason.Reconnect:
                            Message = "Reconnect";
                            break;
                        case DisconnectReason.PeerToPeerConnection:
                            Message = "Peer to Peer Connection";
                            break;
                        case DisconnectReason.PeerNotFound:
                            Message = "Peer not found.";
                            break;
                        default:
                            break;
                    }
                }
                Logger.Log(ConsoleColor.Red, $"Disconnect reason: {message}");
                bool Reconnect = ShouldReconnect(message.Reason);
                if (Reconnect)
                {
                    s_NextReconnectAt = DateTime.UtcNow.AddSeconds(k_ReconnectDelaySeconds * (s_ReconnectAttempts + 1));
                    Diag.Net($"unexpected disconnect ({message.Reason}), reconnect {s_ReconnectAttempts + 1}/{k_MaxReconnectAttempts} in {k_ReconnectDelaySeconds * (s_ReconnectAttempts + 1):0} s");
                }
                Diag.Disconnects++;
                m_IsReady = false;
                PlayersManager.DestoryPlayers();
                m_Instance.Stop();
                if (ModMain.ClientVoice != null && ModMain.ClientVoice.m_IsReady)
                {
                    ModMain.ClientVoice.m_Instance.DisconnectAll();
                    ModMain.ClientVoice.m_Instance.Stop();
                    ModMain.ClientVoice.Dispose();
                    ModMain.ClientVoice = new ClientVoice();
                }
                Dispose();
                ModMain.Client = new Client();
                if (Reconnect)
                {
                    if (s_ReconnectAttempts == 0)
                    {
                        MenuHook.DoPleaseWait("Connection lost", "Reconnecting...");
                    }
                }
                else
                {
                    MenuHook.RemovePleaseWait();
                    MenuHook.OnDisconnected(Message);
                }
                if (uConsole.m_Instance == null)
                {
                    DebugConsole.ReimplementConsole();
                }
            };

            m_Listener.NetworkReceiveEvent += (fromPeer, dataReader, channel, deliveryMethod) =>
            {
                m_HostEndPoint = fromPeer;
                int PacketID = dataReader.GetInt();
                //SkyCoop.Logger.Log(ConsoleColor.Cyan, "PacketID " + PacketID);
                if (m_IsReady)
                {
                    ExecutePacketEvent(PacketID, dataReader);
                    dataReader.Recycle();
                    return;
                }
                else
                {
                    if (PacketID == 0 || PacketID == 1)
                    {
                        ExecutePacketEvent(PacketID, dataReader);
                        dataReader.Recycle();
                    }
                    else
                    {
                        m_DelayedPackage.Add(new DelayedPackage(PacketID, dataReader));
                        SkyCoop.Logger.Log(ConsoleColor.Yellow, "Pushing "+PacketID+" to delay");
                    }
                }
            };
        }

        public void Dispose()
        {
            m_IsReady = false;

            if(m_Instance != null)
            {
                m_Instance.Stop();
            }
            GC.Collect();
        }

        public string GetServerAddress()
        {
            if (m_IsReady)
            {
                return m_HostEndPoint.Address.ToString();
            }
            return "";
        }

        public void ProcessAllDelayedPackages()
        {
            for (int i = 0; i < m_DelayedPackage.Count; i++)
            {
                DelayedPackage Pack = m_DelayedPackage[i];
                SkyCoop.Logger.Log(ConsoleColor.Green, "Processing delayed package " + Pack.m_PackID);
                ExecutePacketEvent(Pack.m_PackID, Pack.m_Reader);
            }
            m_DelayedPackage.Clear();
        }

        public void SendToHost(NetDataWriter writer)
        {
            SendToHost(writer, DeliveryMethod.ReliableOrdered);
        }

        public void SendToHost(NetDataWriter writer, DeliveryMethod method)
        {
            if (m_Instance != null && m_HostEndPoint != null)
            {
                m_HostEndPoint.Send(writer, method);
            }
        }

        public void ConnectToServer(string address)
        {
            int Port = m_ConnectPort;
            string IP = "127.0.0.1";

            if (!string.IsNullOrEmpty(address))
            {
                if (address.Contains(":"))
                {
                    char seperator = Convert.ToChar(":");

                    string[] sliced = address.Split(seperator);
                    IP = sliced[0];
                    Port = int.Parse(sliced[1]);
                } else
                {
                    IP = address;
                    Port = m_ConnectPort;
                }
            }
            ConnectToServer(IP, Port);
        }

        public const int k_MaxReconnectAttempts = 5;
        public const float k_ReconnectDelaySeconds = 3f;
        public static string s_LastIp = "";
        public static int s_LastPort;
        public static string s_LastKey = "";
        public static bool s_Reconnecting = false;
        public static bool s_WasConnected = false;
        public static int s_ReconnectAttempts = 0;
        public static DateTime s_NextReconnectAt = DateTime.MinValue;

        public static bool ShouldReconnect(DisconnectReason Reason)
        {
            if (!s_WasConnected || string.IsNullOrEmpty(s_LastIp)) return false;
            switch (Reason)
            {
                case DisconnectReason.DisconnectPeerCalled:
                case DisconnectReason.RemoteConnectionClose:
                case DisconnectReason.InvalidProtocol:
                case DisconnectReason.ConnectionRejected:
                case DisconnectReason.PeerNotFound:
                    return false;
                default:
                    return true;
            }
        }

        public static void TickReconnect()
        {
            if (ModMain.Client == null) return;

            if (ModMain.Client.m_IsReady)
            {
                if (!s_WasConnected)
                {
                    s_WasConnected = true;
                    s_ReconnectAttempts = 0;
                    s_NextReconnectAt = DateTime.MinValue;
                }
                return;
            }

            if (s_NextReconnectAt == DateTime.MinValue || DateTime.UtcNow < s_NextReconnectAt) return;
            s_NextReconnectAt = DateTime.MinValue;

            if (s_ReconnectAttempts >= k_MaxReconnectAttempts)
            {
                Logger.Log(ConsoleColor.Red, $"[net] reconnect to {s_LastIp}:{s_LastPort} gave up after {s_ReconnectAttempts} attempts");
                s_ReconnectAttempts = 0;
                s_WasConnected = false;
                MenuHook.RemovePleaseWait();
                MenuHook.OnDisconnected("Connection lost, " + k_MaxReconnectAttempts + " reconnect attempts failed");
                return;
            }

            s_ReconnectAttempts++;
            Diag.Reconnects++;
            Logger.Log(ConsoleColor.Yellow, $"[net] reconnect attempt {s_ReconnectAttempts}/{k_MaxReconnectAttempts} to {s_LastIp}:{s_LastPort}");
            s_Reconnecting = true;
            ModMain.Client.ConnectToServer(s_LastIp, s_LastPort, s_LastKey);
            s_Reconnecting = false;
            MenuHook.RemovePleaseWait();
            MenuHook.DoPleaseWait("Connection lost", $"Reconnecting, attempt {s_ReconnectAttempts} of {k_MaxReconnectAttempts} to {s_LastIp}:{s_LastPort}...");
        }

        public void ConnectToServer(string ip, int port, string key = Packet.c_Key)
        {
            if (!s_Reconnecting)
            {
                s_LastIp = ip;
                s_LastPort = port;
                s_LastKey = key;
                s_ReconnectAttempts = 0;
                s_WasConnected = false;
                s_NextReconnectAt = DateTime.MinValue;
            }
            Diag.Net($"connecting to {ip}:{port}" + (s_Reconnecting ? " (reconnect)" : ""));
            SkyCoopClient.PeerMesh.Start();
            if (!s_Reconnecting)
            {
                MenuHook.DoPleaseWait("Connecting...", "Trying to connect to "+ip+":"+port);
            }
            Logger.Log($"Trying to connect to {ip}:{port} with key: {key}");
            Logger.Log("m_Instance.DisconnectTimeout "+ m_Instance.DisconnectTimeout);
            m_Instance.Start();
            m_MyEndPoint = m_Instance.Connect(ip, port, key);
        }

        public void ConnectToServerVoice(int port)
        {
            ModMain.ClientVoice = new SkyCoopClient.ClientVoice();
            ModMain.ClientVoice.Connect(ModMain.Client.m_HostEndPoint.Address, port);
        }
    }
}
