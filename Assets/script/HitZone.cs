using UnityEngine;

/// <summary>
/// Attach this to every body part collider on the bot prefab.
/// Set the bodyPart field in Inspector to match which part it is.
/// </summary>
public class HitZone : MonoBehaviour
{
    [Header("Body Part Type")]
    public BodyPart bodyPart = BodyPart.Chest;

    [Header("Hit Flash (optional)")]
    public Renderer partRenderer;
    public Color hitColor = Color.red;
    private Color originalColor;
    private bool flashing = false;

    void Start()
    {
        if (partRenderer == null)
            partRenderer = GetComponent<Renderer>();

        if (partRenderer != null)
            originalColor = partRenderer.material.color;
    }

    public void TakeHit()
    {
        // Find parent BotController
        BotController bot = GetComponentInParent<BotController>();
        if (bot != null)
        {
            bot.OnBodyPartHit(bodyPart);
        }

        // Flash effect
        if (!flashing && partRenderer != null)
        {
            StartCoroutine(FlashRed());
        }
    }

    System.Collections.IEnumerator FlashRed()
    {
        flashing = true;
        if (partRenderer)
            partRenderer.material.color = hitColor;

        yield return new WaitForSeconds(0.1f);

        if (partRenderer)
            partRenderer.material.color = originalColor;

        flashing = false;
    }
}
