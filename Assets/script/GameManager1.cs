using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using TMPro;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("AR Components")]
    public ARPlaneManager arPlaneManager;
    public ARRaycastManager arRaycastManager;
    public Camera arCamera;

    [Header("Spawning")]
    public GameObject botPrefab;
    public float spawnInterval = 3f;
    public float spawnDistance = 2.5f;
    public float spawnAngleRange = 40f; // degrees left/right from camera forward
    public int maxBots = 5;

    [Header("UI")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI healthText;
    public TextMeshProUGUI statusText;
    public Image crosshairImage;
    public GameObject gameOverPanel;
    public TextMeshProUGUI finalScoreText;

    [Header("Gun Settings")]
    public int maxAmmo = 30;
    public float reloadTime = 2f;
    public float fireRate = 0.2f;
    public AudioSource gunAudioSource;
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip emptySound;

    // Private state
    private int score = 0;
    private int currentAmmo;
    private int playerHealth = 100;
    private bool isReloading = false;
    private float nextFireTime = 0f;
    private bool gameActive = false;
    private List<GameObject> activeBots = new List<GameObject>();
    private Coroutine spawnCoroutine;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        currentAmmo = maxAmmo;
        UpdateUI();
        statusText.text = "Move phone to detect floor, then tap to start!";
        gameOverPanel.SetActive(false);
    }

    void Update()
    {
        if (!gameActive) return;

        HandleShooting();
        UpdateUI();
    }

    void HandleShooting()
    {
        // Touch input for shooting
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                TryShoot();
            }
        }

        // Keyboard for editor testing
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TryShoot();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            StartReload();
        }
    }

    void TryShoot()
    {
        if (isReloading)
        {
            statusText.text = "Reloading...";
            return;
        }

        if (currentAmmo <= 0)
        {
            if (gunAudioSource && emptySound)
                gunAudioSource.PlayOneShot(emptySound);
            StartReload();
            return;
        }

        if (Time.time < nextFireTime) return;

        nextFireTime = Time.time + fireRate;
        currentAmmo--;

        if (gunAudioSource && shootSound)
            gunAudioSource.PlayOneShot(shootSound);

        // Raycast from center of screen
        Ray ray = arCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 50f))
        {
            HitTarget(hit);
        }

        // Muzzle flash effect
        StartCoroutine(FlashCrosshair());

        if (currentAmmo == 0)
            StartReload();
    }

    void HitTarget(RaycastHit hit)
    {
        // Check what body part was hit
        HitZone hitZone = hit.collider.GetComponent<HitZone>();
        if (hitZone != null)
        {
            hitZone.TakeHit();
        }
    }

    IEnumerator FlashCrosshair()
    {
        if (crosshairImage)
        {
            crosshairImage.color = Color.red;
            yield return new WaitForSeconds(0.05f);
            crosshairImage.color = Color.white;
        }
    }

    void StartReload()
    {
        if (!isReloading && currentAmmo < maxAmmo)
        {
            StartCoroutine(Reload());
        }
    }

    IEnumerator Reload()
    {
        isReloading = true;
        statusText.text = "Reloading...";

        if (gunAudioSource && reloadSound)
            gunAudioSource.PlayOneShot(reloadSound);

        yield return new WaitForSeconds(reloadTime);

        currentAmmo = maxAmmo;
        isReloading = false;
        statusText.text = "";
    }

    public void StartGame()
    {
        gameActive = true;
        score = 0;
        playerHealth = 100;
        currentAmmo = maxAmmo;
        gameOverPanel.SetActive(false);
        statusText.text = "";
        spawnCoroutine = StartCoroutine(SpawnBots());
    }

    IEnumerator SpawnBots()
    {
        while (gameActive)
        {
            yield return new WaitForSeconds(spawnInterval);

            // Clean up null bots
            activeBots.RemoveAll(b => b == null);

            if (activeBots.Count < maxBots)
            {
                SpawnBot();
            }
        }
    }

    void SpawnBot()
    {
        if (arCamera == null || botPrefab == null) return;

        // Calculate spawn position in front of camera within angle range
        float randomAngle = Random.Range(-spawnAngleRange, spawnAngleRange);
        Vector3 cameraForward = arCamera.transform.forward;
        cameraForward.y = 0; // Keep horizontal
        cameraForward.Normalize();

        Quaternion rotation = Quaternion.Euler(0, randomAngle, 0);
        Vector3 spawnDir = rotation * cameraForward;

        Vector3 spawnPosition = arCamera.transform.position + spawnDir * spawnDistance;
        spawnPosition.y = arCamera.transform.position.y - 1.0f; // Place at ground level approx

        // Try AR plane raycast for accurate ground placement
        List<ARRaycastHit> hits = new List<ARRaycastHit>();
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

        if (arRaycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon))
        {
            spawnPosition.y = hits[0].pose.position.y;
        }

        GameObject bot = Instantiate(botPrefab, spawnPosition, Quaternion.identity);

        // Make bot face the camera
        Vector3 lookDir = arCamera.transform.position - spawnPosition;
        lookDir.y = 0;
        if (lookDir != Vector3.zero)
            bot.transform.rotation = Quaternion.LookRotation(lookDir);

        BotController botCtrl = bot.GetComponent<BotController>();
        if (botCtrl == null)
            botCtrl = bot.AddComponent<BotController>();

        botCtrl.Initialize(arCamera.transform);
        activeBots.Add(bot);
    }

    public void AddScore(int points)
    {
        score += points;
        UpdateUI();
    }

    public void TakeDamage(int damage)
    {
        playerHealth -= damage;
        UpdateUI();

        if (playerHealth <= 0)
        {
            GameOver();
        }
    }

    public void BotKilled(GameObject bot)
    {
        activeBots.Remove(bot);
    }

    void GameOver()
    {
        gameActive = false;
        if (spawnCoroutine != null) StopCoroutine(spawnCoroutine);

        // Destroy all bots
        foreach (var bot in activeBots)
        {
            if (bot != null) Destroy(bot);
        }
        activeBots.Clear();

        gameOverPanel.SetActive(true);
        if (finalScoreText) finalScoreText.text = "Final Score: " + score;
    }

    void UpdateUI()
    {
        if (scoreText) scoreText.text = "Score: " + score;
        if (ammoText) ammoText.text = currentAmmo + "/" + maxAmmo;
        if (healthText) healthText.text = "HP: " + playerHealth;
    }

    public void RestartGame()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public void OnPlaneDetected()
    {
        if (!gameActive)
        {
            statusText.text = "Floor detected! Tap anywhere to start!";
        }
    }
}
