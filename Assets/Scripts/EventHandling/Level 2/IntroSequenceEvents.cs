using UnityEngine;
using System.Collections;

public class Lvl2IntroSequenceEvents : Event
{
    private PersistantManager persistantManager;
    private GameObject player;
    private ZeroGravity zeroGravity;
    private InventoryManager inventoryManager;

    //flashlight references
    private Flashlight flashlight;

    //event trigger references
    private BoxCollider GeistHallRunTrigger;
    private BoxCollider GeistHallAppearTrigger;

    //bar group
    [Header("Bars")]
    [SerializeField] private GameObject barsGroup;
    public Material[] barsMaterials;
    public MeshRenderer[] barsMeshes;
    private Color[] initBarEmissives;
    

    [Header("Light Glitch")]
    public AnimationCurve glitchCurve;
    //bool flags for event triggers
    public float powerDownDuration = 1f;
    public float glitchDuration = 10f; // How long one cycle of the curve takes
    public float intensityMultiplier = 1f;
    [Header("Light Restore")]
    public float restoreDuration = 3f;
    public float restoreFrequency = 15f;

    [Header("Auxilliary Lights")]
    //light group
    [SerializeField] private GameObject lightsGroup;
    [SerializeField] private MeshRenderer[] lightMeshes;
    public Light[] lights;
    private Material[] lightMaterials;
    private float[] initLightIntensities;
    private Color[] initLightEmissives;

    [Header("Hazard Lights")]
    //hazard light group
    public GameObject hazardLightGroup;
    public HazardLight[] hazardLights;

    [Header("Wall Lights")]
    //wall lights
    public GameObject wallLightGroup;
    public MeshRenderer[] wallLightMeshes;
    public Material[] wallLightMaterials;
    public Color[] initWallLightEmissionColors;

    [Header("Doors")]
    //doors references
    [SerializeField] private DoorScript[] doorScripts;
    [SerializeField] private GameObject doorsGroup;
    [SerializeField] private MeshRenderer[] doorMeshes;
    [SerializeField] private Material[] doorMaterials;
    Color[] initDoorEmissionColors;
    [SerializeField] private DoorScript exitFromStorage;

    [Header("Connectors")]
    //connector references
    [SerializeField] private GameObject connectorGroup;
    [SerializeField] private MeshRenderer[] connectorMeshes;
    [SerializeField] private Material[] connectorMaterials;
    Color[] initConnectorEmissionColors;

    [Header("Floating Objects Static Before Event")]
    [SerializeField] private GameObject floatingObjectsGroup;
    [SerializeField] private FloatingObject[] floatingObjects;

    [Header("Cubby Doors Static Before Event")]
    [SerializeField] private GameObject cubbyDoorsGroup;
    [SerializeField] private HingeJoint[] cubbyDoors;

    [Header("Walls to shake")]
    [SerializeField] private GameObject[] wallsArray;
    [SerializeField] private Vector3[] wallOrigins;
    [SerializeField] private AnimationCurve wallShakeCurve;
    [SerializeField] float wallShakeDuration = 10f;
    [SerializeField] float wallShakeMagnitude = 0.05f;
    [SerializeField] float wallShakeFrequency = 25f;

    [Header("Geist Cutscene")]
    //Geist and Animator
    [SerializeField] private SpawnGeistBehavior geistSpawner;
    [SerializeField] private GeistsCutsceneRoute hallRunRoute;
    private bool hallRunPlayed;

    [SerializeField] private GeistsCutsceneRoute hallAppearRoute;
    private bool hallAppearPlayed;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        persistantManager = PersistantManager.Instance;
        if (persistantManager != null)
        {
            player = persistantManager.PlayerObject;
            zeroGravity = persistantManager.Player;
            inventoryManager = persistantManager.InventoryManager;
            flashlight = inventoryManager.flashlight;
        }
        else
        {
            Debug.LogError("PersistantManager not found in the scene.");
        }
        //store the light data using a helper function from Event.cs
        lights = GetLights(lightsGroup);
        initLightIntensities = GetLightIntensities(lights);
        var (mats, meshes, initEmissive) = GetObjectMaterialsPerObject(lightsGroup);
        lightMaterials = mats;
        lightMeshes = meshes;
        initLightEmissives = initEmissive;

        //hazardlights
        hazardLights = GetHazardLights(hazardLightGroup);

        //bars
        var (matsb, meshesb, initEmissivesb) = GetObjectMaterialsPerObject(barsGroup);
        barsMaterials = matsb;
        barsMeshes = meshesb;
        initBarEmissives = initEmissivesb;

        //wall lights
        var (matsw, meshsw, initEmissivesw) = GetObjectMaterialsPerObject(wallLightGroup);
        wallLightMaterials = matsw;
        wallLightMeshes = meshsw;
        initWallLightEmissionColors = initEmissivesw;

        //doors
        var (matsd, meshesd, initEmissivesd) = GetObjectMaterialsPerObject(doorsGroup);
        doorMaterials = matsd;
        doorMeshes = meshesd;
        initDoorEmissionColors = initEmissivesd;
        doorScripts = GetDoors(doorsGroup);
        StoreDoorStates(doorScripts);

