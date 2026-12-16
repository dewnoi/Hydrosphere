using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using Hydrosphere.Calendar;
using Hydrosphere.Labor;
using Hydrosphere.UI;

namespace Hydrosphere.Levels
{
    // Live state of one condition, read by the objective UI
    public class ConditionStatus
    {
        public WinCondition Condition { get; }
        public bool IsMet { get; internal set; }

        public ConditionStatus(WinCondition condition) => Condition = condition;
    }

    /* Rules must always hold, a broken rule fails the level at once.
       Level with objectives: all objectives met wins, DayRequired is the time limit.
       Level without objectives: survive DayRequired days with every rule holding. */
    public class WinningManager : MonoBehaviour {
        public static WinningManager Instance { get; private set; }

        [SerializeField] private List<LevelData> _levelDetails = new List<LevelData>();

        // Fail window text when the time limit runs out before objectives are met
        [SerializeField] [TextArea] private string _timeOutFailText = "Ran out of time";

        private int _currentLevelIndex = -1;
        private LevelData _currentLevel;

        private int _dateLeft;
        private bool _isSubscribed;
        private bool _hasResult;
        private bool _hasObjective;

        private readonly List<ConditionStatus> _statuses = new List<ConditionStatus>();
        private readonly List<string> _failTexts = new List<string>();

        private const string k_MainMenuName = "MainMenu";

        // For the objective UI
        public event Action OnConditionsUpdated;
        public IReadOnlyList<ConditionStatus> Conditions => _statuses;
        public LevelData CurrentLevel => _currentLevel;
        public bool IsReady => _currentLevel != null;
        public int DaysLeft => _dateLeft;
        public int DayRequired => _currentLevel != null ? _currentLevel.DayRequired : 0;
        public bool HasTimeLimit => _hasObjective;
        public bool HasResult => _hasResult;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy() {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (_currentLevel != null && !_hasResult) SubscribeToTime();
        }

        private void OnDisable() => UnsubscribeFromTime();

        private IEnumerator Start()
        {
            // Wait for labors to finish initialize
            yield return new WaitUntil(() => LaborManager.Instance != null && LaborManager.Instance.IsStarted);

            if (!SetUpWinningCondition()) yield break;

            // First state for the UI only, results start from the first hour
            RefreshStatuses();
            OnConditionsUpdated?.Invoke();

            SubscribeToTime();
        }

        private bool SetUpWinningCondition()
        {
            // Level picked in level select or by LevelBootstrapper, else match the open scene
            string sceneName = SceneManager.GetActiveScene().name;
            _currentLevelIndex = LevelSession.Current != null ? _levelDetails.IndexOf(LevelSession.Current) : -1;
            if (_currentLevelIndex < 0)
                _currentLevelIndex = _levelDetails.FindIndex(level => level != null && level.SceneName == sceneName);

            if (_currentLevelIndex < 0)
            {
                Debug.LogError($"[WinningManager]: No LevelData with SceneName '{sceneName}'");
                return false;
            }

            _currentLevel = _levelDetails[_currentLevelIndex];
            _dateLeft = _currentLevel.DayRequired;

            _statuses.Clear();
            _hasObjective = false;
            foreach (WinCondition condition in _currentLevel.Conditions)
            {
                if (condition == null) continue;
                _statuses.Add(new ConditionStatus(condition));
                if (condition.IsObjective) _hasObjective = true;
            }

            if (_statuses.Count == 0)
                Debug.LogWarning($"[WinningManager]: {_currentLevel.DisplayName} has no conditions, survive {_dateLeft} day(s) to win");

            return true;
        }

        private void SubscribeToTime()
        {
            if (TimeManager.Instance == null)
            {
                Debug.LogError("[WinningManager]: TimeManager instance not found");
                return;
            }

            UnsubscribeFromTime();
            TimeManager.Instance.OnHourChanged += OnHourChanged;
            TimeManager.Instance.OnDayChanged += OnDayChanged;
            _isSubscribed = true;
        }

        private void UnsubscribeFromTime()
        {
            if (!_isSubscribed) return;

            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnHourChanged -= OnHourChanged;
                TimeManager.Instance.OnDayChanged -= OnDayChanged;
            }
            _isSubscribed = false;
        }

        // TimeManager raises hour before day, so the deadline sees this hour's state
        [ContextMenu("Trigger Check Conditions")]
        private void OnHourChanged()
        {
            if (_hasResult || _currentLevel == null) return;

            RefreshStatuses();
            OnConditionsUpdated?.Invoke();

            if (CollectBrokenRules()) Fail(_failTexts);
            else if (_hasObjective && AllObjectivesMet()) Win();
        }

        [ContextMenu("Trigger Day Passed")]
        private void OnDayChanged()
        {
            if (_hasResult || _currentLevel == null) return;

            _dateLeft -= 1;
            Debug.Log($"[WinningManager]: {_dateLeft} day(s) left");
            OnConditionsUpdated?.Invoke();

            if (_dateLeft > 0) return;

            if (_hasObjective)
            {
                RefreshStatuses();
                _failTexts.Clear();
                _failTexts.Add(_timeOutFailText);
                foreach (ConditionStatus status in _statuses)
                    if (status.Condition.IsObjective && !status.IsMet) _failTexts.Add(status.Condition.FailText);

                Fail(_failTexts);
                return;
            }

            // Survival level: last rule check at the deadline
            RefreshStatuses();
            if (CollectBrokenRules()) Fail(_failTexts);
            else Win();
        }

        private void RefreshStatuses()
        {
            foreach (ConditionStatus status in _statuses)
                status.IsMet = status.Condition.Evaluate();
        }

        // Fills _failTexts, true when any rule is broken
        private bool CollectBrokenRules()
        {
            _failTexts.Clear();
            foreach (ConditionStatus status in _statuses)
                if (!status.Condition.IsObjective && !status.IsMet) _failTexts.Add(status.Condition.FailText);

            return _failTexts.Count > 0;
        }

        private bool AllObjectivesMet()
        {
            foreach (ConditionStatus status in _statuses)
                if (status.Condition.IsObjective && !status.IsMet) return false;

            return true;
        }

        private void Win()
        {
            EndLevel();

            // Unlock next level
            LevelProgress.MarkCleared(_currentLevel);

            bool isLastLevel = _currentLevelIndex >= _levelDetails.Count - 1;
            LevelData nextLevel = isLastLevel ? null : _levelDetails[_currentLevelIndex + 1];
            string nextScene = nextLevel != null ? nextLevel.SceneName : k_MainMenuName;

            if (nextLevel != null) LevelSession.Select(nextLevel);
            else LevelSession.Clear();
            WindowManager.Instance?.ShowCompleteWindow(_currentLevel.DisplayName, nextScene);
        }

        private void Fail(List<string> failTexts)
        {
            EndLevel();
            WindowManager.Instance?.ShowFailWindow(string.Join("\n", failTexts));
        }

        // Stop checking once a result is shown
        private void EndLevel()
        {
            _hasResult = true;
            UnsubscribeFromTime();
            OnConditionsUpdated?.Invoke();
        }
    }
}