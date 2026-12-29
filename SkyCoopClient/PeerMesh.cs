using System;
using System.Collections.Generic;
using System.Net;
using LiteNetLib;
using LiteNetLib.Utils;
using SkyCoop;
using SkyCoopServer;

namespace SkyCoopClient
{
    public static class PeerMesh
    {
        public const int c_MeshPort = 37866;
        public static NetManager m_Instance;
        public static int s_Token = 0;
        public static readonly Dictionary<int, IPEndPoint> s_Peers = new Dictionary<int, IPEndPoint>();
        public static long s_Sent = 0;
        public static long s_Recv = 0;
        public static long s_Rejected = 0;
        static EventBasedNetListener s_Listener;

        public static void Start()
        {
            if (m_Instance != null) return;

            s_Listener = new EventBasedNetListener();
            s_Listener.NetworkReceiveUnconnectedEvent += (IPEndPoint from, NetPacketReader reader, UnconnectedMessageType type) =>
            {
                if (type != UnconnectedMessageType.BasicMessage) return;
                try
                {
                    if (reader.GetInt() != s_Token)
                    {
                        s_Rejected++;
                        return;
                    }
                    int PacketID = reader.GetInt();
                    if (PacketID == (int)Packet.Type.ClientAnimalControlReply)
                    {
                        s_Recv++;
                        ClientHandle.ParseAnimalSync(reader);
                    }
                }
                catch (Exception e)
                {
                    SkyCoopServer.Diag.Net("mesh datagram dropped: " + e.Message);
                }
            };

            m_Instance = new NetManager(s_Listener);
            m_Instance.UnconnectedMessagesEnabled = true;
            if (m_Instance.Start(c_MeshPort))
            {
                SkyCoopServer.Diag.Net($"mesh listening on udp {c_MeshPort}");
            }
            else
            {
                SkyCoopServer.Diag.Net($"mesh could not bind udp {c_MeshPort}, host relay only");
                m_Instance = null;
            }
        }

        public static void UpdatePeers(int Token, List<(int Id, string Ip)> Entries)
        {
            s_Token = Token;
            s_Peers.Clear();
            foreach ((int Id, string Ip) in Entries)
            {
                string Address = Ip;
                if (string.IsNullOrEmpty(Address)) Address = SkyCoop.Client.s_LastIp;
                if (string.IsNullOrEmpty(Address)) continue;
                if (IPAddress.TryParse(Address, out IPAddress Addr))
                {
                    s_Peers[Id] = new IPEndPoint(Addr, c_MeshPort);
                }
            }
            SkyCoopServer.Diag.Net($"mesh peers: {s_Peers.Count}");
        }

        public static void SendAnimalSync(NetDataWriter Writer, int TargetPlayer)
        {
            if (m_Instance == null || s_Token == 0) return;
            if (!s_Peers.TryGetValue(TargetPlayer, out IPEndPoint Ep)) return;

            m_Instance.SendUnconnectedMessage(Writer, Ep);
            s_Sent++;
        }
    }
}
