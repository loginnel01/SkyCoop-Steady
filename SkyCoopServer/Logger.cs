
namespace SkyCoopServer
{
    public class Logger
    {
        public struct LogData
        {
            public ConsoleColor m_Color = ConsoleColor.White;
            public string m_Message;
            public LogData(ConsoleColor Color, string Message)
            {
                m_Color = Color;
                m_Message = Message;
            }
            public LogData(string Message)
            {
                m_Message = Message;
            }
        }

        static string s_LastMessage = "";
        static DateTime s_LastAt = DateTime.MinValue;
        static int s_Suppressed = 0;

        static bool Pass(string Message)
        {
            if (string.IsNullOrEmpty(Message)) return true;
            DateTime Now = DateTime.UtcNow;
            if (Message == s_LastMessage && (Now - s_LastAt).TotalSeconds < 3.0)
            {
                s_Suppressed++;
                if (s_Suppressed >= 200)
                {
                    s_Suppressed = 0;
                    Server.OnLog(new LogData(ConsoleColor.DarkGray, "[log] 200 identical lines suppressed"));
                }
                return false;
            }
            s_LastMessage = Message;
            s_LastAt = Now;
            return true;
        }

        public static void Log(ConsoleColor Color, string Message)
        {
            if (Pass(Message)) Server.OnLog(new LogData(Color, Message));
        }
        public static void Log(string Message)
        {
            if (Pass(Message)) Server.OnLog(new LogData(Message));
        }
    }
}
