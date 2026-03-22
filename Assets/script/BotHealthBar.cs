using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Floating health bar above each bot that always faces the camera.
/// Attach to the bot prefab. Assign the worldSpaceCanvas and healthSlider in Inspector.
/// </summary>
public class BotHealthBar : MonoBehaviour
{
    [Header("UI References")]
    public Canvas worldSpaceCanvas;
    public Slider healthSlider;
    public Image fillImage;

    [Header("Colors")]
    public Color fullHealthColor = Color.green;
    public Color lowHealthColor = Color.red;

    private Camera mainCamera;
    private int maxHealth = 11; // 1+2+3+3+1+1 total hits across all parts (simplified)
    private int currentHealth;

    void Start()
    {
        mainCamera = Camera.main;
        currentHealth = maxHealth;

        if (healthSlider)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = maxHealth;
        }

        if (worldSpaceCanvas)
            worldSpaceCanvas.worldCamera = mainCamera;
    }

    void LateUpdate()
    {
        // Always face camera (billboard effect)
        if (mainCamera && worldSpaceCanvas)
        {
            worldSpaceCanvas.transform.LookAt(mainCamera.transform);
            worldSpaceCanvas.transform.Rotate(0, 180f, 0);
        }
    }

    public void UpdateHealth(int newHealth)
    {
        currentHealth = Mathf.Max(0, newHealth);

        if (healthSlider)
            healthSlider.value = currentHealth;

        // Update color
        if (fillImage)
        {
            float t = (float)currentHealth / maxHealth;
            fillImage.color = Color.Lerp(lowHealthColor, fullHealthColor, t);
        }
    }
}
