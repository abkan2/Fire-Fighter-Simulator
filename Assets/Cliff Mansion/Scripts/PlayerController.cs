using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro; // Added for summary text support

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 5f;
    public float sprintMultiplier = 1.8f;

    [Header("Look")]
    public float mouseSensitivity = 2f;
    public float maxPitch = 80f;
    public bool lockCursor = true;
    public Transform cameraTransform;

    [Header("Player Reference")]
    public GameObject playerModel; // optional: player GameObject (with Rigidbody); if empty, this GameObject is used

    private Rigidbody rb;
    private Transform playerTransform;

    // look state
    private float yaw;
    private float pitch;

    public Camera playerCamera;

    public GameObject welcomeScreen;

    // movement state
    private Vector3 inputMove = Vector3.zero;
    private float currentSpeed = 0f;

    private Vector3 startingRotation = new Vector3(-0.024f, 4.531f, 0.307f);
    private Vector3 startingCameraRotation = new Vector3(8.635f, -181.947f, 0.203f);
    public GameObject checkpoint1Screen;

    [Header("Checkpoint 1 Feedback")]
    public GameObject safeIndicator;
    public GameObject proceedIndicator;
    

    // state for freezing while UI is shown
    private bool wasWelcomeActive = false;
    private RigidbodyConstraints previousConstraints;

    public GameObject observation1;
    public GameObject observation2;
    public GameObject observation3; 
    public GameObject observationScreen; // Assign the object with the AudioSource here

    [Header("Interaction Settings")]
    public LayerMask interactableLayer; // Set this in the Inspector
    public float maxRayDistance = 50f;

    private float hoverTimer = 0f;
    private GameObject currentHoverTarget = null;
    private float hoverThreshold = 1.5f;

    private bool doneTalking = false;
    private int observationCount = 0; // Move count to class level
    private bool observationsCompleted = false; // Track if we already finished

     [Header("Checkpoint 1 UI Response")]

    public bool chooseSafe = false;
    public bool chooseRescue = false;
    private bool canMove = true;
    public GameObject AlarmSoundBad;
    public GameObject AlarmSoundGood;

    public GameObject DistortedCanvas;

    public GameObject CheckPoint1Area;

    public GameObject observationCompleteAudio;

    public GameObject proceedAudio;

    [Header("Decision 2 Stuff")]
    public GameObject fireEstiguisherAcknowledgement;
    public GameObject checkpoint2Screen;

    public GameObject rescueIndicator;
    public GameObject containmentIndicator;

    [Header("End Screen Summary")]
    public TextMeshProUGUI summaryText; // Assign your TMP text component here
    public GameObject EndPanel;

    private Vector3 initialPlayerPosition = new Vector3(1.027f,1.28f, 2.856f);

    public GameObject ResultsPanel;


    void Start()
    {
        GameObject target = playerModel != null ? playerModel : gameObject;
        playerTransform = target.transform;
        rb = target.GetComponent<Rigidbody>();
        playerTransform.eulerAngles = startingRotation;
        if (rb != null) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }

        if (rb == null)
        {
            Debug.LogError("PlayerController: no Rigidbody found on the playerModel or this GameObject.");
            enabled = false;
            return;
        }

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        Vector3 e = playerTransform.eulerAngles;
        yaw = e.y;
        pitch = 0f;

