using UnityEngine;
using extOSC;

public class OSCReceiverTest : MonoBehaviour
{
    public OSCReceiver receiver;

    private void Start()
    {
        Debug.Log("Receiver started");

        Debug.Log("Receiver Port: " + receiver.LocalPort);

        receiver.Bind("/test", ReceivedTest);
    }

    private void ReceivedTest(OSCMessage message)
    {
        Debug.Log("RECEIVED /test");
    }
}