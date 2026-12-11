using AudioSystem;
using UnityEngine;

public class PickableItem : MonoBehaviour
{
    public int amount = 1;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.TryGetComponent(out PlayerController player)) return;

        player.addPickable(amount);
        AudioEventBus.RaiseCollectiblePicked(transform.position, amount);
        Destroy(this.gameObject);
    }
}
