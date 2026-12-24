using System.Collections.Generic;
using UnityEngine;

namespace TrophyRoom
{
    /// <summary>Small lights in the floor that run from the door to each trophy still under its sheet.</summary>
    internal sealed class Guide
    {
        static readonly Color Warm = new Color(1, .8f, .42f);

        readonly Transform root;
        readonly List<(MeshRenderer lens, float far)> studs = new List<(MeshRenderer, float)>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        float level;
        bool on;

        internal Guide(Transform parent, IEnumerable<List<Vector3>> paths, bool lit)
        {
            root = Model.Child(parent, "Guide");
            level = lit ? 1 : 0;
            on = true;
            var taken = new List<Vector3>();
            foreach (var path in paths)
                foreach (var p in Trail.Spread(path))
                {
                    if (taken.Exists(q => (q - p.at).sqrMagnitude < .3f * .3f)) continue;
                    taken.Add(p.at);
                    var t = Model.Child(root, "Stud", p.at);
                    Model.Draw(t, "Stud", Model.Prop);
                    studs.Add((Model.Draw(t, "StudGlow", Model.Lamp).GetComponent<MeshRenderer>(), p.far));
                }
        }

        internal bool Off => level <= 0 && !on;
        internal void Stop() => on = false;

        internal void Tick(bool visible)
        {
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            level = Mathf.MoveTowards(level, on ? 1 : 0, Time.deltaTime / 1.5f);
            if (!visible) return;
            foreach (var s in studs)
            {
                // A soft wave walks towards the trophy.
                float wave = Mathf.Pow(.5f + .5f * Mathf.Cos(s.far * .9f - Time.time * 3), 3);
                block.SetColor("_EmissionColor", Warm * (level * (.22f + .78f * wave)));
                s.lens.SetPropertyBlock(block);
            }
        }

        internal void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
