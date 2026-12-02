using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum GeistCondition { Sensing = 0, NonSensing = 1 }
public enum CauseType { Unknown = 0, Sound = 1, ZoneHint = 2, LastKnownPos = 3, LocationHint = 4, RandomRoam = 5, Scripted = 6 }
public enum ActionType { Bounce = 1, Stim = 2, GrabItem = 3, ThrowItem = 4, KickWall = 5, PowerZone = 6, BarGrab = 7, Propel = 8 }
public enum OutcomeType { None = 0, Grabbed = 1, Killed = 2 }

// channel: 0 = cause, 1 = player action, 2 = encounter, 3 = outcome
[Serializable]
public class TelemetryEvent
{
    public float t; public int channel; public int code; public float dist;
    public Vector3 geistPos; public Vector3 playerPos;
}

[Serializable]
public class Encounter
{
    public int id; public float arrivalT;
    public float preWindowActual;
    public float postWindowActual;
    public int cause;                       // CauseType
    public int attributable;                // 0/1: a player action preceded the cause within attributionWindow
    public int precedingAction;             // ActionType, 0 if none
    public float actionToCauseLagSec = -1f, causeToArrivalSec = -1f;
    public float preMeanSpeed, postMeanSpeed, deltaSpeed;
    public float preNoiseRate, postNoiseRate, deltaNoiseRate;          // noisy actions per minute
    public float preStillFraction, postStillFraction, deltaStillFraction;
    public float stillLatencySec = -1f;     // arrival -> first still sample, -1 if never
    public float distAtArrival, postMinDist, postEndDist, distChange;
    public int outcome;                     // OutcomeType;
    public float firstGrabAfterSec = -1f;
}

[Serializable] public class CauseCount { public int cause; public int count; public int attributable; }

[Serializable]
public class Summary
{
    public float durationMin; public int encounters; public float encountersPerMinute;
    public float fractionAttributable;
    public int nAttributable, nNonAttributable;
    public float meanDeltaSpeed, meanDeltaNoiseRate, meanDeltaStillFraction;
    public float meanDeltaNoiseRateAttributable, meanDeltaNoiseRateNonAttributable;
    public float noiseRateFirstHalf, noiseRateSecondHalf;
    public float noiseRateSlope;
    public int totalNoiseActions;
    public List<CauseCount> byCause = new List<CauseCount>();
}

[Serializable]
public class Session
{
    public string participantId; public int condition; public string build; public string startedUtc;
    public Summary summary = new Summary();
    public List<Encounter> encounters = new List<Encounter>();
    public List<TelemetryEvent> events = new List<TelemetryEvent>();
    public int usingSensingAtStart = -1;   // -1 = never read, 0 = off, 1 = on
    public int sensingChanges;             // times the value flipped mid-session
    public int configMismatch;             // 1 if sensing doesn't match the condition
}

public class GeistTelemetry : MonoBehaviour
{
    public static GeistTelemetry I { get; private set; }

    [Header("Study")]
    [SerializeField] private string participantId = "P00";
    [SerializeField] private GeistCondition condition = GeistCondition.Sensing;
    public bool UsesSensing => condition == GeistCondition.Sensing;   // Director = sensing on, Scripted = off
    private GeistDirectorBrain brain;
    private bool sensingKnown, lastSensing;

    [Header("Windows (seconds)")]
    [SerializeField] private float sampleInterval = 0.25f;
    [SerializeField] private float preWindow = 30f;
    [SerializeField] private float postWindow = 30f;
    [SerializeField] private float attributionWindow = 5f;   // a player action this close before a cause counts
    [SerializeField] private float causeStaleAfter = 60f;    // older causes are ignored -> Unknown
    [SerializeField] private float encounterCooldown = 20f;  // min gap between encounters
    [SerializeField] private float stillSpeed = 0.2f;
    [SerializeField] private float reacquireGap = 5f;   // LOS must be absent this long before the next arrival counts
    private float prevEncounterEndT = -999f;
    private float lastSeenT = -999f;

    private struct Sample { public float t, speed, dist; }
    private struct Act { public float t; public ActionType kind; public bool noise; }
    private struct CauseRec { public float t; public CauseType kind; }

