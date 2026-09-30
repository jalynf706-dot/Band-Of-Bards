using UnityEngine;
using extOSC;

public class OSCReceiverTest : MonoBehaviour
{
    public OSCReceiver receiver;

    private void Start()
    {
        Debug.Log("Receiver started");

        receiver.Bind("*", message =>
        {
            Debug.Log("Address: " + message.Address);
        });
    }

    private void HandleMessage(OSCMessage message)
    {
        Debug.Log("Address: " + message.Address);
    }
}