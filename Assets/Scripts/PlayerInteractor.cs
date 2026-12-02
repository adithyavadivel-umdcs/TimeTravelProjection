using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField, Min(0.1f)] private float interactionDistance = 3f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    private PlayerTestControls playerControls;
    private string prompt;
    private string feedback;
    private float feedbackUntil;
    private AudioSource bell;
    private AudioSource horn;
    private int bookshopNote;
    private GUIStyle promptStyle;
    private static readonly string[] BookshopNotes =
    {
        "Local history · The first road here was a dirt track.",
        "Local history · The city grew around the same crossing.",
        "Local history · Stand at the crossing and press T to compare eras."
    };

    private void Awake()
    {
        playerControls = GetComponentInParent<PlayerTestControls>();
    }

    private void Update()
    {
        prompt = null;
        if (viewCamera == null || (playerControls != null && playerControls.ViewTransitionActive))
        {
            return;
        }

        Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance,
            interactionLayers, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        GameObject focusedObject = FindPresentObject(hit.transform);
        TimelineInteraction interaction = hit.collider.GetComponentInParent<TimelineInteraction>();
        bool hasTimelineInteraction = interaction != null && interaction.isActiveAndEnabled;
        prompt = hasTimelineInteraction ? "Interact" : GetAction(focusedObject == null ? null : focusedObject.name);

        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        if (hasTimelineInteraction)
        {
            interaction.Interact();
        }
        else if (focusedObject != null)
        {
            UsePresentObject(focusedObject);
        }
    }

    private static GameObject FindPresentObject(Transform hit)
    {
        GameObject target = null;
        for (Transform current = hit; current != null; current = current.parent)
        {
            if (current.name == "PresentWorld")
            {
                return target;
            }

            if (target == null && GetAction(current.name) != null)
            {
                target = current.gameObject;
            }
        }

        return null;
    }

    private static string GetAction(string objectName) => objectName switch
    {
        "Corner Market" => "Read the market sign",
        "Neighborhood Cafe" => "Read the cafe menu",
        "Bookshop" => "Browse the local history shelf",
        "Garden Pavilion" or "Pavilion Gabled Roof" => "Toggle the pavilion lantern",
        "Parked Car" => "Honk the horn",
        "Town Hall" or "Town Hall facade" => "Ring the Town Hall bell",
        "Garden Reflecting Pool" or "Limestone Pool Surround" => "Toggle the pool light",
        _ => null
    };

    private void UsePresentObject(GameObject target)
    {
        switch (target.name)
        {
            case "Corner Market":
                feedback = "Corner Market · Fresh produce daily · 8 AM–6 PM";
                break;
            case "Neighborhood Cafe":
                feedback = "Neighborhood Cafe · Espresso, iced tea, and lemon cake";
                break;
            case "Bookshop":
                feedback = BookshopNotes[bookshopNote];
                bookshopNote = (bookshopNote + 1) % BookshopNotes.Length;
                break;
            case "Garden Pavilion":
            case "Pavilion Gabled Roof":
                Transform pavilion = target.transform.parent.Find("Garden Pavilion");
                if (pavilion == null)
                {
                    return;
                }
                feedback = ToggleLight(pavilion, "Pavilion Lantern", new Color(1f, 0.62f, 0.25f), 2.7f)
                    ? "Pavilion lantern on" : "Pavilion lantern off";
                break;
            case "Parked Car":
                PlayTone(ref horn, target.transform, "Car Horn", 350f, 440f, 0.35f, 1f, 4f);
                feedback = "Beep!";
                break;
            case "Town Hall":
            case "Town Hall facade":
                PlayTone(ref bell, target.transform, "Town Hall Chime", 392f, 981f, 2f, 4f, 12f);
                feedback = "Town Hall bell rang";
                break;
            case "Garden Reflecting Pool":
            case "Limestone Pool Surround":
                Transform garden = target.transform.parent;
                Transform pool = garden.Find("Garden Reflecting Pool");
                if (pool == null)
                {
                    return;
                }
                feedback = ToggleLight(pool, "Pool Light", new Color(0.2f, 0.75f, 1f), 1f)
                    ? "Pool light on" : "Pool light off";
                break;
            default:
                return;
        }

        feedbackUntil = Time.unscaledTime + 3f;
    }

    private static bool ToggleLight(Transform target, string name, Color color, float height)
    {
        Transform existing = target.Find(name);
        if (existing != null)
        {
            existing.gameObject.SetActive(!existing.gameObject.activeSelf);
            return existing.gameObject.activeSelf;
        }

        Light lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(target);
        lamp.transform.position = target.position + Vector3.up * height;
        lamp.type = LightType.Point;
        lamp.color = color;
        lamp.intensity = 4f;
        lamp.range = 7f;
        return true;
    }

    private static void PlayTone(ref AudioSource source, Transform target, string name,
        float firstFrequency, float secondFrequency, float duration, float decay, float audibleDistance)
    {
        if (source == null)
        {
            source = target.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = audibleDistance;
            source.volume = 0.55f;

            const int sampleRate = 24000;
            float[] samples = new float[Mathf.RoundToInt(sampleRate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / sampleRate;
                float envelope = Mathf.Clamp01(Mathf.Min(time * 120f, (duration - time) * 40f)) *
                    Mathf.Exp(-decay * time);
                samples[i] = envelope * (0.65f * Mathf.Sin(2f * Mathf.PI * firstFrequency * time) +
                    0.2f * Mathf.Sin(2f * Mathf.PI * secondFrequency * time));
            }

            source.clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            source.clip.SetData(samples, 0);
        }

        source.Play();
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint ||
            (playerControls != null && playerControls.ViewTransitionActive))
        {
            return;
        }

        string message = Time.unscaledTime < feedbackUntil ? feedback :
            prompt == null ? null : "E  ·  " + prompt;
        if (message != null)
        {
            promptStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
            promptStyle.fontSize = Mathf.Clamp(Screen.height / 43, 16, 34);
            float width = Mathf.Min(Screen.width - 24f, promptStyle.CalcSize(new GUIContent(message)).x + 24f);
            GUI.Box(new Rect((Screen.width - width) / 2f, Screen.height * 0.86f,
                width, promptStyle.fontSize + 16f), message, promptStyle);
        }
    }
}
