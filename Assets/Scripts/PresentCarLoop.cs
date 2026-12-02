using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PresentCarLoop : MonoBehaviour
{
    private const float MergeStart = 35f;
    private const float MergeLength = 8f;
    private const float CurbOffset = 1.55f;
    private const float FollowingDistance = 5f;
    private const float MergeGap = 8f;
    private static readonly List<PresentCarLoop> activeCars = new List<PresentCarLoop>();

    [Tooltip("Speed along the road. Negative values drive west.")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float westEnd = -42f;
    [SerializeField] private float eastEnd = 42f;
    [SerializeField, Min(0f)] private float hiddenDistanceAtEnds = 2f;
    [SerializeField] private bool mergeFromCurb;

    private MeshRenderer[] carRenderers;
    private float laneZ;
    private bool waitingToMerge;

    private void Awake()
    {
        carRenderers = GetComponentsInChildren<MeshRenderer>();
        laneZ = transform.localPosition.z;
        waitingToMerge = mergeFromCurb &&
            transform.localPosition.x * Mathf.Sign(speed) <= -MergeStart;
    }

    private void OnEnable()
    {
        activeCars.Add(this);
    }

    private void OnDisable()
    {
        activeCars.Remove(this);
    }

    private void Update()
    {
        float routeLength = eastEnd - westEnd;
        if (routeLength <= 0f || speed == 0f)
        {
            return;
        }

        Vector3 position = transform.localPosition;
        float direction = Mathf.Sign(speed);
        float distance = Mathf.Abs(speed) * Time.deltaTime;
        float progress = position.x * direction;

        if (waitingToMerge && progress >= -MergeStart && HasMergeGap(position.x))
        {
            waitingToMerge = false;
        }

        if (waitingToMerge)
        {
            // Stop at the start of the taper until there is room in the main lane.
            distance = Mathf.Min(distance, Mathf.Max(0f, -MergeStart - progress));
        }
        else
        {
            distance = LimitByCarAhead(position.x, direction, routeLength, distance);
        }

        float nextX = position.x + direction * distance;
        if (nextX < westEnd || nextX >= eastEnd)
        {
            waitingToMerge = mergeFromCurb;
        }

        position.x = westEnd + Mathf.Repeat(nextX - westEnd, routeLength);
        if (mergeFromCurb)
        {
            float mergeProgress = waitingToMerge ? 0f :
                Mathf.Clamp01((position.x * direction + MergeStart) / MergeLength);
            position.z = laneZ + direction * Mathf.SmoothStep(CurbOffset, 0f, mergeProgress);
        }
        transform.localPosition = position;

        float hiddenDistance = Mathf.Min(hiddenDistanceAtEnds, routeLength / 2f);
        bool offFloor = position.x < westEnd + hiddenDistance ||
            position.x > eastEnd - hiddenDistance;
        foreach (MeshRenderer carRenderer in carRenderers)
        {
            carRenderer.forceRenderingOff = offFloor;
        }
    }

    private bool IsInSameTrafficLane(PresentCarLoop other)
    {
        return other != this && !other.waitingToMerge && transform.parent == other.transform.parent &&
            Mathf.Abs(laneZ - other.laneZ) < 0.2f && speed * other.speed > 0f;
    }

    private bool HasMergeGap(float x)
    {
        foreach (PresentCarLoop other in activeCars)
        {
            if (IsInSameTrafficLane(other) &&
                Mathf.Abs(other.transform.localPosition.x - x) < MergeGap)
            {
                return false;
            }
        }

        return true;
    }

    private float LimitByCarAhead(float x, float direction, float routeLength, float distance)
    {
        foreach (PresentCarLoop other in activeCars)
        {
            if (IsInSameTrafficLane(other))
            {
                float gap = Mathf.Repeat((other.transform.localPosition.x - x) * direction, routeLength);
                distance = Mathf.Min(distance, Mathf.Max(0f, gap - FollowingDistance));
            }
        }

        return distance;
    }
}
