using TMPro;
using UnityEngine;

namespace TrophyRoom
{
    /// <summary>The box next to the exit door that clears the trophies. Lifting its guard is the first step, a long press the second.</summary>
    internal sealed class ClearButton
    {
        /// <summary>The guard falls back by itself after this long without a press, or as soon as the player walks away.</summary>
        const float Patience = 7, Reach = 3;
        const float Button = .055f, Hinge = .168f, Lifted = 105, Travel = .024f;

        readonly Transform guard, cap;
        readonly TextMeshPro label;
        readonly Light glow;
        float angle, until, pressed, sunk;
        string text;

        internal bool Open { get; private set; }
        internal Vector3 Center { get; }

        internal ClearButton(Transform room, Vector3 at, float yaw)
        {
            var box = Model.Draw(room, "ClearBox", Model.Prop, at, yaw);
            cap = Model.Draw(box, "ClearButton", Model.Prop, new Vector3(0, Button, .17f));
            guard = Model.Draw(box, "ClearGuard", Model.Prop, new Vector3(0, Hinge, .18f));
            label = Model.Text(box, new Vector3(0, -.131f, .1775f), Vector3.forward, new Vector2(.306f, .07f), .03f, new Color(.1f, .062f, .028f));
            glow = Model.Child(box, "Lamp", new Vector3(0, Button, .42f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1, .22f, .14f);
            glow.range = 1.1f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
            Center = box.TransformPoint(new Vector3(0, Button, .2f));
        }

        internal void Lift()
        {
            Open = true;
            until = Time.time + Patience;
            Sound.Play(Cue.Light, Center, .8f);
        }

        /// <summary>The player is holding the key: 0 to 1. The button sinks with it and the guard waits.</summary>
        internal void Press(float progress)
        {
            pressed = progress;
            if (progress > 0) until = Mathf.Max(until, Time.time + 2);
        }

        internal void Shut()
        {
            if (!Open) return;
            Open = false;
            Sound.Play(Cue.Light, Center, .6f);
        }

        internal void Tick(Vector3 eye, bool visible)
        {
            if (Open && (Time.time > until || (eye - Center).sqrMagnitude > Reach * Reach)) Shut();
            glow.enabled = visible && Open;
            if (!visible) return;
            string now = Lang.T("CLEAR ALL TROPHIES", "VIDER LES TROPHÉES");
            if (text != now) label.text = "<b>" + (text = now) + "</b>";
            angle = Mathf.MoveTowards(angle, Open ? Lifted : 0, Time.deltaTime * (Open ? 420 : 620));
            guard.localRotation = Quaternion.Euler(-angle, 0, 0);
            sunk = Mathf.MoveTowards(sunk, pressed, Time.deltaTime * 6);
            cap.localPosition = new Vector3(0, Button, .17f - Travel * sunk);
            glow.intensity = .9f + 1.6f * pressed;
            pressed = 0;
        }
    }
}
