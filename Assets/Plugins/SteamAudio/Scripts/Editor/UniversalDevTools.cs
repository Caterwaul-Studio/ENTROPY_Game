using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;


public class UniversalDevTools : EditorWindow
{
    //declare a gameobject so we can set the player as a reference.
    //with the reference to the player we can set the processes. 
    private Component geistBrain;
    private PropertyInfo geistWaypointProp, geistPathProp, geistGrabbingProp;
    private double nextGeistSearch;

    private GameObject player;

    //booleans for the all toggleable elements
    private bool invincible;
    private bool playerFreeMoveNoClip;

    // A float created to store the value of the no clip move speed, this is used for the slider in the dev tools
    // and also set the value in ZeroGravity.cs through reflection
    private float noClipMoveSpeed = 5f;

    // Gizmo toggles (static so DrawGizmo can read them)
    private static bool drawGrabRange = false;
    private static bool drawBarLines = true;
    private static bool drawLaunchDirection = false;
    private static bool drawBoundingSphere = false;

    private static bool drawGeist = false;
    private static bool showGeistStatus = true;
    private static bool drawGeistLabel = true;
    private static bool drawGeistWaypointLine = true;
    private static bool drawGeistPath = true;


    [MenuItem("Tools/UniversalDevTools")]
    public static void ShowWidow()
    {
        GetWindow(typeof(UniversalDevTools)); // Get window is a method inherited from EditorWindow
    }

    //this method will execute once the devtools window opens
    private void OnEnable()
    {
        FindPlayer();
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }
    public void OnGUI()
    {

        // Get a reference to the player
        // This is a reference to the container component of the player
        // ZeroGravity.cs is a component of "Zero G Player", therefore we need to search for the script in the children components
        if (player == null)
        {
            FindPlayer();
        }
        TryFindGeist();

        //create a label for the window also bold it so we can see it
        GUILayout.Label("Player Controller Tools", EditorStyles.boldLabel);

        // Create a toggle to allow the player to go into god mode
        // While in god mode, the bool will block the Health related methods inside of ZeroGravity.cs
        // Therefore, we cannot die
        invincible = EditorGUILayout.Toggle("->God Mode", invincible);
        playerFreeMoveNoClip = EditorGUILayout.Toggle("->Free Move with No Clip",  playerFreeMoveNoClip);
        //method calls to set up each section of the dev tools window
        PlayerControlsTools();
        GeistTools();
        // Gizmo toggles section
        GizmoToggles();
    }

    #region Helper Methods
    private void GizmoToggles()
    {
        // Gizmo toggles
        EditorGUILayout.Space();
        GUILayout.Label("Gizmos (Viewable in Scene View)", EditorStyles.boldLabel);
        drawGrabRange = EditorGUILayout.ToggleLeft("Draw Grab Range (grabRange)", drawGrabRange);
        drawBarLines = EditorGUILayout.ToggleLeft("Draw Bar Lines (potential / grabbed)", drawBarLines);
        drawLaunchDirection = EditorGUILayout.ToggleLeft("Draw Launch Direction (when grabbing)", drawLaunchDirection);
        drawBoundingSphere = EditorGUILayout.ToggleLeft("Draw Bounding Sphere (collision)", drawBoundingSphere);
    }

