using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEngine.UI;
namespace ForestCleanup {
public class GameSession : MonoBehaviour {
    public static GameSession Current {get; private set;}
    public PlayerMotor player;
    public Interaction interaction;
    public MonsterBrain monster;
    internal HidingSpot[] hidingSpots;
    internal const float HideLimit = 8f;
    HidingSpot hiddenSpot;
    Vector3 returnPosition;
    double hideDeadline;
    bool hideTimedOut;
    Canvas hidingHud;
    Text hidingCountdown;
    public bool IsHidden => hiddenSpot != null;
    public float HideTimeRemaining => IsHidden ? Mathf.Max(0f, (float)(hideDeadline - Time.timeAsDouble)) : 0f;
    public int Collected {get; private set;}
    public bool Playing {get; private set;} = true;
    public bool ShowingJumpscare {get; private set;}
    public bool Paused {get; private set;}
    public bool Won {get; private set;}
    public const int Total = 10;
    public Vector3 exit;
    public Vector3[] monsterSpawnPoints;
    Font font;
    GUIStyle text, title, button, hideHint;
    public string notice="쓰레기 10개를 수거한 뒤 동쪽 점검 사다리로 가세요.";
    float noticeUntil=12;
    void Awake() { Current=this; Time.timeScale=1; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},24); }
    public void RecordPickup() {
        Collected++; SoundBank.Play(player.transform.position,700,.2f,.15f);
        if(Collected==1) StartCoroutine(SpawnMonster());
        if(Collected==Total) { notice="모두 수거했습니다. 동쪽 사다리의 EXIT 표지로 가세요!"; noticeUntil=float.PositiveInfinity; }
    }
    IEnumerator SpawnMonster() {
        yield return new WaitForSeconds(10);
        var route = new NavMeshPath();
        while(Playing) {
            foreach(Vector3 p in monsterSpawnPoints) {
                Vector3 screen=player.view.WorldToViewportPoint(p+Vector3.up);
                bool visible=screen.z>0 && screen.x>-.1f && screen.x<1.1f && screen.y>-.1f && screen.y<1.1f && !Physics.Linecast(player.view.transform.position,p+Vector3.up,1<<0);
                if(Vector3.Distance(p,player.transform.position)<18 || visible) continue;
                if (!NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas)) continue;
                if (!NavMesh.SamplePosition(player.transform.position, out var playerFloor, 2f, NavMesh.AllAreas)
                    || !NavMesh.CalculatePath(hit.position, playerFloor.position, NavMesh.AllAreas, route)
                    || route.status != NavMeshPathStatus.PathComplete) continue;
                monster.transform.position=hit.position; monster.gameObject.SetActive(true);
                notice="하수도 안쪽에서 발소리가 들립니다."; noticeUntil=Time.time+5; yield break;
            }
            yield return new WaitForSeconds(.5f);
        }
    }
    void Update() {
        if(Playing && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) SetPause(!Paused);
        if(!Playing || Paused || player==null) return;
        if (IsHidden) {
            if (Time.timeAsDouble >= hideDeadline) LoseToHideTimeout();
            else UpdateHidingCountdown();
            return;
        }
        if(Vector3.Distance(player.transform.position, exit) < 1.6f &&
            !Physics.Linecast(player.view.transform.position, exit + Vector3.up, 1 << 0, QueryTriggerInteraction.Ignore)) {
            if(Collected==Total) Finish(true);
            else {notice=$"아직 쓰레기 {Total-Collected}개가 남았습니다.";noticeUntil=Time.time+2;}
        }
    }
    internal void EnterHiding(HidingSpot spot) {
        returnPosition = player.transform.position;
        hiddenSpot = spot;
        hideDeadline = Time.timeAsDouble + HideLimit;
        spot.SetOccupied(player.view, true);
        player.Teleport(spot.HiddenPosition);
        player.FaceHidingExit(spot.EntryPosition - spot.HiddenPosition);
        if (!hidingHud) CreateHidingHud();
        UpdateHidingCountdown();
        hidingHud.gameObject.SetActive(true);
    }

    internal void LeaveHiding() {
        if (Time.timeAsDouble >= hideDeadline) LoseToHideTimeout();
        else RestoreFromHiding();
    }

    void RestoreFromHiding() {
        hiddenSpot.SetOccupied(player.view, false);
        hiddenSpot = null;
        hidingHud.gameObject.SetActive(false);
        player.Teleport(returnPosition);
    }

    void LoseToHideTimeout() {
        hideTimedOut = true;
        Finish(false);
    }

    void CreateHidingHud() {
        var displayCamera = player.view.GetComponent<RetroCameraView>().OutputCamera;
        var overlay = new GameObject("Hiding letterbox", typeof(Canvas), typeof(CanvasScaler));
        overlay.layer = RetroCameraView.UiLayer;
        overlay.transform.SetParent(displayCamera.transform, false);
        hidingHud = overlay.GetComponent<Canvas>();
        hidingHud.renderMode = RenderMode.ScreenSpaceCamera;
        hidingHud.worldCamera = displayCamera;
        hidingHud.planeDistance = .5f;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        CreateHidingBand("Upper band", .93f, 1f);
        var lower = CreateHidingBand("Lower band", 0f, .07f);
        var label = new GameObject("Exit and countdown", typeof(RectTransform), typeof(Text));
        label.layer = RetroCameraView.UiLayer;
        var rect = (RectTransform)label.transform;
        rect.SetParent(lower, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        hidingCountdown = label.GetComponent<Text>();
        hidingCountdown.font = font;
        hidingCountdown.fontSize = 22;
        hidingCountdown.alignment = TextAnchor.MiddleCenter;
        hidingCountdown.raycastTarget = false;
    }

    RectTransform CreateHidingBand(string label, float bottom, float top) {
        var band = new GameObject(label, typeof(RectTransform), typeof(Image));
        band.layer = RetroCameraView.UiLayer;
        var rect = (RectTransform)band.transform;
        rect.SetParent(hidingHud.transform, false);
        rect.anchorMin = new Vector2(0f, bottom);
        rect.anchorMax = new Vector2(1f, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = band.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
        return rect;
    }

    void UpdateHidingCountdown() {
        hidingCountdown.text = $"E: 나오기    ·    남은 시간 {HideTimeRemaining:0.0}초";
    }

    public void SetPause(bool value) { Paused=value; Time.timeScale=value?0:1; Cursor.lockState=value?CursorLockMode.None:CursorLockMode.Locked; Cursor.visible=value; }
    static readonly int Jumpscare = Animator.StringToHash("Base Layer.Jumpscare");

    public void Caught(Animator character) {
        if (!Playing || IsHidden) return;
        if (!character || !character.runtimeAnimatorController || !character.HasState(0, Jumpscare)) {
            Finish(false);
            return;
        }
        Playing = false;
        ShowingJumpscare = true;
        // Frame the lunge using the camera pose supplied with the Changdae prefab.
        var view = player.view;
        var model = character.transform;
        view.transform.SetPositionAndRotation(
            model.TransformPoint(new Vector3(1.001f, 2.067f, 1.708f)),
            model.rotation * Quaternion.Euler(0f, 180f, 0f));
        view.fieldOfView = 38f;
        view.nearClipPlane = .018f;
        // Only render the character during the close-up so the tunnel walls cannot obscure it.
        foreach (var renderer in character.GetComponentsInChildren<Renderer>(true))
            renderer.gameObject.layer = monster.gameObject.layer;
        view.cullingMask = 1 << monster.gameObject.layer;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = Color.black;
        // The handheld beam is tuned for corridors and overexposes the face at this distance.
        if (view.TryGetComponent<Light>(out var flashlight)) flashlight.enabled = false;
        var portraitLight = new GameObject("Jumpscare key light").AddComponent<Light>();
        portraitLight.transform.SetParent(view.transform, false);
        portraitLight.transform.localRotation = Quaternion.Euler(25f, 32f, 0f);
        portraitLight.type = LightType.Directional;
        portraitLight.intensity = .8f;
        portraitLight.cullingMask = view.cullingMask;
        character.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        character.Play(Jumpscare, 0, 0f);
        character.Update(0f);
        SoundBank.Play(view.transform.position, 40, .6f, .8f);
        StartCoroutine(WaitForJumpscare(character));
    }

    IEnumerator WaitForJumpscare(Animator character) {
        while (character && character.isActiveAndEnabled) {
            var state = character.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != Jumpscare || state.normalizedTime >= 1f) break;
            yield return null;
        }
        ShowingJumpscare = false;
        ShowResult(false);
    }

    public void Finish(bool won) {
        if (!Playing) return;
        if (IsHidden) RestoreFromHiding();
        Playing = false;
        SoundBank.Play(player.transform.position, won ? 500 : 40, .6f, .8f);
        ShowResult(won);
    }

    void ShowResult(bool won) {
        Won = won;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    void OnApplicationFocus(bool focus) { if(!focus && Playing) SetPause(true); }
    public void Restart() { Time.timeScale=1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    void OnGUI() {
        if (ShowingJumpscare || (IsHidden && !Paused)) return;
        if(text==null) { text=new GUIStyle(GUI.skin.label){font=font,fontSize=22,wordWrap=true}; text.normal.textColor=new Color(.85f,.9f,.82f); title=new GUIStyle(text){fontSize=48}; button=new GUIStyle(GUI.skin.button){font=font,fontSize=24}; hideHint=new GUIStyle(text){alignment=TextAnchor.MiddleCenter}; }
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f); GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        GUI.color=new Color(0,0,0,.65f); GUI.DrawTexture(new Rect(20,20,350,110),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(40,30,330,35),"하수도 청소 / NIGHT SHIFT",text);
        GUI.Label(new Rect(40,70,330,40),$"수거 {Collected} / {Total}",text);
        GUI.Label(new Rect(30,h-42,w-60,35),"WASD 이동   ·   마우스 시점   ·   Shift 달리기   ·   E 상호작용   ·   Esc 일시정지",text);
        if(Playing && !Paused) {
            if(player != null && player.StaminaBarVisible) DrawStaminaBar(w, h);
            GUI.Label(new Rect(w/2-6,h/2-16,25,30),"·",text);
            if(interaction!=null && interaction.Target!=null) GUI.Label(new Rect(w/2-60,h/2+35,250,35),"E: 줍기",text);
            else if(interaction!=null && interaction.HideTarget!=null) GUI.Label(new Rect(w/2-150,h/2+35,300,35),$"E: 숨기 (최대 {HideLimit:0}초)",hideHint);
            if(Time.time<noticeUntil) GUI.Label(new Rect(w/2-300,145,600,75),notice,text);
        } else {
            GUI.color=new Color(0,0,0,.88f);GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(w/2-230,h/2-140,700,70),Paused?"잠시 멈춤":Won?"하수도를 벗어났습니다":hideTimedOut?"너무 오래 숨었습니다":"붙잡혔습니다",title);
            GUI.Label(new Rect(w/2-230,h/2-55,550,70),Paused?"계속하려면 버튼을 누르세요.":Won?"오늘 밤의 청소는 끝났습니다.":hideTimedOut?$"{HideLimit:0}초가 지나기 전에 은신처에서 나오세요.":"발소리에 귀를 기울이고, 시야를 끊으세요.",text);
            if(GUI.Button(new Rect(w/2-150,h/2+40,300,55),Paused?"계속하기":"다시 시작",button)) { if(Paused)SetPause(false);else Restart(); }
            if(GUI.Button(new Rect(w/2-150,h/2+110,300,50),"종료",button)) Application.Quit();
        }
    }
    void DrawStaminaBar(float w, float h) {
        float x = w / 2 - 150, y = h - 86;
        GUI.color = new Color(0, 0, 0, .75f);
        GUI.DrawTexture(new Rect(x - 4, y - 4, 308, 24), Texture2D.whiteTexture);
        GUI.color = new Color(.2f, .25f, .23f);
        GUI.DrawTexture(new Rect(x, y, 300, 16), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(new Color(.95f, .4f, .25f), new Color(.55f, .85f, .7f), player.Stamina);
        GUI.DrawTexture(new Rect(x, y, 300 * player.Stamina, 16), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
}
