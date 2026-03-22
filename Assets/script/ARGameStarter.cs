using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles AR Session startup, plane detection, and triggers game start on tap.
/// </summary>
public class ARGameStarter : MonoBehaviour
{
    [Header("AR References")]
    public ARSession arSession;
    public ARPlaneManager planeManager;
    public ARRaycastManager raycastManager;

    [Header("UI")]
    public TextMeshProUGUI instructionText;
    public GameObject startPanel;
    public Button startButton;

    [Header("Visual Plane Indicator")]
    public GameObject placementIndicator; // A simple circle/ring mesh to show detected surface

    private bool planeFound = false;
    private bool gameStarted = false;
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private Pose placementPose;
    private bool placementPoseIsValid = false;

    void Start()
    {
        // Make sure AR Session is enabled
        if (arSession != null)
            arSession.enabled = true;

        if (placementIndicator != null)
            placementIndicator.SetActive(false);

        if (startPanel != null)
            startPanel.SetActive(false);

        if (startButton != null)
            startButton.onClick.AddListener(OnStartButtonPressed);

        ARSession.stateChanged += OnARStateChanged;
        instructionText.text = "Initializing AR...\nPoint camera at the floor and move slowly.";
    }

    void OnDestroy()
    {
        ARSession.stateChanged -= OnARStateChanged;
    }

    void OnARStateChanged(ARSessionStateChangedEventArgs args)
    {
        switch (args.state)
        {
            case ARSessionState.SessionTracking:
                instructionText.text = "Move camera slowly over the floor to detect surface.";
                break;
            case ARSessionState.Unsupported:
                instructionText.text = "AR is NOT supported on this device!";
                break;
            case ARSessionState.NeedsInstall:
                instructionText.text = "Please install Google Play Services for AR (ARCore).";
                break;
            case ARSessionState.Installing:
                instructionText.text = "Installing ARCore...";
                break;
        }
    }

    void Update()
    {
        if (gameStarted) return;

        UpdatePlacementIndicator();
        CheckForTapToStart();
    }

    void UpdatePlacementIndicator()
    {
        // Raycast from screen center to find AR plane
        var screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        placementPoseIsValid = raycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon);

        if (placementPoseIsValid)
        {
            placementPose = hits[0].pose;

            if (placementIndicator != null)
            {
                placementIndicator.SetActive(true);
                placementIndicator.transform.SetPositionAndRotation(placementPose.position, placementPose.rotation);
            }

            if (!planeFound)
            {
                planeFound = true;
                instructionText.text = "Surface found!\nTap to place and start the game.";
                GameManager.Instance?.OnPlaneDetected();
            }
        }
        else
        {
            if (placementIndicator != null)
                placementIndicator.SetActive(false);
        }
    }

    void CheckForTapToStart()
    {
        if (!planeFound || !placementPoseIsValid) return;

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            StartGame();
        }
    }

    void OnStartButtonPressed()
    {
        if (placementPoseIsValid)
            StartGame();
        else
            instructionText.text = "No surface detected yet. Keep scanning the floor.";
    }

    void StartGame()
    {
        gameStarted = true;

        // Disable placement indicator
        if (placementIndicator != null)
            placementIndicator.SetActive(false);

        // Hide start UI
        if (startPanel != null)
            startPanel.SetActive(false);

        instructionText.text = "";

        // Stop showing new planes (optional: keep for continuous tracking)
        // planeManager.enabled = false;

        // Start the game
        GameManager.Instance?.StartGame();
    }
}
