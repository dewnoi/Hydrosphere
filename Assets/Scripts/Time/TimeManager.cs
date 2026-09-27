using UnityEngine;
using System; 

namespace Hydrosphere.Calendar
{
    public class TimeManager : MonoBehaviour {
        public static int Day { get; private set; } 
        public static int Hour { get; private set; }
        public static int Minute { get; private set; }  

        // Constant for the time frequencies.
        // Might add other later such as season,
        public const int k_MinuteInHour = 60;
        public const int k_HourInDay = 24; 
        public const int k_DayInMonth = 30;

        // Values for when initialize time 
        // Later would change to read from save? 
        [Header("Time Setting")]
        [SerializeField] private int _startDate = 0; 
        [SerializeField] private int _startHour = 0; 
        [SerializeField] private int _startMinute = 0; 

        public static TimeManager Instance { get; private set; }
        
        // Events. Might also add some other date signal if needed; day/night for example
        public event Action OnDayChanged; 
        public event Action OnMinuteChanged;
        public event Action OnHourChanged; 

        [Header("Time multipliers")]
        [SerializeField] private int _fastForwardMultiplier = 4; 
        [SerializeField] private int _superFastForwardMultiplier = 20;
        [SerializeField] private float _gameMinuteInWorldSecond = 1f; 

        private bool _isFastForward = false; 
        private bool _isSuperFastForward = false; 

        private float _minuteToRealTimeSecond; 
        private float _timer;

        void Awake() {
            // Standard Singleton setup
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResetTime(); 
        }

        public void ResetTime(){ 
            Day = Mathf.Max(0, _startDate); 
            Hour = Mathf.Max(0, _startHour); 
            Minute = Mathf.Max(0, _startMinute); 

            OnMinuteChanged?.Invoke();
            OnHourChanged?.Invoke();
            OnDayChanged?.Invoke();
        }

        public void SetTimeTo(int day, int hour, int minute){
            if (day < 0 || hour < 0 || minute < 0) 
            {
                Debug.LogError("[TimeManager] Can't set time using negative value.");
                return ; 
            }

            _startDate = day; 
            _startHour = hour; 
            _startMinute = minute; 
            
            ResetTime();
        }

        void Start(){ 
            // Using max to prevent 1/0
            _minuteToRealTimeSecond = 1f / Mathf.Max(_gameMinuteInWorldSecond,0.001f);
            _timer = _minuteToRealTimeSecond; 
        }

        void Update() {
            _timer -= Time.deltaTime;

            bool isUpdateHour = false; 
            bool isUpdateDay = false; 

            if (_timer <= 0){
                Minute += 1;

                if (Minute >= k_MinuteInHour){
                    isUpdateHour = true; 
                    Hour += (int) (Minute / k_MinuteInHour) ;
                    Minute %= k_MinuteInHour;
                }

                if (Hour >= k_HourInDay){
                        isUpdateDay = true; 
                        Day += (int) (Hour / k_HourInDay) ;
                        Hour %= k_HourInDay;
                }


                // Notice the subscriber.
                OnMinuteChanged?.Invoke();
                if (isUpdateHour) OnHourChanged?.Invoke();
                if (isUpdateDay) OnDayChanged?.Invoke();

                int multiplier = 1;
                if (_isSuperFastForward) multiplier = _superFastForwardMultiplier;
                else if (_isFastForward) multiplier = _fastForwardMultiplier;

                _timer = (_minuteToRealTimeSecond / multiplier);
            }
        }


        [ContextMenu("Trigger Fast Forward")]
        public void TriggerFastForward(){ 
            _isFastForward = !_isFastForward; 
            if (_isFastForward) _isSuperFastForward = false;
        }

        [ContextMenu("Trigger Super Fast Forward")]
        public void TriggerSuperFastForward(){ 
            _isSuperFastForward = !_isSuperFastForward; 
            if (_isSuperFastForward) _isFastForward = false; 
        }

    }
}