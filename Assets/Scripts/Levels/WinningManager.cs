using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Hydrosphere.Calendar;
using Hydrosphere.Labor; 
using Hydrosphere.UI;

namespace Hydrosphere.Levels
{
    public  class WinningManager : MonoBehaviour {
        public static WinningManager Instance { get; private set; }

        public bool IsReady => _currentLevel != null;
        public int DayRequired => _currentLevel != null ? _currentLevel.DayRequired : 0;
        public int DaysLeft => Mathf.Max(_dateLeft, 0);
        public float StartHappiness => _startHappiness;
        private int _currentLevelIndex = 0; 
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

            SetUpWinningCondition(); 
            SubscribeToTime(); 
        }

        private void SetUpWinningCondition(){ 
            _currentLevel = _levelDetails[_currentLevelIndex];
            
            _dateLeft = _currentLevel.DayRequired;

            if (LaborManager.Instance == null)
            {
                Debug.LogError("[WinningManager]: LaborManager instance not found");
                return;
            } 

            _startHappiness = LaborManager.Instance.GetAverageLaborHappiness(); 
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
                string sceneName = (_currentLevelIndex >= _levelDetails.Count - 1) ? k_MainMenuName: _levelDetails[_currentLevelIndex + 1].SceneName;
                WindowManager.Instance?.ShowCompleteWindow(_currentLevel.DisplayName, sceneName); 
            }
            else
            {
                WindowManager.Instance?.ShowFailWindow(failText);
            }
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