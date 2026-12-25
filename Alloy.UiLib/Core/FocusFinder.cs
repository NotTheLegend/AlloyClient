using System;
using System.Collections.Generic;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Core;

internal static class FocusFinder {

    private const int Overlap = 4; // borders of neighbours can share a few pixels

    // The targets are in tab order
    public static DisplayObject Find(List<DisplayObject> targets, DisplayObject current, FocusDirection direction) {
        if (targets.Count == 0) {
            return null;
        }

        var index = targets.IndexOf(current);
        return direction switch {
            FocusDirection.Next => targets[(index + 1) % targets.Count],
            FocusDirection.Previous => targets[index <= 0 ? targets.Count - 1 : index - 1],
            _ => index == -1 ? targets[0] : FindClosest(targets, current, direction)
        };
    }

    private static DisplayObject FindClosest(List<DisplayObject> targets, DisplayObject current, FocusDirection direction) {
        var from = Turn(current.GetBounds(null), direction);
        var closest = current;
        var closestScore = (int.MaxValue, int.MaxValue);

        foreach (var target in targets) {
            if (target == current) {
                continue;
            }

            var to = Turn(target.GetBounds(null), direction);
            var forward = (to.Min.X + to.Max.X - from.Min.X - from.Max.X) / 2;
            var sideways = Math.Abs(to.Min.Y + to.Max.Y - from.Min.Y - from.Max.Y) / 2;
            var gap = Math.Max(0, Math.Max(to.Min.Y - from.Max.Y, from.Min.Y - to.Max.Y));
            var isAhead = to.Min.X >= from.Max.X - Overlap;
            var isInside = gap == 0 && forward > sideways; // like the delete button of a character row
            if (forward <= 0 || !(isAhead || isInside)) {
                continue;
            }

            var score = (Math.Max(0, to.Min.X - from.Max.X) + gap * 2, sideways);
            if (score.CompareTo(closestScore) < 0) {
                closest = target;
                closestScore = score;
            }
        }

        return closest;
    }

    // Turns it so the direction is always to the right
    private static Box2i Turn(Box2i bounds, FocusDirection direction) => direction switch {
        FocusDirection.Left => new Box2i(-bounds.Max.X, bounds.Min.Y, -bounds.Min.X, bounds.Max.Y),
        FocusDirection.Down => new Box2i(bounds.Min.Y, bounds.Min.X, bounds.Max.Y, bounds.Max.X),
        FocusDirection.Up => new Box2i(-bounds.Max.Y, bounds.Min.X, -bounds.Min.Y, bounds.Max.X),
        _ => bounds
    };
}