    private void PlayerControlsTools()
    {
        //ensure that we have a player reference
        if (player != null)
        {
            //Debug.Log("Player reference found: " + player.name, player);

            // editor scripts cannot directly reference runtime scripts
            //therefore we must use proper namespace to handle the component dynamically
            // note: we need to ensure that we are looking in the children of the player reference
            // as stated above, "player" is a reference to the container. ZeroGravity.cs is a component of its child, not itself
            Component playerScript = null;

            //This is a reference to the fps display counter
            Component fpsCounter = null;
            //array of all components of the player container
            Component[] allComponents = player.GetComponentsInChildren<Component>();
            //look for the ZeroGravity.cs component in the children
            foreach(Component comp in allComponents)
            {
                //Debug.Log("looking for player component)");
                //if the name of the component is "ZeroGravity"
                if (comp != null && comp.GetType().Name == "ZeroGravity")
                {
                    //set the player script to this component
                    playerScript = comp;
                }
                //if the name of the component is "FPS Display"
                if (comp != null && comp.GetType().Name == "FPSDisplay")
                {
                    // set the fps Counter to this component
                    fpsCounter = comp;
                    //let the checks continue as we are still looking for the "ZeroGravity" as well
                }
                //once we have found both components
                if(playerScript != null && fpsCounter != null)
                {
                    //break the loop
                    break;
                }
            }

            //ensure the script is not empty
            if (playerScript != null)
            {
                // use reflection to access all necessary properties created in ZeroGravity.cs
                System.Type type = playerScript.GetType();
                PropertyInfo godModeProp = type.GetProperty("GodMode");
                PropertyInfo freeMoveNoClipProp = type.GetProperty("PlayerFreeMoveNoClip");
                PropertyInfo noClipMoveSpeedProp = type.GetProperty("NoClipMoveSpeed");
                PropertyInfo healthProp = type.GetProperty("PlayerHealth");
                PropertyInfo isDeadProp = type.GetProperty("IsDead");
                // use reflection again to get the FPS property
                PropertyInfo fpsProp = null;
                if (fpsCounter != null)
                {
                    System.Type fpsType = fpsCounter.GetType();
                    fpsProp = fpsType.GetProperty("FPS");
                }
                else
                {
                    EditorGUILayout.HelpBox("No FPS Display component found on the player object!", MessageType.Warning);
                }
                // where we store logic for all player controller tools
                //calling methods that create and display the tools
                SetHealth(playerScript, healthProp);
                GodMode(playerScript, godModeProp);
                FreeMoveNoClip(playerScript, freeMoveNoClipProp);  
                NoClipMoveSpeedSlider(playerScript, noClipMoveSpeedProp);

                //display the current player status
                PlayerStatus(playerScript, healthProp, isDeadProp, fpsCounter, fpsProp);

                //This method forces the GUI to restore each frame. Without it the GUI only updates once when first being created or the when the player provides input
                Repaint();
            } // Below are error calls that show directly in the GUI, if something is wrong with finding a specific component you will know which one 
            else
            {
                EditorGUILayout.HelpBox("No ZeroGravity component found on the player object!", MessageType.Warning);
            }
        }
        else
        {
            EditorGUILayout.HelpBox("Please assign a player reference to enable dev tools.", MessageType.Info);
        }
    }

    private void FindPlayer()
    {
        // Store a reference based n a call searching for "Player" component in scene
        // this is intensive, however only performs when player is null. So only happens once on scene load. 
        foreach (GameObject tagged in GameObject.FindGameObjectsWithTag("Player"))
        {
            foreach (Component c in tagged.GetComponentsInParent<Component>(true))
            {
                if (c != null && c.GetType().Name == "ZeroGravity")
                {
                    player = c.gameObject;
                    return;
                }
            }
        }
    }

    private void SetHealth(UnityEngine.Component playerScript, PropertyInfo healthProp)
    {
        if (healthProp == null)
        {
            EditorGUILayout.HelpBox("PlayerHealth property not found! Make sure it exists in ZeroGravity.cs", MessageType.Error);
            return;
        }

        int currentHealth = (int)healthProp.GetValue(playerScript);

        EditorGUI.BeginChangeCheck();
        int newHealth = EditorGUILayout.IntSlider("->Set Health", currentHealth, 0, 4);
        if (EditorGUI.EndChangeCheck())
        {
            healthProp.SetValue(playerScript, newHealth);
        }
    }
    private void GodMode(UnityEngine.Component playerScript, PropertyInfo godModeProp)
    {
        //if the god mode property reference we store is not empty
        if (godModeProp != null)
        {
            //set the GodMode bool within ZeroGravity.cs to the toggle we created for the EditorWindow
            godModeProp.SetValue(playerScript, invincible);
        }
        else
        {
            EditorGUILayout.HelpBox("GodMode property not found! Make sure you added it to ZeroGravity.cs", MessageType.Error);
        }
    }

