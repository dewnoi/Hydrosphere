using System;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    public enum LaborJobState
    {
        Queued,
        Walking,
        Working,
        Done,
        Cancelled
    }

    // Caller handle what after the job done
    public class LaborJob
    {
        public JobType Type { get; }

        public Vector2Int TargetCell { get; }

        // For cell that cannot stand on
        public bool StopNextToTarget { get; }

        // Game minutes for an average (stat 2)
        public float WorkAmount { get; }

        public LaborJobState State { get; private set; } = LaborJobState.Queued;

        public LaborUnit Worker { get; private set; }

        // Game minutes of work done
        public float WorkDone { get; private set; }

        public float Progress => WorkAmount > 0f ? Mathf.Clamp01(WorkDone / WorkAmount) : 1f;

        public bool IsFinished => State == LaborJobState.Done || State == LaborJobState.Cancelled;

        // False cancels the job, e.g. the target is gone
        public Func<bool> IsValid { get; set; }

        // Called once with the worker multiplier
        public Action<LaborJob, float> OnCompleted { get; set; }

        public Action<LaborJob> OnCancelled { get; set; }

        public LaborJob(JobType type, Vector2Int targetCell, float workAmount, bool stopNextToTarget = false)
        {
            Type = type;
            TargetCell = targetCell;
            WorkAmount = workAmount;
            StopNextToTarget = stopNextToTarget;
        }

        public bool CheckValid() => IsValid == null || IsValid();

        // State changes below are for LaborJobQueue only

        internal void Assign(LaborUnit worker)
        {
            Worker = worker;
            State = LaborJobState.Walking;
        }

        internal void StartWorking()
        {
            State = LaborJobState.Working;
        }

        internal void AddWork(float gameMinutes)
        {
            WorkDone += gameMinutes;
        }

        internal void Unassign()
        {
            Worker = null;
            State = LaborJobState.Queued;
        }

        internal void Finish()
        {
            State = LaborJobState.Done;
        }

        internal void Cancel()
        {
            State = LaborJobState.Cancelled;
        }
    }
}
