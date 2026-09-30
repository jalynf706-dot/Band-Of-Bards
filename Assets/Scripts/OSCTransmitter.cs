using UnityEngine;
using extOSC;

public class LocalLoopbackTest : MonoBehaviour
{
    public OSCTransmitter transmitter;

    private float timer;

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer >= 1f)
        {
            timer = 0f;

            var message = new OSCMessage("/test");
            message.AddValue(OSCValue.Int(1));

            transmitter.Send(message);

            Debug.Log("Sent /test");
        }
    }
}