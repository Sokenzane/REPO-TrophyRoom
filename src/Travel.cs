using UnityEngine;

namespace TrophyRoom
{
    internal static class Travel
    {
        static readonly int Ground = LayerMask.GetMask("Default", "PlayerOnlyCollision");

        internal static bool Clear(Vector3 feet)
        {
            foreach (var c in Physics.OverlapCapsule(feet + Vector3.up * .42f, feet + Vector3.up * 1.5f, .34f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!PlayerAvatar.instance || !c.transform.IsChildOf(PlayerAvatar.instance.transform.root)) return false;
            return true;
        }

        /// <summary>A free place to stand in front of the way in.</summary>
        internal static Vector3 Outside(Vector3 door, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            for (float z = .9f; z < 3.6f; z += .55f)
                for (int i = 0; i < 5; i++)
                {
                    var p = door + rot * new Vector3((i + 1) / 2 * (i % 2 == 0 ? .6f : -.6f), 0, z);
                    if (Physics.Linecast(door + rot * Vector3.forward * .5f + Vector3.up * .9f, p + Vector3.up * .9f, 1, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var hit, 1.2f, Ground, QueryTriggerInteraction.Ignore) || hit.normal.y < .85f || hit.rigidbody) continue;
                    if (Clear(hit.point + Vector3.up * .04f)) return hit.point + Vector3.up * .04f;
                }
            return door + rot * Vector3.forward * .9f + Vector3.up * .06f;
        }

        internal static void Release()
        {
            var g = PhysGrabber.instance;
            if (!g) return;
            if (g.grabbed) g.ReleaseObject(-1, .65f);
            g.OverrideGrabDisable(.65f);
        }

        internal static void Warp(Vector3 feet, float yaw)
        {
            var a = PlayerAvatar.instance;
            var p = PlayerController.instance;
            if (!a || !p || !p.rb) return;
            Release();
            float offset = p.col && p.col.enabled ? Mathf.Clamp(p.transform.position.y - p.col.bounds.min.y, 0, 1.1f) : .15f;
            var target = feet + Vector3.up * offset;
            var rot = Quaternion.Euler(0, yaw, 0);
            if (CameraAim.Instance)
            {
                CameraAim.Instance.SetPlayerAim(rot, true);
                CameraAim.Instance.OverrideNoSmooth(.25f);
            }
            p.transform.SetPositionAndRotation(target, rot);
            p.rb.position = target;
            p.rb.rotation = rot;
            if (!p.rb.isKinematic) p.rb.linearVelocity = Vector3.zero;
            p.Velocity = p.VelocityImpulse = Vector3.zero;
            p.JumpImpulse = false;
            a.transform.SetPositionAndRotation(target, rot);
            a.rb.position = target;
            a.rb.rotation = rot;
            if (!a.rb.isKinematic) a.rb.linearVelocity = Vector3.zero;
            a.clientPosition = a.clientPositionCurrent = target;
            a.clientRotation = a.clientRotationCurrent = rot;
            if (a.playerAvatarVisuals) a.playerAvatarVisuals.visualPosition = target;
            a.FallDamageResetSet(2);
            if (a.playerHealth) a.playerHealth.InvincibleSet(Mathf.Max(2, a.playerHealth.invincibleTimer));
            p.CollisionController.ResetFalling();
        }

        /// <summary>Host: anything that ended up in the room goes back in front of the way in (a dead player's head, for instance).</summary>
        internal static void ReturnObjects(System.Func<Vector3, bool> inRoom, Vector3 door, float yaw)
        {
            var objects = RoundDirector.instance ? RoundDirector.instance.physGrabObjects : null;
            if (objects == null) return;
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                var o = objects[i];
                if (!o || !o.rb || o.dead || o.isPlayer || o.GetComponent<PlayerTumble>() || !inRoom(o.transform.position)) continue;
                o.Teleport(Outside(door, yaw) + Vector3.up * .6f, o.transform.rotation);
                Plugin.Log.LogInfo(o.name + " brought back from the trophy room.");
            }
        }
    }
}
