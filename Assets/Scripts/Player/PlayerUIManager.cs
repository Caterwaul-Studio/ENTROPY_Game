using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using NUnit.Framework;
using UnityEngine.SceneManagement;

public class PlayerUIManager : MonoBehaviour
{
    [Header("== Managers ==")]
    [SerializeField]
    private ZeroGravity player;
    [SerializeField]
    private Rigidbody rb;
    [SerializeField]
    private PickupScript pickupScript;
    [SerializeField] private InventoryManager inventoryManager;
    [SerializeField]
    private DoorManager doorManager;
    private GameObject stimDispenserContainer;
    private StimDispenser[] stimDispensers;
    private bool lookingAtStim;
    private bool barInRaycast;
    private bool barInPeripheral;
    private bool floatingObjInRaycast;
    private bool canPushOffWall;

    [SerializeField]
    TerminalManager terminalManager;
    [SerializeField]
    WristMonitor wristMonitor;


    [Header("== UI Canvas ==")]
    [SerializeField]
    private CameraFade cameraFade;
    [SerializeField]
    private TextMeshProUGUI grabUIText;

    [SerializeField]
    private GameObject billboardPrefab;
    private GameObject billboardObject;
    private GameObject pushBillboardObject;

    public bool interactBillboardObjectInScene;

    [SerializeField]
    private float iconScale = 0.0025f;


    //canvas elements
    [SerializeField]
    private GameObject characterPivot;
    [SerializeField]
    private UnityEngine.UI.Image crosshair;
    [SerializeField]
    private UnityEngine.UI.Image grabber;
    [SerializeField]
    private UnityEngine.UI.Image inputIndicator;
    [SerializeField]
    private UnityEngine.UI.Image inputIndicatorThrow;
    [SerializeField]
    private UnityEngine.UI.Image healthIndicator;
    [SerializeField]
    private UnityEngine.UI.Image progressBar;

    public UnityEngine.UI.Image throwChargeBar;
    public UnityEngine.UI.Image pushChargeBar;

    //sprite assets
    //grabber
    [SerializeField]
    private Sprite openHand;
    [SerializeField]
    private Sprite closedHand;
    [SerializeField]
    private Sprite crosshairIcon;

    //input indicators
    [SerializeField]
    private Sprite wasdIndicator;
    [SerializeField]
    private Sprite spaceIndicator;
    [SerializeField]
    private Sprite rightClickIndicator;
    [SerializeField]
    private Sprite leftClickIndicator;
    [SerializeField]
    private Sprite keyFIndicator;

    //health indicators
    [SerializeField]
    private Sprite dangerIndicator;
    [SerializeField]
    private Sprite midDangerIndicator;
    [SerializeField]
    private Sprite highDangerIndicator;

    [SerializeField]
    private LayerMask barLayer; // Set a specific layer containing bars to grab onto
    [SerializeField]
    private LayerMask barrierLayer; //set layer for barriers
    [SerializeField]
    private LayerMask doorLayer;
    [SerializeField]
    private LayerMask raycastLayer; // Layer for general raycast interactions
    [SerializeField]
    private LayerMask floatingObjLayer;
    //this list stores the tags of all Interactable items we will have in ENTROPY, this will hopefully future proof ui interaction 
    [SerializeField]
    private List<string> interactables = new List<string>() { }; //populated in inspector

    //optimizing

    //helper bools
    bool billBoardObjNeeded = false;

    //components to cache the grabber rect transform and crosshair
    private RectTransform grabberRectTransform;
    private RectTransform crosshairRectTransform;

    public Collider uiBar;

    private IInteractable currentInteractable;

    #region properties
    public IInteractable CurrentInteractable
    {
        get { return currentInteractable; }
    }

    public bool BarInRaycast
    {
        get { return barInRaycast; }
    }
    public bool BarInPeripheral
    {
        get { return barInPeripheral; }
    }

    public bool UIHandled
    {
        get { return UIHandled; }
    }

    public UnityEngine.UI.Image InputIndicator
    {
        get { return inputIndicator; }
        set { inputIndicator = value; }
    }

    public UnityEngine.UI.Image InputIndicatorThrow
    {
        get { return inputIndicatorThrow; }
        set { inputIndicatorThrow = value; }
    }

    public UnityEngine.UI.Image Crosshair
    {
        get { return crosshair; }
        set { crosshair = value; }
    }

    public UnityEngine.UI.Image ProgressBar
    {
        get { return progressBar; }
        set { progressBar = value; }
    }

    public bool CanPushOffNow
    {
        get { return canPushOffWall; }
    }

    public Sprite CrosshairIcon { get { return crosshairIcon; } }

    public Sprite WASDIndicator { get { return wasdIndicator; } }

    public Sprite SpaceIndicator { get { return spaceIndicator; } }

    public Sprite RightClickIndicator { get { return rightClickIndicator; } }

    public Sprite LeftClickIndicator { get { return leftClickIndicator; } }

    public Sprite KeyFIndicator { get { return keyFIndicator; } }

    public Sprite DangerIndicator { get { return dangerIndicator; } }

    public Sprite HighDangerIndicator { get { return highDangerIndicator; } }

    public LayerMask BarLayer
    {
        get { return barLayer; }
    }

    public LayerMask BarrierLayer
    {
        get { return barrierLayer; }
    }

    public LayerMask DoorLayer
    {
        get { return doorLayer; }
    }

