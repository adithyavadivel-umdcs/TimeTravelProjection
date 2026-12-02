using System;
using System.Collections;
using UnityEngine;

internal sealed class TimeTravelTransition : MonoBehaviour
{
    private const float PullBackDuration = 0.68f;
    private const float ReturnDuration = 0.75f;
    private const float PullBackDistance = 22f;
    private const float LiftHeight = 18f;
    private const float LookAheadDistance = 12f;

    private Coroutine animation;
    private Camera viewCamera;
    private PlayerTestControls playerControls;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private float originalFieldOfView;
    private Vector3 pulledBackPosition;
    private Quaternion pulledBackRotation;

    public bool IsPlaying => animation != null;

    public void Play(Camera camera, Action switchWorld)
    {
        if (camera == null)
        {
            switchWorld();
            return;
        }

        viewCamera = camera;
        Transform view = camera.transform;
        originalPosition = view.localPosition;
        originalRotation = view.localRotation;
        originalFieldOfView = camera.fieldOfView;

        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = Vector3.forward;
        }

        Vector3 offset = Vector3.up * LiftHeight - forward * PullBackDistance;
        Quaternion wideAngle = Quaternion.LookRotation(forward * (PullBackDistance + LookAheadDistance) - Vector3.up * LiftHeight);
        Transform parent = view.parent;
        pulledBackPosition = parent == null
            ? view.position + offset
            : parent.InverseTransformPoint(view.position + offset);
        pulledBackRotation = parent == null ? wideAngle : Quaternion.Inverse(parent.rotation) * wideAngle;

        playerControls = camera.GetComponentInParent<PlayerTestControls>();
        if (playerControls != null)
        {
            playerControls.ViewTransitionActive = true;
        }

        animation = StartCoroutine(Animate(switchWorld));
    }

    public void Cancel()
    {
        if (animation != null)
        {
            StopCoroutine(animation);
            animation = null;
        }

        RestoreView();
    }

    private void RestoreView()
    {
        if (viewCamera != null)
        {
            viewCamera.transform.SetLocalPositionAndRotation(originalPosition, originalRotation);
            viewCamera.fieldOfView = originalFieldOfView;
        }
        viewCamera = null;

        if (playerControls != null)
        {
            playerControls.ViewTransitionActive = false;
        }
        playerControls = null;
    }

    private IEnumerator Animate(Action switchWorld)
    {
        yield return MoveCamera(0f, 1f, PullBackDuration);

        // Keep the current world visible during departure. Swap at the widest view.
        switchWorld();
        yield return MoveCamera(1f, 0f, ReturnDuration);

        animation = null;
        RestoreView();
    }

    private IEnumerator MoveCamera(float from, float to, float duration)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            SetCameraPose(Mathf.SmoothStep(from, to, elapsed / duration));
            yield return null;
        }

        SetCameraPose(to);
    }

    private void SetCameraPose(float amount)
    {
        if (viewCamera == null)
        {
            return;
        }

        viewCamera.transform.SetLocalPositionAndRotation(
            Vector3.Lerp(originalPosition, pulledBackPosition, amount),
            Quaternion.Slerp(originalRotation, pulledBackRotation, amount));
        viewCamera.fieldOfView = Mathf.Lerp(originalFieldOfView,
            Mathf.Min(originalFieldOfView + 12f, 150f), amount);
    }

    private void OnDisable()
    {
        Cancel();
    }
}
