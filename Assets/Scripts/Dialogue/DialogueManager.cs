using System;
using System.Collections.Generic;
using Hydrosphere.Calendar;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Text.RegularExpressions;

namespace Hydrosphere.Dialogue
{
    // This make the script run after Inspect (for now, until we decide what to do with Inspect(Debug))
    [DefaultExecutionOrder(100)]
    public class DialogueManager : MonoBehaviour
    {
        private const string k_HiddenTag = "<alpha=#00>";

        //  color tag overwrite  hidden tag, so we need to remove it using regex
        private static readonly Regex k_ColorTags = new Regex(@"<(/?color|alpha|#|/?mark|/?gradient)[^<>]*>", RegexOptions.IgnoreCase);
        // regex for find tags
        // NOTE: If there are any custom tags we wanted to skip, you can do that by added them below into the list
        private static readonly Regex k_Tag = new Regex(
        @"\G<(#[0-9a-f]+|/?(a|align|allcaps|alpha|b|br|color|cspace|font|font-weight|gradient|i|indent|line-height|line-indent|link|lowercase|margin|mark|mspace|nobr|noparse|pos|rotate|s|size|smallcaps|space|sprite|style|sub|sup|u|uppercase|voffset|width)(?![\w-])[^<>]*)>",
        RegexOptions.IgnoreCase);

        public static DialogueManager Instance { get; private set; }

        [SerializeField] private DialogueView _view;
        [SerializeField] private float _charactersPerSecond = 40f;

        [Header("Typing Sound")]
        [SerializeField] private AudioSource _voiceSource;
        [SerializeField] private DialogueVoice _defaultVoice = new DialogueVoice();

        private DialogueData _dialogue;
        private int _lineIndex;
        private Action _onFinished;

        private string _fullText = string.Empty;
        private float _revealed;
        private int _shownCount;

        private DialogueVoice _voice;
        private int _lettersUntilBlip;

        private readonly List<string> _logNames = new List<string>();
        private readonly List<string> _logTexts = new List<string>();

        public bool IsActive => _dialogue != null;

        // For a future text speed setting. Takes effect from the next frame, even mid-line.
        public float CharactersPerSecond
        {
            get => _charactersPerSecond;
            set => _charactersPerSecond = Mathf.Max(value, 1f);
        }
        private bool IsTyping => _shownCount < _fullText.Length;
        
        private bool IsCovered => ScreenManager.Instance != null && ScreenManager.Instance.CurrentScreen != null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (_view == null) _view = GetComponent<DialogueView>();
        }

        private void OnDestroy()
        {

            if (IsActive) SetLocked(false);
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (_view == null)
            {
                Debug.LogError("[DialogueManager] DialogueView is not assigned.");
                return;
            }
            _view.BoxClicked += Advance;
            _view.SkipClicked += Skip;
            _view.LogClicked += ShowLog;
        }

        private void OnDisable()
        {
            if (_view == null) return;
            _view.BoxClicked -= Advance;
            _view.SkipClicked -= Skip;
            _view.LogClicked -= ShowLog;
        }

        // Returns false and plays nothing if the dialogue is empty or other is running.
        public bool Play(DialogueData dialogue, Action onFinished = null)
        {
            if (dialogue == null || dialogue.Lines == null || dialogue.Lines.Count == 0)
            {
                Debug.LogError("[DialogueManager] Dialogue is null or has no lines.");
                return false;
            }
            if (IsActive)
            {
                Debug.LogError($"[DialogueManager] Can't play '{dialogue.name}', '{_dialogue.name}' is still running.");
                return false;
            }
            if (_view == null) return false;

            _dialogue = dialogue;
            _onFinished = onFinished;
            SetLocked(true);
            ShowLine(0);
            return true;
        }

        private void Update()
        {
            if (!IsActive || IsCovered) return;

            if (Keyboard.current != null && Keyboard.current[Keybinds.DialogueNext].wasPressedThisFrame)
                Advance();

            if (IsTyping) TypeStep();
        }

        // finish the line/go to the next line.
        private void Advance()
        {
            if (!IsActive || IsCovered) return;

            if (_view.IsPanelOpen) return;

            if (IsTyping) RevealAll();
            else if (_lineIndex + 1 < _dialogue.Lines.Count) ShowLine(_lineIndex + 1);
            else End();
        }

