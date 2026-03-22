using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Optional gun visual controller.
/// Attach to the gun GameObject in the HUD (UI Canvas in world space or Screen Space Overlay).
/// </summary>
public class GunController : MonoBehaviour
{
    [Header("Muzzle Flash")]
    public GameObject muzzleFlash;
    public float flashDuration = 0.05f;

    [Header("Recoil Animation")]
    public RectTransform gunImage;  // The gun UI image RectTransform
    public Vector2 recoilOffset = new Vector2(0, -20f);
    public float recoilSpeed = 15f;
    public float returnSpeed = 8f;

    private Vector2 originalPosition;
    private Vector2 targetPosition;
    private bool recoiling = false;

    void Start()
    {
        if (gunImage)
            originalPosition = gunImage.anchoredPosition;

        if (muzzleFlash)
            muzzleFlash.SetActive(false);
    }

    void Update()
    {
        // Smooth return from recoil
        if (gunImage)
        {
            if (recoiling)
            {
                gunImage.anchoredPosition = Vector2.Lerp(
                    gunImage.anchoredPosition, targetPosition, recoilSpeed * Time.deltaTime);

                if (Vector2.Distance(gunImage.anchoredPosition, targetPosition) < 0.5f)
                    recoiling = false;
            }
            else
            {
                gunImage.anchoredPosition = Vector2.Lerp(
                    gunImage.anchoredPosition, originalPosition, returnSpeed * Time.deltaTime);
            }
        }
    }

    public void PlayShootAnimation()
    {
        // Recoil
        if (gunImage)
        {
            targetPosition = originalPosition + recoilOffset;
            recoiling = true;
        }

        // Muzzle flash
        if (muzzleFlash)
            StartCoroutine(ShowMuzzleFlash());
    }

    IEnumerator ShowMuzzleFlash()
    {
        muzzleFlash.SetActive(true);
        yield return new WaitForSeconds(flashDuration);
        muzzleFlash.SetActive(false);
    }
}
