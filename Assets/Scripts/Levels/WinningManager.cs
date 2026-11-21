using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Hydrosphere.Calendar;
using Hydrosphere.Labor; 
using Hydrosphere.UI;
using Unity.VisualScripting;
using Hydrosphere.Utility;

namespace Hydrosphere.Levels
{
    public  class WinningManager : MonoBehaviour {
        public static WinningManager Instance { get; private set; }
        private int _currentLevelIndex = 0; 
        private LevelData _currentLevel;
        [SerializeField] private List<LevelData> _levelDetails = new List<LevelData>(); 

        private int _dateLeft;
        private float _startHappiness; 

        [SerializeField] private LevelCompleteWindow _levelCompleteWindow;
        [SerializeField] private LevelFailWindow _levelFailWindow;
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
            // Wait for labors to finish intialize
            yield return new WaitUntil(() => LaborManager.Instance != null && LaborManager.Instance.IsStarted);

            _levelCompleteWindow.Close();
            _levelFailWindow.Close();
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
            if (_dateLeft != 0) return; 

            // Pause time and input for showing results
            TimeManager.Instance.RequestPause(this); 
            GameInput.Block(this); 

            // Check if fail any requirement
            if (CheckRequirement())
            {
                // Unlock next level 
                _currentLevel.LevelClear(); 
                // raise level complete window 
                string sceneName = (_currentLevelIndex >= _levelDetails.Count) ? k_MainMenuName: _levelDetails[_currentLevelIndex + 1].SceneName;
                _levelCompleteWindow.Show(new LevelCompleteData(_currentLevel.DisplayName, sceneName));
            }
            else
                _levelFailWindow.Open();
        }

        private bool CheckRequirement(){
            if (LaborManager.Instance != null &&
                _startHappiness > LaborManager.Instance.GetAverageLaborHappiness()
                )
                return false; 
                
            return true; 
        }

    }
}