using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;


public class FuseboxTest : Event, IInteractable
{
    [SerializeField]
    GameObject powerManagerObject;
    PowerManager powerManager;
    public int storedFuses;
    //private bool inRange = false;
    [SerializeField]
    private bool canInteract = false;
    public bool interacting = false;
    private GameObject playerObj;
    private ZeroGravity playerScript;
    [SerializeField] private GameObject target;
    [SerializeField] private Camera mainCamera;
    [SerializeField]
    private UnityEngine.UI.Image crosshair;
    private RectTransform crosshairRectTransform;
    [SerializeField]
    private LayerMask buttonLayer;

    //IInteractable related fields
    [SerializeField]
    private Sprite promptIcon;
    [SerializeField]
    private InputActionReference interactActionReference;
    [SerializeField]
    private Transform billboardParent;

    //IInteractable related Properties
    // is the interactable available for interaction
    public bool IsAvailableForInteraction { get { return true; } }
    // does hovering on this object hide the crosshair
    public bool HideCrosshairOnLook { get { return false; } }
    // the prompt icon for interacting, usually F key indicator sprite
    public Sprite PromptIcon { get { return promptIcon; } }
    // what color is the prompt, usually white
    public Color PromptColor { get { return interacting ? Color.clear : Color.white; } }
    // what message goes on this interactable
    public string PromptText { get { return interacting ? "" : "Use Fusebox"; } }
    //where does the billboard object appear on screen
    public Transform BillboardParent { get { return billboardParent; } }

    //IInteractable methods
    public void OnLookEnter() { canInteract = true; Debug.Log("Looked at fusebox"); }
    public void OnLookExit() { canInteract = false; Debug.Log("Looked away from fusebox"); }

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (canInteract && !interacting)
        {
            interacting = true;
            playerScript.PlayerCutSceneHandler(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Move player smoothly to the fusebox
            StartCoroutine(LerpPosition(target.transform.position, 0.75f, true));
        }
        else if (interacting)
        {
            interacting = false;
            playerScript.PlayerCutSceneHandler(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void OnEnable()
    {
        if (interactActionReference)
        {
            interactActionReference.action.performed += OnInteract;
        }
    }

    private void OnDisable()
    {
        if (interactActionReference)
        {
            interactActionReference.action.performed -= OnInteract;
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        playerScript = FindFirstObjectByType<ZeroGravity>();
        playerObj = playerScript.gameObject;
        mainCamera = playerObj.transform.Find("MainCamera").GetComponent<Camera>();
        powerManager = powerManagerObject.GetComponent<PowerManager>();
        crosshairRectTransform = crosshair.GetComponent<RectTransform>();
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();
        if (interacting && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Debug.Log("Reached Fusebox Raycast");
            //Ray mouseRay = new Ray(mainCamera.transform.position, mainCamera.transform.forward);
            Ray mouseRay = mainCamera.ScreenPointToRay(new Vector3(crosshairRectTransform.position.x, crosshairRectTransform.position.y, 0));
            Debug.DrawRay(mouseRay.origin, mouseRay.direction, Color.green);
            RaycastHit hit;
            if (Physics.Raycast(mouseRay, out hit, 100f, buttonLayer) && hit.transform.tag == "FuseSpace") {
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    powerManager.PowerKeyPress(hit.transform.name);
                }
            }
            /*if (Keyboard.current[Key.Digit1].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("A1");
            }
            if (Keyboard.current[Key.Digit2].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("A2");
            }
            if (Keyboard.current[Key.Digit3].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("A3");
            }
            if (Keyboard.current[Key.Digit4].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("B1");
            }
            if (Keyboard.current[Key.Digit5].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("B2");
            }
            if (Keyboard.current[Key.Digit6].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("B3");
            }
            if (Keyboard.current[Key.Digit7].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("C1");
            }
            if (Keyboard.current[Key.Digit8].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("C2");
            }
            if (Keyboard.current[Key.Digit9].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("C3");
            }
            if (Keyboard.current[Key.Digit0].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("D1");
            }
            if (Keyboard.current[Key.Minus].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("D2");
            }
            if (Keyboard.current[Key.Equals].wasPressedThisFrame)
            {
                powerManager.PowerKeyPress("D3");
            }*/
        }
    }
    /*
    private void OnTriggerEnter(Collider other)
    {
        if(other.tag == "Player")
        {
            inRange = true;
        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.tag == "Player")
        {
            inRange = false;
        }
    }*/
}
