using System;
using UnityEngine;

namespace Core.BossFight
{
    /// <summary>
    /// Defines the logical position states of a boss relative to the player and arena.
    /// </summary>
    public enum BossPosition
    {
        Behind,
        Mid,
        Front
    }

    /// <summary>
    /// Represents discrete vertical lanes or elevation tiers in the arena.
    /// </summary>
    public enum VerticalLane
    {
        Top,
        Middle,
        Bottom
    }

    /// <summary>
    /// Provides the current active vertical lane so bosses can align with dynamic level elevations.
    /// </summary>
    public interface ILaneProvider
    {
        /// <summary>
        /// Gets the currently active vertical lane in the level.
        /// </summary>
        VerticalLane CurrentLane { get; }
    }

    /// <summary>
    /// Groups Transform anchor points for each vertical lane in the Inspector.
    /// </summary>
    [Serializable]
    public struct LaneAnchorSet
    {
        [Tooltip("Anchor used when the active lane is Top.")]
        public Transform top;

        [Tooltip("Anchor used when the active lane is Middle (default).")]
        public Transform middle;

        [Tooltip("Anchor used when the active lane is Bottom.")]
        public Transform bottom;

        /// <summary>
        /// Returns the Transform corresponding to the requested vertical lane,
        /// falling back to the middle anchor if a specific lane anchor is unassigned.
        /// </summary>
        /// <param name="lane">The active vertical lane.</param>
        /// <returns>The matching anchor Transform, or null if none are assigned.</returns>
        public Transform GetAnchor(VerticalLane lane)
        {
            return lane switch
            {
                VerticalLane.Top => top != null ? top : middle,
                VerticalLane.Bottom => bottom != null ? bottom : middle,
                _ => middle
            };
        }
    }
}