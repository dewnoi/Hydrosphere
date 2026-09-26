using UnityEngine;
using System; 

public class TimeManager : MonoBehaviour {
    // Constant for the time frequencies.
    // Might add other later such as season,
    public const int k_MinuteInHour = 60;
    public const int k_HourInDay = 24; 
    public const int k_DayInMonth = 30;

    public static TimeManager Instance { get; private set; }
    // Events. Might also add some other date signal if needed; day/night for example
    public event Action OnDayChanged; 
    public event Action OnMinuteChanged;
    public event Action OnHourChanged; 

    // These values are just a proxy for now
    public static int Day { get; private set; } = 1;
    public static int Minute { get; private set; } = 0; 
    public static int Hour { get; private set;}= 12; 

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
    }

    void Start(){ 
        // Using max to prevent 1/0
        _minuteToRealTimeSecond = 1f / Mathf.Max(_gameMinuteInWorldSecond,0.001f);
        _timer = _minuteToRealTimeSecond; 
    }

    void Update() {
        _timer -= Time.deltaTime;

        if (_timer <= 0){
            Minute += 1;

            // Notice the subscriber.
            OnMinuteChanged?.Invoke();

            if (Minute >= k_MinuteInHour){
                Hour += (int) (Minute / k_MinuteInHour) ;
                Minute %= 60;

                if (Hour >= k_HourInDay){
                    Day += (int) (Hour / k_HourInDay) ;
                    Hour %= k_HourInDay;
                    OnDayChanged?.Invoke();
                }

                OnHourChanged?.Invoke();
            }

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