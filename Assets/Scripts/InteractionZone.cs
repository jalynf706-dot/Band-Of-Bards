using UnityEngine;

public class InteractionZone : MonoBehaviour
{
    [SerializeField]
    private string locationName;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Entered " + locationName);
        }
    }
}