    #endregion

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Awake()
    {
        // scene - level managers
        if(doorManager == null)
        {
            doorManager = FindFirstObjectByType<DoorManager>();
        }
        if(terminalManager == null)
        {
                terminalManager = FindFirstObjectByType<TerminalManager>();
        }
        if(wristMonitor == null)
        {
            wristMonitor = FindFirstObjectByType<WristMonitor>();
        }
        if(stimDispenserContainer == null)
        {
            stimDispenserContainer = GameObject.Find("StimDispensers");
        }

        if (stimDispenserContainer != null)
        {
            stimDispensers = stimDispenserContainer.GetComponentsInChildren<StimDispenser>();
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // create the billboardPrefab. Not hardcoded.
        billboardObject = GameObject.Instantiate(billboardPrefab);
        pushBillboardObject = GameObject.Instantiate(billboardPrefab);
        billboardObject.transform.SetParent(transform, false);
        billboardObject.SetActive(false);

        //set the crosshair and grabber sprites accordingly;
        crosshair.sprite = crosshairIcon;
        //set bar in view intially as false
        barInRaycast = false;
        barInPeripheral = false;
        floatingObjInRaycast = false;
        // default false
        canPushOffWall = false;
        //erase the grabber
        grabber.sprite = null;
        grabber.color = new Color(0, 0, 0, 0); //transparent
        //erase the input indicator
        inputIndicator.sprite = null;
        inputIndicator.color = new Color(0, 0, 0, 0); // transparent
        //erase input Indicator Throw
        inputIndicatorThrow.sprite = null;
        inputIndicatorThrow.color = new Color(0, 0, 0, 0);
        //hide the health indicator
        healthIndicator.sprite = null;
        healthIndicator.color = new Color(0, 0, 0, 0); //transparent

        //cached so we don't need to constantly look for them all the time 
        grabberRectTransform = grabber.GetComponent<RectTransform>();
        crosshairRectTransform = crosshair.GetComponent<RectTransform>();
        if(stimDispenserContainer != null)
        stimDispensers = stimDispenserContainer.GetComponentsInChildren<StimDispenser>();
        progressBar.enabled = false;
        throwChargeBar.enabled = false;
        pushChargeBar.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {

        if(billboardObject == null)
        {
            billboardObject = GameObject.Instantiate(billboardPrefab);
            billboardObject.transform.SetParent(transform, false);
            billboardObject.SetActive(false);
        }

        if(pushBillboardObject == null)
        {
            pushBillboardObject = GameObject.Instantiate(billboardPrefab);
            pushBillboardObject.transform.SetParent(transform, false);
            pushBillboardObject.SetActive(false);
        }

        //if the player is in free move noclip mode, hide all the UI elements, we don't need them and it just gets in the way
        if (player.PlayerFreeMoveNoClip)
        {
            crosshair.enabled = false;
            HideGrabber();
            HideInteractables();
            HideBillboardUI(billboardObject);
            return;
        }
        else if(!player.PlayerFreeMoveNoClip)
        {
            crosshair.enabled = true;
        }

            HandleHealthUI();
        if (!player.IsGrabbing)
        {
            //if there are no bars in the raycast 
            if (!BarInRaycast)
            {
                //Debug.Log("NoBarInRaycast");
                //then we search for closest bar in the peripheral
                player.PotentialGrabbedBar = UpdateClosestBarInView();
            }
            //if there are no bars in the raycast or peripheral
            if (!BarInPeripheral && !barInRaycast)
            {
                //hide the hand
                HideGrabber();
            }
        }
        //search for bars and other stuff in the raycast
        HandleRaycastUI();
        grabberRectTransform = grabber.GetComponent<RectTransform>();
    }

    /// <summary>
    /// This method conrols the logic handling all of the raycasts from the player to diffeent objects in the scene allowing for multiple movement/ interaction options
    /// </summary>
    public void HandleRaycastUI()
    {      
        if (Time.frameCount % 2 != 0) return; //skip every other frame

        if (interactBillboardObjectInScene)
        {
            interactBillboardObjectInScene = false;
        }
        //Debug.Log("handle raycast called");
        RaycastHit hit;
        //create a raycast that stores the most favorable hit object, this will ensure when a bar is on screen it is chosen
        RaycastHit? barHit = null;
        //stores if something labeled as "button, switch" or any other interactable is hit by a ray
        RaycastHit? interactableHit = null;
        float bestBarHitDistance = float.MaxValue;
        float bestInteractableHitDistance = float.MaxValue;
        //this is a raycast that stores a fall back to ensure we can fall back on a previous hit if need be
        RaycastHit? wallHit = null;

        Vector2 screenCenter = crosshairRectTransform.position;
        float padding = player.GrabPadding;

        // Define padded bounds
        float screenWidth = Screen.width;
        float screenHeight = Screen.height;
        Vector2 paddedMin = new Vector2(screenCenter.x - player.GrabPadding, screenCenter.y - player.GrabPadding);
        Vector2 paddedMax = new Vector2(screenCenter.x + player.GrabPadding, screenCenter.y + player.GrabPadding);

        for (float x = paddedMin.x; x <= paddedMax.x; x += player.GrabPadding / 4f)
        {
            for (float y = paddedMin.y; y <= paddedMax.y; y += player.GrabPadding / 4f)
            {
                Ray ray = player.cam.ScreenPointToRay(new Vector3(x, y, 0));
                string tag = null;

                //don't do this if the player is grabbing
                if (!player.IsGrabbing)
                {
                    // 1. Raycast to detect a bar
                    if (Physics.Raycast(ray, out hit, player.GrabRange, barLayer))
                    {
                        float distanceToBar = hit.distance;

                        // 2. Check for barriers between player and bar
                        RaycastHit[] barrierHits = Physics.RaycastAll(ray, distanceToBar, barrierLayer);
                        float closestBarrierDistance = float.MaxValue;
                        bool blocked = false;

                        foreach (var barrierHit in barrierHits)
                        {
                            // Ignore barriers attached to bars
                            if (barrierHit.transform.parent != null && barrierHit.transform.parent.CompareTag("Bar"))
                                continue;

                            // First real barrier blocks the bar
                            if (barrierHit.distance < closestBarrierDistance)
                            {
                                closestBarrierDistance = barrierHit.distance;
                                blocked = true;
                                break; // stop checking further barriers
                            }
                        }

                        if (!blocked)
                        {
                            // Bar is valid, no real barrier in the way
                            Vector2 hitScreenPoint = player.cam.WorldToScreenPoint(hit.point);
                            float distanceToCenter = Vector2.Distance(hitScreenPoint, screenCenter);

                            if (distanceToCenter < bestBarHitDistance)
                            {
                                bestBarHitDistance = distanceToCenter;
                                barHit = hit;
                            }
                        }
                    }


                }
                //<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<
                //will need to create a raycast for the floating objects seperate of this one, something to go back and fix
                if (Physics.Raycast(ray, out hit, player.GrabRange, raycastLayer))
                {
                    tag = hit.transform.tag;
                    //Debug.Log(tag);
                    //if we have this tag in our list
                    for (int i = 0; i < interactables.Count; i++)
                    {
                        //Debug.Log(interactables[i]);
                        if (tag == interactables[i])
                        {
                            //Debug.Log("interactable hit verified");
                            //Debug.Log("hit bar");
                            //create a vector for the position of the bar on the screen
                            Vector2 hitScreenPoint = player.cam.WorldToScreenPoint(hit.point);
                            //calculate the distance from the center to that point
                            float distanceToCenter = Vector2.Distance(hitScreenPoint, screenCenter);
                            if (distanceToCenter < bestInteractableHitDistance)
                            {
                                interactableHit = hit;
                                bestInteractableHitDistance = distanceToCenter;
                            }
                        }
                    }
                }
                if (Physics.Raycast(ray, out hit, player.GrabRange, barrierLayer) && !player.IsGrabbing)
                {
                    tag = hit.transform.tag;
                    if (tag == "Barrier")
                    {
                        //ensure we arent continuously updating wall detections. we only need one
                        if (wallHit == null)
                        {
                            //store the barrier as a fallback if we don't get a bar on screen
                            wallHit = hit;
                        }
                    }
                }
            }
        }

        if (interactableHit != null && !inventoryManager.InTutorial)
        {
            string interactTag = interactableHit.Value.collider.tag;
            //set the IInterctable Proxy collider to a reference so we can use it here dynamically
            IInteractable hitInteractable = interactableHit.Value.collider.GetComponentInParent<IInteractable>();

            //Debug.Log($"[UI] hit collider: {interactableHit.Value.collider.name}, " +
            // $"tag: {interactableHit.Value.collider.tag}, " +
            // $"found IInteractable: {(hitInteractable != null ? hitInteractable.GetType().Name : "NULL")}");

            //set it to the current IInteractable locally stored
            if (hitInteractable != null)
            {
                if (currentInteractable != hitInteractable)
                {
                    currentInteractable?.OnLookExit();
                    hitInteractable.OnLookEnter();
                    currentInteractable = hitInteractable;
                }
            }
            else if (currentInteractable != null)
            {
                currentInteractable.OnLookExit();
                currentInteractable = null;
                HideInteractables();
            }

            switch (interactTag)
            {
                case "DoorButton":
                    interactBillboardObjectInScene = true;
                    RayCastHandleDoorButton(interactableHit);
                    break;
                case "StimDispenser":
                    //Debug.Log("WristMonitor Detected");
                    interactBillboardObjectInScene = true;
                    RayCastHandleStimDispenser(interactableHit);
                    break;
                case "Terminal":
                    //Debug.Log("Terminal Detected");
                    interactBillboardObjectInScene = true;
                    RayCastHandleTerminal(interactableHit);
                    break;
                //case "PickupObject":
                //    RayCastHandleFloatingObject(interactableHit);
                //    break;
                default:
                    if (hitInteractable != null && hitInteractable.IsAvailableForInteraction)
                    {
                        Debug.Log("IInteractable in raycast");
                        ShowBillboardUI(
                            billboardObject,
                            hitInteractable.PromptIcon,
                            hitInteractable.PromptColor,
                            hitInteractable.BillboardParent,
                            hitInteractable.PromptText,
                            hitInteractable.HideCrosshairOnLook
                            );
                        interactBillboardObjectInScene = true;
                    }
                    else if(!hitInteractable.IsAvailableForInteraction)
                    {
                        currentInteractable?.OnLookExit();
                        currentInteractable = null;
                        HideInteractables();
                    }
                        break;
            }
        }
        else if (interactableHit == null)
        {
            currentInteractable?.OnLookExit();
            currentInteractable = null;
            //Debug.Log("interactable null");
            HideInteractables();
            if (lookingAtStim)
            {
                lookingAtStim = false;
                foreach (StimDispenser stim in stimDispensers)
                {
                    stim.CanRefill = false;
                }
            }
            if(terminalManager != null)
            {
                if (terminalManager.CurrentTerminal != null)
                {
                    terminalManager.CurrentTerminal = null;
                }
            }
        }

        if (barHit != null && player.CanGrab && !player.IsGrabbing)
        {
            //Debug.Log("bar hit: " + barHit);
            RayCastHandleGrab(barHit);
            return;
        }
        else if (barHit == null)
        {
            barInRaycast = false;
        }

        // Had to add a ton of else statements here to reset the UI. I wanted to get this into the RayCastHandlePushOffWall function, but couldn't find a workaround in time.
        // This works, just doesn't feel the most organized.
        if (/*wallHit != null */ /*&& !barInPeripheral*/ /*&&*/ !barInRaycast && player.CanPushOff/* && !player.IsGrabbing*/ && terminalManager.currentTerminal == null)
        {
            // Center raycast for visual consistancy. Shotgun handles functionality, this single ray is purely aesthetic.
            Ray centerRay = player.cam.ScreenPointToRay(new Vector2(Screen.width / 2f, Screen.height / 2f));
            RaycastHit centerHit;
            if (Physics.Raycast(centerRay, out centerHit, player.GrabRange, barrierLayer) && centerHit.transform.CompareTag("Barrier"))
            {
                RayCastHandlePushOffWall(centerHit);
            }
            else
            {
                if (canPushOffWall)
                {
                    canPushOffWall = false;
                    HideBillboardUI(pushBillboardObject);
                }
            }
            return;
        }
        else
        {
            if (canPushOffWall)
            {
                canPushOffWall = false;
                HideBillboardUI(pushBillboardObject);
            }
        }
    }

    //helper methods for raycast handling
    public void RayCastHandleGrab(RaycastHit? hit)
    {
        //Debug.Log("raycast called");
        barInRaycast = true;
        player.PotentialGrabbedBar = hit.Value.collider;

    }

    public void RayCastHandleDoorButton(RaycastHit? hit)
    {
        if (hit.Value.transform.gameObject.CompareTag("DoorButton"))
        {
            //store the gameobject of the detected item and store it
            GameObject door = hit.Value.transform.parent.gameObject;
            DoorScript ds = door.GetComponent<DoorScript>();

            if (ds.DoorState == DoorScript.States.Open)
            {
                //set the selected door in the door manager as this door
                doorManager.CurrentSelectedDoor = door;
                inputIndicator.sprite = keyFIndicator;
                grabUIText.text = "Close Door";
                inputIndicator.color = new Color(1f, 1f, 1f, 0.5f);
            }
            else if (ds.DoorState == DoorScript.States.Closed)
            {
                doorManager.CurrentSelectedDoor = door;
                inputIndicator.sprite = keyFIndicator;
                grabUIText.text = "Open Door";
                inputIndicator.color = new Color(1f, 1f, 1f, 0.5f);
            }

        }
        else
        {
            doorManager.CurrentSelectedDoor = null;
            inputIndicator.sprite = null;
            inputIndicator.color = new Color(0, 0, 0, 0);
            grabUIText.text = "";

        }
    }

    public void RayCastHandlePushOffWall(RaycastHit? hit)
    {
        if (rb.linearVelocity.magnitude <= player.PushSpeed)
        {
            //Debug.Log("Push off raycast happening");
            if (hit.Value.transform.CompareTag("Barrier") && !barInRaycast /*&& !barInPeripheral*/)
            {
                player.PotentialWall = hit.Value.transform;
                //if in tutorial mode
                //easy fix for playtest, return to fix
                //<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<
                if (!player.TutorialMode)
                {
                    if (player.CanPushOff)
                    {
                        ShowBillboardUI(pushBillboardObject,spaceIndicator, null, "SPACE", true);
                        pushBillboardObject.transform.position = hit.Value.point;
                        canPushOffWall = true;
                    }
                }
            }
            else
            {
                canPushOffWall = false;
                HidePushIndicator();

            }
        }
    }

    public void RayCastHandleStimDispenser(RaycastHit? hit)
    {
        if (hit.Value.transform.CompareTag("StimDispenser"))
        {
            StimDispenser stim = hit.Value.transform.parent.GetComponent<StimDispenser>();

            if (stim != null)
            {
                if (stim.IsUsable)
                {
                    lookingAtStim = true; 
                    stim.CanRefill = true;

                    //check to see if the player's stims aren't full
                    if (player.NumStims < 3)
                    {
                        //Debug.Log("I see a stim dispenser");

                        ShowBillboardUI(billboardObject,keyFIndicator, null, "refill e-stims");
                        billboardObject.transform.position = hit.Value.point;

                    }
                    else
                    {
                        ShowBillboardUI(billboardObject, keyFIndicator, null, "estims full");
                        billboardObject.transform.position = hit.Value.point;
                    }
                }
                else //if the stim dispenser is out of order
                {
                    //no logic here for now
                }

            }


        }
    }

    /// <summary>
    /// Raycast handler for the terminal event. Icon and text popup when raycast hits the deactivated terminal
    /// </summary>
    /// <param name="hit"></param>
    public void RayCastHandleTerminal(RaycastHit? hit)
    {
        if (hit.Value.transform.CompareTag("Terminal"))
        {
            Terminal terminal = hit.Value.transform.parent.GetComponent<Terminal>();
            //Debug.Log("terminal activated? " + terminal.isActivated);
            if (terminal != null)
            {
                terminalManager.CurrentTerminal = terminal;
                if (!wristMonitor.HasWristMonitor)
                {

                    ShowBillboardUI(billboardObject, null, new Color(1f,1f,1f,0f), null, "requires wrist monitor", true);
                    billboardObject.transform.position = hit.Value.point;
                    return;
                }

                if (terminal.isActivated)
                {
                    HideBillboardUI(billboardObject);
                    return;
                }
                else
                {
                    terminal.isLookedAt = true;
                    ShowBillboardUI(billboardObject,keyFIndicator, null, "press to reconnect alan", true);
                    billboardObject.transform.position = hit.Value.point;
                    //Debug.Log("Deactivated TERMINAL HIT");
                }
            }
        }

    }

    /// <summary>
    /// This needs to be incorporated with pick up script working directlyt in this script
    /// </summary>
    /// <param name="hit"></param>
    public void RayCastHandleFloatingObject(RaycastHit? hit)
    {
        if (hit.Value.transform.CompareTag("PickupObject"))
        {
            floatingObjInRaycast = true;
            //UpdateGrabberPosition(hit.Value.transform);
            //grabber.gameObject.GetComponent<RectTransform>().localScale = new Vector3(-1, 1, 1);
        }
    }

    public void HideInteractables()
    {
        //easy fix spam reset wasd in tutorialfor playtest, need to come back to ensure this is most efficient
        //<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<
        if (!player.TutorialMode)
        {
            //erase the input indicator
            inputIndicator.sprite = null;
            inputIndicator.color = new Color(0, 0, 0, 0);
            grabUIText.text = "";
            floatingObjInRaycast = false;
            /*doorManager.DoorUI.SetActive(false);*/

            HideBillboardUI(billboardObject);
        }
    }
    /// <summary>
    /// this method removes the grabber sprite from the screen. making sure there are no floating grabbers in the ui
    /// </summary>
    public void HideGrabber()
    {
        //Debug.Log("hide grabber called");
        grabber.sprite = null;
        grabber.color = new Color(0, 0, 0, 0); //transparent
        //set the bar in view bool as false
        if(player != null)
        player.PotentialGrabbedBar = null;
    }

    public void HidePushIndicator()
    {
        if (inputIndicator.sprite == spaceIndicator)
        {
            inputIndicator.sprite = null;
            inputIndicator.color = new Color(0, 0, 0, 0);

        }

        HideBillboardUI(pushBillboardObject);
    }

    public void ToggleThrowIndicatorVisible(bool visible)
    {
        if(inputIndicatorThrow != null)
        {
            if (visible)
            {
                inputIndicatorThrow.sprite = leftClickIndicator;
                inputIndicatorThrow.color = new Color(1, 1, 1, 1);
            }
            else
            {
                inputIndicatorThrow.sprite = null;
                inputIndicatorThrow.color = new Color(1, 1, 1, 0);
            }
        }
    }

    public void ReleaseGrabber()
    {
        grabber.sprite = openHand;
        inputIndicator.sprite = null;
        inputIndicator.color = new Color(0, 0, 0, 0);
    }

    /// <summary>
    /// This method calculates the closest bar in the player's screen. it will return a bar 
    /// transform so we can calculate its position relative to what ever raycasts, to get 
    /// one singular update grabber position call per frame
    /// </summary>
    /// <returns></returns>
    public Collider UpdateClosestBarInView()
    {
        //Debug.Log("updated closest bar in view executed");
        //check for all nearby bars to the player
        Collider[] nearbyBars = Physics.OverlapSphere(transform.position, player.GrabRange, barLayer);

        Collider[] nearbyObjects;



        // Only track floating objects if able to pick up object
        if (pickupScript.CanPickUp && !pickupScript.HeldObject)
        {
            nearbyObjects = Physics.OverlapSphere(transform.position, pickupScript.PickUpRange, pickupScript.ObjectLayer);
        }
        else
        {
            nearbyObjects = new Collider[0];
        }

        // merge bar and object arrays
        Collider[] totalNearby = nearbyBars.Concat(nearbyObjects).ToArray();

        //string allNames = string.Join(", ", nearbyBars.Select(c => c.name));
        //Debug.Log("Total nearby: " + allNames);


        //initialize a transform for the closest bar and distance to that bar
        Collider closestObject = null;
        float closestDistance = Mathf.Infinity;
        // this will be for checking the data of a barrier that may be hit between the player and the grabbable
        RaycastHit hit;
        //check through each bar in our array
        foreach (Collider obj in totalNearby)
        {
            // Skip barrier colliders
            //if (obj.CompareTag("Barrier")) continue;

            // we are going to skip objects that are blocked by an obstacle
            float distanceToObj = (obj.ClosestPoint(transform.position) - transform.position).magnitude;
            Vector3 directionToObj = (obj.ClosestPoint(transform.position) - transform.position).normalized;

            // Raycast toward object to see if a barrier is in the way

            if (Physics.Raycast(transform.position, directionToObj, out hit, distanceToObj, barrierLayer))
            {
                if (hit.transform.parent == null || !hit.transform.parent.CompareTag("Bar"))
                {
                    continue;
                }
            }

            //set specifications for the viewport
            Vector3 viewportPoint = player.cam.WorldToViewportPoint(obj.ClosestPoint(transform.position));

            //check if the bar is in the viewport and in front of the player
            if (viewportPoint.z > 0 && viewportPoint.x >= 0 && viewportPoint.x <= 1 && viewportPoint.y >= 0 && viewportPoint.y <= 1)
            {
                float distanceToBar = Vector3.Distance(transform.position, obj.ClosestPoint(transform.position));
                if (distanceToBar < closestDistance)
                {
                    closestDistance = distanceToBar;
                    closestObject = obj;
                }
            }
        }
        //the closest object is not null and the player is not currently grabbing
        if (closestObject != null && !player.IsGrabbing)
        {
            // ensure closest object is a bar
            if (closestObject.gameObject.CompareTag("Grabbable"))
            {
                //Debug.Log("closestbar called");
                //update the grabber if a new bar is detected
                if (player.PotentialGrabbedBar != closestObject)
                {
                    //the potential bar is now this bar in view
                    //Debug.Log(closestObject.name);
                    player.PotentialGrabbedBar = closestObject;
                    barInPeripheral = true;
                    //Debug.Log("update closest bar in view found a bar");              
                }
                //update the sprite for the grabber
                grabberRectTransform.localScale = new Vector3(1, 1, 1);
                return closestObject;
            }
        }
        if (!floatingObjInRaycast)
        {
            HideGrabber();
        }
        barInPeripheral = false;
        return null;
    }

    // this method will update the grabber icon's position based on the nearest grabbable object
    public void UpdateGrabberPosition(Collider bar)
    {
        if (bar == null)
        {
            player.CurrentGrabPosition = Vector3.zero;

            //if in tutorial mode
            if (player.TutorialMode)
            {
                //grabUIText.text = "press and hold 'RIGHT MOUSE BUTTON'";
                //set the sprite for the right click
                //<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<
                if (player.PotentialGrabbedBar == null)
                {
                    inputIndicator.sprite = null;
                    inputIndicator.color = new Color(0f, 0f, 0f, 0f);
                }
            }

            return;
        }

        uiBar = bar;


        if (player.CanGrab)
        {
            //check if there is a bar in the viewport
            if (bar != null)
            {
                //Debug.Log("updateGrabberexecuted");
                if (!player.IsGrabbing)
                {
                    // we need to calculate the point of the bar that is the closest to where the player is looking
                    // to do this first I will calculate the distance of the bar from the player
                    float distanceFromBar = Vector3.Distance(bar.transform.position, transform.position);
                    // now I will find the point that is the distance of the bar away from the player's forward
                    Vector3 focusPoint = player.cam.transform.position + player.cam.transform.forward * distanceFromBar;
                    // finally, I will test the grab point to the closest point on the bar to that focus point
                    Vector3 potentialGrabPosition = bar.ClosestPoint(focusPoint);

                    player.CurrentGrabPosition = potentialGrabPosition;
                }
            }
            //set the position of the bar as a screen point
            Vector3 screenPoint = player.cam.WorldToScreenPoint(player.CurrentGrabPosition);

            //ensure the grabber is on the screen
            if (screenPoint.z > 0 &&
                screenPoint.x > 0 && screenPoint.x < Screen.width &&
                screenPoint.y > 0 && screenPoint.y < Screen.height)
            {
                //update grabber position
                grabberRectTransform.position = screenPoint;

                //set hand icon open if not grabbing
                if (!player.IsGrabbing)
                {
                    grabber.sprite = openHand;
                    grabber.color = Color.white;

                    //if in tutorial mode
                    if (player.TutorialMode)
                    {
                        //grabUIText.text = "press and hold 'RIGHT MOUSE BUTTON'";
                        //set the sprite for the right click
                        //<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<
                        if(player.PotentialGrabbedBar != null)
                        {
                            inputIndicator.sprite = rightClickIndicator;
                            inputIndicator.color = new Color(1f, 1f, 1f, 0.5f);
                        }
                    }
                }
                //set closed hand icon if grabbing
                else if (player.IsGrabbing)
                {
                    grabber.sprite = closedHand;
                    grabber.color = Color.white;

                    //if in tutorial mode
                    if (player.TutorialMode)
                    {
                        //set the sprite for the wasd pending if they can propel
                        //<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<
                        if (player.CanPropel)
                        {
                            inputIndicator.sprite = WASDIndicator;
                            inputIndicator.color = new Color(1f, 1f, 1f, 0.5f);
                        }
                        else if (!player.CanPropel)
                        {
                            inputIndicator.sprite = null;
                            inputIndicator.color = new Color(0f, 0f, 0f, 0f);
                        }
                    }
                }
                //else
                //{
                //    //if in tutorial mode
                //    if (player.TutorialMode)
                //    {
                //        //grabUIText.text = "press and hold 'RIGHT MOUSE BUTTON'";
                //        //set the sprite for the right click
                //        //<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<
                //        inputIndicator.sprite = null;
                //        inputIndicator.color = new Color(0f, 0f, 0f, 0f);
                //    }
                //}
                HidePushIndicator();
            }
            //if the z position of the grabber is off screen
            else
            {
                if (player.IsGrabbing)
                {
                    //update grabber position
                    if (screenPoint.z < 0)
                    {
                        screenPoint *= -1;
                    }
                    //create the screen center so we can translate the grabber to the edge relative to its position behind us
                    Vector3 screenCenter = new Vector3(Screen.width, Screen.height, 0) / 2;

                    //make 00 center of the screen instead of bottom left
                    screenPoint -= screenCenter;

                    //find angle from center of screen to mouse position
                    //takes x and y and creates an angle between them
                    float angle = Mathf.Atan2(screenPoint.y, screenPoint.x);
                    //subtract by 90 degrees converted to radians
                    angle -= 90 * Mathf.Deg2Rad;

                    //create a cos and sin from our angle created
                    float cos = Mathf.Cos(angle);
                    float sin = -Mathf.Sin(angle);

                    //apply a translation to the screenpoint from center based on the angle we created
                    screenPoint = screenCenter + new Vector3(sin * 150, cos * 150, 0);

                    // y = mx + b format
                    float m = cos / sin;

                    Vector3 screenBounds = screenCenter * 0.9f;

                    //check up and down to see which boundary of the screen to place the marker on
                    if (cos > 0)
                    {
                        screenPoint = new Vector3(screenBounds.y / m, screenBounds.y, 0);
                    }
                    else
                    {
                        //down 
                        screenPoint = new Vector3(-screenBounds.y / m, -screenBounds.y, 0);
                    }
                    //if out of bounds, get point on appropriate side
                    if (screenPoint.x > screenBounds.x) //out of bounds, must be on the right
                    {
                        screenPoint = new Vector3(screenBounds.x, screenBounds.x * m, 0);
                    }
                    else if (screenPoint.x < -screenBounds.x) // out of bounds left
                    {
                        screenPoint = new Vector3(-screenBounds.x, -screenBounds.x * m, 0);
                    } //else in bounds

                    //remove coordinate translation
                    screenPoint += screenCenter;
                    grabberRectTransform.position = screenPoint;

                    //set hand icon open if not grabbing
                    if (!player.IsGrabbing)
                    {
                        grabber.sprite = openHand;
                        grabber.color = Color.white;
                    }
                    //set closed hand icon if grabbing
                    else if (player.IsGrabbing)
                    {
                        grabber.sprite = closedHand;
                        grabber.color = Color.white;
                    }

                    //grabber.transform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
                    HidePushIndicator();

                }
            }
        }
        else if (bar == null)
        {
            //remove the grabber
            HideGrabber();
        }
    }

    //previously there was only one billboard object, many calls exist with this assumption in mind, this overload works for them.
    public void ShowBillboardUI(Sprite icon, Transform parent = null, String text = "", bool hideCrosshair = false)
    {
        ShowBillboardUI(billboardObject, icon, new Color(1f, 1f, 1f, 1f), parent, text, hideCrosshair);
    }
    // billboard UI interactions
    public void ShowBillboardUI(GameObject targetBillboard, Sprite icon, Transform parent = null, String text = "", bool hideCrosshair = false)
    {
        ShowBillboardUI(targetBillboard, icon, new Color(1f, 1f, 1f, 1f), parent, text, hideCrosshair);
        //Debug.Log("hiding crosshair icon");
    }

    public void ShowBillboardUI(GameObject targetBillboard, Sprite icon, Color color, Transform parent = null, String text = "", bool hideCrosshair = false)
    {
        billBoardObjNeeded = true;
        //Debug.Log($"[Billboard] ShowBillboardUI called: icon={icon}, parent={parent?.name ?? "NULL"}, text='{text}'");
        if (targetBillboard != null && billBoardObjNeeded)
        {
            TextMeshProUGUI tmp = targetBillboard.GetComponentInChildren<TextMeshProUGUI>(true);
            Image image = targetBillboard.GetComponentInChildren<Image>(true);

            // only change things if they are different
            // only allows change if sprite, text, or parent is different from what it currently is
            if (image.sprite != icon ||
                tmp.text != text ||
                targetBillboard.transform.parent != parent)
            {
                //Debug.Log("[Billboard] change detected, updating display");
                // hides crosshair while billboard visible
                if (hideCrosshair)
                    crosshair.color = crosshair.color = new Color(1f, 1f, 1f, 0f);

                // set display settings
                image.sprite = icon;
                image.color = color;
                tmp.text = text;

                targetBillboard.transform.SetParent(parent, false);
                targetBillboard.transform.localPosition = Vector3.zero;
                targetBillboard.transform.localScale = new Vector3(iconScale,iconScale,iconScale);
                targetBillboard.transform.rotation = Quaternion.identity;

                // make visible
                targetBillboard.SetActive(true);
                //Debug.Log("showing billboard with text: " + text);
            }
            else
            {
                //Debug.Log("[Billboard] SKIPPED - no change detected (icon/text/parent identical to current state)");
            }
        }
        else
        {
            Debug.LogError($"[Billboard] billboardObject null={targetBillboard == null}, billBoardObjNeeded={billBoardObjNeeded}");
        }
    }

    //previously, there was only one billboard object, it is being updated so there are multiple, many calls exist assuming the previous setup, this overlord works for those.
    public void HideBillboardUI()
    {
        HideBillboardUI(billboardObject);
    }
    public void HideBillboardUI(GameObject targetBillboard)
    {
        if (targetBillboard != null && billBoardObjNeeded)
        {
            bool canHide = !pickupScript.CanPickUp &&
                      !CanPushOffNow &&
                      (terminalManager.currentTerminal == null || terminalManager.currentTerminal.isActivated) &&
                      !lookingAtStim &&
                      (currentInteractable == null || !currentInteractable.IsAvailableForInteraction);

            //Debug.Log($"[HideBillboard] canHide={canHide} | pickup={pickupScript.CanPickUp} " +
            //     $"push={CanPushOffNow} terminal={terminalManager.currentTerminal} " +
            //     $"stim={lookingAtStim} interactable={currentInteractable}");

            // make sure nothing currently needs the billboard
            // fence that prevents hiding the billboard if its currently being used by one of these said properties
            //~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
            // check for the event calls that are hardcoded into this script for some reason.
            // need to remove them later but I am currently deep into this task
            if (canHide)
            {
                // returns crosshair to full opacity
                crosshair.color = crosshair.color = new Color(1f, 1f, 1f, 1f);

                // deactivates billboard while not needed
                targetBillboard.SetActive(false);
                // removes itself as child of a parent
                targetBillboard.transform.SetParent(null,false);

                TextMeshProUGUI tmp = targetBillboard.GetComponentInChildren<TextMeshProUGUI>(true);
                Image image = targetBillboard.GetComponentInChildren<Image>(true);

                //Debug.Log("hiding billboard with text: " + tmp.text);

                // clear display settings
                // text - empty
                // sprite - empty
                tmp.text = "";
                image.sprite = null;

                //helper bool to ensure we only hide once
                billBoardObjNeeded = false;
            }

            else
            {
                // debug for billboard UI hiding
                //Debug.Log("prevented hiding");
                //Debug.Log(!pickupScript.CanPickUp);
                //Debug.Log(!CanPushOffNow);
                //Debug.Log(terminalManager.currentTerminal == null || terminalManager.currentTerminal.isActivated);
                //Debug.Log((dormHallEvent != null || !dormHallEvent.CanGrab));
                //Debug.Log((lockdownEvent != null || !lockdownEvent.CanPull));
                //Debug.Log(!lookingAtStim);
            }


        }

    }

    public void ForceDetachBillboard()
    {
        if (billboardObject != null)
        {
            Debug.Log("detachingt billboard");
            billboardObject.SetActive(false);
            billboardObject.transform.SetParent(transform, false);
        }
    }


    //Health Methods
    //controls the UI for the Player Health
    public void HandleHealthUI()
    {
        switch (player.PlayerHealth)
        {
            case 4:
                healthIndicator.sprite = null;
                healthIndicator.color = new Color(0, 0, 0, 0);
                break;
            case 3:
                healthIndicator.sprite = dangerIndicator;
                healthIndicator.color = new Color(1f, 1f, 1f, 0.5f);
                break;
            case 2:
                healthIndicator.sprite = midDangerIndicator;
                healthIndicator.color = Color.white;
                break;
            case 1:
                healthIndicator.sprite = highDangerIndicator;
                healthIndicator.color = Color.white;
                break;
            default:
                break;
        }
    }

    public void DoorUI()
    {
        inputIndicator.sprite = keyFIndicator;
        inputIndicator.color = new Color(1f, 1f, 1f, 0.5f);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(ReinitializeAfterFrame());
    }

    private IEnumerator ReinitializeAfterFrame()
    {
        // Wait for the end of the frame to ensure all objects are initialized
        yield return new WaitForEndOfFrame();

        // re-fetch scene bound manager references
        doorManager = FindFirstObjectByType<DoorManager>();
        terminalManager = FindFirstObjectByType<TerminalManager>();
        wristMonitor = FindFirstObjectByType<WristMonitor>();

        currentInteractable = null;

        // destroy stale instance of billboard UI
        if (billboardObject != null )
        {
            Destroy(billboardObject);
        }

        if (pushBillboardObject != null)
        {
            Destroy(pushBillboardObject);
        }
        //reinstantiate from prefab
        if (billboardPrefab != null)
        {
            billboardObject = Instantiate(billboardPrefab);
            billboardObject.SetActive(false);
        }
        else
        {
            Debug.LogError("billboardPrefab is NULL - not assigned in Inspector!");
        }
        //copied method
        if (pushBillboardObject != null)
        {
            pushBillboardObject = Instantiate(billboardPrefab);
            pushBillboardObject.SetActive(false);
        }
        else
        {
            Debug.LogError("billboardPrefab is NULL - not assigned in Inspector!");
        }


        // Optionally, you can also reset or update any UI elements here if needed
    }
    //void OnDrawGizmos()
    //{
    //    // Visualize the crosshair padding as a box in front of the camera
    //    if (player.cam != null && crosshairRectTransform != null)
    //    {
    //        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, crosshairRectTransform.position);

    //        // Define padded bounds
    //        float screenWidth = Screen.width;
    //        float screenHeight = Screen.height;
    //        Vector2 paddedMin = new Vector2(screenPoint.x - player.GrabPadding, screenPoint.y - player.GrabPadding);
    //        Vector2 paddedMax = new Vector2(screenPoint.x + player.GrabPadding, screenPoint.y + player.GrabPadding);

    //        // Draw a box at the grab range with padding
    //        Gizmos.color = Color.green;
    //        for (float x = paddedMin.x; x <= paddedMax.x; x += player.GrabPadding / 4f)
    //        {
    //            for (float y = paddedMin.y; y <= paddedMax.y; y += player.GrabPadding / 4f)
    //            {
    //                Ray ray = player.cam.ScreenPointToRay(new Vector3(x, y, 0));
    //                Gizmos.DrawRay(ray.origin, ray.direction * player.GrabRange);
    //            }
    //        }
    //    }
    //}

}
