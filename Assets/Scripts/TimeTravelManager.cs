using System;
using UnityEngine;
using UnityEngine.InputSystem;

// An enum gives each time period a name instead of using unexplained numbers.
public enum TimelineId
{
    // Explicit values preserve existing scene and Inspector assignments.
    Past = 0,
    Present = 2,
    Future = 1
}

[DisallowMultipleComponent]
public class TimeTravelManager : MonoBehaviour
{
    // One Inspector entry connects a timeline name to its parent GameObject.
    [Serializable]
    private class TimelineWorld
    {
        public TimelineId timeline;
        public GameObject root;

        public TimelineWorld(TimelineId timeline)
        {
            this.timeline = timeline;
        }
    }

    [SerializeField] private Renderer sharedFloorRenderer;
    [SerializeField] private bool pastHasOwnGround;
    private TimeTravelTransition transition;

    // SerializeField makes a private variable editable in the Unity Inspector.
    [SerializeField] private TimelineWorld[] timelines =
    {
        new TimelineWorld(TimelineId.Past),
        new TimelineWorld(TimelineId.Present),
        new TimelineWorld(TimelineId.Future)
    };

    // Other scripts can read these properties, but only this manager can change them.
    public TimelineId CurrentTimeline { get; private set; } = TimelineId.Past;
    public bool IsInitialized { get; private set; }
    // Objects that react to time travel listen for this event.
    public event Action<TimelineId> TimelineChanged;

    // Unity calls Start once when this component first begins running.
    private void Start()
    {
        if (!SetTimeline(TimelineId.Past))
        {
            Debug.LogError("TimeTravelManager: Cannot start. Check the timeline assignments.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.rKey.wasPressedThisFrame)
        {
            Travel(-1);
        }
        else if (keyboard.tKey.wasPressedThisFrame)
        {
            Travel(keyboard.shiftKey.isPressed ? -1 : 1);
        }
    }

    private void Travel(int direction)
    {
        Camera camera = Camera.main;
        if ((transition != null && transition.IsPlaying) || !ValidateConfiguration(camera))
        {
            return;
        }

        int currentIndex = FindTimelineIndex(CurrentTimeline);
        int nextIndex = (currentIndex + direction + timelines.Length) % timelines.Length;
        if (transition == null)
        {
            transition = gameObject.AddComponent<TimeTravelTransition>();
        }

        transition.Play(camera, () => ActivateWorld(nextIndex));
    }

    private int FindTimelineIndex(TimelineId timeline)
    {
        for (int i = 0; i < timelines.Length; i++)
        {
            if (timelines[i].timeline == timeline)
            {
                return i;
            }
        }

        // -1 means no matching entry was found.
        return -1;
    }

    public bool SetTimeline(TimelineId timeline)
    {
        if (!ValidateConfiguration(Camera.main))
        {
            return false;
        }

        int targetIndex = FindTimelineIndex(timeline);
        if (targetIndex < 0)
        {
            Debug.LogError($"TimeTravelManager: No world assigned for {timeline}.", this);
            return false;
        }

        if (transition != null)
        {
            transition.Cancel();
        }
        ActivateWorld(targetIndex);
        return true;
    }

    private void OnDisable()
    {
        if (transition != null)
        {
            transition.Cancel();
        }
    }

    private void ActivateWorld(int targetIndex)
    {
        TimelineWorld world = timelines[targetIndex];
        if (IsInitialized && CurrentTimeline == world.timeline)
        {
            return;
        }

        // Disable other worlds first so their renderers, colliders, and scripts stop together.
        for (int i = 0; i < timelines.Length; i++)
        {
            if (i != targetIndex)
            {
                timelines[i].root.SetActive(false);
            }
        }

        CurrentTimeline = world.timeline;
        if (sharedFloorRenderer != null)
        {
            // Keep the shared floor collider available during timeline transitions.
            bool worldHasOwnGround = CurrentTimeline == TimelineId.Future ||
                (CurrentTimeline == TimelineId.Past && pastHasOwnGround);
            sharedFloorRenderer.enabled = !worldHasOwnGround;
        }
        world.root.SetActive(true);
        IsInitialized = true;
        Debug.Log($"TimeTravelManager: Active timeline = {CurrentTimeline}.", this);
        TimelineChanged?.Invoke(CurrentTimeline);
    }

    // Check Inspector assignments before changing which world is active.
    private bool ValidateConfiguration(Camera mainCamera)
    {
        if (timelines == null || timelines.Length < 2)
        {
            Debug.LogError("TimeTravelManager: Assign at least two timelines.", this);
            return false;
        }

        for (int i = 0; i < timelines.Length; i++)
        {
            if (timelines[i] == null || timelines[i].root == null)
            {
                Debug.LogError($"TimeTravelManager: Timeline entry {i} needs a world root.", this);
                return false;
            }

            Transform root = timelines[i].root.transform;
            if (transform.IsChildOf(root) ||
                (mainCamera != null && mainCamera.transform.IsChildOf(root)))
            {
                Debug.LogError("TimeTravelManager: Keep the manager and Main Camera outside all world roots.", this);
                return false;
            }

            for (int j = 0; j < i; j++)
            {
                Transform otherRoot = timelines[j].root.transform;
                if (timelines[i].timeline == timelines[j].timeline ||
                    root.IsChildOf(otherRoot) || otherRoot.IsChildOf(root))
                {
                    Debug.LogError("TimeTravelManager: Use unique timelines and separate, unnested world roots.", this);
                    return false;
                }
            }
        }

        return true;
    }
}
