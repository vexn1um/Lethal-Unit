using UnityEngine;

public class RoomTrigger : MonoBehaviour
{
    public StorageDoor storageDoor; 

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Игрок зашел ВНУТРЬ комнаты");
            storageDoor.isPlayerInsideRoom = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Игрок ВЫШЕЛ из комнаты");
            storageDoor.isPlayerInsideRoom = false;
        }
    }
}