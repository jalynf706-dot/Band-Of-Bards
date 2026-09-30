using UnityEngine;
using extOSC;

public class OSCTestSender : MonoBehaviour
{
    public OSCTransmitter transmitter;

    private void Start()
    {
        Debug.Log("Start() called");

        OSCMessage message = new OSCMessage("/test");
        message.AddValue(OSCValue.Int(1));

        transmitter.Send(message);

        Debug.Log("Sent /test");
    }
}