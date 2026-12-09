using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using Hydrosphere.Calendar;
using Hydrosphere.Labor; 
using Hydrosphere.UI;

namespace Hydrosphere.Levels
{
    public  class WinningManager : MonoBehaviour {
        public static WinningManager Instance { get; private set; }
        private int _currentLevelIndex; 
        private LevelData _currentLevel;
        [SerializeField] private List<LevelData> _levelDetails = new List<LevelData>(); 

        private int _dateLeft;
        private float _startHappiness; 

        private const string k_MainMenuName = "MainMenu"; 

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

        private void OnDisable() {
            if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.OnDayChanged -= CheckWinning;
                }
        }

        // Subscribe to time for check winning condition
        private IEnumerator Start()
        {
            // Wait for labors to finish initialize
            yield return new WaitUntil(() => LaborManager.Instance != null && LaborManager.Instance.IsStarted);

            if (!SetUpWinningCondition()) yield break;
            SubscribeToTime(); 
        }

        // Returns false when this scene can't be played as a level
        private bool SetUpWinningCondition(){ 
            _currentLevelIndex = FindCurrentLevelIndex();
            if (_currentLevelIndex < 0)
            {
                Debug.LogError($"[WinningManager]: Scene '{SceneManager.GetActiveScene().name}' is not in level details");
                return false;
            }

            _currentLevel = _levelDetails[_currentLevelIndex];
            
            _dateLeft = _currentLevel.DayRequired;

            if (LaborManager.Instance == null)
            {
                Debug.LogError("[WinningManager]: LaborManager instance not found");
                return false;
            } 

            _startHappiness = LaborManager.Instance.GetAverageLaborHappiness(); 
            return true;
        }

        // Use the selected level (from level select or LevelBootstrapper). If none (e.g. pressing Play
        // in an old scene without a bootstrapper), fall back to matching the open scene with SceneName. -1 if not found
        private int FindCurrentLevelIndex()
        {
            string sceneName = SceneManager.GetActiveScene().name;

            LevelData selected = LevelSession.Current;
            if (selected != null)
            {
                int selectedIndex = _levelDetails.IndexOf(selected);
                if (selectedIndex >= 0) return selectedIndex;
            }

            for (int i = 0; i < _levelDetails.Count; i++)
            {
                if (_levelDetails[i] == null) continue;
                if (_levelDetails[i].SceneName == sceneName) return i;
            }

            return -1;
        }

        private void SubscribeToTime()
        {
            if(TimeManager.Instance == null)
            {
                Debug.LogError("[WinningManager]: TimeManager instance not found");
                return; 
            }

            TimeManager.Instance.OnDayChanged -= CheckWinning; 
            TimeManager.Instance.OnDayChanged += CheckWinning; 
        }

        [ContextMenu("Trigger Check Winning")]
        private void CheckWinning()
        {
            Debug.Log("[WinningManager]: Check winning...");
            _dateLeft -= 1; 

            // Not reach deadline yet
            if (_dateLeft > 0) return; 

            // Check if fail any requirement
            if (CheckRequirement(out string failText))
            {
                // Unlock next level 
                _currentLevel.LevelClear(); 
                // raise level complete window 
                string sceneName = SelectNextLevel();
                WindowManager.Instance?.ShowCompleteWindow(_currentLevel.DisplayName, sceneName); 
            }
            else
            {
                WindowManager.Instance?.ShowFailWindow(failText);
            }
        }

        // Select the next level so the next scene knows which level it is.
        // Returns the scene to load, main menu when this is the last level
        private string SelectNextLevel()
        {
            bool isLastLevel = _currentLevelIndex >= _levelDetails.Count - 1;
            if (isLastLevel)
            {
                LevelSession.Clear();
                return k_MainMenuName;
            }

            LevelData nextLevel = _levelDetails[_currentLevelIndex + 1];
            LevelSession.Select(nextLevel);
            return nextLevel.SceneName;
        }

        private bool CheckRequirement(out string failText){
            failText = "";

            if (LaborManager.Instance != null &&
                _startHappiness > LaborManager.Instance.GetAverageLaborHappiness()
                )
            {   
                failText = "The Animals happiness are not enough";
                return false; 
            }
                
            return true; 
        }

    }
}