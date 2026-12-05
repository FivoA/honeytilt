using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace NetworkController
{

    [Serializable]
    public struct ControllerInputPacket
    {
        public int p; // Spieler-ID (z. B. 1 oder 2)
        public float x; // Normierter X-Wert
        public float y; // Normierter Y-Wert
    }

    public enum ConnectionState
    {
        Disconnected,
        Connecting,
        Connected
    }

    public class WebSocketConnector : MonoBehaviour
    {
        [Header("Verbindung")] [SerializeField]
        private string serverUrl = "ws://31.70.91.191:8080";

        [SerializeField] private string clientRoleMessage = "{\"role\":\"unity\"}";
        [SerializeField] private float reconnectDelaySeconds = 1.5f;
        [SerializeField] private bool autoConnectOnStart = true;

        public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
        public bool IsConnected => State == ConnectionState.Connected;

        public event Action<ConnectionState> OnConnectionStateChanged;
        public event Action<ControllerInputPacket> OnPacketReceived;
        public event Action<string> OnRawMessageReceived;

        private ClientWebSocket _socket;
        private CancellationTokenSource _cts;
        private readonly ConcurrentQueue<string> _incomingQueue = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<byte[]> _outgoingQueue = new ConcurrentQueue<byte[]>();

        void Start()
        {
            if (autoConnectOnStart)
            {
                Connect();
            }
        }
        
        public void Connect(string overrideUrl = null)
        {
            if (!string.IsNullOrWhiteSpace(overrideUrl))
            {
                serverUrl = overrideUrl;
            }

            Disconnect();

            _cts = new CancellationTokenSource();
            _ = RunConnectionLoopAsync(serverUrl, _cts.Token);
        }
        
        public void Disconnect()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }

            DisposeSocket();
            SetState(ConnectionState.Disconnected);
        }

        public void SendText(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            _outgoingQueue.Enqueue(Encoding.UTF8.GetBytes(message));
        }

        private async Task RunConnectionLoopAsync(string url, CancellationToken ct)
        {
            Uri uri = new Uri(url);

            while (!ct.IsCancellationRequested)
            {
                SetState(ConnectionState.Connecting);
                DisposeSocket();
                _socket = new ClientWebSocket();

                try
                {
                    await _socket.ConnectAsync(uri, ct);
                    SetState(ConnectionState.Connected);

                    if (!string.IsNullOrEmpty(clientRoleMessage))
                    {
                        byte[] helloBytes = Encoding.UTF8.GetBytes(clientRoleMessage);
                        await _socket.SendAsync(
                            new ArraySegment<byte>(helloBytes),
                            WebSocketMessageType.Text,
                            true,
                            ct
                        );
                    }

                    Task receiveTask = ReceiveLoopAsync(_socket, ct);
                    Task sendTask = SendLoopAsync(_socket, ct);

                    await Task.WhenAny(receiveTask, sendTask);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[WebSocket] Verbindung fehlgeschlagen: {ex.Message}");
                }
                finally
                {
                    DisposeSocket();
                    if (!ct.IsCancellationRequested)
                    {
                        SetState(ConnectionState.Disconnected);
                    }
                }

                if (!ct.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(reconnectDelaySeconds), ct);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }

            SetState(ConnectionState.Disconnected);
        }

        private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken ct)
        {
            byte[] buffer = new byte[2048];
            StringBuilder messageBuilder = new StringBuilder();

            while (!ct.IsCancellationRequested && socket.State == WebSocketState.Open)
            {
                WebSocketReceiveResult result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    ct
                );

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Closing",
                        CancellationToken.None
                    );
                    break;
                }

                messageBuilder.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));

                if (result.EndOfMessage)
                {
                    string completeMessage = messageBuilder.ToString();
                    messageBuilder.Clear();
                    _incomingQueue.Enqueue(completeMessage);
                }
            }
        }

        private async Task SendLoopAsync(ClientWebSocket socket, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && socket.State == WebSocketState.Open)
            {
                if (_outgoingQueue.TryDequeue(out byte[] payload))
                {
                    await socket.SendAsync(
                        new ArraySegment<byte>(payload),
                        WebSocketMessageType.Text,
                        true,
                        ct
                    );
                }
                else
                {
                    await Task.Delay(10, ct);
                }
            }
        }

        private void Update()
        {
            while (_incomingQueue.TryDequeue(out string rawMessage))
            {
                OnRawMessageReceived?.Invoke(rawMessage);

                if (TryParsePacket(rawMessage, out ControllerInputPacket packet))
                {
                    OnPacketReceived?.Invoke(packet);
                }
            }
        }

        private static bool TryParsePacket(string json, out ControllerInputPacket packet)
        {
            packet = default;
            if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{"))
            {
                return false;
            }

            try
            {
                packet = JsonUtility.FromJson<ControllerInputPacket>(json);
                return packet.p == 1 || packet.p == 2;
            }
            catch
            {
                return false;
            }
        }

        private void SetState(ConnectionState nextState)
        {
            if (State == nextState) return;
            State = nextState;
            OnConnectionStateChanged?.Invoke(nextState);
        }

        private void DisposeSocket()
        {
            if (_socket != null)
            {
                try
                {
                    _socket.Dispose();
                }
                catch
                {
                    // Ignorieren beim Aufräumen
                }
                _socket = null;
            }
        }

        private void OnDisable()
        {
            Disconnect();
        }

        private void OnDestroy()
        {
            Disconnect();
        }
        
    }

}
