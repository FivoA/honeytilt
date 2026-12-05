using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace NetworkController
{
    public class ControllerStateBuffer : MonoBehaviour
    {
        [SerializeField] private WebSocketConnector connector;

        public Vector2 Player1Tilt { get; private set; }
        public Vector2 Player2Tilt { get; private set; }

        private void OnEnable()
        {
            if (connector != null)
            {
                connector.OnPacketReceived += HandlePacket;
                connector.OnConnectionStateChanged += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            if (connector != null)
            {
                connector.OnPacketReceived -= HandlePacket;
                connector.OnConnectionStateChanged -= HandleStateChanged;
            }
        }

        private void HandlePacket(ControllerInputPacket packet)
        {
            Vector2 tilt = new Vector2(packet.x, packet.y);

            if (packet.p == 1)
            {
                Player1Tilt = tilt;
            }
            else if (packet.p == 2)
            {
                Player2Tilt = tilt;
            }
        }

        private void HandleStateChanged(ConnectionState state)
        {
            if (state != ConnectionState.Connected)
            {
                Player1Tilt = Vector2.zero;
                Player2Tilt = Vector2.zero;
            }
        }

        private void FixedUpdate()
        {
            print(Player1Tilt + " player 1 tilt");
            print(Player2Tilt + " player 2 tilt");
        }
    }
}