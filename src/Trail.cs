using System.Collections.Generic;
using UnityEngine;

namespace TrophyRoom
{
    /// <summary>Where the lights in the floor go. No scene objects here, the tests compile it.</summary>
    internal static class Trail
    {
        const float Step = .8f, Lane = 1.16f, Start = 4.3f, Front = .95f;

        /// <summary>The way on the floor, in room coordinates: along the carpet, then across to the front of the stand.</summary>
        internal static List<Vector3> Path(Vector3 stand, Vector3 forward, Section section, Vector3 shameDoor)
        {
            var end = stand + forward * Front;
            float side = stand.x < 0 ? -Lane : Lane;
            var path = new List<Vector3> { new Vector3(side, 0, Start) };
            if (section == Section.Shame)
            {
                path.Add(new Vector3(side, 0, shameDoor.z));
                path.Add(new Vector3(shameDoor.x - 1.1f, 0, shameDoor.z));
            }
            else path.Add(new Vector3(side, 0, end.z));
            path.Add(new Vector3(end.x, 0, end.z));
            return path;
        }

        internal static float Length(List<Vector3> path)
        {
            float sum = 0;
            for (int i = 1; i < path.Count; i++) sum += (path[i] - path[i - 1]).magnitude;
            return sum;
        }

        /// <summary>
        /// How strongly a corner calls, 0 to 1. Several corners take turns, from the door inwards, then all of them rest a moment.
        /// </summary>
        internal static float Turn(float time, int rank, int count)
        {
            const float gap = .5f, swell = 1.15f;
            float cycle = gap * (count - 1) + swell + .6f, t = Mathf.Repeat(time - rank * gap, cycle);
            if (t >= swell) return 0;
            float s = Mathf.Sin(Mathf.PI * t / swell);
            return s * s;
        }

        /// <summary>Points at even distances. The third value of each is its distance from the door.</summary>
        internal static List<(Vector3 at, float far)> Spread(List<Vector3> path)
        {
            var points = new List<(Vector3, float)>();
            float next = 0, walked = 0;
            for (int i = 1; i < path.Count; i++)
            {
                var way = path[i] - path[i - 1];
                float length = way.magnitude;
                while (next <= walked + length && length > 0)
                {
                    points.Add((path[i - 1] + way * ((next - walked) / length), next));
                    next += Step;
                }
                walked += length;
            }
            return points;
        }
    }
}
