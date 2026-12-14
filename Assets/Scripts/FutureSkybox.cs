using UnityEngine;

[DisallowMultipleComponent]
public sealed class FutureSkybox : MonoBehaviour
{
    [SerializeField] private Material skybox;
    private Material previousSkybox;

    private void OnEnable()
    {
        if (skybox == null)
            return;

        previousSkybox = RenderSettings.skybox;
        RenderSettings.skybox = skybox;
    }

    private void OnDisable()
    {
        if (skybox != null && RenderSettings.skybox == skybox)
            RenderSettings.skybox = previousSkybox;
    }
}
