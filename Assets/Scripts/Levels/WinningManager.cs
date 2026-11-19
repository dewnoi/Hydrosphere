using UnityEngine;
using System.Collections.Generic;
using Hydrosphere.Calendar;

namespace Hydrosphere.Levels{
    public  class WinningManager : MonoBehaviour {
        public static WinningManager Instance { get; private set; }
        private int _currentLevelIndex = 1; 
        private List<LevelData> _levelDetails; 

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

        private void private void OnDisable() {
            if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.OnDayChanged -= CheckWinning;
                }
        }
        // Subscribe to time for check winning condition
        private void OnEnable()
        {
            SetUpWinningCondition(); 
            SubscribeToTime(); 
        }

        private void SetUpWinningCondition(){ 
            LevelData currentLevel = _levelDetails[_currentLevelIndex];
            
        }
        private void SubscribeToTime()
        {
            if(TimeManager.Instance == null)
            {
                Debug.LogError("[WinningManager]: TimeManager instance not found ");
                return; 
            }

            TimeManager.Instance.OnDayChanged -= CheckWinning; 
            TimeManager.Instance.OnDayChanged += CheckWinning; 
        }

        private void CheckWinning()
        {
            
        }
    }
}