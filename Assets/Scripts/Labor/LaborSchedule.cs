using System.Collections.Generic;
using Hydrosphere.Calendar;
using Hydrosphere.Structures;
using UnityEngine;

namespace Hydrosphere.Labor
{
    public enum LaborRestState
    {
        Awake,
        WalkingHome,
        SleepingHome,
        SleepingOutside
    }

    public class LaborSchedule
    {
        private const float k_MinutesPerHour = 60f;

        private readonly LaborManager _manager;
        private bool _wasNight;

        private readonly HashSet<LaborUnit> _floodedOut = new HashSet<LaborUnit>();

        public LaborSchedule(LaborManager manager)
        {
            _manager = manager;
        }

        public bool IsNight
        {
            get
            {
                if (TimeManager.Instance == null) return false;

                int hour = TimeManager.Hour;
                int start = _manager.NightStartHour;
                int end = _manager.NightEndHour;

                return start > end ? hour >= start || hour < end : hour >= start && hour < end;
            }
        }

        public void Update(float deltaTime, IReadOnlyList<LaborUnit> units, LaborJobQueue jobs)
        {
            bool night = IsNight;

            if (!night)
            {
                if (_wasNight) WakeAll(units);
                _wasNight = false;
                _floodedOut.Clear();
                return;
            }

            _wasNight = true;

            for (int i = 0; i < units.Count; i++)
                UpdateAtNight(units[i], deltaTime, jobs);
        }

        public void Wake(LaborUnit unit)
        {
            if (unit.RestState == LaborRestState.Awake) return;

            unit.View.SetHidden(false);
            unit.Movement.SetSleeping(false);
            unit.RestState = LaborRestState.Awake;
        }

        private void UpdateAtNight(LaborUnit unit, float deltaTime, LaborJobQueue jobs)
        {
            // Wild animals keep wandering at night
            if (!unit.IsLabor)
            {
                Wake(unit);
                return;
            }

            if (!unit.IsIdle)
            {
                if (_manager.NightShift) return;

                jobs.RequeueJobOf(unit);
            }

            switch (unit.RestState)
            {
                case LaborRestState.Awake:
                    GoToBed(unit);
                    break;

                case LaborRestState.WalkingHome:
                    UpdateWalkingHome(unit);
                    break;

                case LaborRestState.SleepingHome:
                    if (!unit.HasHome)
                    {
                        unit.View.SetHidden(false);
                        unit.RestState = LaborRestState.SleepingOutside;
                        break;
                    }

                    if (IsFlooded(unit.AssignedHome) || IsFlooded(unit.Movement.Cell))
                    {
                        SleepOutside(unit);
                        _floodedOut.Add(unit);
                        break;
                    }

                    unit.AddEnergy(_manager.HomeRechargePerHour * deltaTime / k_MinutesPerHour);
                    break;

                case LaborRestState.SleepingOutside:
                    if (_floodedOut.Contains(unit) && CanReturnHome(unit))
                    {
                        _floodedOut.Remove(unit);
                        GoToBed(unit);
                        break;
                    }

                    unit.AddEnergy(_manager.HomelessRechargePerHour * deltaTime / k_MinutesPerHour);
                    break;
            }
        }

        private void GoToBed(LaborUnit unit)
        {
            HouseStructure home = unit.AssignedHome;

            if (home != null && unit.Movement.MoveToArea(new RectInt(home.GridPosition, home.Size), true))
            {
                unit.RestState = LaborRestState.WalkingHome;
                return;
            }

            SleepOutside(unit);
        }

        private void UpdateWalkingHome(LaborUnit unit)
        {
            LaborMovement movement = unit.Movement;

            if (!unit.HasHome || movement.IsBlocked || !movement.HasCommand)
            {
                SleepOutside(unit);
                return;
            }

            if (!movement.HasArrived) return;

            movement.Stop();
            movement.SetSleeping(true);
            unit.View.SetHidden(true);
            unit.RestState = LaborRestState.SleepingHome;

            HouseRestStatus.Ensure(unit.AssignedHome);
        }

        private bool CanReturnHome(LaborUnit unit)
        {
            if (!unit.HasHome) return false;
            if (unit.Movement.IsEscapingWater || IsFlooded(unit.Movement.Cell)) return false;

            return !IsFlooded(unit.AssignedHome);
        }

        private bool IsFlooded(Vector2Int cell)  => _manager.Navigation.GetColumnHeights(cell).IsFlooded;

        private bool IsFlooded(HouseStructure house)
        {
            if (house == null) return false;

            for (int x = 0; x < house.Size.x; x++)
                for (int y = 0; y < house.Size.y; y++)
                {
                    if (IsFlooded(new Vector2Int(house.GridPosition.x + x, house.GridPosition.y + y))) return true;
                }

            return false;
        }

        private static void SleepOutside(LaborUnit unit)
        {
            unit.Movement.Stop();
            unit.Movement.SetSleeping(true);
            unit.View.SetHidden(false);
            unit.RestState = LaborRestState.SleepingOutside;
        }

        private void WakeAll(IReadOnlyList<LaborUnit> units)
        {
            for (int i = 0; i < units.Count; i++)
            {
                LaborUnit unit = units[i];
                if (unit.RestState == LaborRestState.WalkingHome) unit.Movement.Stop();
                Wake(unit);
            }
        }
    }
}