        private void Skip()
        {
            if (!IsActive || IsCovered) return;
            End();
        }

        private void ShowLog()
        {
            if (!IsActive || IsCovered) return;

            _logNames.Clear();
            _logTexts.Clear();
            for (int i = 0; i <= _lineIndex; i++)
            {
                DialogueLine line = _dialogue.Lines[i];
                _logNames.Add(line.Speaker != null ? line.Speaker.DisplayName : string.Empty);
                _logTexts.Add(line.Text ?? string.Empty);
            }
            _view.OpenLog(_logNames, _logTexts);
        }

        private void ShowLine(int index)
        {
            _lineIndex = index;
            DialogueLine line = _dialogue.Lines[index];

            if (line.Speaker == null)
                Debug.LogError($"[DialogueManager] '{_dialogue.name}' line {index} has no speaker.");

            _fullText = line.Text ?? string.Empty;
            _revealed = 0f;
            _shownCount = 0;

            _lettersUntilBlip = 1;
            _voice = line.Speaker != null && line.Speaker.Voice != null && line.Speaker.Voice.HasClips
                ? line.Speaker.Voice
                : _defaultVoice;

            _view.ShowLine(
                line.Speaker != null ? line.Speaker.DisplayName : string.Empty,
                line.Speaker != null ? line.Speaker.Portrait : null,
                BuildTypedText(0));
        }

        private void TypeStep()
        {
            _revealed += Time.unscaledDeltaTime * Mathf.Max(_charactersPerSecond, 1f);
            int count = Mathf.Min(Mathf.FloorToInt(_revealed), _fullText.Length);
            if (count <= _shownCount) return;

            count = SkipTags(_shownCount, count);
            _revealed = Mathf.Max(_revealed, count);

            CountForBlip(_shownCount, count);
            _shownCount = count;
            _view.SetText(BuildTypedText(_shownCount));
        }

        // Find the end index of tags
        private int TagEnd(int i)
        {
            // The one that isn't '<' will be automatically skipped from the first compare.
            Match match = k_Tag.Match(_fullText, i);
            return match.Success ? i + match.Length : -1;
        }

        // If the current characters (from) is a tag, we will make the type writing skip the whole tag characters
        private int SkipTags(int from, int to)
        {
            int i = from;
            while (i < to)
            {
                int end = TagEnd(i);
                i = end < 0 ? i + 1 : end;
            }
            return i;
        }

        // Only letters and digits count, one blip per frame.
        private void CountForBlip(int from, int to)
        {
            int i = from;
            while (i < to)
            {
                int end = TagEnd(i);
                if (end >= 0) { i = end; continue; }

                if (char.IsLetterOrDigit(_fullText[i])) _lettersUntilBlip--;
                i++;
            }

            if (_lettersUntilBlip > 0 || _voice == null) return;
            _lettersUntilBlip = _voice.NextBlipGap();

            AudioClip clip = _voice.NextClip();
            if (clip == null || _voiceSource == null) return;

            _voiceSource.pitch = _voice.NextPitch();
            _voiceSource.PlayOneShot(clip, _voice.Volume);
        }

        private void RevealAll()
        {
            _shownCount = _fullText.Length;
            _view.SetText(_fullText);
        }

        private string BuildTypedText(int count)
        {
            if (count >= _fullText.Length) return _fullText;

            string cleanHiddenText = k_ColorTags.Replace(_fullText.Substring(count), string.Empty);
            return _fullText.Substring(0, count) + k_HiddenTag + cleanHiddenText;
        }

        private void End()
        {
            Action onFinished = _onFinished;

            _dialogue = null;
            _onFinished = null;
            _fullText = string.Empty;
            _view.Hide();
            SetLocked(false);

            onFinished?.Invoke();
        }

        // World input and time stop while a dialogue runs.
        private void SetLocked(bool locked)
        {
            if (locked) GameInput.Block(this);
            else GameInput.Unblock(this);

            if (TimeManager.Instance == null) return;
            if (locked) TimeManager.Instance.RequestHardPause(this);
            else TimeManager.Instance.ReleaseHardPause(this);
        }
    }
}
