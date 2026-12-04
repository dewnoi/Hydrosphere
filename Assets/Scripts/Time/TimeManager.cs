using UnityEngine;
using System; 
using System.Collections.Generic;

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
        [Min(0)]
        [SerializeField] private int _startDate = 0; 
        [Range(0, k_HourInDay - 1)]
        [SerializeField] private int _startHour = 0; 
        [Range(0, k_MinuteInHour - 1)]
        [SerializeField] private int _startMinute = 0;

        public static TimeManager Instance { get; private set; }
        
        // Events. Might also add some other date signal if needed; day/night for example
        public event Action OnDayChanged; 
        public event Action OnMinuteChanged;
        public event Action OnHourChanged; 
        public event Action<bool> OnPauseChanged;

        [Header("Time multipliers")]
        [SerializeField] private int _fastForwardMultiplier = 4; 
        [SerializeField] private int _superFastForwardMultiplier = 20;
        [SerializeField] private float _gameMinuteInWorldSecond = 30f;

        private bool _isFastForward = false; 
        private bool _isSuperFastForward = false; 

        private float _timer;

        // Time runs only while no one holds a pause
        private readonly HashSet<object> _pauseSources = new HashSet<object>();
        private readonly object _playerPauseSource = new object();

        // Force run beats every pause, used by debug tools like inspect
        private readonly HashSet<object> _forceRunSources = new HashSet<object>();

        // Hard pause (Pause menu) > force run.
        private readonly HashSet<object> _hardPauseSources = new HashSet<object>();

        public bool IsPaused => _hardPauseSources.Count > 0 || (_forceRunSources.Count == 0 && _pauseSources.Count > 0);

        public bool IsPlayerPaused => _pauseSources.Contains(_playerPauseSource);
        public bool IsFastForward => _isFastForward;
        public bool IsSuperFastForward => _isSuperFastForward;

        // Exposed so real-time systems (labor movement) can follow fast forward
        public int SpeedMultiplier {
            get {
                if (_isSuperFastForward) return _superFastForwardMultiplier;
                if (_isFastForward) return _fastForwardMultiplier;
                return 1;
            }
        }

        // Read live, so the clock and labor always use the same speed, even if changed during Play
        private float GameMinutesPerSecond => Mathf.Max(_gameMinuteInWorldSecond, 0.001f);
        private float MinuteToRealTimeSecond => 1f / GameMinutesPerSecond;

        // Game minutes passed this frame
        public float DeltaGameMinutes => Time.deltaTime * Mathf.Max(_gameMinuteInWorldSecond, 0.001f) * SpeedMultiplier;

        void Awake() {
            // Standard Singleton setup
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResetTime(); 
        }

        void OnDestroy() {
            if (Instance != this) return;

            // timeScale is global, restore it so the next scene does not start frozen
            Time.timeScale = 1f;
            Instance = null;
        }
        private bool IsValidTime(int day, int hour, int minute){
            if (day < 0 || hour < 0 || minute < 0) 
            {
                Debug.LogError("[TimeManager] Can't set time using negative value.");
                return false; 
            }

            if (hour >= k_HourInDay || minute >= k_MinuteInHour) 
            {
                Debug.LogError($"[TimeManager] Can't set time to {hour}:{minute}, hour must be below {k_HourInDay} and minute below {k_MinuteInHour}.");
                return false; 
            }

            return true;
        }

        public void ResetTime(){ 
            if(!IsValidTime(_startDate, _startHour, _startMinute))
            {
                return;
            }

            Day = _startDate; 
            Hour = _startHour; 
            Minute = _startMinute; 

            OnMinuteChanged?.Invoke();
            OnHourChanged?.Invoke();
            OnDayChanged?.Invoke();
        }

        public void SetTimeTo(int day, int hour, int minute){
            if(!IsValidTime(day, hour, minute))
            {
                return;
            }

            _startDate = day; 
            _startHour = hour; 
            _startMinute = minute; 
            
            // Count the new minute from zero
            _timer = (MinuteToRealTimeSecond / SpeedMultiplier);
            ResetTime();
        }

        void Start(){ 
            _timer = MinuteToRealTimeSecond; 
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

                _timer = (MinuteToRealTimeSecond / SpeedMultiplier);
            }
        }

        public void RequestPause(object source){
            if (source == null) {
                Debug.LogError("[TimeManager] Pause source can't be null.");
                return;
            }

            bool wasPaused = IsPaused;
            // HashSet ignores repeats, so callers don't need to track their own state
            if (_pauseSources.Add(source)) ApplyPause(wasPaused);
        }

        public void ReleasePause(object source){
            if (source == null) return;

            bool wasPaused = IsPaused;
            if (_pauseSources.Remove(source)) ApplyPause(wasPaused);
        }

        public void RequestForceRun(object source){
            if (source == null) {
                Debug.LogError("[TimeManager] Force run source can't be null.");
                return;
            }

            bool wasPaused = IsPaused;
            if (_forceRunSources.Add(source)) ApplyPause(wasPaused);
        }

        public void ReleaseForceRun(object source){
            if (source == null) return;

            bool wasPaused = IsPaused;
            if (_forceRunSources.Remove(source)) ApplyPause(wasPaused);
        }

        public void RequestHardPause(object source){
            if (source == null) {
                Debug.LogError("[TimeManager] Hard pause source cannot be null.");
                return;
            }

            bool wasPaused = IsPaused;
            if (_hardPauseSources.Add(source)) ApplyPause(wasPaused);
        }

        public void ReleaseHardPause(object source){
            if (source == null) return;

            bool wasPaused = IsPaused;
            if (_hardPauseSources.Remove(source)) ApplyPause(wasPaused);
        }

        [ContextMenu("Trigger Pause")]
        public void TogglePause(){
            if (_pauseSources.Contains(_playerPauseSource)) ReleasePause(_playerPauseSource);
            else RequestPause(_playerPauseSource);
        }

        private void ApplyPause(bool wasPaused){
            // Only react when the overall state flips, not on every extra source
            if (wasPaused == IsPaused) return;

            Time.timeScale = IsPaused ? 0f : 1f;
            OnPauseChanged?.Invoke(IsPaused);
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

        [ContextMenu("Set Time")]
        private void SetTime(){
            SetTimeTo(_startDate, _startHour, _startMinute);
            Debug.Log($"[TimeManager] Set time to dates:{_startDate}, hours:{_startHour}, minutes: {_startMinute}.");
        }

    }
}