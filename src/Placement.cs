using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TrophyRoom
{
    /// <summary>Finds a free piece of wall for the poster, of one matter from the poster's foot to its top, or free floor for the sign. Host only.</summary>
    internal static class Placement
    {
        const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;
        static readonly int Wall = LayerMask.GetMask("Default");
        static readonly int Things = LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "StaticGrabObject");
        /// <summary>What a player can stand on: floors, and the shop's closed trapdoors.</summary>
        static readonly int Ground = LayerMask.GetMask("Default", "PhysGrabObjectHinge");
        static readonly Dictionary<string, int> refused = new Dictionary<string, int>();
        static Vector3? previous;

        /// <summary>A place for the way in.</summary>
        internal struct Spot
        {
            public Vector3 Pos;
            public float Yaw;
            public bool Small, Boards;
            public string Matter;
            public float Scale => Small ? Entrance.SmallScale : 1;
        }

        /// <summary>
        /// The walls that fit, by their material. The shop's own are boards up to 1.55 m and plaster above: the small poster stays within the boards.
        /// </summary>
        static bool Suits(string material, out bool small, out bool boards)
        {
            small = material == "Shop Wall" || material == "Shop Wall 1";
            boards = small || material == "Shop Attic Wall";
            return boards || material.StartsWith("Wall Arctic Concrete") || material.StartsWith("Shop Bathroom Wall") || material == "Wall Brick Fine";
        }

        internal static bool Pick(out Spot spot, out bool sign)
        {
            var truck = LevelGenerator.Instance.LevelPathTruck;
            var start = truck ? truck.transform.position : PlayerAvatar.instance.transform.position;
            var inside = new List<Vector3>();
            var points = SemiFunc.LevelPointsGetAll();
            if (points != null) inside.AddRange(points.Where(p => p && !p.Truck).Select(p => p.transform.position));
            inside.AddRange(Object.FindObjectsByType<ItemVolume>(FindObjectsSortMode.None).Select(v => v.transform.position));
            if (ShopManager.instance.extractionPoint) inside.Add(ShopManager.instance.extractionPoint.transform.position);
            inside.RemoveAll(p => Vector3.Distance(p, start) < 3.5f || p.y < start.y - 15 || p.y > start.y + 15);

            var keepOut = new List<(Vector3 at, float distance)>();
            foreach (var e in RoundDirector.instance.extractionPointList) if (e) keepOut.Add((e.transform.position, 2.6f));
            if (ShopKeeper.instance) keepOut.Add((ShopKeeper.instance.transform.position, 2.5f));
            foreach (var d in Object.FindObjectsByType<ShopKeycardDoor>(FindObjectsSortMode.None)) keepOut.Add((d.transform.position, 2));
            foreach (var p in Links.Neighbours()) keepOut.Add((p, 3));
            // The truck's shutter is shut when the shop loads and looks like a perfect wall. It opens two seconds later.
            var doors = Object.FindObjectsByType<TruckDoor>(FindObjectsSortMode.None).Select(d => d.transform).ToList();
            var mouth = doors.Count > 0 ? doors.OrderBy(d => Flat(d.position - start)).First().position : start;
            mouth.y = start.y;
            bool Far(Vector3 p, float truckDistance)
            {
                foreach (var k in keepOut) if (Flat(p - k.at) < k.distance && Mathf.Abs(p.y - k.at.y) < 5) return false;
                return Flat(p - mouth) >= truckDistance && Flat(p - start) >= truckDistance - .6f;
            }

            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)).ToList();
            var skins = new List<(Bounds box, Spot look)>();
            foreach (var r in renderers)
                foreach (var m in r.sharedMaterials)
                    if (m && Suits(m.name, out bool small, out bool boards)) skins.Add((r.bounds, new Spot { Small = small, Boards = boards, Matter = m.name }));

            Doors.Find();
            refused.Clear();
            var walls = new List<Spot>();
            var floors = new List<Spot>();
            var tried = new HashSet<(int, int, int, int)>();
            foreach (var from in Spread(inside, 40))
            {
                if (!Physics.Raycast(from + Vector3.up * .6f, Vector3.down, out var floor, 3, Wall, Ignore) || floor.normal.y < .95f) continue;
                for (int i = 0; i < 24; i++)
                {
                    var dir = Quaternion.Euler(0, i * 15, 0) * Vector3.forward;
                    if (!Physics.Raycast(floor.point + Vector3.up * 1.05f, dir, out var hit, 12, Wall, Ignore)) continue;
                    var free = hit.point + hit.normal * .75f;
                    free.y = floor.point.y;
                    if (Far(free, 4.5f) && Sign(free)) floors.Add(new Spot { Pos = free, Yaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(floor.point - free, Vector3.up) + Vector3.forward * .001f).eulerAngles.y });
                    if (!Upright(hit)) continue;
                    // Then all along that wall, every 20 cm.
                    var normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                    var right = Vector3.Cross(Vector3.up, normal);
                    float along = Mathf.Round(Vector3.Dot(hit.point, right) / .2f) * .2f - Vector3.Dot(hit.point, right);
                    for (int k = -12; k <= 12; k++)
                    {
                        var at = hit.point + right * (along + k * .2f);
                        if (!tried.Add((Mathf.RoundToInt(at.x * 10), Mathf.RoundToInt(floor.point.y * 2), Mathf.RoundToInt(at.z * 10), Mathf.RoundToInt(hit.normal.x)))) continue;
                        if (!Far(at, 2.95f)) Refuse("too close to the truck or a counter");
                        else if (Physics.Raycast(at + normal * .5f, -normal, out var h, .6f, Wall, Ignore) && Panel(h, skins, out var found)) walls.Add(found);
                    }
                }
            }
            var near = Reachable(walls, start);
            var open = Reachable(floors, start);
            // Nothing at all: the walkable map must have a gap at the truck. Same floor as the truck will do.
            if (near.Count + open.Count == 0)
            {
                near = walls.Where(w => Mathf.Abs(w.Pos.y - start.y) < 1.2f).ToList();
                open = floors.Where(w => Mathf.Abs(w.Pos.y - start.y) < 1.2f).ToList();
            }
            int reached = near.Count;
            near = Best(near, renderers);
            sign = near.Count == 0;
            if (sign) Plugin.Log.LogInfo($"No wall for the poster: {walls.Count} fit, {reached} within reach, none clear of windows. Refused: {(refused.Count == 0 ? "none" : string.Join(", ", refused.OrderByDescending(e => e.Value).Select(e => $"{e.Key} {e.Value}")))}.");
            var options = sign ? open : near;
            spot = default;
            if (options.Count == 0) return false;
            if (previous is Vector3 last && options.Any(o => Vector3.Distance(o.Pos, last) > 2.5f)) options.RemoveAll(o => Vector3.Distance(o.Pos, last) <= 2.5f);
            spot = options[Random.Range(0, options.Count)];
            previous = spot.Pos;
            return true;
        }

        static bool Refuse(string why)
        {
            refused.TryGetValue(why, out int n);
            refused[why] = n + 1;
            return false;
        }

        static float Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;

        /// <summary>The game tags its real walls. Fridges and shelves are flat too, but don't carry the tag. The extraction point's invisible box does.</summary>
        static bool Real(RaycastHit h)
        {
            if (Moves(h) || !h.collider.CompareTag("Wall") || h.collider.GetComponentInParent<ExtractionPoint>()) return false;
            string name = h.collider.name;
            // "Wall Door" is the solid wall on both sides of a doorway.
            return (!name.Contains("Door") || name.StartsWith("Wall Door")) && !name.Contains("Floor") && !name.Contains("Stair") && name != "Collider" && !name.StartsWith("Collider (");
        }

        /// <summary>Keeps the spots one can walk to from the truck without the keycard. No attic, no locked office.</summary>
        static List<Spot> Reachable(List<Spot> spots, Vector3 start)
        {
            if (spots.Count == 0 || !NavMesh.SamplePosition(start, out var from, 4, NavMesh.AllAreas)) return spots;
            var locks = Object.FindObjectsByType<ShopKeycardDoor>(FindObjectsSortMode.None).Select(d => d.transform.position).ToList();
            var path = new NavMeshPath();
            bool Walk(Vector3 pos, float yaw)
            {
                var front = pos + Quaternion.Euler(0, yaw, 0) * Vector3.forward * .9f;
                if (!NavMesh.SamplePosition(front, out var to, 1, NavMesh.AllAreas) || Mathf.Abs(to.position.y - pos.y) > .6f) return false;
                if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
                var c = path.corners;
                for (int i = 1; i < c.Length; i++)
                    foreach (var k in locks)
                    {
                        Vector3 a = c[i - 1], d = c[i] - a, near = a + d * Mathf.Clamp01(Vector3.Dot(k - a, d) / Mathf.Max(.0001f, d.sqrMagnitude));
                        if (Vector3.ProjectOnPlane(near - k, Vector3.up).magnitude < 1.3f && Mathf.Abs(near.y - k.y) < 3) return false;
                    }
                return true;
            }
            return spots.Where(s => Walk(s.Pos, s.Yaw)).ToList();
        }

        /// <summary>Shutters and hinged doors are not walls.</summary>
        static bool Moves(RaycastHit h) => h.rigidbody || h.collider.GetComponentInParent<TruckDoor>() || h.collider.GetComponentInParent<ShopKeycardDoor>();

        /// <summary>Is the wall still behind the poster?</summary>
        internal static bool Backed(Vector3 pos, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            foreach (float y in new[] { .6f, 1.1f, 1.6f })
                for (int i = -1; i <= 1; i++)
                    if (Physics.Raycast(pos + rot * new Vector3(i * .4f, y, .06f), rot * Vector3.back, out var h, .15f, Wall, Ignore) && !Moves(h)) return true;
            return false;
        }

        /// <summary>The walls where the poster covers nothing, away from windows and corners, with room in front.</summary>
        static List<Spot> Best(List<Spot> walls, List<Renderer> renderers)
        {
            // Walls and floors are larger than anything hung on them. Dirt is only paint.
            var panes = new List<Bounds>();
            var things = new List<Bounds>();
            foreach (var r in renderers)
            {
                var b = r.bounds;
                if (r.name.Contains("Glass") || r.name.ToLowerInvariant().Contains("window frame")) panes.Add(b);
                else if (b.size.y < 3.6f && b.size.x < 6 && b.size.z < 6 && b.size.sqrMagnitude > .003f && !(r.sharedMaterial && r.sharedMaterial.name.Contains("Grime"))) things.Add(b);
            }
            float Cost(Spot w)
            {
                var rot = Quaternion.Euler(0, w.Yaw, 0);
                Bounds Box(float half, float low, float high, float near, float far)
                {
                    var b = new Bounds(w.Pos + rot * new Vector3(-half, low, near), Vector3.zero);
                    b.Encapsulate(w.Pos + rot * new Vector3(half, high, far));
                    return b;
                }
                float k = w.Scale, half = Entrance.HalfWidth * k;
                Bounds poster = Box(half, Entrance.Low * k, Entrance.High * k, .005f, .4f), around = Box(half + .2f, Entrance.Low * k, Entrance.High * k, .005f, .3f), floor = Box(.7f, .05f, 1, .1f, 1);
                if (panes.Any(p => p.Intersects(poster))) return float.MaxValue;
                float cost = Front(w.Pos, w.Yaw, 1.2f) ? 0 : 2;
                if (panes.Any(p => p.Intersects(around))) cost += .5f;
                foreach (var t in things) cost += t.Intersects(poster) ? 3 : t.Intersects(around) ? .5f : t.Intersects(floor) ? .7f : 0;
                return cost;
            }
            var scored = walls.Select(w => (spot: w, cost: Cost(w))).Where(w => w.cost < float.MaxValue).ToList();
            if (scored.Count == 0) return new List<Spot>();
            float best = scored.Min(s => s.cost);
            return scored.Where(s => s.cost <= best + .2f).Select(s => s.spot).ToList();
        }

        static IEnumerable<Vector3> Spread(List<Vector3> points, int max)
        {
            var kept = new List<Vector3>();
            foreach (var p in points.OrderBy(_ => Random.value))
            {
                if (kept.Count >= max) break;
                if (kept.All(k => (k - p).sqrMagnitude > .8f)) kept.Add(p);
            }
            return kept;
        }

        static bool Upright(RaycastHit hit) => Mathf.Abs(hit.normal.y) < .03f && Real(hit);

        /// <summary>The poster must hang on one flat wall that suits it, with free floor in front.</summary>
        static bool Panel(RaycastHit hit, List<(Bounds box, Spot look)> skins, out Spot spot)
        {
            spot = default;
            if (!Upright(hit)) return Refuse("not a wall");
            var normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            if (!Physics.Raycast(hit.point + normal * .3f, Vector3.down, out var floor, 2, Wall, Ignore) || floor.normal.y < .98f) return Refuse("no floor");
            var pos = new Vector3(hit.point.x, floor.point.y, hit.point.z);
            var skin = skins.FirstOrDefault(s => { var b = s.box; b.Expand(.05f); return b.Contains(pos + Vector3.up); });
            if (skin.look.Matter == null) return Refuse("other material");
            spot = skin.look;
            var right = Vector3.Cross(Vector3.up, normal);
            float k = spot.Scale;
            var close = skins.Where(s => s.look.Matter == skin.look.Matter && s.box.SqrDistance(pos + Vector3.up) < 4).Select(s => { var b = s.box; b.Expand(.05f); return b; }).ToList();
            for (int i = -2; i <= 2; i++)
                foreach (float y in new[] { Entrance.Low, .7f, 1.2f, 1.7f, Entrance.High })
                {
                    var eye = pos + right * (i * .5f * (Entrance.HalfWidth * k + .02f)) + Vector3.up * (y * k) + normal * .6f;
                    if (!Physics.Raycast(eye, -normal, out var h, .7f, Wall, Ignore) || !Real(h) || Mathf.Abs(h.distance - .6f) > .012f || Vector3.Dot(h.normal, normal) < .99f) return Refuse("not flat or too narrow");
                    var there = h.point;
                    // The same wall, or its neighbour with the same skin.
                    if (!close.Any(b => b.Contains(there))) return Refuse("two materials");
                }
            var rot = Quaternion.LookRotation(normal);
            spot.Pos = pos;
            spot.Yaw = rot.eulerAngles.y;
            if (Physics.CheckBox(pos + normal * .17f + Vector3.up * (k * (Entrance.Low + Entrance.High) / 2), new Vector3(Entrance.HalfWidth * k, 1 * k, .1f), rot, Things, Ignore)) return Refuse("something on it");
            if (Doors.Hit(pos, rot, new Vector3(Entrance.HalfWidth * k, 1, .05f))) return Refuse("behind a door");
            return Front(pos, spot.Yaw) || Refuse("no room in front");
        }

        /// <summary>
        /// Free floor to stand on in front of the poster. One edge may lie on a closed trapdoor: the shop hides one at the foot of a good wall.
        /// Most of the floor is solid, so nobody falls if the trapdoor opens, and the poster stays when it does (placed).
        /// </summary>
        internal static bool Front(Vector3 pos, float yaw, float depth = .5f, bool placed = false)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            var normal = rot * Vector3.forward;
            if (Physics.CheckBox(pos + normal * (.25f + depth / 2) + Vector3.up * 1.06f, new Vector3(.58f, .92f, depth / 2), rot, Things, Ignore)) return false;
            int solid = 0;
            foreach (float x in new[] { -.42f, -.15f, .15f, .42f })
            {
                var eye = pos + normal * .5f + rot * Vector3.right * x + Vector3.up * .3f;
                if (Physics.Raycast(eye, Vector3.down, out var h, .5f, Wall, Ignore) && Mathf.Abs(h.point.y - pos.y) <= .1f) solid++;
                else if (!placed && (!Physics.Raycast(eye, Vector3.down, out h, .5f, Ground, Ignore) || Mathf.Abs(h.point.y - pos.y) > .1f)) return false;
            }
            return solid >= 3;
        }

        static bool Sign(Vector3 p)
        {
            if (Physics.CheckBox(p + Vector3.up * 1.06f, new Vector3(.42f, .95f, .42f), Quaternion.identity, Things, Ignore)) return false;
            if (Doors.Hit(p, Quaternion.identity, new Vector3(.42f, .95f, .42f))) return false;
            foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                if (!Physics.Raycast(p + d * .38f + Vector3.up * .3f, Vector3.down, out var h, .5f, Wall, Ignore) || Mathf.Abs(h.point.y - p.y) > .05f) return false;
            return true;
        }
    }
}
