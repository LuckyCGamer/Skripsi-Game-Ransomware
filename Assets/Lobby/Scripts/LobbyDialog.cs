using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Dialog bar with name plate, talking portrait, typewriter text and a bouncing "next" arrow.
public class LobbyDialog : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Image portrait;
    [SerializeField] private Image indicator;
    [SerializeField] private Sprite[] indicatorFrames;
    [SerializeField] private float charsPerSecond = 40f;
    [SerializeField] private float talkFrameTime = 0.12f;
    [SerializeField] private float idleFrameTime = 0.5f;

    private string[] lines;
    private int index;
    private Sprite[] portraitIdle, portraitTalk;
    private Action onDone;
    private float typed;
    private float animTime;
    private int openedFrame;
    private Vector2 indicatorBase;

    public bool IsOpen => root.activeSelf;
    public bool IsTyping { get; private set; }

    private void Awake()
    {
        indicatorBase = indicator.rectTransform.anchoredPosition;
        root.SetActive(false);
    }

    public void Show(string speaker, string[] text, Sprite[] idle, Sprite[] talk, Action done = null)
    {
        if (text == null || text.Length == 0) { done?.Invoke(); return; }
        nameText.text = speaker;
        lines = text;
        portraitIdle = idle;
        portraitTalk = talk;
        onDone = done;
        openedFrame = Time.frameCount;
        bool wasOpen = root.activeSelf;
        root.SetActive(true);
        if (!wasOpen) UITween.PopIn(root, 0.28f, root.transform); // panel dialog sendiri yang membesar
        StartLine(0);
    }

    private void StartLine(int i)
    {
        index = i;
        bodyText.text = lines[i];
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        typed = 0f;
        IsTyping = true;
    }

    private void Update()
    {
        if (!IsOpen) return;
        animTime += Time.deltaTime;

        int total = bodyText.textInfo.characterCount;
        if (IsTyping)
        {
            typed += charsPerSecond * Time.deltaTime;
            int visible = Mathf.Min((int)typed, total);
            // Bunyi "bicara" setiap dua huruf yang muncul (spasi tidak dihitung).
            if (visible / 2 > bodyText.maxVisibleCharacters / 2 && visible > 0 && visible <= total
                && !char.IsWhiteSpace(bodyText.textInfo.characterInfo[visible - 1].character))
                Sfx.Play(Sfx.DialogBlip);
            bodyText.maxVisibleCharacters = visible;
            if (typed >= total) IsTyping = false;
        }

        var frames = IsTyping ? portraitTalk : portraitIdle;
        float ft = IsTyping ? talkFrameTime : idleFrameTime;
        if (frames != null && frames.Length > 0)
            portrait.sprite = frames[(int)(animTime / ft) % frames.Length];

        indicator.enabled = !IsTyping;
        if (!IsTyping && indicatorFrames != null && indicatorFrames.Length > 0)
        {
            int f = (int)(animTime / 0.12f) % indicatorFrames.Length;
            indicator.sprite = indicatorFrames[f];
            indicator.rectTransform.anchoredPosition =
                indicatorBase + Vector2.down * Mathf.Round(Mathf.PingPong(animTime * 12f, 4f));
        }

        if (Time.frameCount == openedFrame || !LobbyInput.AdvancePressed()) return;

        if (IsTyping)
        {
            IsTyping = false;
            bodyText.maxVisibleCharacters = total;
        }
        else if (index + 1 < lines.Length)
        {
            StartLine(index + 1);
        }
        else
        {
            root.SetActive(false);
            var done = onDone;
            onDone = null;
            done?.Invoke();
        }
    }
}
