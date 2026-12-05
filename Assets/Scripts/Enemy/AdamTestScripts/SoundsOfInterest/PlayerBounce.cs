using UnityEngine;

public class PlayerBounce : SoundOfInterest
{
    private GeistDirectorBrain geistDirector;
    private Transform geist;
    private Transform soundPos;
    private AudioSource audioSource;
    private SoundType soundType = SoundType.PlayerBounce;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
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

        if(audioSource == null)
        {
            audioSource = this.GetComponent<AudioSource>();
            if(audioSource == null)
            {
                Debug.LogError("AudioSource component not found on SoundOfInterest object.");
            }
        }
    }

    // Update is called once per frame
    protected override void Update()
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
        CheckDistanceToGeist(soundType);
    }
}