    private Session session;
    private float sessionTime;
    private readonly List<Sample> samples = new List<Sample>();
    private readonly List<Act> acts = new List<Act>();
    private readonly List<float> noiseTimes = new List<float>();   // never pruned, tiny
    private CauseRec lastCause;
    private bool hasCause, hasLastPos;
    private float nextSample, lastSampleT, lastEncounterT = -999f, nextGeistSearch;
    private Vector3 lastPlayerPos;
    private Transform geist, player;
    private ZeroGravity zgPlayer;
    private Encounter pending; private float pendingFinalizeT;
    private string path;

    void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);

        session = new Session
        {
            participantId = participantId,
            condition = (int)condition,
            build = Application.version,
            startedUtc = DateTime.UtcNow.ToString("o")
        };
        string dir = Path.Combine(Application.persistentDataPath, "GeistTelemetry");
        Directory.CreateDirectory(dir);
        path = Path.Combine(dir, $"{participantId}_{condition}_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        Debug.Log($"[Telemetry] writing to {path}");
    }

    void Update()
    {
        sessionTime = Time.time;
        if (player == null)
        {
            var zg = FindFirstObjectByType<ZeroGravity>();
            if (zg != null) { player = zg.transform; zgPlayer = zg; }
        }
        if (brain == null && Time.time >= nextGeistSearch)
        {
            nextGeistSearch = Time.time + 1f;
            brain = FindFirstObjectByType<GeistDirectorBrain>();
        }
        if (brain != null) geist = brain.transform;
        if (player == null || geist == null) return;

        if (Time.time >= nextSample)
        {
            float dt = Time.time - lastSampleT;
            float speed = (hasLastPos && dt > 0f) ? (player.position - lastPlayerPos).magnitude / dt : 0f;
            lastSampleT = Time.time;
            lastPlayerPos = player.position; hasLastPos = true;
            samples.Add(new Sample { t = Time.time, speed = speed, dist = Vector3.Distance(player.position, geist.position) });
            nextSample = Time.time + sampleInterval;

            samples.RemoveAll(s => s.t < Time.time - (preWindow + postWindow + 5f));
            acts.RemoveAll(a => a.t < Time.time - 180f);

            if (brain != null && brain.SensingReady)
            {
                bool now = brain.UsingSensingActive;
                if (!sensingKnown)
                {
                    sensingKnown = true; lastSensing = now;
                    session.usingSensingAtStart = now ? 1 : 0;
                    bool expected = condition == GeistCondition.Sensing;   // assumption: Director = sensing on
                    session.configMismatch = (now != expected) ? 1 : 0;
                    if (session.configMismatch == 1)
                        Debug.LogWarning($"[Telemetry] CONFIG MISMATCH: condition={condition} but UsingSensing={now}");
                    else
                        Debug.Log($"[Telemetry] condition={condition}, UsingSensing={now} (consistent)");
                }
                else if (now != lastSensing)
                {
                    lastSensing = now; session.sensingChanges++;
                    Log(4, now ? 1 : 0);   // channel 4 = sensing flip
                }
            }
        }

        if (pending != null && Time.time >= pendingFinalizeT) FinalizePending();
    }

    #region Static API (null-safe, call from anywhere)
    public static void RegisterGeist(Transform g) { if (I != null) I.geist = g; }
    public static void Cause(CauseType kind) { if (I != null) I.RecordCause(kind); }
    public static void PlayerAction(ActionType kind, bool makesNoise = false) { if (I != null) I.RecordAction(kind, makesNoise); }
    public static void LOS(bool seen) { if (I != null) I.RecordLOS(seen); }
    public static void Outcome(OutcomeType o)
    {
        if (I == null) return;
        if (I.pending != null)
        {
            if ((int)o > I.pending.outcome) I.pending.outcome = (int)o;
            if (o == OutcomeType.Grabbed && I.pending.firstGrabAfterSec < 0f)
                I.pending.firstGrabAfterSec = Time.time - I.pending.arrivalT;
        }
        I.Log(3, (int)o);
    }
    #endregion

    private void Log(int channel, int code)
    {
        session.events.Add(new TelemetryEvent
        {
            t = Time.time,
            channel = channel,
            code = code,
            geistPos = geist != null ? geist.position : Vector3.zero,
            playerPos = player != null ? player.position : Vector3.zero,
            dist = (geist != null && player != null) ? Vector3.Distance(geist.position, player.position) : -1f
        });
    }

    private void RecordCause(CauseType kind)
    {
        if (hasCause && kind == lastCause.kind && Time.time - lastCause.t < 1f) return;
        lastCause = new CauseRec { t = Time.time, kind = kind };
        hasCause = true;
        Log(0, (int)kind);
    }

    private void RecordAction(ActionType kind, bool noise)
    {
        bool involuntary = zgPlayer != null && (zgPlayer.IsBeingGrabbed || Time.time - zgPlayer.LastThrownTime < 6f);
        if (!involuntary)
        {
            acts.Add(new Act { t = Time.time, kind = kind, noise = noise });
            if (noise) noiseTimes.Add(Time.time);
        }
        Log(1, involuntary ? -(int)kind : (int)kind);   // negative code = involuntary, kept in the log
    }

    private void RecordLOS(bool seen)
    {
        if (!seen) return;
        bool newArrival = Time.time - lastSeenT >= reacquireGap;
        lastSeenT = Time.time;
        if (newArrival && Time.time - lastEncounterT >= encounterCooldown)
        {
            if (pending != null) FinalizePending();
            BeginEncounter();
        }
    }

    private void BeginEncounter()
    {
        lastEncounterT = Time.time;
        var e = new Encounter { id = session.encounters.Count + 1, arrivalT = Time.time };

        if (hasCause && Time.time - lastCause.t <= causeStaleAfter)
        {
            e.cause = (int)lastCause.kind;
            e.causeToArrivalSec = Time.time - lastCause.t;
            for (int i = acts.Count - 1; i >= 0; i--)
            {
                float lag = lastCause.t - acts[i].t;
                if (lag < 0f) continue;                 // action happened after the cause
                if (lag > attributionWindow) break;
                e.attributable = 1; e.precedingAction = (int)acts[i].kind; e.actionToCauseLagSec = lag;
                break;
            }
            hasCause = false;   // each cause explains one arrival at most
        }
        else e.cause = (int)CauseType.Unknown;

        e.distAtArrival = (geist != null && player != null) ? Vector3.Distance(geist.position, player.position) : -1f;
        pending = e; pendingFinalizeT = Time.time + postWindow;
        Log(2, e.id);
    }

    private void FinalizePending()
    {
        Encounter e = pending; pending = null;
        float a = e.arrivalT;

        float win = Mathf.Min(postWindow, sessionTime - a);
        e.postWindowActual = win;

        float freeWin = e.firstGrabAfterSec > 0f ? Mathf.Min(win, e.firstGrabAfterSec) : win;
        e.postWindowActual = freeWin;

        // pre-window must not reach back into the previous encounter's response
        float preStart = Mathf.Max(a - preWindow, prevEncounterEndT);
        float preLen = Mathf.Max(a - preStart, 0f);
        e.preWindowActual = preLen;

        float preSum = 0, postSum = 0, postMin = float.MaxValue, postEnd = -1f;
        int preN = 0, postN = 0, preStill = 0, postStill = 0; float firstStill = -1f;

        foreach (var s in samples)
        {
            if (s.t >= preStart && s.t < a)
            { preSum += s.speed; preN++; if (s.speed < stillSpeed) preStill++; }
            else if (s.t >= a && s.t <= a + freeWin)
            {
                postSum += s.speed; postN++; postMin = Mathf.Min(postMin, s.dist); postEnd = s.dist;
                if (s.speed < stillSpeed) { postStill++; if (firstStill < 0f) firstStill = s.t - a; }
            }
        }
        e.preMeanSpeed = preN > 0 ? preSum / preN : 0f;
        e.postMeanSpeed = postN > 0 ? postSum / postN : 0f;
        e.deltaSpeed = e.postMeanSpeed - e.preMeanSpeed;
        e.preStillFraction = preN > 0 ? (float)preStill / preN : 0f;
        e.postStillFraction = postN > 0 ? (float)postStill / postN : 0f;
        e.deltaStillFraction = e.postStillFraction - e.preStillFraction;
        e.stillLatencySec = firstStill;
        e.postMinDist = postN > 0 ? postMin : -1f;
        e.postEndDist = postEnd;
        e.distChange = postEnd >= 0f ? postEnd - e.distAtArrival : 0f;

        int preNoise = 0, postNoise = 0;
        foreach (float t in noiseTimes)
        {
            if (t >= preStart && t < a) preNoise++;
            else if (t >= a && t <= a + freeWin) postNoise++;
        }
        e.preNoiseRate = preLen >= 5f ? preNoise * 60f / preLen : 0f; // no baseline under 5s
        e.postNoiseRate = postNoise * 60f / Mathf.Max(freeWin, 1f);
        e.deltaNoiseRate = e.postNoiseRate - e.preNoiseRate;

        prevEncounterEndT = a + freeWin;   // the next encounter's baseline starts here

        session.encounters.Add(e);
        Save();
    }

    private void BuildSummary()
    {
        var sm = session.summary;
        sm.durationMin = sessionTime / 60f;
        sm.encounters = session.encounters.Count;
        sm.encountersPerMinute = sm.durationMin > 0f ? sm.encounters / sm.durationMin : 0f;
        sm.byCause.Clear();

        float dSpeed = 0, dNoise = 0, dStill = 0, dNoiseA = 0, dNoiseN = 0;
        int nA = 0, nN = 0;
        var post = new List<float>();

        foreach (var e in session.encounters)
        {
            dSpeed += e.deltaSpeed; dNoise += e.deltaNoiseRate; dStill += e.deltaStillFraction;
            post.Add(e.postNoiseRate);
            if (e.attributable == 1) { nA++; dNoiseA += e.deltaNoiseRate; }
            else { nN++; dNoiseN += e.deltaNoiseRate; }

            var cc = sm.byCause.Find(c => c.cause == e.cause);
            if (cc == null) { cc = new CauseCount { cause = e.cause }; sm.byCause.Add(cc); }
            cc.count++; cc.attributable += e.attributable;
        }

        int n = sm.encounters;
        sm.nAttributable = nA; sm.nNonAttributable = nN;
        sm.fractionAttributable = n > 0 ? (float)nA / n : 0f;
        sm.meanDeltaSpeed = n > 0 ? dSpeed / n : 0f;
        sm.meanDeltaNoiseRate = n > 0 ? dNoise / n : 0f;
        sm.meanDeltaStillFraction = n > 0 ? dStill / n : 0f;
        sm.meanDeltaNoiseRateAttributable = nA > 0 ? dNoiseA / nA : 0f;
        sm.meanDeltaNoiseRateNonAttributable = nN > 0 ? dNoiseN / nN : 0f;

        float half = sessionTime / 2f; int h1 = 0, h2 = 0;
        foreach (float t in noiseTimes) { if (t < half) h1++; else h2++; }
        sm.totalNoiseActions = noiseTimes.Count;
        float halfMin = half / 60f;
        sm.noiseRateFirstHalf = halfMin > 0f ? h1 / halfMin : 0f;
        sm.noiseRateSecondHalf = halfMin > 0f ? h2 / halfMin : 0f;

        float slope = 0f;   // least-squares slope of postNoiseRate over encounter index
        if (post.Count >= 2)
        {
            float mx = (post.Count - 1) / 2f, my = 0f;
            foreach (float y in post) my += y;
            my /= post.Count;
            float num = 0f, den = 0f;
            for (int i = 0; i < post.Count; i++) { num += (i - mx) * (post[i] - my); den += (i - mx) * (i - mx); }
            slope = den > 0f ? num / den : 0f;
        }
        sm.noiseRateSlope = slope;
    }

    public void Save()
    {
        if (session == null) return;
        BuildSummary();
        File.WriteAllText(path, JsonUtility.ToJson(session, true));
    }

    void OnApplicationQuit() { if (pending != null) FinalizePending(); else Save(); }
    void OnDestroy() { if (I == this) { Save(); I = null; } }
}