    private void FreeMoveNoClip(UnityEngine.Component playerScript, PropertyInfo freeMoveNoClipProp)
    {
        if(freeMoveNoClipProp != null)
        {
            freeMoveNoClipProp.SetValue(playerScript, playerFreeMoveNoClip);

            //store logic to create a pop up to display the free move controls once the player clicks on the checkbox
            if (playerFreeMoveNoClip)
            {
                EditorGUILayout.HelpBox(
                    "Controls:\n" +
                    "W/S -> Forward & Back\n" +
                    "A/D -> Left & Right\n" +
                    "Q/E -> Roll\n" +
                    "Space -> Up\n" +
                    "C -> Down",
                    MessageType.None
                    );
            }
            else
            {
                //set the player rb .IsKinematic to false
                FieldInfo rbField = playerScript.GetType().GetField("rb", BindingFlags.NonPublic | BindingFlags.Instance);
                if(rbField != null)
                {
                    Rigidbody rb = rbField.GetValue(playerScript) as Rigidbody;
                    if(rb != null)
                    {
                        rb.isKinematic = false;
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox("Rigidbody field not found! Make sure you have a Rigidbody component and that it's assigned to the 'rb' field in ZeroGravity.cs", MessageType.Error);
                }
            }
        }
        else
        {
            EditorGUILayout.HelpBox("FreeMoveNoClip property not found! Make sure you added it to ZeroGravity.cs", MessageType.Error);
        }
    }

    private void NoClipMoveSpeedSlider(UnityEngine.Component playerScript, PropertyInfo noClipMoveSpeedProp)
    {
        if(noClipMoveSpeedProp == null)
        {
            EditorGUILayout.HelpBox("NoClipMoveSpeed property not found!", MessageType.Error);
            return;
        }

        noClipMoveSpeed = EditorGUILayout.Slider("->MoveSpeed", noClipMoveSpeed, 0.01f, 10f);
        noClipMoveSpeedProp.SetValue(playerScript, noClipMoveSpeed);
    }

    private void PlayerStatus(UnityEngine.Component playerScript, PropertyInfo healthProp, PropertyInfo isDeadProp, UnityEngine.Component fpsCounter, PropertyInfo fpsProp)
    {
        //display current status
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Status:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("FPS: " + Mathf.Round((float)fpsProp.GetValue(fpsCounter)) + " also view in game - 'P' key", EditorStyles.boldLabel);

        if (healthProp != null)
        {
            EditorGUILayout.LabelField("Player Health: " + healthProp.GetValue(playerScript));
        }

        if (isDeadProp != null)
        {
            bool isDead = (bool)isDeadProp.GetValue(playerScript);
            EditorGUILayout.LabelField("Is Dead: " + (isDead ? "Yes" : "No"));
        }
    }

    #endregion

    #region Geist
    private void TryFindGeist()
    {
        if (geistBrain != null || !Application.isPlaying) return;
        if (EditorApplication.timeSinceStartup < nextGeistSearch) return;
        nextGeistSearch = EditorApplication.timeSinceStartup + 1.0; // don't scan the scene every repaint
        FindGeist();
    }

    private void FindGeist()
    {
        if (!Application.isPlaying) return;

        foreach (MonoBehaviour mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb != null && mb.GetType().Name == "GeistDirectorBrain")
            {
                geistBrain = mb;
                System.Type t = mb.GetType();
                geistWaypointProp = t.GetProperty("CurrentWaypoint");
                geistPathProp = t.GetProperty("Path");
                geistGrabbingProp = t.GetProperty("IsGrabbingPlayer");
                return;
            }
        }
    }

    private Component GetGeistWaypoint()
    {
        return geistWaypointProp != null ? geistWaypointProp.GetValue(geistBrain) as Component : null;
    }

    private int GetGeistPathCount()
    {
        System.Collections.ICollection path = geistPathProp != null ? geistPathProp.GetValue(geistBrain) as System.Collections.ICollection : null;
        return path != null ? path.Count : 0;
    }

