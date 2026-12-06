using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.Labor;
using Hydrosphere.Calendar;

namespace Hydrosphere.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class TimeProgressDialUIS : MonoBehaviour
    {
        private const string k_BackgroundName = "Background";
        private const string k_LidMorningName = "LidMorning";
        private const string k_LidNightName = "LidEvening";

        private const int k_MinutesInDay = TimeManager.k_HourInDay * TimeManager.k_MinuteInHour;

        // Time when noon in minutes
        private const float k_NoonMinute = k_MinutesInDay * 0.5f;

        // Circle angle
        private const float k_DegreesInTurn = 360f;

        // Cap in one minute
        private const float k_MaxMinuteProgress = 0.999f;

        // Change lid time change here
        private const float k_NightTimeLid = 18f;
        private const float k_MorningTimeLid = 6f;

        private UIDocument _document;
        private VisualElement _background;
        private VisualElement _lidMorning;
        private VisualElement _lidNight;

        private TimeManager _time;

        private float _minuteProgress;
        private float _shownAngle = float.NaN;
        private bool? _nightLid;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            VisualElement root = _document.rootVisualElement;
            if (root == null) return;

            string owner = GetType().Name;
            _background = UIQuery.Require<VisualElement>(root, k_BackgroundName, owner);
            _lidMorning = UIQuery.Require<VisualElement>(root, k_LidMorningName, owner);
            _lidNight = UIQuery.Require<VisualElement>(root, k_LidNightName, owner);

            _nightLid = null;
            _shownAngle = float.NaN;
            Bind();
        }

        private void OnDisable()
        {
            Unbind();
            _background = null;
            _lidMorning = null;
            _lidNight = null;
        }

        private void Update()
        {
            if (_time == null) Bind();

            RefreshLid();
            RefreshAngle();
        }

        private void Bind()
        {
            if (_time != null || TimeManager.Instance == null) return;

            _time = TimeManager.Instance;
            _time.OnMinuteChanged += OnMinuteChanged;
            _minuteProgress = 0f;
        }

        private void Unbind()
        {
            if (_time == null) return;

            _time.OnMinuteChanged -= OnMinuteChanged;
            _time = null;
        }

        private void OnMinuteChanged()
        {
            _minuteProgress = 0f;
        }

        // Rotate follow TimeManager time + progress in each minute
        private void RefreshAngle()
        {
            if (_background == null || _time == null) return;

            // Change in each minute
            _minuteProgress = Mathf.Min(_minuteProgress + _time.DeltaGameMinutes, k_MaxMinuteProgress);

            float angle = GetAngle(_minuteProgress);
            if (Mathf.Approximately(angle, _shownAngle)) return;

            _shownAngle = angle;
            _background.style.rotate = new StyleRotate(new Rotate(new Angle(angle, AngleUnit.Degree)));
        }

        // Calcualte angle from minute progress of day
        private static float GetAngle(float minuteProgress)
        {
            float minuteOfDay = TimeManager.Hour * TimeManager.k_MinuteInHour + TimeManager.Minute + minuteProgress;
            return (minuteOfDay - k_NoonMinute) / k_MinutesInDay * k_DegreesInTurn;
        }

        // Change lid (morning/evening)
        private void RefreshLid()
        {
            if (_lidMorning == null || _lidNight == null) return;

            bool night = TimeManager.Hour >= k_NightTimeLid || TimeManager.Hour <= k_MorningTimeLid;
            if (_nightLid == night) return;

            _nightLid = night;
            _lidMorning.style.display = night ? DisplayStyle.None : DisplayStyle.Flex;
            _lidNight.style.display = night ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}