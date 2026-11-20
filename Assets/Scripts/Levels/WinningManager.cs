using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Hydrosphere.Calendar;
using Hydrosphere.Labor; 

namespace Hydrosphere.Levels{
    public  class WinningManager : MonoBehaviour {
        public static WinningManager Instance { get; private set; }
        private int _currentLevelIndex = 0; 
        private LevelData currentLevel;
        [SerializeField] private List<LevelData> _levelDetails = new List<LevelData>(); 

        private int _dateLeft;
        private float _startHappiness; 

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

            SetUpWinningCondition(); 
            SubscribeToTime(); 
        }

        private void SetUpWinningCondition(){ 
            currentLevel = _levelDetails[_currentLevelIndex];
            
            _dateLeft = currentLevel.DayRequired;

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

        private void CheckWinning()
        {
            Debug.Log("[WinningManager]: Check winning...");
            _dateLeft -= 1; 

            // Not reach deadline yet
            if (_dateLeft != 0) return; 

            // Check if fail any requirement
            if (CheckRequirement())
            {
                Debug.Log("[WinningManager]: Level clear!");
                // Unlock next level 
                currentLevel.LevelClear(); 
                    
                // raise level complete window 
            }
            else
                Debug.Log("[WinningManager]: fail ;(");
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