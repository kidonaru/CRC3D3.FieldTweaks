using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using CrcMove;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    internal sealed class InvisibleWalls
    {
        private static readonly int BackgroundMask = LayerMask.GetMask("BackGround");
        private static readonly Regex WallName = new Regex(@"\AWallCube( \([0-9]+\))?\z");
        private static readonly Regex GroupName = new Regex(@"\Akabe[0-9]*( \([0-9]+\))?\z");
        private const float LookAheadSeconds = 0.1f;
        private const float MaxLookAhead = 10f;
        private readonly Collider[] nearby = new Collider[64];
        private readonly List<BoxCollider> ignored = new List<BoxCollider>();
        private readonly WallGeometry geometry = new WallGeometry();
        private CharacterController player;
        private Vector3 lastCenter;
        private float lastDeltaTime = 1f;

        internal void Tick(CharacterController current)
        {
            if (current == null || !current.enabled || !current.gameObject.activeInHierarchy)
            {
                if (!ReferenceEquals(player, null))
                    Restore();
                return;
            }

            if (player != current)
            {
                Restore();
                player = current;
                lastCenter = player.bounds.center;
            }

            var center = player.bounds.center;
            int count = Physics.OverlapCapsuleNonAlloc(center, center + PredictMovementUntilNextCheck(center), player.height, nearby,
                BackgroundMask, QueryTriggerInteraction.Ignore);
            for (int i = ignored.Count - 1; i >= 0; i--)
            {
                var wall = ignored[i];
                if (wall != null && Array.IndexOf(nearby, wall, 0, count) >= 0)
                    continue;
                if (wall != null)
                    Physics.IgnoreCollision(player, wall, false);
                ignored.RemoveAt(i);
            }

            for (int i = 0; i < count; i++)
            {
                if (!(nearby[i] is BoxCollider wall))
                    continue;

                bool owned = ignored.Contains(wall);
                bool skipped = Physics.GetIgnoreCollision(player, wall);
                if (!owned && (skipped || !IsOutdoorWall(wall)))
                    continue;

                bool clear = IsPassageClear(wall);
                if (clear != skipped)
                    Physics.IgnoreCollision(player, wall, clear);
                if (clear && !owned)
                    ignored.Add(wall);
                else if (!clear && owned)
                    ignored.Remove(wall);
            }
            Array.Clear(nearby, 0, count);
        }

        private Vector3 PredictMovementUntilNextCheck(Vector3 center)
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return Vector3.zero;

            var velocity = (center - lastCenter) / Mathf.Min(dt, lastDeltaTime);
            float longestInterval = Mathf.Max(LookAheadSeconds, dt);
            lastCenter = center;
            lastDeltaTime = dt;
            return Vector3.ClampMagnitude(velocity * longestInterval, MaxLookAhead);
        }

        private bool IsPassageClear(BoxCollider wall)
        {
            var transform = wall.transform;
            if (Mathf.Abs(transform.up.y) < 0.999f)
                return false;

            // 壁の厚み全体を、主人公が横切る幅と高さで調べる。
            var size = Vector3.Scale(wall.size, transform.lossyScale);
            bool alongX = Mathf.Abs(size.x) >= Mathf.Abs(size.z);
            var axis = alongX ? transform.right : transform.forward;
            float length = Mathf.Abs(alongX ? size.x : size.z);
            float depth = Mathf.Abs(alongX ? size.z : size.x);
            var bounds = player.bounds;
            var center = wall.bounds.center;
            float offset = Mathf.Clamp(Vector3.Dot(bounds.center - center, axis), -length / 2, length / 2);
            center += axis * offset;
            center.y = bounds.center.y + player.skinWidth / 2;
            var half = new Vector3(player.radius, bounds.extents.y - player.skinWidth / 2, depth / 2 + player.skinWidth);
            return geometry.IsClear(center, half, Quaternion.LookRotation(Vector3.Cross(axis, Vector3.up)));
        }

        private static bool IsOutdoorWall(BoxCollider wall)
        {
            var group = wall.transform.parent;
            if (group == null || !WallName.IsMatch(wall.name) || !GroupName.IsMatch(group.name))
                return false;

            var bg = wall.GetComponentInParent<MoveBG>();
            if (bg == null || bg.transform.parent == null)
                return false;
            var scene = bg.transform.parent.name;
            return scene == "field_main_world(Clone)" || scene.StartsWith("Exterior_", StringComparison.Ordinal);
        }

        internal void Restore()
        {
            if (player != null)
                foreach (var wall in ignored)
                    if (wall != null)
                        Physics.IgnoreCollision(player, wall, false);
            ignored.Clear();
            player = null;
            geometry.Clear();
        }
    }
}