    private void GeistTools()
    {
        EditorGUILayout.Space();
        GUILayout.Label("Geist Tools", EditorStyles.boldLabel);

        showGeistStatus = EditorGUILayout.ToggleLeft("Show Geist Status", showGeistStatus);
        drawGeist = EditorGUILayout.ToggleLeft("Draw Geist Position (Scene View)", drawGeist);
        if (drawGeist)
        {
            EditorGUI.indentLevel++;
            drawGeistLabel = EditorGUILayout.ToggleLeft("Label", drawGeistLabel);
            drawGeistWaypointLine = EditorGUILayout.ToggleLeft("Line to Current Waypoint", drawGeistWaypointLine);
            drawGeistPath = EditorGUILayout.ToggleLeft("Remaining Path", drawGeistPath);
            EditorGUI.indentLevel--;
        }

        if (geistBrain == null)
        {
            EditorGUILayout.HelpBox(Application.isPlaying ? "Searching for the Geist..." : "Enter Play mode, the Geist is spawned at runtime.", MessageType.Info);
            return;
        }

        Vector3 pos = geistBrain.transform.position;

        if (showGeistStatus)
        {
            Component wp = GetGeistWaypoint();
            EditorGUILayout.LabelField("Active: " + (geistBrain.gameObject.activeInHierarchy ? "Yes" : "No (dormant)"));
            EditorGUILayout.LabelField("Position: " + pos.ToString("F1"));
            EditorGUILayout.LabelField("Current Waypoint: " + (wp != null ? wp.name : "None"));
            EditorGUILayout.LabelField("Path Remaining: " + GetGeistPathCount());
            if (geistGrabbingProp != null)
                EditorGUILayout.LabelField("Grabbing Player: " + geistGrabbingProp.GetValue(geistBrain));
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Select Geist")) Selection.activeGameObject = geistBrain.gameObject;
        if (GUILayout.Button("Frame in Scene View") && SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.Frame(new Bounds(pos, Vector3.one * 3f), false);
        EditorGUILayout.EndHorizontal();
    }

    private void DrawGeistGizmos(SceneView sceneView)
    {
        if (geistBrain == null) return;

        Vector3 pos = geistBrain.transform.position;
        Component wp = GetGeistWaypoint();

        // marker always draws while the main toggle is on
        Handles.color = Color.magenta;
        Handles.DrawWireDisc(pos, Vector3.up, 1f);
        Handles.DrawWireDisc(pos, Vector3.right, 1f);
        Handles.DrawWireDisc(pos, Vector3.forward, 1f);

        if (drawGeistLabel)
            Handles.Label(pos + Vector3.up * 1.3f, "Geist" + (wp != null ? "\n@ " + wp.name : ""));

        if (drawGeistWaypointLine && wp != null)
        {
            Handles.color = Color.yellow;
            Handles.DrawLine(pos, wp.transform.position);
        }

        if (drawGeistPath)
        {
            System.Collections.IEnumerable path = geistPathProp != null ? geistPathProp.GetValue(geistBrain) as System.Collections.IEnumerable : null;
            if (path != null)
            {
                Handles.color = Color.green;
                Vector3 previous = pos;
                foreach (object o in path)
                {
                    Component pw = o as Component;
                    if (pw == null) continue;
                    Handles.DrawLine(previous, pw.transform.position);
                    previous = pw.transform.position;
                }
            }
        }

        sceneView.Repaint();
    }
    #endregion

    #region Gizmo Draw Methods
    /// <summary>
    /// Handles custom scene view rendering for visualizing player-related gizmos in the Unity Editor.
    /// </summary>
    /// <remarks>This method is intended to be used within the Unity Editor to provide visual debugging aids,
    /// such as grab ranges, bounding spheres, and directional indicators for the player. It should be called from an
    /// editor script's scene GUI event handler. The method does not execute in play mode or in builds.</remarks>
    /// <param name="sceneView">The SceneView instance in which the custom gizmos are drawn.</param>
    private void OnSceneGUI(SceneView sceneView)
    {
        if (drawGeist) DrawGeistGizmos(sceneView);
        // ensure the player reference is valid
        if (player == null) return;

        // find ZeroGravity component
        Component zeroGravity = null;
        foreach (Component comp in player.GetComponentsInChildren<Component>())
        {
            // check for ZeroGravity component by name
            if (comp != null && comp.GetType().Name == "ZeroGravity")
            {
                // set the component reference
                zeroGravity = comp;
                //break the loop once found
                break;
            }
        }
        //ensure we found the ZeroGravity component
        if (zeroGravity == null) return;

        // use reflection to access necessary fields and properties
        System.Type zgType = zeroGravity.GetType();
        //store player position
        Vector3 playerPos = zeroGravity.transform.position;

        // grab range
        if (drawGrabRange)
        {
            PropertyInfo grabRangeProp = zgType.GetProperty("GrabRange");
            if (grabRangeProp != null)
            {
                float grabRange = (float)grabRangeProp.GetValue(zeroGravity);
                Handles.color = Color.cyan;
                Handles.DrawWireDisc(playerPos, Vector3.up, grabRange);
                Handles.DrawWireDisc(playerPos, Vector3.right, grabRange);
                Handles.DrawWireDisc(playerPos, Vector3.forward, grabRange);
            }
        }

        // bounding sphere
        if (drawBoundingSphere)
        {
            FieldInfo boundingSphereField = zgType.GetField("boundingSphere", BindingFlags.NonPublic | BindingFlags.Instance);
            if (boundingSphereField != null)
            {
                CapsuleCollider bs = boundingSphereField.GetValue(zeroGravity) as CapsuleCollider;
                if (bs != null)
                {
                    Handles.color = new Color(0f, 0.5f, 1f, 0.8f);
                    Handles.DrawWireDisc(playerPos, Vector3.up, bs.radius + 0.01f);
                    Handles.DrawWireDisc(playerPos, Vector3.right, bs.radius + 0.01f);
                    Handles.DrawWireDisc(playerPos, Vector3.forward, bs.radius + 0.01f);
                }
            }
        }

        // bar lines
        if (drawBarLines)
        {
            // potential bar - yellow line
            FieldInfo potentialBarField = zgType.GetField("potentialGrabbedBar", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (potentialBarField != null)
            {
                Collider potentialBar = potentialBarField.GetValue(zeroGravity) as Collider;
                if (potentialBar != null)
                {
                    Handles.color = Color.yellow;
                    Handles.DrawLine(playerPos, potentialBar.transform.position);
                    Handles.Label(potentialBar.transform.position, "Potential Bar");
                }
            }

            // grabbed bar - green line
            PropertyInfo grabbedProp = zgType.GetProperty("GrabbedBar");
            if (grabbedProp != null)
            {
                Collider grabbedBar = grabbedProp.GetValue(zeroGravity) as Collider;
                if (grabbedBar != null)
                {
                    Handles.color = Color.green;
                    Handles.DrawLine(playerPos, grabbedBar.transform.position);
                    Handles.Label(grabbedBar.transform.position, "Grabbed Bar");
                }
            }
        }

        // launch direction
        if (drawLaunchDirection)
        {
            FieldInfo camField = zgType.GetField("cam", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo thrustField = zgType.GetField("thrust1D", BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo strafeField = zgType.GetField("strafe1D", BindingFlags.NonPublic | BindingFlags.Instance);
            PropertyInfo isGrabbingProp = zgType.GetProperty("IsGrabbing");

            if (camField != null && thrustField != null && strafeField != null && isGrabbingProp != null)
            {
                bool isGrabbing = (bool)isGrabbingProp.GetValue(zeroGravity);
                if (isGrabbing)
                {
                    Camera cam = camField.GetValue(zeroGravity) as Camera;
                    float thrust = (float)thrustField.GetValue(zeroGravity);
                    float strafe = (float)strafeField.GetValue(zeroGravity);

                    if (cam != null)
                    {
                        Vector3 launchDir = (cam.transform.forward * thrust + cam.transform.right * strafe).normalized;
                        if (launchDir.magnitude > 0.01f)
                        {
                            Handles.color = Color.red;
                            Handles.DrawLine(playerPos, playerPos + launchDir * 3f);
                            Handles.Label(playerPos + launchDir * 3f, "Launch");
                        }
                    }
                }
            }
        }
        //need to repaint the scene view to ensure the gizmos update in real time as we change values in the dev tools
        sceneView.Repaint();
    }
    #endregion
}
