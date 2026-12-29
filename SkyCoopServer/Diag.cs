using System;
using LiteNetLib;

namespace SkyCoopServer
{
    public static class Diag
    {
        public static bool Enabled = true;
        public static int Connections, Disconnects, Reconnects;

        class Snap { public long Sent, Recv, Loss, SentB, RecvB; }

        static readonly Snap s_Server = new Snap();
        static readonly Snap s_Client = new Snap();

        static string Stats(NetManager m, Snap s)
        {
            if (m == null) return "netmanager=null";
            NetStatistics st = m.Statistics;
            long sent = st.PacketsSent - s.Sent, recv = st.PacketsReceived - s.Recv, loss = st.PacketLoss - s.Loss;
            long sentB = st.BytesSent - s.SentB, recvB = st.BytesReceived - s.RecvB;
            s.Sent = st.PacketsSent; s.Recv = st.PacketsReceived; s.Loss = st.PacketLoss; s.SentB = st.BytesSent; s.RecvB = st.BytesReceived;
            return $"peers={m.ConnectedPeersCount} out={sent}p/{sentB / 1024}K in={recv}p/{recvB / 1024}K lost={loss}";
        }

        public static void ServerSummary(Server server)
        {
            if (!Enabled) return;
            Logger.Log(ConsoleColor.DarkGray, $"[diag] server {Stats(server != null ? server.m_Instance : null, s_Server)} flushed={PlayersDataManager.s_FlushedTransforms} radiusSkip={PlayersDataManager.s_SkippedByRadius} animalSync={DataStr.AnimalEntity.s_RelayedSyncs} animalCtl={DataStr.AnimalEntity.s_RelayedControl} handoffs={DataStr.AnimalEntity.s_Handoffs} conns={Connections} disc={Disconnects}");
            PlayersDataManager.s_FlushedTransforms = 0;
            PlayersDataManager.s_SkippedByRadius = 0;
            DataStr.AnimalEntity.s_RelayedSyncs = 0;
            DataStr.AnimalEntity.s_RelayedControl = 0;
            DataStr.AnimalEntity.s_Handoffs = 0;
        }

        public static void ClientSummary(NetManager manager, int ping, long MeshSent, long MeshRecv)
        {
            if (!Enabled) return;
            Logger.Log(ConsoleColor.Cyan, $"[diag] client {Stats(manager, s_Client)} ping={ping}ms meshOut={MeshSent} meshIn={MeshRecv} reconnects={Reconnects}");
        }

        public static void Net(string msg)
        {
            if (Enabled) Logger.Log(ConsoleColor.Gray, "[net] " + msg);
        }
    }
}
