using WebSocketSharp;
using WebSocketSharp.Server;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PPPredictor.WebSocket
{
    internal class WebSocketOverlayServer
    {
        private WebSocketServer server;
        private readonly object sendLock = new object();
        private readonly LinkedList<(Func<string> Serialize, bool Replaceable)> pending = new LinkedList<(Func<string>, bool)>();
        private bool sending, closed;

        public bool HasClients => server?.WebSocketServices["/socket"]?.Sessions.Count > 0;

        public void StartSocket()
        {
            server = new WebSocketServer($"ws://0.0.0.0:{Plugin.ProfileInfo.StreamOverlayPort}");
            server.AddWebSocketService<PPPreditorWS>("/socket");
            server.Start();
        }

        public void CloseSocket()
        {
            lock (sendLock)
            {
                closed = true;
                pending.Clear();
            }
            server.Stop();
        }

        public void SendData(Func<string> serialize, bool replaceable = false)
        {
            lock (sendLock)
            {
                if (closed) return;
                // Lifecycle events delimit the ranges in which gameplay updates can be merged.
                if (replaceable && pending.Last != null && pending.Last.Value.Replaceable)
                    pending.Last.Value = (serialize, true);
                else
                    pending.AddLast((serialize, replaceable));
                if (sending) return;
                sending = true;
                _ = Task.Run(Drain);
            }
        }

        private void Drain()
        {
            while (true)
            {
                Func<string> serialize;
                lock (sendLock)
                {
                    if (pending.First == null)
                    {
                        sending = false;
                        return;
                    }
                    serialize = pending.First.Value.Serialize;
                    pending.RemoveFirst();
                }
                try
                {
                    var sessions = server.WebSocketServices["/socket"]?.Sessions;
                    if (sessions?.Count > 0) sessions.Broadcast(serialize());
                }
                catch (Exception ex)
                {
                    Plugin.ErrorPrint($"Overlay send failed: {ex.Message}");
                }
            }
        }
    }

    internal class PPPreditorWS : WebSocketBehavior
    {
        protected override void OnMessage(MessageEventArgs e)
        {
        }
    }
}
