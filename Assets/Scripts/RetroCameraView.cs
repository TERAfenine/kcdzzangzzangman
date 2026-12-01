using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ForestCleanup {
[RequireComponent(typeof(Camera))]
public class RetroCameraView : MonoBehaviour {
    const int TargetHeight = 480;
    internal const int UiLayer = 5;
    public Camera OutputCamera { get; private set; }
    public RenderTexture WorldTexture { get; private set; }
    Camera worldCamera;
    RawImage frame;

    void Awake() {
        worldCamera = GetComponent<Camera>();
        worldCamera.cullingMask &= ~(1 << UiLayer);

        var display = new GameObject("Game display", typeof(Camera));
        display.transform.SetParent(transform, false);
        OutputCamera = display.GetComponent<Camera>();
        OutputCamera.depth = worldCamera.depth + 1f;
        OutputCamera.cullingMask = 1 << UiLayer;
        OutputCamera.clearFlags = CameraClearFlags.SolidColor;
        OutputCamera.backgroundColor = Color.black;
        OutputCamera.orthographic = true;
        OutputCamera.nearClipPlane = .01f;
        OutputCamera.farClipPlane = 2f;
        OutputCamera.allowHDR = false;
        OutputCamera.allowMSAA = false;
        OutputCamera.useOcclusionCulling = false;
        var outputData = OutputCamera.GetUniversalAdditionalCameraData();
        outputData.renderShadows = false;
        outputData.requiresDepthOption = CameraOverrideOption.Off;
        outputData.requiresColorOption = CameraOverrideOption.Off;

        var canvasObject = new GameObject("World frame", typeof(Canvas));
        canvasObject.layer = UiLayer;
        canvasObject.transform.SetParent(display.transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = OutputCamera;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = -1;

        var quad = new GameObject("480p image", typeof(RectTransform), typeof(RawImage));
        quad.layer = UiLayer;
        frame = quad.GetComponent<RawImage>();
        frame.raycastTarget = false;
        var rect = frame.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Resize(Screen.width, Screen.height);
    }

    void LateUpdate() { Resize(Screen.width, Screen.height); }

    internal void Resize(int width, int height) {
        if (width < 1 || height < 1) return;
        int rows = Mathf.Min(TargetHeight, height);
        int columns = Mathf.Max(1, Mathf.RoundToInt((float)width * rows / height));
        if (WorldTexture && WorldTexture.width == columns && WorldTexture.height == rows) return;
        var old = WorldTexture;
        WorldTexture = new RenderTexture(columns, rows, 24, RenderTextureFormat.Default) {
            name = "First person 480p", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            antiAliasing = 1, useMipMap = false
        };
        worldCamera.targetTexture = WorldTexture;
        frame.texture = WorldTexture;
        if (old) Destroy(old);
    }

    void OnDestroy() {
        if (worldCamera) worldCamera.targetTexture = null;
        if (WorldTexture) Destroy(WorldTexture);
    }
}
}