        //connectors
        var (matsc, meshesc, initEmissivesc) = GetObjectMaterialsPerObject(connectorGroup);
        connectorMaterials = matsc;
        connectorMeshes = meshesc;
        initConnectorEmissionColors = initEmissivesc;

        //floating objects
        floatingObjects = GetFloatingObjects(floatingObjectsGroup);
        SetFloatingObjsStaticState(floatingObjects);

        //cubby doors
        cubbyDoors = GetCubbyDoors(cubbyDoorsGroup);
        SetCubbyDoorStaticState(true, cubbyDoors);

        //walls
        wallOrigins = GetWallsOrigins(wallsArray);
    }

    // Update is called once per frame
    protected override void Update()
    {

    }

    #region storage room impact tremor
    public void TriggerExplosion()
    {
        StartCoroutine(ExplosionRocksTheShip());
    }

    public IEnumerator ExplosionRocksTheShip()
    {
        //Debug.Log("ExplosionRocksTheShip event started.");
        //flag that guards if th flashlight has been aquired
        if (flashlight.HasFlashlight)
        {
            yield return new WaitForSeconds(3f);

            //start rumbling of the walls
            StartCoroutine(ShakeWalls(wallsArray, wallOrigins, wallShakeCurve, wallShakeDuration, wallShakeMagnitude, wallShakeFrequency));

            //floating objects spill out of cubbys
            SetCubbyDoorStaticState(false, cubbyDoors);

            yield return new WaitForSeconds(1f);
            //start glitching of the lights
            StartCoroutine(GlitchLights(
                lights, lightMaterials, glitchCurve, glitchDuration,
                intensityMultiplier, initLightEmissives, 1f));
            //bars glitch with this
            StartCoroutine(GlitchObjectEmissives(
                barsMaterials, glitchCurve, glitchDuration, initBarEmissives, 1f));
            //wall lights glitch too
            StartCoroutine(GlitchObjectEmissives(
                wallLightMaterials, glitchCurve, glitchDuration, 
                initWallLightEmissionColors, 1f));
            //connector lights
            StartCoroutine(GlitchObjectEmissives(
                connectorMaterials, glitchCurve, glitchDuration,
                initConnectorEmissionColors, 1f));
            //door lights
            //StartCoroutine(GlitchObjectEmissives(
            //    doorMaterials, glitchCurve, glitchDuration,
            //    initDoorEmissionColors, 1f));
            //set doors broken
            StartCoroutine(SetBrokenDoors(true, false, doorScripts, 1f));
            
            yield return new WaitForSeconds(3f);
            //turn on the hazard lights
            StartCoroutine(SetActiveHazardLights(true, hazardLights, .5f));
            yield return new WaitForSeconds(8f);

            //everything shuts off, lights, power, doors etc.
            StartCoroutine(SetActiveHazardLights(false, hazardLights, .5f));
            StartCoroutine(SetBrokenDoors(false, false, doorScripts, 1f));
            exitFromStorage.SetState(DoorScript.States.Closed);
        }
        yield return new WaitForSeconds(1f);
    }
    #endregion

    #region power restored
    public void TriggerPowerRestored()
    {
        StartCoroutine(PowerRestored());
    }

    private IEnumerator PowerRestored()
    {
        //Debug.Log("Power restored called");

        yield return StartCoroutine(FlickerLightsOn(
            lights, initLightIntensities, lightMaterials, initLightEmissives, restoreDuration, restoreFrequency));

        StartCoroutine(FlickerLightsOn(null, null, barsMaterials, initBarEmissives, restoreDuration, restoreFrequency));
        StartCoroutine(FlickerLightsOn(null, null, wallLightMaterials, initWallLightEmissionColors, restoreDuration, restoreFrequency));
        StartCoroutine(FlickerLightsOn(null, null, connectorMaterials, initConnectorEmissionColors, restoreDuration, restoreFrequency));
        StartCoroutine(FlickerLightsOn(null, null, doorMaterials, initDoorEmissionColors, restoreDuration, restoreFrequency));

        StartCoroutine(SetBrokenDoors(false, true, doorScripts, 1f));
    }

    #endregion

    #region Geist spooks
    public void TriggerGeistHallRun()
    {
        if (geistSpawner == null)
            geistSpawner = FindFirstObjectByType<SpawnGeistBehavior>(FindObjectsInactive.Include);

        Debug.Log($"HallRun: spawner={(geistSpawner != null ? geistSpawner.name : "NONE")}, " +
                  $"cutscene={geistSpawner != null && geistSpawner.Cutscene != null}", this);

        TriggerGeistCutscene(ref hallRunPlayed, geistSpawner, hallRunRoute);
    }

    public void TriggerGeistAppear()
    {
        TriggerGeistCutscene(ref hallAppearPlayed, geistSpawner, hallAppearRoute);
    }

    #endregion
}