// Ensure we have cameraTransform first (your code already does this)
if (cameraTransform != null)
{
    // Initialize yaw/pitch from the startingCameraRotation
    yaw = startingCameraRotation.y;

    pitch = startingCameraRotation.x;
    pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

    // Apply: body gets yaw, camera gets pitch
    playerTransform.eulerAngles = new Vector3(0f, yaw, 0f);

    if (cameraTransform.IsChildOf(playerTransform))
        cameraTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);
    else
        cameraTransform.rotation = Quaternion.Euler(pitch, yaw, 0f);
}


    }

    void Update()
    {
       

        if (welcomeScreen != null && welcomeScreen.activeSelf) return;

        // Mouse look
        float mx = Input.GetAxis("Mouse X");
        float my = Input.GetAxis("Mouse Y");
        yaw += mx * mouseSensitivity;
        pitch -= my * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

        // Movement input (arrow keys or WASD via default axes)
        float h = Input.GetAxis("Horizontal"); // Left/Right arrows
        float v = Input.GetAxis("Vertical");   // Up/Down arrows

        inputMove = new Vector3(h, 0f, v);

        // Sprint
        bool sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        currentSpeed = walkSpeed * (sprint ? sprintMultiplier : 1f);

        if (doneTalking)
        {
            SpotIssues();
        }

    
    }

    void FixedUpdate()
    {
        if (rb == null || playerTransform == null) return;

        // Apply yaw to the player's rigidbody (body rotation)
        Quaternion bodyRot = Quaternion.Euler(0f, yaw, 0f);
        rb.MoveRotation(bodyRot);

        // Apply pitch to camera
        if (cameraTransform != null)
        {
            if (cameraTransform.IsChildOf(playerTransform))
            {
                cameraTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);
            }
            else
            {
                cameraTransform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }

        // Move relative to current view (right/forward after rotation)
        Vector3 right = playerTransform.right;
        Vector3 forward = playerTransform.forward;
        Vector3 moveWorld = (right * inputMove.x + forward * inputMove.z).normalized * currentSpeed * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + moveWorld);
    }


    private void SpotIssues()
    {
        if (playerCamera == null || observationsCompleted) return;

        // Raycast from the center of the camera viewport
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;

        // Use the LayerMask and max distance. 
        if (Physics.Raycast(ray, out hit, maxRayDistance, interactableLayer, QueryTriggerInteraction.Collide))
        {
            GameObject hitObject = hit.collider.gameObject;

            // Check if the object has one of the target tags
            if (hitObject.CompareTag("Smoke") || hitObject.CompareTag("BuildingStructure") || hitObject.CompareTag("Doors"))
            {
                if (currentHoverTarget == hitObject)
                {
                    // Increment timer if still looking at the same object
                    hoverTimer += Time.deltaTime;
                    if (hoverTimer >= hoverThreshold)
                    {
                        bool newlyAdded = false;

                        // Activate the corresponding observation and increment count ONLY if not already active
                        if (hitObject.CompareTag("Smoke") && observation1 != null && !observation1.activeSelf)
                        {
                            observation1.SetActive(true);
                            observationCount++;
                            newlyAdded = true;
                        }
                        else if (hitObject.CompareTag("BuildingStructure") && observation2 != null && !observation2.activeSelf) 
                        {
                            observation2.SetActive(true);
                            observationCount++;
                            newlyAdded = true;
                        }
                        else if (hitObject.CompareTag("Doors") && observation3 != null && !observation3.activeSelf) 
                        {
                            observation3.SetActive(true);
                            observationCount++;
                            newlyAdded = true;
                        }

                        // Check if all observations are done
                        if (newlyAdded && observationCount >= 3)
                        {
                            observationsCompleted = true;
                            StartCoroutine(HandleObservationsDone());
                        }
                    }
                }
                else
                {
                    // New target found, reset timer
                    currentHoverTarget = hitObject;
                    hoverTimer = 0f;
                }
            }
            else
            {
                // Looking at something else, reset
                currentHoverTarget = null;
                hoverTimer = 0f;
            }
        }
        else
        {
            // Looking at nothing, reset
            currentHoverTarget = null;
            hoverTimer = 0f;
        }


    }

    private IEnumerator TalkAboutInitalObservations()
    {
        if (observationScreen != null)
        {
            AudioSource audio = observationScreen.GetComponent<AudioSource>();
            if (audio != null)
            {
                // Ensure the component is enabled and play the clip
                audio.enabled = true;
                audio.Play();
            }
            yield return new WaitForSeconds(12);
        
            doneTalking = true;
        }
    }

    private IEnumerator HandleObservationsDone()
    {
        yield return new WaitForSeconds(5);
        observationCompleteAudio.SetActive(true);
        yield return new WaitForSeconds(5);
        observationScreen.SetActive(false);
        CheckPoint1Area.SetActive(true);
        
    }

    // This Unity event runs automatically when the player enters a Trigger collider
    private void OnTriggerEnter(Collider other)
    {
        // Check if the object we walked into has the correct tag
        if (other.CompareTag("InitialObservationArea"))
        {
            StartCoroutine(TalkAboutInitalObservations());

            // Optional: Disable the trigger collider so the audio doesn't play again if you re-enter
            other.enabled = false;
        }
        else if (other.CompareTag("AssessmentOneStart"))
        {
            StartAssessmentOne();
            other.enabled = false;
        }
        else if (other.CompareTag("FireAlarmArea"))
        {
            if (chooseSafe)
            {
                DistortedCanvas.SetActive(true);
                AlarmSoundGood.SetActive(true);
    
            }
            else
            {
                AlarmSoundBad.SetActive(true);
                
                // 1. Ensure the canvas is active so we can see the changes
                DistortedCanvas.SetActive(true);

                // 2. Use GetComponentInChildren to find the Image (works even if on a child Panel)
                Image img = DistortedCanvas.GetComponentInChildren<Image>();
                if (img != null)
                {
                    Color c = img.color;
                    c.a = 125f / 255f; // Convert 0-255 range to 0.0-1.0
                    img.color = c;
                }
            }
            
            // Optional: Disable the trigger so this logic only runs once
            other.enabled = false;
        }

        else if (other.CompareTag("supressantAck"))
        {
            fireEstiguisherAcknowledgement.SetActive(true);
            other.enabled = false;
        }

        else if (other.CompareTag("Assesment2Area"))
        {
            checkpoint2Screen.SetActive(true);
            other.enabled = false;
        }
    }



    private void StartAssessmentOne()
    {
         if (checkpoint1Screen != null)
        {
            checkpoint1Screen.SetActive(true); // Show the UI panel
            AudioSource audio = checkpoint1Screen.GetComponent<AudioSource>();
            if (audio != null)
            {
                // Ensure the component is enabled and play the clip
                audio.enabled = true;
                audio.Play();
            }
            canMove = false;

            // Unlock cursor so the user can click buttons
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        
    }

    // Link these methods to your UI Buttons in the Inspector

    public void SelectRescue()
    {
        chooseRescue = true;
        ScenarioState.searchedForOccupant = true;
        ScenarioState.focusedOnContainment = false;
        StartCoroutine(handleCheckpoint2Attempt());
    }

    public void SelectContainment()
    {
        chooseRescue = false;
        ScenarioState.searchedForOccupant = false;
        ScenarioState.focusedOnContainment = true;
        StartCoroutine(handleCheckpoint2Attempt());
    }

    public void SelectSafeOption()
    {
        chooseSafe = true;
        ScenarioState.checkedDoor = true;
        ScenarioState.forcedEntry = false;
        StartCoroutine(handleCheckpoint1Attempt());
    }

    public void SelectUnsafeOption()
    {
        chooseSafe = false;
        ScenarioState.checkedDoor = false;
        ScenarioState.forcedEntry = true;
        StartCoroutine(handleCheckpoint1Attempt());
    }




    private IEnumerator handleCheckpoint2Attempt()
    {
        if (chooseRescue)
        {
            rescueIndicator.SetActive(true);
            yield return new WaitForSeconds(3);
            StartCoroutine(EndSimulation());
        }
        else
        {
            containmentIndicator.SetActive(true);
            yield return new WaitForSeconds(3);
            StartCoroutine(EndSimulation());
        }
    }

    private IEnumerator handleCheckpoint1Attempt()
    {

        if (chooseSafe)
        {
            if (safeIndicator != null) safeIndicator.SetActive(true);
            yield return new WaitForSeconds(3);
            if (safeIndicator != null) safeIndicator.SetActive(false);
            if (proceedIndicator != null) proceedIndicator.SetActive(true);
            
            proceedAudio.SetActive(true);

            if (checkpoint1Screen.activeInHierarchy)
            { checkpoint1Screen.SetActive(false);
                
            }
            else
            {
                checkpoint2Screen.SetActive(false);
            }
               
        }
        else
        {
            Debug.Log("Player chose the unsafe option. Hazards increased.");
            
            // Allow movement again after the penalty/feedback
            yield return new WaitForSeconds(2);
            proceedAudio.SetActive(true);
             if (checkpoint1Screen.activeInHierarchy)
            { checkpoint1Screen.SetActive(false);
                
            }
            else
            {
                checkpoint2Screen.SetActive(false);
                }
    
        }
        
    }

    private IEnumerator EndSimulation()
    {
        if (EndPanel == null) yield break;

        // Get the CanvasGroup component
        CanvasGroup canvasGroup = EndPanel.GetComponent<CanvasGroup>();
        
        // Ensure the panel is active and starts invisible if CanvasGroup exists
        EndPanel.SetActive(true);
        if (canvasGroup != null) canvasGroup.alpha = 0;

        float duration = 2f;
        float elapsed = 0f;

        // Fade in over 2 seconds
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
            }
            yield return null;
        }

        // Ensure it's fully visible at the end
        if (canvasGroup != null) canvasGroup.alpha = 1;


        // Reset player position, rotation, and physics velocity
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        
        playerTransform.position = initialPlayerPosition;
        playerTransform.eulerAngles = startingRotation;

        // Reset camera look angles to match starting rotation
        yaw = startingCameraRotation.y;
        pitch = startingCameraRotation.x;

        StartCoroutine(HandleSimEnded());

        // Unlock cursor and stop movement for the end screen
        canMove = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Simulation Ended. Thank you for participating!");
    }

    private IEnumerator HandleSimEnded()
    {
        yield return new WaitForSeconds(2);
        EndPanel.SetActive(false);
        ResultsPanel.SetActive(true);
                // Use the static state to show the final summary
        if (summaryText != null)
        {
            string d1 = ScenarioState.checkedDoor ? "<color=green>Checked Door (Safe)</color>" : "<color=red>Forced Entry (Unsafe)</color>";
            string d2 = ScenarioState.searchedForOccupant ? "<color=green>Search & Rescue</color>" : "<color=yellow>Fire Containment</color>";
            string finalOutcome = GetOutcome();
            
            summaryText.text = $"<b>SIMULATION RESULTS</b>\n\n" +
                               $"Entry Method: {d1}\n" +
                               $"Primary Action: {d2}\n\n" +
                               $"OVERALL OUTCOME: <b>{finalOutcome}</b>";
        }
    }

    private string GetOutcome()
    {
        if (ScenarioState.checkedDoor && ScenarioState.searchedForOccupant)
            return "<color=green>OPTIMAL</color>";
        else if (ScenarioState.checkedDoor && ScenarioState.focusedOnContainment)
            return "<color=yellow>RISKY</color>";
        else if (ScenarioState.forcedEntry && ScenarioState.searchedForOccupant)
            return "<color=yellow>RISKY</color>";
        else
            return "<color=red>DANGEROUS</color>";
    }
}

public static class ScenarioState
{
    // Decision 1
    public static bool checkedDoor;
    public static bool forcedEntry;

    // Decision 2
    public static bool searchedForOccupant;
    public static bool focusedOnContainment;
}