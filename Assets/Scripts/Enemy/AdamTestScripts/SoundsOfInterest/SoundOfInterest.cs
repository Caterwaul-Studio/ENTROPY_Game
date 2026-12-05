using UnityEngine;

public class SoundOfInterest : MonoBehaviour
{
    public GeistDirectorBrain geistDirector;
    public Transform geist;
    public Transform soundPos;
    public AudioSource audioSource;
    public SoundType soundType;

    public enum SoundType {
        PlayerBounce,
        PlayrKickOffWall,
        ThrownItemBounce,
        ItemPickup,
        Etinguisher,
    }


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected virtual void Start()
    {
        //refind persistent player is mising
        if (geistDirector == null)
        {
            geistDirector = FindFirstObjectByType<GeistDirectorBrain>();
            if (geistDirector != null)
            {
                geist = geistDirector.gameObject.transform;
            }
            else
            {
                Debug.LogError("GeistDirctor not found in the scene.");
            }
        }

        soundPos = transform;
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                Debug.LogError("AudioSource component not found on SoundOfInterest object.");
        }
    }

    // Update is called once per frame
    protected virtual void Update()
    {
        //refind persistent player is mising
        if (geistDirector == null)
        {
            geistDirector = FindFirstObjectByType<GeistDirectorBrain>();
            if (geistDirector != null)
            {
                geist = geistDirector.gameObject.transform;
            }
            else
            {
                Debug.LogError("GeistDirctor not found in the scene.");
            }
        }
        if(geistDirector != null && geist != null)
            CheckDistanceToGeist(soundType);
    }

    public void CheckDistanceToGeist(SoundType soundType)
    {
        //get distance between the sound and the geist as target
        Vector3 distanceVector = soundPos.position - geist.position;
        float distance = distanceVector.magnitude;
        float radius = geistDirector.detectionRadius > 0f ? geistDirector.detectionRadius : geistDirector.defaultDetectionRadius;
        //if the distance is less than the detectionradius, and sound playing
        //alert the geist
        if (distance < radius / 2f && audioSource.isPlaying)
        {
            //Debug.Log($"[SOI-1] {name} in range: dist={distance:F1} radius={radius:F1} type={soundType}", this);
            geistDirector.AddToPotentialSoundsOfInterests(audioSource, soundType);
        }
        else if (audioSource.isPlaying)
        {
            //Debug.Log($"[SOI-1] {name} playing but OUT of range: dist={distance:F1} radius={radius:F1}", this);
        }
    }
}
